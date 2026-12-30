using UnityEngine;

public enum BeyPowerCue { Ready, Unleashed }

// Shows a bey's power on the bey itself, in steps that are easy to tell apart:
//   gauge nearly full   a small, faint aura
//   gauge fills         a bright shine, settling into a small aura that breathes
//   held                wind gathers around the bey
//   power unleashed     the beast appears over the bey and shatters, and the blade shines while the
//                       power lasts, leaving its beast's trail
//   power ended         all of that shrinks and fades away
public class BeyPowerView : MonoBehaviour
{
    // For whatever goes along with the look, such as sound
    public static event System.Action<BeyPowerCue, BeyDesign> Cued;

    [SerializeField] private BeyFeelSettings settings;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer flames;
    [SerializeField] private SpriteRenderer wind;
    [SerializeField, Tooltip("The bey's silhouette, a child of the spinning sprite")]
    private SpriteRenderer shine;
    [SerializeField] private SpriteRenderer glint;
    [SerializeField] private BeastSeal seal;
    [SerializeField] private BeastTrail trail;

    private Color color = Color.white;
    private float windAngle;
    private float flameAngle;
    private float aura;                      // how strongly the gauge's aura shows, eased
    private float flareAge = float.MaxValue; // seconds since the beast appeared
    private BeyDesign design;
    private float unreadyTime = float.MaxValue;
    private float fullAge = float.MaxValue;  // seconds since the gauge filled
    private bool wasFull;
    private float power; // how much of the unleashed look is left: 1 while on, then fading to 0

    public void Dress(BeyDesign next)
    {
        design = next;
        color = design.energyColor;
        shine.sprite = design.flash;
        seal.Hide();
        trail.Dress(design.trailStyle, design.energyColor);
    }

    public void Draw(float gauge, float charge, bool isPowered, float dt)
    {
        bool isOn = isPowered || charge >= 1f;

        // A release can leave a moment between the full hold and the launch, which isn't a new flare
        if (isOn && unreadyTime > settings.powerFlareGap)
        {
            flareAge = 0f;
            Cued?.Invoke(BeyPowerCue.Unleashed, design);
        }
        unreadyTime = isOn ? 0f : unreadyTime + dt;
        flareAge += dt;
        power = isOn ? 1f : Mathf.MoveTowards(power, 0f, dt / settings.powerFadeOutTime);

        // Eased, so that the fade neither starts nor stops with a jolt
        float on = Mathf.SmoothStep(0f, 1f, power);
        float shrink = Mathf.Lerp(settings.powerFadeOutSize, 1f, on);

        bool isFull = gauge >= 1f;
        if (isFull && !wasFull)
        {
            fullAge = 0f;
            Cued?.Invoke(BeyPowerCue.Ready, design);
        }
        wasFull = isFull;
        fullAge += dt;

        float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.powerBreathRate * 2f * Mathf.PI);
        DrawAura(isFull, gauge, charge, on, shrink, breath, dt);
        DrawWind(charge, on, dt);
        DrawBlade(on);
        DrawShine(on);

