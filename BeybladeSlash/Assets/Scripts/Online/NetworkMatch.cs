using System.Globalization;
using System.Text.RegularExpressions;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// Joins the scene's match to the other player. The host runs the physics, damage and match rules.
// The other device sends grab and release commands and shows what the host sends back.
// Without a connection this does nothing, and both beys are played on this device.
// The beasts are picked once both players are in the scene, and then each device counts down to the start.
public class NetworkMatch : NetworkBehaviour
{
    private const int HostSlot = 0;
    private const int GuestSlot = 1;

    [SerializeField] private GameManager match;

    private readonly SnapshotPlayback playback = new SnapshotPlayback();
    private BeySnapshot[] shown; // guest only: the beys as they are drawn
    private HostCommands hostCommands; // guest only
    private bool isLive;         // both players are in this scene
    private System.Action unsubscribeViews; // host only

    // The match is still waiting to begin when this is called
    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            match.RematchOverride = Rematch;
        }
        else
        {
            BecomeGuest();
            ReadyRpc();
        }
    }

    public override void OnNetworkDespawn()
    {
        CharacterStatus.DurabilityLost -= SendDamage;
        ExplosionBounce.Clashed -= SendClash;
        ExplosionBounce.WallHit -= SendWallHit;
        match.MatchEnded -= SendMatchEnd;
        GameManager.DraftChanged -= SendDraft;
        unsubscribeViews?.Invoke();
        unsubscribeViews = null;
        // The beys can be destroyed first when the game is closing
        if (match.Beys[GuestSlot] != null)
            Launcher(GuestSlot).HeldBeyHit -= SendHeldBeyHit;
    }

    private BeyLauncher Launcher(int slot) => match.Beys[slot].GetComponent<BeyLauncher>();

    private BeyViewDriver View(int slot) => match.Beys[slot].GetComponent<BeyViewDriver>();

    // ----- Host -----

    [Rpc(SendTo.Server)]
    private void ReadyRpc()
    {
        if (isLive)
            return;

        isLive = true;

        CharacterStatus.DurabilityLost += SendDamage;
        ExplosionBounce.Clashed += SendClash;
        ExplosionBounce.WallHit += SendWallHit;
        match.MatchEnded += SendMatchEnd;
        for (int i = 0; i < match.Beys.Count; i++)
            SendViewEvents(i);
        Launcher(GuestSlot).HeldBeyHit += SendHeldBeyHit;
        GameManager.DraftChanged += SendDraft;
        match.OpenDraft(slot => slot == HostSlot);
    }

    private void Rematch()
    {
        // Loaded through the network, so that this object is shared again in the new scene
        if (match.State.IsOver)
            NetworkManager.SceneManager.LoadScene(SceneManager.GetActiveScene().name, LoadSceneMode.Single);
    }

    [Rpc(SendTo.Server)]
    private void RematchRpc() => Rematch();

    [Rpc(SendTo.Server)]
    private void PickRpc(int beast)
    {
        if (isLive)
            match.Pick(GuestSlot, beast);
    }

    private void SendDraft(GameManager changed) =>
        DraftRpc(changed.Draft.firstSlot, changed.Draft.firstPick, changed.Draft.secondPick);

    [Rpc(SendTo.Server)]
    private void GrabRpc()
    {
        if (isLive && !(match.IsRunning && Launcher(GuestSlot).TryGrab()))
            GrabRefusedRpc();
    }

    [Rpc(SendTo.Server)]
    private void ReleaseRpc(Vector2 drag, double seenAt)
    {
        if (isLive && float.IsFinite(drag.x) && float.IsFinite(drag.y))
            Launcher(GuestSlot).Release(drag, seenAt);
    }

    private void FixedUpdate()
    {
        if (!IsSpawned || !IsServer || !isLive)
            return;

        var beys = new BeySnapshot[match.Beys.Count];
        for (int i = 0; i < beys.Length; i++)
        {
            Transform bey = match.Beys[i].transform;
            beys[i] = new BeySnapshot
            {
                position = bey.position,
                angle = bey.eulerAngles.z,
                canGrab = Launcher(i).CanGrab,
                frozen = !match.Beys[i].GetComponent<Rigidbody2D>().simulated,
                powerGauge = match.Beys[i].GetComponent<BeyPower>().Gauge,
                powerCharge = Launcher(i).PowerCharge,
                powered = match.Beys[i].GetComponent<BeyPower>().IsActive
            };
        }

        SnapshotRpc(new MatchSnapshot
        {
            time = Time.fixedTimeAsDouble,
            elapsed = match.State.elapsed,
            beys = beys
        });
    }

    // Anything that happens now shows from the next snapshot on
    private static double EventTime => Time.fixedTimeAsDouble + Time.fixedDeltaTime;

    private void SendDamage(CharacterStatus bey, float loss)
    {
        for (int i = 0; i < match.Beys.Count; i++)
        {
            if (match.Beys[i] == bey)
                DamageRpc(EventTime, i, loss, bey.Durability);
        }
    }

    private void SendHeldBeyHit() => HeldBeyHitRpc(EventTime);

    private void SendClash(Vector2 point, Vector2 normal, float impactSpeed) =>
        ClashRpc(EventTime, point, normal, impactSpeed);

    private void SendWallHit(Vector2 point, Vector2 normal, float impactSpeed, float speed) =>
        WallHitRpc(EventTime, point, normal, impactSpeed, speed);

    private void SendMatchEnd(MatchState state) =>
        MatchEndRpc(EventTime, state.elapsed, state.outcome, state.winner);

    // How a bey reacts on screen is worked out here, so the other device is told what to show
    private void SendViewEvents(int slot)
    {
        BeyViewDriver view = View(slot);
        System.Action<Vector2, float, bool> impact = (normal, speed, fromBey) =>
            ImpactRpc(EventTime, slot, normal, speed, fromBey);
        System.Action<Vector2, float> launch = (direction, power) => LaunchRpc(EventTime, slot, direction, power);

        view.Impacted += impact;
        view.Launched += launch;
        unsubscribeViews += () =>
        {
            view.Impacted -= impact;
            view.Launched -= launch;
        };
    }

    // ----- Guest -----

    private void BecomeGuest()
    {
        TryDelayFromAddress();
        match.IsRemote = true;
        match.RematchOverride = () => RematchRpc();
        match.PickOverride = beast => PickRpc(beast);

        // Kinematic beys don't collide, but can still be pointed at
        for (int i = 0; i < match.Beys.Count; i++)
        {
            Rigidbody2D body = match.Beys[i].GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.linearVelocity = Vector2.zero;
            Launcher(i).enabled = false;
        }

        hostCommands = new HostCommands(this);
        match.Beys[GuestSlot].GetComponent<DraggableLauncher>().Commands = hostCommands;
    }

    // For comparing how online play feels: a web page opened with ?delay=0 (in seconds) uses that playback delay
    private void TryDelayFromAddress()
    {
        Match setting = Regex.Match(Application.absoluteURL, @"[?&]delay=(\d*\.?\d+)");
        if (setting.Success)
            playback.Delay = double.Parse(setting.Groups[1].Value, CultureInfo.InvariantCulture);
    }

    [Rpc(SendTo.NotServer)]
    private void DraftRpc(int firstSlot, int firstPick, int secondPick) =>
        match.ShowDraft(new BeastDraft { firstSlot = firstSlot, firstPick = firstPick, secondPick = secondPick },
            slot => slot == GuestSlot, TravelTime);

    // Seconds a message from the host takes to get here. Taking it off the countdown makes both devices
    // start at the same moment.
    private float TravelTime =>
        NetworkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId) / 2000f;

    [Rpc(SendTo.NotServer)]
    private void GrabRefusedRpc() => match.Beys[GuestSlot].GetComponent<DraggableLauncher>().CancelAim();

    // Takes effect when the guest sees the hit
    [Rpc(SendTo.NotServer)]
    private void HeldBeyHitRpc(double time) => playback.Schedule(time, () => hostCommands.NoteHit(time));

    [Rpc(SendTo.NotServer, Delivery = RpcDelivery.Unreliable)]
    private void SnapshotRpc(MatchSnapshot snapshot) => playback.Add(snapshot);

    [Rpc(SendTo.NotServer)]
    private void DamageRpc(double time, int slot, float loss, float remaining) =>
        playback.Schedule(time, () => match.Beys[slot].SyncDurability(loss, remaining));

    [Rpc(SendTo.NotServer)]
    private void ClashRpc(double time, Vector2 point, Vector2 normal, float impactSpeed) =>
        playback.Schedule(time, () => ExplosionBounce.RaiseClashed(point, normal, impactSpeed));

    [Rpc(SendTo.NotServer)]
    private void WallHitRpc(double time, Vector2 point, Vector2 normal, float impactSpeed, float speed) =>
        playback.Schedule(time, () => ExplosionBounce.RaiseWallHit(point, normal, impactSpeed, speed));

    [Rpc(SendTo.NotServer)]
    private void ImpactRpc(double time, int slot, Vector2 normal, float speed, bool fromBey) =>
        playback.Schedule(time, () => View(slot).ShowImpact(normal, speed, fromBey));

    [Rpc(SendTo.NotServer)]
    private void LaunchRpc(double time, int slot, Vector2 direction, float power) =>
        playback.Schedule(time, () => View(slot).ShowLaunch(direction, power));

    [Rpc(SendTo.NotServer)]
    private void MatchEndRpc(double time, float elapsed, MatchOutcome outcome, int winner) =>
        playback.Schedule(time, () =>
            match.ApplyState(new MatchState { elapsed = elapsed, outcome = outcome, winner = winner }));

    private void Update()
    {
        if (!IsSpawned || IsServer)
            return;

        if (!playback.Advance(Time.deltaTime, out MatchSnapshot from, out MatchSnapshot to, out float blend))
            return;

        for (int i = 0; i < match.Beys.Count; i++)
        {
            Transform bey = match.Beys[i].transform;
            Vector2 position = Vector2.Lerp(from.beys[i].position, to.beys[i].position, blend);
            bey.SetPositionAndRotation(new Vector3(position.x, position.y, bey.position.z),
                Quaternion.Euler(0f, 0f, Mathf.LerpAngle(from.beys[i].angle, to.beys[i].angle, blend)));
            View(i).RemoteFrozen = from.beys[i].frozen;
            View(i).RemotePowerGauge = from.beys[i].powerGauge;
            View(i).RemotePowerCharge = from.beys[i].powerCharge;
            View(i).RemotePowered = from.beys[i].powered;
        }
        shown = from.beys;

        if (!match.State.IsOver)
            match.ApplyState(new MatchState { elapsed = from.elapsed });
    }

    private class HostCommands : IBeyCommands
    {
        private readonly NetworkMatch network;
        private double? hitTime;

        public HostCommands(NetworkMatch network) => this.network = network;

        public bool CanGrab => network.shown != null && network.shown[GuestSlot].canGrab;

        public bool IsHoldBroken => hitTime.HasValue &&
            !network.Launcher(GuestSlot).StillCounts(hitTime.Value, network.playback.Clock);

        public void NoteHit(double time) => hitTime = time;

        public void Grab()
        {
            hitTime = null;
            network.GrabRpc();
        }

        // The host judges the release by what was on this screen when it was made
        public void Release(Vector2 drag) => network.ReleaseRpc(drag, network.playback.Clock);
    }
}
