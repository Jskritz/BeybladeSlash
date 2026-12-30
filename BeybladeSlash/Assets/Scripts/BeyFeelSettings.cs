using UnityEngine;

// Tuning for how the beys move on screen. Purely visual: nothing here changes the physics or damage.
// Values changed while the game is playing are kept after Play mode stops.
// Distances are in bey widths, so they stay right if the beys are resized.
[CreateAssetMenu(fileName = "BeyFeelSettings", menuName = "Beyblade/Bey Feel Settings")]
public class BeyFeelSettings : ScriptableObject
{
    [Header("Spin, in turns per second")]
    [Min(0f)] public float idleSpin = 0.9f;

    [Tooltip("Spin at fullSpinSpeed and above. Much over 5 starts to look like it turns backwards.")]
    [Min(0f)] public float fastSpin = 4f;

    [Tooltip("Movement speed that shows the fastest spin")]
    [Min(1f)] public float fullSpinSpeed = 22f;

    [Tooltip("Below 1 makes slow movement already show in the spin")]
    [Range(0.2f, 2f)] public float spinCurve = 0.6f;

    [Tooltip("How quickly the spin rises and falls towards its target, per second")]
    [Min(0.1f)] public float spinUpRate = 14f;
    [Min(0.1f)] public float spinDownRate = 2.5f;

    [Header("Speed effects")]
    [Tooltip("The blur starts to show above this many turns per second and is full at fastSpin")]
    [Min(0f)] public float blurStartSpin = 1.4f;

    [Range(0f, 1f)] public float streakAlpha = 0.85f;

    [Tooltip("Movement speed from which a trail is drawn")]
    [Min(0f)] public float trailSpeed = 6f;
    [Min(0f)] public float trailTime = 0.16f;

    [Header("Wind-up while aiming (all grow with the pull)")]
    [Tooltip("Spin at a full pull")]
    [Min(0f)] public float windUpSpin = 4.6f;

    [Tooltip("How far the spin surges up and down, like an engine revving")]
    [Range(0f, 1f)] public float revDepth = 0.35f;

    [Tooltip("Revs per second at the start and at a full pull")]
    public Vector2 revRate = new Vector2(3f, 9f);

    [Tooltip("How far the top of the bey leans towards the launch direction")]
    [Range(0f, 0.4f)] public float leanDistance = 0.13f;

    [Tooltip("How far the shadow is left behind, which makes the lean read")]
    [Range(0f, 0.4f)] public float pullBackDistance = 0.12f;

    [Tooltip("How much the bey looks tipped over")]
    [Range(0f, 0.5f)] public float leanSquash = 0.22f;

    [Range(0f, 0.1f)] public float shake = 0.03f;

    [Tooltip("Sparks a second thrown backwards at a full pull")]
    [Min(0f)] public float sparkRate = 45f;

    [Header("Impacts")]
    [Tooltip("Impact speed that gives the strongest reaction")]
    [Min(1f)] public float fullImpactSpeed = 30f;

    [Tooltip("Slower impacts show nothing")]
    [Min(0f)] public float minImpactSpeed = 1f;

    [Range(0f, 0.6f)] public float impactSquash = 0.34f;

    [Tooltip("Squash and stretch cycles per second")]
    [Min(1f)] public float wobbleRate = 9f;

    [Tooltip("How quickly the wobble dies away")]
    [Min(1f)] public float wobbleDamping = 10f;

    [Tooltip("How hard a hit knocks the bey off balance")]
    [Min(0f)] public float impactTip = 4f;

    [Tooltip("Seconds the white flash lasts after a hit from another bey")]
    [Min(0.01f)] public float flashTime = 0.14f;

    [Header("Launch")]
    [Range(0f, 0.6f)] public float launchStretch = 0.3f;

    [Header("Power gauge, sizes in bey widths")]
    [Tooltip("The aura starts to show, small and faint, once the gauge is this full")]
    [Range(0f, 1f)] public float powerNearlyFull = 0.85f;

    [Tooltip("Strength of the aura when nearly full, as a share of the full one")]
    [Range(0f, 1f)] public float powerNearlyStrength = 0.4f;

