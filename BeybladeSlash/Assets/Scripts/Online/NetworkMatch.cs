using System.Collections;
using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

// Joins the scene's match to the other player. The host runs the physics, damage and match rules.
// The other device sends grab and release commands and shows what the host sends back.
// Without a connection this does nothing, and both beys are played on this device.
public class NetworkMatch : NetworkBehaviour
{
    private const int HostSlot = 0;
    private const int GuestSlot = 1;

    [SerializeField] private GameManager match;

    // Set by the host just before it reloads the scene for both players
    private static bool startingMatch;

    private readonly SnapshotPlayback playback = new SnapshotPlayback();
    private BeySnapshot[] shown; // guest only: the beys as they are drawn
    private HostCommands hostCommands; // guest only
    private bool isMatch;        // host only: this scene was loaded for both players
    private bool isLive;         // both players are in this scene
    private System.Action unsubscribeViews; // host only

    public override void OnNetworkSpawn()
    {
        if (IsServer)
        {
            isMatch = startingMatch;
            startingMatch = false;
            match.RematchOverride = Rematch;
            if (isMatch)
            {
                match.IsPaused = true;
                ControlBey(-1);
            }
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
        unsubscribeViews?.Invoke();
        unsubscribeViews = null;
        // The beys can be destroyed first when the game is closing
        if (match.Beys[GuestSlot] != null)
            Launcher(GuestSlot).HeldBeyHit -= SendHeldBeyHit;
    }

    // Lets this device drag only the given bey, or none for -1
    private void ControlBey(int slot)
    {
        for (int i = 0; i < match.Beys.Count; i++)
            match.Beys[i].GetComponent<DraggableLauncher>().enabled = i == slot;
    }

    private BeyLauncher Launcher(int slot) => match.Beys[slot].GetComponent<BeyLauncher>();

    private BeyViewDriver View(int slot) => match.Beys[slot].GetComponent<BeyViewDriver>();

    // ----- Host -----

    // Scenes must be loaded through the network while hosting, or this object stops being shared
    private void ReloadScene() =>
        NetworkManager.SceneManager.LoadScene(SceneManager.GetActiveScene().name, LoadSceneMode.Single);

    private void StartMatchForBoth()
    {
        startingMatch = true;
        ReloadScene();
    }

    private IEnumerator StartMatchNextFrame()
    {
        // Lets the joining player's connection finish before the scene changes under it
        yield return null;
        StartMatchForBoth();
    }

    [Rpc(SendTo.Server)]
    private void ReadyRpc()
    {
        if (!isMatch)
        {
            StartCoroutine(StartMatchNextFrame());
        }
        else if (!isLive)
        {
            isLive = true;
            match.IsPaused = false;
            ControlBey(HostSlot);

            CharacterStatus.DurabilityLost += SendDamage;
            ExplosionBounce.Clashed += SendClash;
            ExplosionBounce.WallHit += SendWallHit;
            match.MatchEnded += SendMatchEnd;
            for (int i = 0; i < match.Beys.Count; i++)
                SendViewEvents(i);
            Launcher(GuestSlot).HeldBeyHit += SendHeldBeyHit;
            BeginRpc();
        }
    }

    private void Rematch()
    {
        if (!match.State.IsOver)
            return;

        // A host still waiting for the other player only restarts its own practice
        if (isMatch)
            StartMatchForBoth();
        else
            ReloadScene();
    }

    [Rpc(SendTo.Server)]
    private void RematchRpc() => Rematch();

    [Rpc(SendTo.Server)]
    private void GrabRpc()
    {
        if (isLive && !Launcher(GuestSlot).TryGrab())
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
                frozen = !match.Beys[i].GetComponent<Rigidbody2D>().simulated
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
        match.IsRemote = true;
        match.RematchOverride = () => RematchRpc();
        ControlBey(-1);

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

    [Rpc(SendTo.NotServer)]
    private void BeginRpc()
    {
        isLive = true;
        ControlBey(GuestSlot);
    }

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
