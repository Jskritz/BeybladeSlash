using UnityEngine;

// Shared tuning for beyblade clashes. Both beys use the same asset, and values changed
// while the game is playing are kept after Play mode stops.
[CreateAssetMenu(fileName = "ClashSettings", menuName = "Beyblade/Clash Settings")]
public class ClashSettings : ScriptableObject
{
    [Header("Impact pause")]
    [Tooltip("Seconds both beys freeze at the moment of impact")]
    [Range(0f, 0.25f)] public float pauseDuration = 0.075f;

    [Tooltip("Seconds after a clash before another can pause the beys")]
    [Range(0f, 1f)] public float cooldown = 0.3f;

    [Tooltip("Hits with a lower closing speed bounce without the clash effect")]
    [Min(0f)] public float minImpactSpeed = 1f;
}
