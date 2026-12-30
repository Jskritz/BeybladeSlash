using UnityEngine;

// A bey's beast, the gauge that fills as it moves, and whether its power is at work.
// BeyLauncher starts and ends the power.
[RequireComponent(typeof(Rigidbody2D))]
public class BeyPower : MonoBehaviour
{
    private Rigidbody2D body;
    private float chargeDistance;

    public Beast Beast { get; private set; }
    public float HoldTime { get; private set; }
    public bool IsActive { get; private set; }

    // How full the gauge is, from 0 to 1
    public float Gauge { get; private set; }
    public bool IsReady => Gauge >= 1f;

    public PowerModifiers Modifiers => IsActive ? Beast.power : PowerModifiers.None;

    private void Awake() => body = GetComponent<Rigidbody2D>();

    public void Equip(Beast beast, float holdTime, float fullGaugeDistance)
    {
        Beast = beast;
        HoldTime = holdTime;
        chargeDistance = fullGaugeDistance;
        IsActive = false;
        Gauge = 0f;
    }

    // Spends the gauge
    public void Activate()
    {
        if (!IsReady)
            return;

        IsActive = true;
        Gauge = 0f;
    }

    public void End() => IsActive = false;

    // Every bit of movement counts, whatever caused it, except while the power is at work.
    // Only the device that runs the match moves the body, so only it fills the gauge.
    private void FixedUpdate()
    {
        if (Beast == null || IsActive || !body.simulated)
            return;

        Gauge = Mathf.Min(1f, Gauge + body.linearVelocity.magnitude * Time.fixedDeltaTime / chargeDistance);
    }

    // The speed a bey leaves a bounce with, given the speed it went in with
    public Vector2 AfterBounce(Vector2 bounced, float speedBefore)
    {
        float speed = bounced.magnitude;
        float recovered = Modifiers.bounceSpeedRecovered;
        if (recovered <= 0f || speed <= 0f || speed >= speedBefore)
            return bounced;

        return bounced * (Mathf.Lerp(speed, speedBefore, recovered) / speed);
    }
}
