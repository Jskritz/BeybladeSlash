using UnityEngine;

// Tuning for the clash effect. Values changed while the game is playing are kept after Play mode stops.
// For the ranges, X is used for the weakest hits and Y for hits at full strength.
[CreateAssetMenu(fileName = "SparkSettings", menuName = "Beyblade/Spark Settings")]
public class SparkSettings : ScriptableObject
{
    [Tooltip("Impact speed at which the effect reaches full strength")]
    [Min(1f)] public float fullStrengthSpeed = 30f;

    [Header("Flash (set the size to 0, 0 to turn it off)")]
    public Vector2 flashSize = new Vector2(0.7f, 2.8f);
    [Range(0.02f, 0.5f)] public float flashDuration = 0.13f;
    public Color flashColor = new Color(1f, 0.97f, 0.82f, 1f);

    [Header("Shockwave ring (set the size to 0, 0 to turn it off)")]
    public Vector2 ringSize = new Vector2(0.5f, 3.2f);
    [Range(0.02f, 0.8f)] public float ringDuration = 0.22f;
    public Color ringColor = new Color(1f, 0.93f, 0.65f, 0.8f);

    [Header("Sparks")]
    public Vector2 sparkCount = new Vector2(6f, 52f);
    public Vector2 sparkSpeed = new Vector2(5f, 19f);
    [Tooltip("Shortest and longest time a spark lasts, in seconds")]
    public Vector2 sparkLifetime = new Vector2(0.16f, 0.45f);
    [Min(0f)] public float sparkWidth = 0.11f;
    [Tooltip("How far sparks stray, in degrees, from the line where the two beys grind")]
    [Range(0f, 90f)] public float sparkSpread = 35f;
    [Tooltip("Share of sparks that fly off in any direction")]
    [Range(0f, 1f)] public float scatterShare = 0.25f;
    [Tooltip("Starting colour. Sparks turn orange as they fade.")]
    public Color sparkColor = new Color(1f, 0.95f, 0.62f, 1f);

    [Header("Wall hits (sparks only, sharing the spread and colour above; set the count to 0, 0 to turn off)")]
    [Tooltip("World units the sparks start out from where the bey touches, toward the wall's visible edge. " +
             "The wall's collider sits about 0.16 behind that edge.")]
    [Min(0f)] public float wallSparkOutset = 0.08f;
    [Tooltip("Slower wall hits show nothing")]
    [Min(0f)] public float wallMinImpactSpeed = 2f;
    public Vector2 wallSparkCount = new Vector2(3f, 16f);
    public Vector2 wallSparkSpeed = new Vector2(3f, 10f);
    [Tooltip("Shortest and longest time a wall spark lasts, in seconds")]
    public Vector2 wallSparkLifetime = new Vector2(0.1f, 0.25f);
    [Min(0f)] public float wallSparkWidth = 0.08f;
    [Tooltip("A bey at least this fast throws extra sparks. A full power launch starts at about 23.")]
    [Min(0f)] public float wallFastSpeed = 17f;
    [Min(0)] public int wallFastExtraSparks = 6;
}
