using UnityEngine;

// Shows a bey's power on the bey itself, in steps that are easy to tell apart:
//   gauge nearly full   a small, faint aura
//   gauge full          a soft aura that breathes
//   held                wind gathers around the bey
//   power unleashed     the beast flares up over the bey, and flames and wind stay until the power ends
public class BeyPowerView : MonoBehaviour
{
    [SerializeField] private BeyFeelSettings settings;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer flames;
    [SerializeField] private SpriteRenderer wind;
    [SerializeField] private SpriteRenderer burst;
    [SerializeField] private SpriteRenderer spirit;

    private Color color = Color.white;
    private float windAngle;
    private float flameAngle;
    private float aura;                      // how strongly the gauge's aura shows, eased
    private float flareAge = float.MaxValue; // seconds since the beast appeared
    private float unreadyTime = float.MaxValue;

    public void Dress(BeyDesign design)
    {
        color = design.energyColor;
        spirit.sprite = design.spirit;
    }

    public void Draw(float gauge, float charge, bool isPowered, float dt)
    {
        bool isOn = isPowered || charge >= 1f;

        // A release can leave a moment between the full hold and the launch, which isn't a new flare
        if (isOn && unreadyTime > settings.powerFlareGap)
            flareAge = 0f;
        unreadyTime = isOn ? 0f : unreadyTime + dt;
        flareAge += dt;

        float breath = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.powerBreathRate * 2f * Mathf.PI);
        DrawAura(gauge, charge, isOn, breath, dt);
        DrawWind(charge, isOn, dt);
        DrawFlare(isOn);
    }

    private void DrawAura(float gauge, float charge, bool isOn, float breath, float dt)
    {
        bool isFull = gauge >= 1f;
        float target = isFull ? 1f : gauge >= settings.powerNearlyFull ? settings.powerNearlyStrength : 0f;
        aura = Mathf.MoveTowards(aura, target, dt / settings.powerAuraFadeTime);

        float soft = aura * settings.powerAuraAlpha * Mathf.Lerp(0.65f, 1f, breath);
        float light = isOn ? 1f : Mathf.Max(soft, charge * settings.powerGatherStrength);
        // The flash of the flare swells the light for a moment
        float swell = Mathf.Clamp01(1f - flareAge / settings.powerBurstTime);
        float size = isOn
            ? settings.powerOnGlowSize * (1f + 0.6f * swell)
            : Mathf.Lerp(settings.powerNearlySize, settings.powerAuraSize, aura) * (1f + 0.03f * breath);
        Show(glow, color, light, size);

        // Flames flicker behind the bey: faintly once the gauge is full, fiercely while the power is on
        float fierce = isOn ? 1f : isFull ? settings.powerAuraFlames * Mathf.Lerp(0.6f, 1f, breath) : 0f;
        flameAngle = Mathf.Repeat(flameAngle + (isOn ? settings.powerOnFlameSpin : settings.powerAuraFlameSpin) *
                                  360f * dt, 360f);
        float flicker = isOn ? 1f + 0.07f * Mathf.Sin(Time.time * 37f) : 1f;
        Show(flames, Color.Lerp(color, Color.white, isOn ? 0.2f : 0f), fierce,
             (isOn ? settings.powerOnFlameSize : settings.powerAuraSize) * flicker);
        flames.transform.localRotation = Quaternion.Euler(0f, 0f, flameAngle);
    }

    private void DrawWind(float charge, bool isOn, float dt)
    {
        float strength = isOn ? 1f : charge * charge * settings.powerGatherStrength;
        windAngle = Mathf.Repeat(windAngle + Mathf.Lerp(settings.powerWindSpin.x, settings.powerWindSpin.y, strength) *
                                 360f * dt, 360f);
        // Draws in toward the bey as it gathers
        float size = isOn ? settings.powerWindSize
            : Mathf.Lerp(settings.powerWindSize * 1.6f, settings.powerWindSize, charge);
        Show(wind, Color.Lerp(color, Color.white, 0.35f), strength, size);
        wind.transform.localRotation = Quaternion.Euler(0f, 0f, windAngle);
    }

    // A shock ring, and the beast bursting up over the bey before it fades away
    private void DrawFlare(bool isOn)
    {
        float ring = Mathf.Clamp01(flareAge / settings.powerBurstTime);
        Show(burst, Color.Lerp(Color.white, color, ring), ring < 1f ? 1f - ring * ring : 0f,
             Mathf.Lerp(0.8f, settings.powerBurstSize, 1f - (1f - ring) * (1f - ring)));

        float t = Mathf.Clamp01(flareAge / settings.powerSpiritTime);
        // Lost at once if the hold is broken before the launch
        float alpha = t < 1f && isOn ? Mathf.Clamp01((1f - t) / 0.35f) * settings.powerSpiritAlpha : 0f;
        float grow = Mathf.Clamp01(t / 0.2f);
        float overshoot = Mathf.Sin(grow * Mathf.PI) * 0.15f;
        float size = settings.powerSpiritSize * (Mathf.Lerp(0.3f, 1f, grow) + overshoot + 0.18f * t);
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
