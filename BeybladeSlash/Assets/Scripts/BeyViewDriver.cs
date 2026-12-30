using System;
using UnityEngine;

// Feeds a bey's view. The device that runs the match reads it from the physics. A device that
// joined one is moved by the host, so it works out the speed from that and is told about hits.
[RequireComponent(typeof(Rigidbody2D), typeof(DraggableLauncher), typeof(BeyDamageVisual))]
public class BeyViewDriver : MonoBehaviour
{
    [SerializeField] private BeyView view;

    private const float RemoteSmoothing = 20f; // per second, evens out the speed seen from snapshots

    private Rigidbody2D body;
    private DraggableLauncher input;
    private BeyLauncher launcher;
    private BeyDamageVisual damage;
    private BeyPower power;
    private Vector2 velocity;
    private Vector2 lastPosition;

    // Raised for what this device's physics did to the bey, so that it can be passed on
    public event Action<Vector2, float, bool> Impacted;
    public event Action<Vector2, float> Launched;

    // Set on a joined device, where the physics that pauses a bey isn't running
    public bool RemoteFrozen { get; set; }
    public float RemotePowerGauge { get; set; }
    public float RemotePowerCharge { get; set; }
    public bool RemotePowered { get; set; }

    private bool IsRemote => body.bodyType != RigidbodyType2D.Dynamic;

    private void Awake()
    {
        body = GetComponent<Rigidbody2D>();
        input = GetComponent<DraggableLauncher>();
        launcher = GetComponent<BeyLauncher>();
        damage = GetComponent<BeyDamageVisual>();
        power = GetComponent<BeyPower>();
        lastPosition = transform.position;
    }

    private void OnEnable() => launcher.Launched += OnLaunched;

    private void OnDisable() => launcher.Launched -= OnLaunched;

    public void ShowLaunch(Vector2 direction, float power) => view.Launch(direction, power);

    // The normal points from whatever was hit toward this bey
    public void ShowImpact(Vector2 normal, float speed, bool fromBey) => view.Impact(normal, speed, fromBey);

    // After the network has moved the bey for this frame
    private void LateUpdate()
    {
        bool frozen = IsRemote ? RemoteFrozen : !body.simulated;
        Vector2 position = transform.position;

        // The impact pause reads as zero speed, but the bey carries on once it ends
        if (!frozen && Time.deltaTime > 0f)
        {
            velocity = IsRemote
                ? Vector2.Lerp(velocity, (position - lastPosition) / Time.deltaTime,
                               1f - Mathf.Exp(-RemoteSmoothing * Time.deltaTime))
                : body.linearVelocity;
        }
        lastPosition = position;

        view.Apply(new BeyMotion
        {
            velocity = velocity,
            isFrozen = frozen,
            isAiming = input.isDragging,
            aimDirection = input.AimDirection,
            charge = input.Charge,
            spinFactor = damage.SpinFactor,
            powerGauge = IsRemote ? RemotePowerGauge : power.Gauge,
            powerCharge = IsRemote ? RemotePowerCharge : launcher.PowerCharge,
            isPowered = IsRemote ? RemotePowered : power.IsActive
        });
    }

    private void OnLaunched(Vector2 direction, float power)
    {
        ShowLaunch(direction, power);
        Launched?.Invoke(direction, power);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        // A kinematic bey still gets no collisions, but the host's word is the only one that counts
        if (IsRemote)
            return;

        Vector2 normal = (body.position - collision.GetContact(0).point).normalized;
        float speed = Mathf.Abs(Vector2.Dot(collision.relativeVelocity, normal));
        bool fromBey = collision.gameObject.CompareTag("Player");

        ShowImpact(normal, speed, fromBey);
        Impacted?.Invoke(normal, speed, fromBey);
    }
}
