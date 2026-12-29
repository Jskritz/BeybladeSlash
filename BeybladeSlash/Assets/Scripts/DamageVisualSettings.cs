using UnityEngine;

// Tuning for how damage shows on the beys and the screen. Durability is meant to be felt, not read,
// so these are deliberately coarse.
[CreateAssetMenu(fileName = "DamageVisualSettings", menuName = "Beyblade/Damage Visual Settings")]
public class DamageVisualSettings : ScriptableObject
{
    [System.Serializable]
    public struct CrackStage
    {
        [Tooltip("Shown once the share of durability left is at or below this")]
        [Range(0f, 1f)] public float durabilityShare;
        public Sprite sprite;
    }

    [Header("On the bey")]
    [Tooltip("From least to most damaged")]
    public CrackStage[] crackStages;

    [Tooltip("Spin speed of a broken bey, as a share of the undamaged speed")]
    [Range(0f, 1f)] public float brokenSpinSpeed = 0.3f;

    [Header("Screen warning")]
    [Tooltip("Shown while any bey's share of durability left is at or below this")]
    [Range(0f, 1f)] public float warningShare = 0.25f;

    [Tooltip("The alpha here is the strongest the warning gets")]
    public Color warningColor = new Color(0.8f, 0f, 0f, 0.3f);

    [Tooltip("Share of the strongest warning shown when it starts. It grows from there as the bey wears down.")]
    [Range(0f, 1f)] public float warningStartStrength = 0.4f;

    [Tooltip("Pulses per second")]
    [Min(0f)] public float pulseRate = 1.2f;

    [Tooltip("Share of the colour's alpha that fades in and out with each pulse")]
    [Range(0f, 1f)] public float pulseDepth = 0.35f;

    [Tooltip("Seconds to go from hidden to strongest, or back")]
    [Min(0.01f)] public float fadeTime = 1.5f;
}
