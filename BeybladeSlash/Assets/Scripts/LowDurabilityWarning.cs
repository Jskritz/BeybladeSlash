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
        float target = IsAnyBeyInDanger() ? 1f : 0f;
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

    private bool IsAnyBeyInDanger()
    {
        if (match.State.IsOver)
            return false;

        foreach (CharacterStatus bey in match.Beys)
        {
            if (bey.DurabilityShare <= settings.warningShare)
                return true;
        }
        return false;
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