    [Range(0f, 1f)] public float powerAuraAlpha = 0.75f;
    [Range(0f, 1f)] public float powerAuraFlames = 0.35f;
    [Min(1f)] public float powerNearlySize = 1.2f;
    [Min(1f)] public float powerAuraSize = 1.35f;
    [Tooltip("Breaths per second")]
    [Min(0f)] public float powerBreathRate = 0.9f;
    [Tooltip("Turns per second of the faint flames")]
    public float powerAuraFlameSpin = 0.2f;
    [Min(0.01f)] public float powerAuraFadeTime = 0.3f;

    [Tooltip("The shine as the gauge fills: seconds it lasts and width of its sparkle")]
    [Min(0.01f)] public float powerShineTime = 0.6f;
    [Min(0f)] public float powerShineSize = 3f;

    [Header("Power unleashed, sizes in bey widths")]
    [Tooltip("How strongly the light and wind show just before a held power is unleashed")]
    [Range(0f, 1f)] public float powerGatherStrength = 0.6f;

    [Tooltip("Turns per second of the wind, at its faintest and strongest")]
    public Vector2 powerWindSpin = new Vector2(0.8f, 2.6f);
    [Min(1f)] public float powerWindSize = 2.1f;

    [Min(1f)] public float powerOnGlowSize = 2.4f;
    [Range(0f, 1f)] public float powerOnGlowAlpha = 0.75f;
    [Min(1f)] public float powerCoronaSize = 2.6f;
    [Tooltip("Turns per second of the spikes of light")]
    public float powerCoronaSpin = -0.35f;
    [Tooltip("Pulses per second of an empowered bey")]
    [Min(0f)] public float powerPulseRate = 3.5f;
    [Tooltip("Weakest and strongest light on the blade")]
    public Vector2 powerBladeShine = new Vector2(0.25f, 0.6f);
    [Tooltip("Sparkles a second on the rim, and their width")]
    [Min(0f)] public float powerGlintRate = 2.5f;
    [Min(0f)] public float powerGlintSize = 1f;

    [Tooltip("The shock ring thrown out")]
    [Min(0.01f)] public float powerBurstTime = 0.45f;
    [Min(1f)] public float powerBurstSize = 5.5f;

    [Tooltip("Seconds the beast is on screen")]
    [Min(0.1f)] public float powerSpiritTime = 1f;
    [Min(1f)] public float powerSpiritSize = 3.6f;
    [Range(0f, 1f)] public float powerSpiritAlpha = 0.92f;
    [Tooltip("How far the beast drifts up as it fades")]
    [Min(0f)] public float powerSpiritRise = 0.5f;

    [Tooltip("Seconds the unleashed look takes to fade once the power ends, and the size it shrinks to")]
    [Min(0.01f)] public float powerFadeOutTime = 0.5f;
    [Range(0f, 1f)] public float powerFadeOutSize = 0.45f;

    [Tooltip("The power has to be off this long before the beast can appear again")]
    [Min(0f)] public float powerFlareGap = 0.25f;

    [Header("Beast seal and trail, sizes in bey widths")]
    [Tooltip("Seconds the seal takes to be inked, stays whole, then takes to shatter")]
    [Min(0.01f)] public float sealDrawTime = 0.6f;
    [Min(0f)] public float sealHoldTime = 0.35f;
    [Min(0.01f)] public float sealShatterTime = 0.55f;
    [Min(1f)] public float sealSize = 3.6f;
    [Range(0f, 1f)] public float sealAlpha = 0.9f;

    [Tooltip("The light around a bey that leaves a beast trail")]
    [Min(1f)] public float sealGlowSize = 1.5f;
    [Range(0f, 1f)] public float sealGlowAlpha = 0.5f;
    [Range(0f, 1f)] public float beastTrailAlpha = 1f;
    [Tooltip("Seconds of path the flame tail covers, how far apart its tongues are and how much they weave")]
    [Min(0.05f)] public float flameTailTime = 0.5f;
    [Min(0f)] public float flameTailSpread = 0.23f;
    [Min(0f)] public float flameTailWave = 0.09f;
    [Tooltip("Ground covered between shell stones, and seconds each one lasts")]
    [Min(0.1f)] public float shellStoneSpacing = 0.6f;
    [Min(0.1f)] public float shellStoneTime = 1.1f;

    [Header("Balance")]
    [Tooltip("Stiffness and damping of the spring that returns a bey upright")]
    [Min(1f)] public float balanceStiffness = 260f;
    [Min(0f)] public float balanceDamping = 14f;
}
