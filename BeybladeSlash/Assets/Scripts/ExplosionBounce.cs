using System;
using System.Collections;
using UnityEngine;

// Unity solves the bounce itself (see the BeybladeBounce physics material). This adds the
// clash on top: a short pause on impact, after which both beys carry on with their bounce.
public class ExplosionBounce : MonoBehaviour
{
    [SerializeField] private ClashSettings settings;

    // Raised once per clash with the contact point and impact speed, e.g. to spawn sparks
    public static event Action<Vector2, float> Clashed;

    private float lastExplosionTime = -999f;
    private Rigidbody2D rb;
    private Vector2 velocityBeforeStep;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        if (settings == null)
            Debug.LogWarning("ExplosionBounce has no ClashSettings, so clashes will only bounce.", this);
    }

    private void FixedUpdate()
    {
        // Runs before each physics step, so this is the velocity going into any collision
        velocityBeforeStep = rb.linearVelocity;
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (settings == null || !collision.gameObject.CompareTag("Player"))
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

        Clashed?.Invoke(contact.point, impactSpeed);

        // Unity has already solved the bounce, so these are the velocities to carry on with
        StartCoroutine(PauseBoth(rb, other.rb, rb.linearVelocity, other.rb.linearVelocity));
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
