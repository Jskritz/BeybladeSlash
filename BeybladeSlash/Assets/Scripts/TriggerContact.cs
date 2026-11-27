using UnityEngine;

public class TriggerContact : MonoBehaviour
{
    public float triggerCooldown = 0.3f; // Time after a hit before another can deal damage
    private float lastTriggerTime = -999f;

    private Rigidbody2D rb;
    private Vector2 velocityBeforeStep;

    private void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
    }

    private void FixedUpdate()
    {
        // Runs before each physics step, so this is the velocity going into any collision
        velocityBeforeStep = rb.linearVelocity;
    }

    // Damage is detected from the collision itself. With continuous collision detection the
    // beys can bounce apart without their slightly larger trigger colliders ever overlapping.
    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (!collision.gameObject.CompareTag("Player"))
            return;

        var otherContact = collision.gameObject.GetComponent<TriggerContact>();
        if (otherContact == null)
            return;

        // Prevent repeated damage during cooldown
        if (Time.time - lastTriggerTime < triggerCooldown)
            return;

        float speedA = velocityBeforeStep.magnitude;
        float speedB = otherContact.velocityBeforeStep.magnitude;

        // Only the slowest object processes the hit
        bool isThisSlowest = speedA <= speedB;

        if (!isThisSlowest)
            return;

        // If one is stopped, use the fastest speed for damage
        float speedDiff = (speedA == 0f || speedB == 0f) ? Mathf.Max(speedA, speedB) : Mathf.Abs(speedA - speedB);

        // Apply durability damage to the slowest object (this)
        CharacterStatus status = GetComponent<CharacterStatus>();
        if (status != null)
        {
            status.ChangeDurability(speedDiff);
        }

        // The other bey takes no damage under this rule. Report that too, so both show a number.
        CharacterStatus otherStatus = otherContact.GetComponent<CharacterStatus>();
        if (otherStatus != null)
        {
            otherStatus.ChangeDurability(0f);
        }

        // Set cooldown for both objects
        lastTriggerTime = Time.time;
        otherContact.lastTriggerTime = Time.time;
    }
}
