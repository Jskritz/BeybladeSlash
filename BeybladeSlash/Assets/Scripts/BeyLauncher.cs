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

    private Rigidbody2D rb;
    private bool held;
    private bool launched;
    private Vector2 pendingImpulse;

    // The impact pause reads as zero speed, but the bey carries on once it ends
    private bool IsSlow => rb.simulated && rb.linearVelocity.magnitude < stopVelocityThreshold;

    public bool CanGrab => enabled && IsSlow;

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
        Stop();
        return true;
    }

    // A held bey launches even if it has been hit since it was grabbed
    public void Release(Vector2 drag)
    {
        if (!held || !enabled)
            return;

        held = false;
        pendingImpulse = Vector2.ClampMagnitude(drag, maxDragDistance) / maxDragDistance * maxLaunchForce;
        ApplyPendingImpulse();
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
