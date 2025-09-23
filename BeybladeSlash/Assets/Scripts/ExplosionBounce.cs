using UnityEngine;
using System.Collections;

public class ExplosionBounce : MonoBehaviour
{
    public float explosionForce = 10f;
    public float maxSpeedForFullForce = 10f; // Speed at which force multiplier is 1
    public float minAngleForLeastForce = 1f; // Angle (in degrees) at which force multiplier is 1
    public float stopDuration = 0.2f; // Time to freeze objects before bounce
    public float explosionCooldown = 0.3f; // Time after explosion before another can happen
    public float minExplosionForce = 1f; // Minimum explosion force

    private float lastExplosionTime = -999f;

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Player"))
        {
            // Prevent repeated explosions during cooldown
            if (Time.time - lastExplosionTime < explosionCooldown)
                return;

            Rigidbody2D rbA = GetComponent<Rigidbody2D>();
            Rigidbody2D rbB = collision.gameObject.GetComponent<Rigidbody2D>();

            float speedA = rbA != null ? rbA.linearVelocity.magnitude : 0f;
            float speedB = rbB != null ? rbB.linearVelocity.magnitude : 0f;

            // Only the object with the highest speed (or higher instanceID if equal) handles the explosion
            if (
                speedA > speedB ||
                (Mathf.Approximately(speedA, speedB) && rbA.GetInstanceID() > rbB.GetInstanceID())
            )
            {
                Vector2 vA = rbA != null ? rbA.linearVelocity : Vector2.zero;
                Vector2 vB = rbB != null ? rbB.linearVelocity : Vector2.zero;
                Vector2 contactNormal = collision.contacts[0].normal;

                // Relative velocity along the normal
                float relVel = Vector2.Dot(vA - vB, contactNormal);

                // Calculate force for each object
                float forceA = explosionForce * Mathf.Clamp01(Mathf.Abs(Vector2.Dot(vA, contactNormal)) / maxSpeedForFullForce);
                float forceB = explosionForce * Mathf.Clamp01(Mathf.Abs(Vector2.Dot(vB, -contactNormal)) / maxSpeedForFullForce);

                // Directions
                Vector2 dirA = contactNormal;
                Vector2 dirB = -contactNormal;

                StartCoroutine(FreezeAndPushBoth(rbA, rbB, dirA, dirB, forceA, forceB));
                
                // Set cooldown for both objects
                lastExplosionTime = Time.time;
                var otherBounce = rbB != null ? rbB.GetComponent<ExplosionBounce>() : null;
                if (otherBounce != null)
                    otherBounce.lastExplosionTime = Time.time;
            }
        }
    }

    private IEnumerator FreezeAndPushBoth(Rigidbody2D rbA, Rigidbody2D rbB, Vector2 dirA, Vector2 dirB, float forceA, float forceB)
    {
        rbA.linearVelocity = Vector2.zero;
        rbA.angularVelocity = 0f;
        rbA.simulated = false;

        rbB.linearVelocity = Vector2.zero;
        rbB.angularVelocity = 0f;
        rbB.simulated = false;

        yield return new WaitForSeconds(stopDuration);

        rbA.simulated = true;
        rbB.simulated = true;

        rbA.AddForce(dirA * forceA, ForceMode2D.Impulse);
        rbB.AddForce(dirB * forceB, ForceMode2D.Impulse);
    }
}