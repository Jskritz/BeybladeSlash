using System;
using System.Collections;
using UnityEngine;

// Unity solves the bounce itself (see the BeybladeBounce physics material). This adds the
// clash on top: a short pause on impact, after which both beys carry on with their bounce.
// Wall hits are only reported, so that effects can react. They have no pause or extra push.
public class ExplosionBounce : MonoBehaviour
{
    [SerializeField] private ClashSettings settings;

    // Raised once per clash with the contact point, contact normal and impact speed, e.g. to spawn sparks
    public static event Action<Vector2, Vector2, float> Clashed;

    // Raised on every wall hit with the contact point, the normal pointing off the wall, the speed
    // into the wall and the bey's whole speed
    public static event Action<Vector2, Vector2, float, float> WallHit;

    // Shows a hit that was resolved on the device that runs the match
    public static void RaiseClashed(Vector2 point, Vector2 normal, float impactSpeed) =>
        Clashed?.Invoke(point, normal, impactSpeed);

    public static void RaiseWallHit(Vector2 point, Vector2 normal, float impactSpeed, float speed) =>
        WallHit?.Invoke(point, normal, impactSpeed, speed);

    private float lastExplosionTime = -999f;
    private Rigidbody2D rb;
    private BeyPower power;
    private Vector2 velocityBeforeStep;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        power = GetComponent<BeyPower>();
        if (settings == null)
            Debug.LogWarning("ExplosionBounce has no ClashSettings, so clashes will only bounce.", this);
    }

    private void FixedUpdate()
    {
        // Runs before each physics step, so this is the velocity going into any collision
        velocityBeforeStep = rb.linearVelocity;
    }

    // Anything a bey collides with that isn't another bey is a wall
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
            Clash(collision);
        else
            ReportWallHit(collision);
    }

    private void ReportWallHit(Collision2D collision)
    {
        ContactPoint2D contact = collision.GetContact(0);

        Vector2 normal = contact.normal;
        if (Vector2.Dot(normal, rb.position - contact.point) < 0f)
            normal = -normal;

        // Unity has already solved the bounce
        rb.linearVelocity = power.AfterBounce(rb.linearVelocity, velocityBeforeStep.magnitude);

        float impactSpeed = -Vector2.Dot(velocityBeforeStep, normal);
        WallHit?.Invoke(contact.point, normal, impactSpeed, velocityBeforeStep.magnitude);
    }

    private void Clash(Collision2D collision)
    {
        if (settings == null)
            return;

        var other = collision.gameObject.GetComponent<ExplosionBounce>();
        if (other == null)
            return;

        // Both beys get this call. The first one handles the clash and starts the cooldown for both.
        if (Time.time - lastExplosionTime <= settings.cooldown)
            return;

        ContactPoint2D contact = collision.GetContact(0);

        // Direction from the other bey to this one
        Vector2 normal = contact.normal;
        if (Vector2.Dot(normal, rb.position - other.rb.position) < 0f)
            normal = -normal;

        float impactSpeed = -Vector2.Dot(velocityBeforeStep - other.velocityBeforeStep, normal);
        if (impactSpeed < settings.minImpactSpeed)
            return;

        lastExplosionTime = Time.time;
        other.lastExplosionTime = Time.time;

        Clashed?.Invoke(contact.point, normal, impactSpeed);

        // Unity has already solved the bounce, so start from its result
        Vector2 velocityA = rb.linearVelocity;
        Vector2 velocityB = other.rb.linearVelocity;
        AddClashFeel(normal, impactSpeed, other, ref velocityA, ref velocityB);
        velocityA = power.AfterBounce(velocityA, velocityBeforeStep.magnitude);
        velocityB = other.power.AfterBounce(velocityB, other.velocityBeforeStep.magnitude);

        StartCoroutine(PauseBoth(rb, other.rb, velocityA, velocityB));
    }

    // Exaggerates the bounce without ever leaving the beys with more energy than they arrived with.
    // The normal points from the other bey (b) to this one (a).
    private void AddClashFeel(Vector2 normal, float impactSpeed, ExplosionBounce other,
                              ref Vector2 velocityA, ref Vector2 velocityB)
    {
        float massA = rb.mass;
        float massB = other.rb.mass;
        float energyBefore = Energy(massA, velocityBeforeStep, massB, other.velocityBeforeStep);
        float energyPlainBounce = Energy(massA, velocityA, massB, velocityB);

        velocityA = AddRebound(velocityA, normal, velocityBeforeStep, impactSpeed);
        velocityB = AddRebound(velocityB, -normal, other.velocityBeforeStep, impactSpeed);

        Vector2 push = normal * (settings.boost * impactSpeed);
        velocityA += push;
        velocityB -= push;

        float energyLimit = Mathf.Min(energyBefore,
            Mathf.Max(energyBefore * settings.maxEnergyKept, energyPlainBounce));
        float energyAfter = Energy(massA, velocityA, massB, velocityB);
        if (energyAfter > energyLimit)
        {
            float scale = Mathf.Sqrt(energyLimit / energyAfter);
            velocityA *= scale;
            velocityB *= scale;
        }
    }

    // Throws an attacker back off the other bey. "away" points from the other bey to this one.
    private Vector2 AddRebound(Vector2 bounced, Vector2 away, Vector2 velocityBefore, float impactSpeed)
    {
        float attackSpeed = -Vector2.Dot(velocityBefore, away);
        if (settings.rebound <= 0f || attackSpeed <= 0f)
            return bounced;

        float shortfall = settings.rebound * attackSpeed - Vector2.Dot(bounced, away);
        if (shortfall <= 0f)
            return bounced;

        // Full effect against a still or oncoming bey. It fades out when the other bey is
        // running away, so catching up to one at a similar speed doesn't reverse the attacker.
        float share = Mathf.Clamp01(impactSpeed / attackSpeed);
        return bounced + away * (shortfall * share);
    }

    private static float Energy(float massA, Vector2 a, float massB, Vector2 b)
    {
        // The common factor of one half is left out because only ratios matter
        return massA * a.sqrMagnitude + massB * b.sqrMagnitude;
    }

    private IEnumerator PauseBoth(Rigidbody2D a, Rigidbody2D b, Vector2 velocityA, Vector2 velocityB)
    {
        Freeze(a);
        Freeze(b);

        yield return new WaitForSeconds(settings.pauseDuration);

        Release(a, velocityA);
        Release(b, velocityB);
    }

    private static void Freeze(Rigidbody2D body)
    {
        body.linearVelocity = Vector2.zero;
        body.angularVelocity = 0f;
        body.simulated = false;
    }

    private static void Release(Rigidbody2D body, Vector2 velocity)
    {
        body.simulated = true;
        body.linearVelocity = velocity;
    }
}
