using UnityEngine;

// Applies damage when two beys hit. The formula is in ClashDamage.
public class TriggerContact : MonoBehaviour
{
    [SerializeField] private DamageSettings settings;
    public float triggerCooldown = 0.3f; // Time after a hit before another can deal damage
    private float lastTriggerTime = -999f;

    private Rigidbody2D rb;
    private BeyPower power;
    private Vector2 velocityBeforeStep;
    private Vector2 positionBeforeStep;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        power = GetComponent<BeyPower>();
        if (settings == null)
            Debug.LogWarning("TriggerContact has no DamageSettings, so hits will deal no damage.", this);
    }

    private void FixedUpdate()
    {
        // Runs before each physics step, so these are the values going into any collision
        velocityBeforeStep = rb.linearVelocity;
        positionBeforeStep = rb.position;
    }

    // Damage is detected from the collision itself. With continuous collision detection the
    // beys can bounce apart without their slightly larger trigger colliders ever overlapping.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (settings == null || !collision.gameObject.CompareTag("Player"))
            return;

        var otherContact = collision.gameObject.GetComponent<TriggerContact>();
        if (otherContact == null)
            return;

        // Both beys get this call. The first one handles the hit and starts the cooldown for both.
        if (Time.time - lastTriggerTime < triggerCooldown)
            return;

        lastTriggerTime = Time.time;
        otherContact.lastTriggerTime = Time.time;

        float reach = Radius(collision.otherCollider) + Radius(collision.collider);

        ClashDamage.Calculate(settings, velocityBeforeStep, otherContact.velocityBeforeStep,
                              DirectionAtImpact(otherContact, reach), out float damage, out float otherDamage);

        // A bey that takes nothing is reported too, so that both show a number
        ApplyDamage(this, otherContact, damage);
        ApplyDamage(otherContact, this, otherDamage);
    }

    // The unit vector from this bey's centre to the other's at the moment they first touched.
    // Unity's contact normal isn't used: it can be taken at the end of the physics step, when beys
    // that grazed each other have already slid past, turning it by more than 20 degrees.
    private Vector2 DirectionAtImpact(TriggerContact other, float reach)
    {
        Vector2 offset = other.positionBeforeStep - positionBeforeStep;
        Vector2 relativeVelocity = other.velocityBeforeStep - velocityBeforeStep;

        // Find the time t at which |offset + relativeVelocity * t| = reach
        float a = relativeVelocity.sqrMagnitude;
        float b = 2f * Vector2.Dot(offset, relativeVelocity);
        float c = offset.sqrMagnitude - reach * reach;
        float t = 0f; // stays 0 if they were already touching, or aren't moving relative to each other

        if (c > 0f && a > 0.0001f)
        {
            // If straight paths would just miss, this gives the time they are closest
            float root = Mathf.Sqrt(Mathf.Max(0f, b * b - 4f * a * c));
            t = Mathf.Clamp((-b - root) / (2f * a), 0f, Time.fixedDeltaTime);
        }

        return (offset + relativeVelocity * t).normalized;
    }

    private static float Radius(Collider2D beyCollider)
    {
        return ((CircleCollider2D)beyCollider).radius * Mathf.Abs(beyCollider.transform.lossyScale.x);
    }

    // Both beys' powers can change what the formula gave
    private static void ApplyDamage(TriggerContact bey, TriggerContact attacker, float damage)
    {
        CharacterStatus status = bey.GetComponent<CharacterStatus>();
        if (status != null)
            status.ChangeDurability(damage * attacker.power.Modifiers.damageDealt * bey.power.Modifiers.damageTaken);
    }
}
