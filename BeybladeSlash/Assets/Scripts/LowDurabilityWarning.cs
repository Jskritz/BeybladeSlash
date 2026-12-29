using UnityEngine;

// Pulses the edges of the screen while a bey is close to breaking
[RequireComponent(typeof(SpriteRenderer))]
public class LowDurabilityWarning : MonoBehaviour
{
    [SerializeField] private DamageVisualSettings settings;
    [SerializeField] private GameManager match;

    private SpriteRenderer vignette;
    private float strength; // 0 is hidden, 1 is fully shown

    private void Awake()
    {
        vignette = GetComponent<SpriteRenderer>();
        vignette.enabled = false;
    }

    private void LateUpdate()
    {
        float target = TargetStrength();
        strength = Mathf.MoveTowards(strength, target, Time.deltaTime / settings.fadeTime);

        vignette.enabled = strength > 0f;
        if (!vignette.enabled)
            return;

        float wave = 0.5f + 0.5f * Mathf.Sin(Time.time * settings.pulseRate * 2f * Mathf.PI);
        Color color = settings.warningColor;
        color.a *= strength * (1f - settings.pulseDepth * wave);
        vignette.color = color;
        CoverScreen();
    }

    // Follows the most worn bey: nothing above warningShare, then stronger the closer it gets to breaking
    private float TargetStrength()
    {
        if (match.State.IsOver)
            return 0f;

        float lowest = 1f;
        foreach (CharacterStatus bey in match.Beys)
            lowest = Mathf.Min(lowest, bey.DurabilityShare);

        if (lowest > settings.warningShare)
            return 0f;

        float depth = Mathf.InverseLerp(settings.warningShare, 0f, lowest);
        return Mathf.Lerp(settings.warningStartStrength, 1f, depth);
    }

    private void CoverScreen()
    {
        Camera cam = Camera.main;
        float height = cam.orthographicSize * 2f;
        Vector2 size = vignette.sprite.bounds.size;
        transform.position = new Vector3(cam.transform.position.x, cam.transform.position.y, transform.position.z);
        transform.localScale = new Vector3(height * cam.aspect / size.x, height / size.y, 1f);
    }
}
