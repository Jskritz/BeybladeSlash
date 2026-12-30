using UnityEngine;

// Shows a bey's power on the bey itself, in steps that are easy to tell apart:
//   gauge nearly full   a small, faint aura
//   gauge fills         a bright shine, settling into a small aura that breathes
//   held                wind gathers around the bey
//   power unleashed     the beast flares up, and the blade shines with spikes of light until the power ends
//   power ended         all of that shrinks and fades away
// PowerLookSwitch picks between the beast spirit with wind and spikes, and the seal with a beast trail.
public class BeyPowerView : MonoBehaviour
{
    [SerializeField] private BeyFeelSettings settings;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer flames;
    [SerializeField] private SpriteRenderer wind;
    [SerializeField] private SpriteRenderer burst;
    [SerializeField] private SpriteRenderer spirit;
    [SerializeField] private SpriteRenderer corona;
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
    private float unreadyTime = float.MaxValue;
    private float fullAge = float.MaxValue;  // seconds since the gauge filled
    private float coronaAngle;
    private bool wasFull;
    private float power; // how much of the unleashed look is left: 1 while on, then fading to 0

    public void Dress(BeyDesign design)
    {
        color = design.energyColor;
        spirit.sprite = design.spirit;
        shine.sprite = design.flash;
        seal.Dress(design.seal);
        trail.Dress(design.trailStyle, design.energyColor);
    }

    public void Draw(float gauge, float charge, bool isPowered, float dt)
    {
        bool isOn = isPowered || charge >= 1f;

        // A release can leave a moment between the full hold and the launch, which isn't a new flare
        if (isOn && unreadyTime > settings.powerFlareGap)
            flareAge = 0f;
        unreadyTime = isOn ? 0f : unreadyTime + dt;
        flareAge += dt;
        power = isOn ? 1f : Mathf.MoveTowards(power, 0f, dt / settings.powerFadeOutTime);

        // Eased, so that the fade neither starts nor stops with a jolt
        float on = Mathf.SmoothStep(0f, 1f, power);
        float shrink = Mathf.Lerp(settings.powerFadeOutSize, 1f, on);

        bool isFull = gauge >= 1f;
        if (isFull && !wasFull)
            fullAge = 0f;
        wasFull = isFull;
        fullAge += dt;

        float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.powerBreathRate * 2f * Mathf.PI);
        DrawAura(isFull, gauge, charge, on, shrink, breath, dt);
        DrawWind(charge, on, shrink, dt);
        DrawEmpowered(on, shrink, dt);
        DrawShine(on);
        DrawFlare(on, shrink);

