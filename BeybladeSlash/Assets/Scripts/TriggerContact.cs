using UnityEngine;

public class TriggerContact : MonoBehaviour
{
    public float triggerCooldown = 0.3f; // Time after trigger before another can happen
    private float lastTriggerTime = -999f;

    private void OnTriggerEnter2D(Collider2D other)
    {
        // Only process if BOTH colliders are triggers
        if (!other.isTrigger)
            return;

        if (other.CompareTag("Player"))
        {
            // Prevent repeated triggers during cooldown
            if (Time.time - lastTriggerTime < triggerCooldown){
                return;
            }

            Rigidbody2D rbA = GetComponent<Rigidbody2D>();
            Rigidbody2D rbB = other.GetComponent<Rigidbody2D>();

            float speedA = rbA != null ? rbA.linearVelocity.magnitude : 0f;
            float speedB = rbB != null ? rbB.linearVelocity.magnitude : 0f;
            
            // Only the slowest object processes the trigger
            bool isThisSlowest = speedA <= speedB;

            if (!isThisSlowest)
            {
                return;
            }
            

            // If one is stopped, use the fastest speed for damage
            float speedDiff = (speedA == 0f || speedB == 0f) ? Mathf.Max(speedA, speedB) : Mathf.Abs(speedA - speedB);

            // Apply durability damage to the slowest object (this)
            CharacterStatus status = GetComponent<CharacterStatus>();
            if (status != null)
            {
                status.ChangeDurability(speedDiff);
            }

            // Set cooldown for both objects
            lastTriggerTime = Time.time;
            var otherContact = other.GetComponent<TriggerContact>();
            if (otherContact != null)
                otherContact.lastTriggerTime = Time.time;
        }
    }
}