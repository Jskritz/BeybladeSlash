using UnityEngine;

// Tuning for the damage numbers. Values changed while the game is playing are kept after Play mode stops.
[CreateAssetMenu(fileName = "DamagePopupSettings", menuName = "Beyblade/Damage Popup Settings")]
public class DamagePopupSettings : ScriptableObject
{
    [Header("What to show")]
    [Tooltip("Also show a 0 for a bey that took no damage in a hit")]
    public bool showZero = true;

    [Tooltip("Show the durability the bey has left under the damage")]
    public bool showRemaining = false;

    [Header("Look")]
    [Min(1f)] public float fontSize = 6f;
    public Color damageColor = Color.white;
    public Color zeroColor = new Color(0.75f, 0.75f, 0.75f, 1f);

    [Header("Movement (distances in world units; the screen is 10 tall)")]
    [Tooltip("How far above the middle of the bey a number starts")]
    public float startHeight = 1f;
    public float riseDistance = 1.4f;
    [Tooltip("Seconds a number stays on screen")]
    [Min(0.2f)] public float duration = 1.5f;
    [Tooltip("Share of the duration that passes before the number starts to fade")]
    [Range(0f, 1f)] public float fadeStart = 0.7f;
}
