using UnityEngine;

// Tuning for the sound effects. Values changed while the game is playing are kept after Play mode stops.
[CreateAssetMenu(fileName = "SoundSettings", menuName = "Beyblade/Sound Settings")]
public class SoundSettings : ScriptableObject
{
    [Header("Beys hitting each other")]
    public AudioClip clash;
    [Tooltip("A short clink, for hits that do little or no damage")]
    public AudioClip clashLight;
    [Tooltip("A hit uses the clink when neither bey takes more damage than this")]
    [Min(0f)] public float clashLightMaxDamage = 4f;
    [Range(0f, 1f)] public float clashVolume = 0.6f;
    [Tooltip("Impact speed at which a clash is at full volume")]
    [Min(1f)] public float clashFullSpeed = 22f;
    [Tooltip("Share of the full volume the lightest clash still has")]
    [Range(0f, 1f)] public float clashQuietest = 0.55f;

    [Header("Wall hits")]
    public AudioClip wall;
    [Range(0f, 1f)] public float wallVolume = 0.25f;
    [Tooltip("Slower wall hits are silent")]
    [Min(0f)] public float wallMinImpactSpeed = 2f;
    [Tooltip("Impact speed at which a wall hit is at full volume")]
    [Min(1f)] public float wallFullSpeed = 20f;
    [Range(0f, 1f)] public float wallQuietest = 0.3f;

    [Header("Floor scratching while a bey is held (X when grabbed, Y at a full pull)")]
    public AudioClip scratch;
    [Tooltip("Harsher layer that fades in as the pull grows")]
    public AudioClip scratchHard;
    public Vector2 scratchVolume = new Vector2(0.12f, 0.4f);
    [Tooltip("Playback speed, which also speeds up the pulses in the scraping")]
    public Vector2 scratchPitch = new Vector2(0.7f, 1.15f);
    [Tooltip("Seconds to fade in on a grab and out on a release")]
    [Min(0.01f)] public float scratchFade = 0.06f;

    [Header("Countdown to the start of a match")]
    [Tooltip("On every number")]
    public AudioClip count;
    public AudioClip go;
    [Range(0f, 1f)] public float countdownVolume = 0.6f;

    [Header("End of a match")]
    public AudioClip finish;
    public AudioClip shutter;
    public AudioClip winner;
    public AudioClip draw;
    [Tooltip("The tumbleweed touching something")]
    public AudioClip rustle;
    [Range(0f, 1f)] public float endVolume = 0.6f;
    [Range(0f, 1f)] public float rustleVolume = 0.35f;

    [Header("Beast powers (each beast's own sound is on its design)")]
    [Tooltip("A gauge has filled")]
    public AudioClip powerReady;
    [Range(0f, 1f)] public float powerReadyVolume = 0.8f;
    [Range(0f, 1f)] public float powerVolume = 0.6f;

    [Header("Keeping sounds from piling up (shares of a sound's own volume)")]
    [Tooltip("Left of a sound while a more important one plays")]
    [Range(0f, 1f)] public float duckUnderHigher = 0.3f;
    [Tooltip("Left of a sound once a newer one of the same importance starts")]
    [Range(0f, 1f)] public float duckUnderNewer = 0.6f;
    [Tooltip("Seconds to turn a sound down, and to bring it back")]
    [Min(0.01f)] public float duckTime = 0.08f;
    [Min(0.01f)] public float duckRecoverTime = 0.25f;
    [Tooltip("Sounds of the same importance heard at once. Older ones fade out.")]
    [Min(1)] public int maxAlike = 3;

    [Header("Variation")]
    [Tooltip("How far a hit's pitch can stray, so that repeats don't sound identical")]
    [Range(0f, 0.2f)] public float pitchJitter = 0.06f;
}
