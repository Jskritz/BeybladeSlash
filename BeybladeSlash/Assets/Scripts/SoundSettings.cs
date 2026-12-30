using UnityEngine;

// Tuning for the sound effects. Values changed while the game is playing are kept after Play mode stops.
[CreateAssetMenu(fileName = "SoundSettings", menuName = "Beyblade/Sound Settings")]
public class SoundSettings : ScriptableObject
{
    [Header("Beys hitting each other")]
    public AudioClip clash;
    [Range(0f, 1f)] public float clashVolume = 1f;
    [Tooltip("Impact speed at which a clash is at full volume")]
    [Min(1f)] public float clashFullSpeed = 20f;
    [Tooltip("Share of the full volume the lightest clash still has")]
    [Range(0f, 1f)] public float clashQuietest = 0.6f;

    [Header("Wall hits")]
    public AudioClip wall;
    [Range(0f, 1f)] public float wallVolume = 0.25f;
    [Tooltip("Slower wall hits are silent")]
    [Min(0f)] public float wallMinImpactSpeed = 2f;
    [Tooltip("Impact speed at which a wall hit is at full volume")]
    [Min(1f)] public float wallFullSpeed = 20f;
    [Range(0f, 1f)] public float wallQuietest = 0.3f;

    [Header("Floor scratching while a bey is held")]
    public AudioClip scratch;
    [Range(0f, 1f)] public float scratchVolume = 0.15f;
    [Tooltip("Seconds to fade in on a grab and out on a release")]
    [Min(0.01f)] public float scratchFade = 0.06f;

    [Header("Variation")]
    [Tooltip("How far a hit's pitch can stray, so that repeats don't sound identical")]
    [Range(0f, 0.2f)] public float pitchJitter = 0.06f;
}
