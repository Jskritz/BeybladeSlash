using UnityEngine;

// The physics side of grabbing and launching a bey. Only the device that runs the match uses it,
// and it checks every command, whoever it came from.
[RequireComponent(typeof(Rigidbody2D))]
public class BeyLauncher : MonoBehaviour, IBeyCommands
{
    public float maxLaunchForce = 10f;
    public float maxDragDistance = 1f; // Drag distance that gives full force

    // A bey can only be grabbed below this speed, and a launched bey stops dead once under it
    public float stopVelocityThreshold = 0.1f;

    // A hit cancels a hold. A release this soon after the player saw the hit still counts.
    [Min(0f)] public float hitReleaseGrace = 0.1f; // seconds

    // Longest the network can take to deliver a release that still counts
    private const double MaxReleaseDelay = 1.0;

    private Rigidbody2D rb;
    private bool held;
    private bool launched;
    private Vector2 pendingImpulse;
    private double? hitTime; // when the held bey was hit

    // Raised when another bey hits this one while it is held
    public event System.Action HeldBeyHit;

    // The impact pause reads as zero speed, but the bey carries on once it ends
    private bool IsSlow => rb.simulated && rb.linearVelocity.magnitude < stopVelocityThreshold;

    public bool CanGrab => enabled && IsSlow;

    public bool IsHoldBroken => hitTime.HasValue && !StillCounts(hitTime.Value, Time.timeAsDouble);

    // Whether a release still launches, given the match time the player was seeing when they let go
    public bool StillCounts(double hitAt, double seenAt) => seenAt <= hitAt + hitReleaseGrace;

    private void Awake() => rb = GetComponent<Rigidbody2D>();

    private void OnDisable()
    {
        held = false;
        pendingImpulse = Vector2.zero;
    }

    void IBeyCommands.Grab() => TryGrab();

    public bool TryGrab()
    {
        if (!CanGrab)
            return false;

        held = true;
        hitTime = null;
        Stop();
        return true;
    }

    public void Release(Vector2 drag) => Release(drag, Time.timeAsDouble);

    // The launch is added to whatever movement a late hit has already given the bey
    public void Release(Vector2 drag, double seenAt)
    {
        if (!held || !enabled)
            return;

        held = false;
        if (hitTime is double hitAt &&
            (!StillCounts(hitAt, seenAt) || Time.timeAsDouble > hitAt + MaxReleaseDelay))
            return;

        pendingImpulse = Vector2.ClampMagnitude(drag, maxDragDistance) / maxDragDistance * maxLaunchForce;
        ApplyPendingImpulse();
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!held || hitTime.HasValue || !collision.gameObject.CompareTag("Player"))
            return;

        // The time the hit first shows on screen
        hitTime = Time.fixedTimeAsDouble + Time.fixedDeltaTime;
        HeldBeyHit?.Invoke();
    }

    private void Update()
    {
        // Only zero the velocity, do not set kinematic, so it can still interact and bounce
        if (launched && !held && IsSlow)
        {
            Stop();
            launched = false;
        }
    }

    private void FixedUpdate() => ApplyPendingImpulse();

    // A release during the impact pause waits for the pause to end
    private void ApplyPendingImpulse()
    {
        if (pendingImpulse == Vector2.zero || !rb.simulated)
            return;

        rb.AddForce(pendingImpulse, ForceMode2D.Impulse);
        pendingImpulse = Vector2.zero;
        launched = true;
    }

    private void Stop()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }
}
