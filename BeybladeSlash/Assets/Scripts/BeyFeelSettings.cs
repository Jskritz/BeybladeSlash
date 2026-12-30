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

    [Header("Power, sizes in bey widths")]
    [Tooltip("Strength of the light just before the gauge is full, and once it is")]
    [Range(0f, 1f)] public float powerFillingGlow = 0.25f;
    [Range(0f, 1f)] public float powerFullGlow = 0.55f;

    [Tooltip("How strongly the light and wind show just before a held power is ready")]
    [Range(0f, 1f)] public float powerGatherStrength = 0.6f;

    [Tooltip("Turns per second of the wind, at its faintest and strongest")]
    public Vector2 powerWindSpin = new Vector2(0.8f, 2.6f);

    [Min(1f)] public float powerWindSize = 1.75f;
    [Min(1f)] public float powerGlowSize = 1.9f;
    [Min(0f)] public float powerPulseRate = 3f;

    [Tooltip("The ring thrown out as the power becomes ready")]
    [Min(0.01f)] public float powerBurstTime = 0.35f;
    [Min(1f)] public float powerBurstSize = 3.2f;

    [Header("Balance")]
    [Tooltip("Stiffness and damping of the spring that returns a bey upright")]
    [Min(1f)] public float balanceStiffness = 260f;
    [Min(0f)] public float balanceDamping = 14f;
}