        seal.Draw(ShownArt, IsInked, flareAge, color, on);
        // Left only while the power is really at work: the path behind it fades by itself
        trail.Draw(isPowered);
    }

    private Texture2D ShownArt => PowerLookSwitch.Look is PowerLook.OldInked or PowerLook.OldPop ? design.spirit : design.seal;
    private static bool IsInked => PowerLookSwitch.Look is PowerLook.OldInked or PowerLook.RingInked;

    private void DrawAura(bool isFull, float gauge, float charge, float on, float shrink, float breath, float dt)
    {
        float target = isFull ? 1f : gauge >= settings.powerNearlyFull ? settings.powerNearlyStrength : 0f;
        aura = Mathf.MoveTowards(aura, target, dt / settings.powerAuraFadeTime);

        float soft = aura * settings.powerAuraAlpha * Mathf.Lerp(0.75f, 1f, breath);
        float light = Mathf.Max(on * settings.powerOnGlowAlpha, soft, charge * settings.powerGatherStrength);
        // The light swells for a moment as the gauge fills and as the beast is finished
        float finished = flareAge - seal.ArrivalTime(IsInked);
        float swell = Mathf.Max(Fading(fullAge, settings.powerShineTime),
                                finished < 0f ? 0f : Fading(finished, settings.powerBurstTime));
        float size = Mathf.Lerp(settings.powerNearlySize, settings.powerAuraSize, aura);
        if (on > 0f)
            size = Mathf.Max(size, settings.powerOnGlowSize * shrink);
        Show(glow, color, Mathf.Max(light, swell), size * (1f + 0.7f * swell * swell));

        // Faint flames belong to the gauge only, so that the empowered bey looks like something else
        float faint = on <= 0f && isFull ? settings.powerAuraFlames * Mathf.Lerp(0.6f, 1f, breath) : 0f;
        flameAngle = Mathf.Repeat(flameAngle + settings.powerAuraFlameSpin * 360f * dt, 360f);
        Show(flames, color, faint, settings.powerAuraSize);
        flames.transform.localRotation = Quaternion.Euler(0f, 0f, flameAngle);
    }

    // The blade itself shining
    private void DrawBlade(float on)
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.powerPulseRate * 2f * Mathf.PI);

        // As wide as the bey, so it keeps the size of what it covers
        float blade = on > 0f ? on * Mathf.Lerp(settings.powerBladeShine.x, settings.powerBladeShine.y, pulse)
                              : Fading(fullAge, settings.powerShineTime);
        Show(shine, Color.Lerp(color, Color.white, on > 0f ? 0.25f : 0.8f), blade, 1f);
    }

    // A sparkle: a big one as the gauge fills, then small ones catching the rim of an empowered bey
    private void DrawShine(float on)
    {
        float t = fullAge / settings.powerShineTime;
        Vector2 spot = Vector2.zero;
        float size = 0f;
        float turn = 0f;

        if (t < 1f)
        {
            size = Mathf.Sin(Mathf.Sqrt(t) * Mathf.PI) * settings.powerShineSize;
            turn = 45f * t;
        }
        else if (on > 0f)
        {
            float beat = Time.time * settings.powerGlintRate;
            // Each sparkle lands a good way round from the one before
            float angle = Mathf.Floor(beat) * 2.4f;
            spot = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.4f;
            size = Mathf.Sin(Mathf.Repeat(beat, 1f) * Mathf.PI) * settings.powerGlintSize * on;
        }

        Show(glint, Color.Lerp(color, Color.white, 0.7f), size > 0f ? 1f : 0f, size);
        glint.transform.localPosition = spot;
        glint.transform.localRotation = Quaternion.Euler(0f, 0f, turn);
    }

    // 1 at the start of a moment, easing to 0 by its end
    private static float Fading(float age, float duration)
    {
        float left = 1f - Mathf.Clamp01(age / duration);
        return left * left;
    }

    // Gathers on a held bey, and leaves as the power starts
    private void DrawWind(float charge, float on, float dt)
    {
        float strength = on > 0f ? 0f : charge * charge * settings.powerGatherStrength;
        windAngle = Mathf.Repeat(windAngle + Mathf.Lerp(settings.powerWindSpin.x, settings.powerWindSpin.y, strength) *
                                 360f * dt, 360f);
        // Draws in toward the bey as it gathers
        float size = Mathf.Lerp(settings.powerWindSize * 1.6f, settings.powerWindSize, charge);
        Show(wind, Color.Lerp(color, Color.white, 0.35f), strength, size);
        wind.transform.localRotation = Quaternion.Euler(0f, 0f, windAngle);
    }

    private static void Show(SpriteRenderer part, Color tint, float alpha, float size)
    {
        part.enabled = alpha > 0f;
        tint.a = alpha;
        part.color = tint;
        part.transform.localScale = Vector3.one * size;
    }
}
