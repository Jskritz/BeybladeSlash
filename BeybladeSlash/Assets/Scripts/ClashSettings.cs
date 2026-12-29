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

    [Header("Clash feel (set rebound and boost to 0 for Unity's plain bounce)")]
    [Tooltip("How hard an attacker is thrown back off the bey it hits, as a share of its own speed into the hit")]
    [Range(0f, 0.8f)] public float rebound = 0.4f;

    [Tooltip("Extra push apart for both beys, as a share of the impact speed")]
    [Range(0f, 0.5f)] public float boost = 0.15f;

    [Tooltip("The most movement energy rebound and boost can leave, as a share of what both beys had before impact. " +
             "A plain bounce that already keeps more than this is not slowed down.")]
    [Range(0.5f, 0.95f)] public float maxEnergyKept = 0.9f;
}
