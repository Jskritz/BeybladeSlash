using UnityEngine;

// Shows a bey's power on the bey itself. A light grows as the gauge fills and pulses once it is full.
// Holding it then gathers a twirl of wind, which bursts when the power is ready to be released and
// stays with the bey while the power is at work.
public class BeyPowerView : MonoBehaviour
{
    [SerializeField] private BeyFeelSettings settings;
    [SerializeField] private SpriteRenderer glow;
    [SerializeField] private SpriteRenderer wind;
    [SerializeField] private SpriteRenderer burst;

    private float windAngle;
    private float burstLeft;
    private bool wasReady;

    public void Draw(float gauge, float charge, bool isPowered, Color color, float dt)
    {
        bool isReady = isPowered || charge >= 1f;
        if (isReady && !wasReady)
            burstLeft = settings.powerBurstTime;
        wasReady = isReady;

        // Faint until ready, so that each step up is unmistakable
        float strength = isReady ? 1f : charge * charge * settings.powerGatherStrength;
        float stored = gauge >= 1f ? settings.powerFullGlow : gauge * gauge * settings.powerFillingGlow;
        float light = Mathf.Max(strength * 0.8f, stored);

        windAngle = Mathf.Repeat(windAngle + Mathf.Lerp(settings.powerWindSpin.x, settings.powerWindSpin.y, strength) *
                                 360f * dt, 360f);
        wind.enabled = strength > 0f;
        wind.color = Fade(Color.Lerp(color, Color.white, 0.35f), strength);
        wind.transform.localRotation = Quaternion.Euler(0f, 0f, windAngle);
        // Draws in toward the bey as it gathers
        wind.transform.localScale = Vector3.one *
            (isReady ? settings.powerWindSize : Mathf.Lerp(settings.powerWindSize * 1.6f, settings.powerWindSize, charge));

        float pulse = 1f + 0.12f * Mathf.Sin(Time.time * settings.powerPulseRate * 2f * Mathf.PI);
        glow.enabled = light > 0f;
        glow.color = Fade(color, light);
        glow.transform.localScale = Vector3.one * (settings.powerGlowSize * (isReady || gauge >= 1f ? pulse : 1f));

        burstLeft = Mathf.Max(0f, burstLeft - dt);
        float t = 1f - burstLeft / settings.powerBurstTime;
        burst.enabled = burstLeft > 0f;
        burst.color = Fade(Color.Lerp(Color.white, color, t), 1f - t);
        burst.transform.localScale = Vector3.one * Mathf.Lerp(0.8f, settings.powerBurstSize, t);
    }

    private static Color Fade(Color color, float alpha)
    {
        color.a = alpha;
        return color;
    }
}
