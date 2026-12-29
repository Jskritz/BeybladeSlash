using UnityEngine;

// The physics side of grabbing and launching a bey. Only the device that runs the match uses it,
// and it checks every command, whoever it came from.
[RequireComponent(typeof(Rigidbody2D))]
public class BeyLauncher : MonoBehaviour, IBeyCommands
{
    public float maxLaunchForce = 10f;
    public float maxDragDistance = 1f; // Drag distance that gives full force

    [Tooltip("A bey can be grabbed while it moves slower than this, and grabbing stops it")]
    public float grabSpeedThreshold = 3f;

    [Tooltip("A launched bey stops dead once it is slower than this")]
    public float stopVelocityThreshold = 0.1f;

    private Rigidbody2D rb;
    private bool held;
    private bool launched;
    private Vector2 pendingImpulse;

    // Raised with the direction and share of full force as a launch takes effect
    public event System.Action<Vector2, float> Launched;

    public bool CanGrab => enabled && IsSlowerThan(grabSpeedThreshold);

    // The impact pause reads as zero speed, but the bey carries on once it ends
    private bool IsSlowerThan(float speed) => rb.simulated && rb.linearVelocity.magnitude < speed;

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
        if (launched && !held && IsSlowerThan(stopVelocityThreshold))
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
        Launched?.Invoke(pendingImpulse.normalized, pendingImpulse.magnitude / maxLaunchForce);
        pendingImpulse = Vector2.zero;
        launched = true;
    }

    private void Stop()
    {
        rb.linearVelocity = Vector2.zero;
        rb.angularVelocity = 0f;
    }
}
