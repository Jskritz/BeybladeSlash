using UnityEngine;

// Draws the clash effect where two beys hit. One of these in the scene reuses the same
// three particle systems for every clash.
public class ClashSparks : MonoBehaviour
{
    [SerializeField] private SparkSettings settings;
    [SerializeField] private ParticleSystem flash;
    [SerializeField] private ParticleSystem ring;
    [SerializeField] private ParticleSystem sparks;

    private void OnEnable() => ExplosionBounce.Clashed += Play;

    private void OnDisable() => ExplosionBounce.Clashed -= Play;

    // The normal is the line between the two beys at the point of contact
    public void Play(Vector2 point, Vector2 normal, float impactSpeed)
    {
        if (settings == null)
            return;

        float strength = Mathf.Clamp01(impactSpeed / settings.fullStrengthSpeed);
        Vector3 position = new Vector3(point.x, point.y, transform.position.z);

        EmitBurst(flash, position, Between(settings.flashSize, strength), settings.flashDuration,
                  settings.flashColor, Random.Range(0f, 360f));
        EmitBurst(ring, position, Between(settings.ringSize, strength), settings.ringDuration,
                  settings.ringColor, 0f);
        EmitSparks(position, normal, strength);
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

    private void EmitSparks(Vector3 position, Vector2 normal, float strength)
    {
        if (sparks == null)
            return;

        Vector2 grindLine = Vector2.Perpendicular(normal);
        int count = Mathf.RoundToInt(Between(settings.sparkCount, strength));
        float topSpeed = Between(settings.sparkSpeed, strength);

        for (int i = 0; i < count; i++)
        {
            Vector2 direction;
            if (Random.value < settings.scatterShare)
            {
                direction = Random.insideUnitCircle.normalized;
            }
            else
            {
                // Alternate between the two ends of the grind line
                Vector2 side = i % 2 == 0 ? grindLine : -grindLine;
                float angle = Random.Range(-settings.sparkSpread, settings.sparkSpread);
                direction = Quaternion.Euler(0f, 0f, angle) * side;
            }

            var particle = new ParticleSystem.EmitParams
            {
                position = position,
                velocity = direction * (topSpeed * Random.Range(0.35f, 1f)),
                startSize = settings.sparkWidth * Random.Range(0.6f, 1.3f),
                startLifetime = Random.Range(settings.sparkLifetime.x, settings.sparkLifetime.y),
                startColor = settings.sparkColor
            };
            sparks.Emit(particle, 1);
        }
    }
}
