using UnityEngine;

// Draws the effects where a bey hits another bey or a wall. One of these in the scene reuses
// the same three particle systems for every hit.
public class ClashSparks : MonoBehaviour
{
    [SerializeField] private SparkSettings settings;
    [SerializeField] private ParticleSystem flash;
    [SerializeField] private ParticleSystem ring;
    [SerializeField] private ParticleSystem sparks;

    private void OnEnable()
    {
        ExplosionBounce.Clashed += PlayClash;
        ExplosionBounce.WallHit += PlayWallHit;
    }

    private void OnDisable()
    {
        ExplosionBounce.Clashed -= PlayClash;
        ExplosionBounce.WallHit -= PlayWallHit;
    }

    // The normal is the line between the two beys at the point of contact
    private void PlayClash(Vector2 point, Vector2 normal, float impactSpeed)
    {
        if (settings == null)
            return;

        float strength = Mathf.Clamp01(impactSpeed / settings.fullStrengthSpeed);
        Vector3 position = new Vector3(point.x, point.y, transform.position.z);

        EmitBurst(flash, position, Between(settings.flashSize, strength), settings.flashDuration,
                  settings.flashColor, Random.Range(0f, 360f));
        EmitBurst(ring, position, Between(settings.ringSize, strength), settings.ringDuration,
                  settings.ringColor, 0f);

        // Sparks leave along both ends of the line where the two beys grind
        Vector2 grindLine = Vector2.Perpendicular(normal);
        int count = Mathf.RoundToInt(Between(settings.sparkCount, strength));
        float topSpeed = Between(settings.sparkSpeed, strength);

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = Random.value < settings.scatterShare
                ? Random.insideUnitCircle.normalized
                : Fan(i % 2 == 0 ? grindLine : -grindLine, -settings.sparkSpread, settings.sparkSpread);

            EmitSpark(position, direction * topSpeed, settings.sparkWidth, settings.sparkLifetime);
        }
    }

    // A smaller spray with no flash. The normal points off the wall.
    private void PlayWallHit(Vector2 point, Vector2 normal, float impactSpeed, float speed)
    {
        if (settings == null || impactSpeed < settings.wallMinImpactSpeed)
            return;

        // The bey's whole speed sets the strength, so a fast shallow hit still looks fast
        float strength = Mathf.Clamp01(speed / settings.fullStrengthSpeed);
        Vector2 start = point + normal * settings.wallSparkOutset;
        Vector3 position = new Vector3(start.x, start.y, transform.position.z);

        // Turning this way from the wall line, or the opposite way from its other end, leads off the wall
        Vector2 wallLine = Vector2.Perpendicular(-normal);
        int count = Mathf.RoundToInt(Between(settings.wallSparkCount, strength));
        if (speed >= settings.wallFastSpeed)
            count += settings.wallFastExtraSparks;
        float topSpeed = Between(settings.wallSparkSpeed, strength);

        for (int i = 0; i < count; i++)
        {
            Vector2 direction = i % 2 == 0
                ? Fan(wallLine, 0f, settings.sparkSpread)
                : Fan(-wallLine, -settings.sparkSpread, 0f);

            EmitSpark(position, direction * topSpeed, settings.wallSparkWidth, settings.wallSparkLifetime);
        }
    }

    private static float Between(Vector2 range, float strength) => Mathf.Lerp(range.x, range.y, strength);

    private static void EmitBurst(ParticleSystem system, Vector3 position, float size, float duration,
                                  Color color, float rotation)
    {
        if (system == null || size <= 0f)
            return;

        var particle = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = Vector3.zero,
            startSize = size,
            startLifetime = duration,
            startColor = color,
            rotation = rotation
        };
        system.Emit(particle, 1);
    }

    // The direction turned by a random angle between the two, in degrees
    private static Vector2 Fan(Vector2 direction, float minAngle, float maxAngle)
    {
        return Quaternion.Euler(0f, 0f, Random.Range(minAngle, maxAngle)) * direction;
    }

    // Width and speed vary from spark to spark
    private void EmitSpark(Vector3 position, Vector2 topVelocity, float width, Vector2 lifetime)
    {
        if (sparks == null)
            return;

        var particle = new ParticleSystem.EmitParams
        {
            position = position,
            velocity = topVelocity * Random.Range(0.35f, 1f),
            startSize = width * Random.Range(0.6f, 1.3f),
            startLifetime = Random.Range(lifetime.x, lifetime.y),
            startColor = settings.sparkColor
        };
        sparks.Emit(particle, 1);
    }
}