        seal.Draw(flareAge, color, PowerLookSwitch.UseSeals ? on : 0f);
        // Left only while the power is really at work: the path behind it fades by itself
        trail.Draw(isPowered && PowerLookSwitch.UseSeals);
        if (!PowerLookSwitch.UseSeals)
            trail.Clear();
    }

    private void DrawAura(bool isFull, float gauge, float charge, float on, float shrink, float breath, float dt)
    {
        float target = isFull ? 1f : gauge >= settings.powerNearlyFull ? settings.powerNearlyStrength : 0f;
        aura = Mathf.MoveTowards(aura, target, dt / settings.powerAuraFadeTime);

        float soft = aura * settings.powerAuraAlpha * Mathf.Lerp(0.75f, 1f, breath);
        // Held close around the bey when there is a beast trail to see behind it
        float onAlpha = PowerLookSwitch.UseSeals ? settings.sealGlowAlpha : settings.powerOnGlowAlpha;
        float onSize = PowerLookSwitch.UseSeals ? settings.sealGlowSize : settings.powerOnGlowSize;
        float light = Mathf.Max(on * onAlpha, soft, charge * settings.powerGatherStrength);
        // The light swells for a moment as the gauge fills and as the power is unleashed
        float unleashed = PowerLookSwitch.UseSeals ? flareAge - settings.sealDrawTime : flareAge;
        float swell = Mathf.Max(Fading(fullAge, settings.powerShineTime),
                                unleashed < 0f ? 0f : Fading(unleashed, settings.powerBurstTime));
        float size = Mathf.Lerp(settings.powerNearlySize, settings.powerAuraSize, aura);
        if (on > 0f)
            size = Mathf.Max(size, onSize * shrink);
        Show(glow, color, Mathf.Max(light, swell), size * (1f + 0.7f * swell * swell));

        // Faint flames belong to the gauge only, so that the empowered bey looks like something else
        float faint = on <= 0f && isFull ? settings.powerAuraFlames * Mathf.Lerp(0.6f, 1f, breath) : 0f;
        flameAngle = Mathf.Repeat(flameAngle + settings.powerAuraFlameSpin * 360f * dt, 360f);
        Show(flames, color, faint, settings.powerAuraSize);
        flames.transform.localRotation = Quaternion.Euler(0f, 0f, flameAngle);
    }

    // Spikes of light behind the bey and the blade itself shining
    private void DrawEmpowered(float on, float shrink, float dt)
    {
        float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.powerPulseRate * 2f * Mathf.PI);

        coronaAngle = Mathf.Repeat(coronaAngle + settings.powerCoronaSpin * 360f * dt, 360f);
        Show(corona, color, PowerLookSwitch.UseSeals ? 0f : on * Mathf.Lerp(0.7f, 0.95f, pulse),
             settings.powerCoronaSize * shrink * Mathf.Lerp(0.92f, 1.06f, pulse));
        corona.transform.localRotation = Quaternion.Euler(0f, 0f, coronaAngle);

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

    private void DrawWind(float charge, float on, float shrink, float dt)
    {
        // With a beast trail the wind only gathers during the hold, and leaves as the power starts
        float gathering = charge * charge * settings.powerGatherStrength;
        float strength = PowerLookSwitch.UseSeals ? (on > 0f ? 0f : gathering) : Mathf.Max(on, gathering);
        windAngle = Mathf.Repeat(windAngle + Mathf.Lerp(settings.powerWindSpin.x, settings.powerWindSpin.y, strength) *
                                 360f * dt, 360f);
        // Draws in toward the bey as it gathers
        float size = on > 0f ? settings.powerWindSize * shrink
            : Mathf.Lerp(settings.powerWindSize * 1.6f, settings.powerWindSize, charge);
        Show(wind, Color.Lerp(color, Color.white, 0.35f), strength, size);
        wind.transform.localRotation = Quaternion.Euler(0f, 0f, windAngle);
    }

    // A shock ring, and the beast bursting up over the bey before it fades away
    private void DrawFlare(float on, float shrink)
    {
        float ring = PowerLookSwitch.UseSeals ? 1f : Mathf.Clamp01(flareAge / settings.powerBurstTime);
        Show(burst, Color.Lerp(Color.white, color, ring), ring < 1f ? 1f - ring * ring : 0f,
             Mathf.Lerp(0.8f, settings.powerBurstSize, 1f - (1f - ring) * (1f - ring)));

        float t = Mathf.Clamp01(flareAge / settings.powerSpiritTime);
        float alpha = t < 1f && !PowerLookSwitch.UseSeals
            ? Mathf.Clamp01((1f - t) / 0.35f) * settings.powerSpiritAlpha * on : 0f;
        float grow = Mathf.Clamp01(t / 0.2f);
        float overshoot = Mathf.Sin(grow * Mathf.PI) * 0.15f;
        float size = settings.powerSpiritSize * shrink * (Mathf.Lerp(0.3f, 1f, grow) + overshoot + 0.18f * t);
        // Arrives white hot, then takes the beast's colour
        Show(spirit, Color.Lerp(Color.white, color, Mathf.Clamp01((t - 0.1f) / 0.25f)), alpha, size);
        // It stays upright over the bey while it rises
        spirit.transform.localPosition = Vector3.up * (settings.powerSpiritRise * t);
    }

    private static void Show(SpriteRenderer part, Color tint, float alpha, float size)
    {
        part.enabled = alpha > 0f;
        tint.a = alpha;
        part.color = tint;
        part.transform.localScale = Vector3.one * size;
    }
}
