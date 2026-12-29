using UnityEngine;

// Shows a bey's wear on the bey itself: cracks, and a spin that slows down (drawn by BeyView)
[RequireComponent(typeof(CharacterStatus))]
public class BeyDamageVisual : MonoBehaviour
{
    [SerializeField] private DamageVisualSettings settings;

    [SerializeField, Tooltip("A child of the spinning sprite, so that the cracks turn with it")]
    private SpriteRenderer cracks;

    private CharacterStatus status;

    // The bey's spin as a share of an undamaged bey's
    public float SpinFactor { get; private set; } = 1f;

    private void Awake() => status = GetComponent<CharacterStatus>();

    private void OnEnable() => CharacterStatus.DurabilityLost += OnDurabilityLost;

    private void OnDisable() => CharacterStatus.DurabilityLost -= OnDurabilityLost;

    private void Start() => Refresh();

    private void OnDurabilityLost(CharacterStatus bey, float amount)
    {
        if (bey == status)
            Refresh();
    }

    private void Refresh()
    {
        float share = status.DurabilityShare;
        SpinFactor = Mathf.Lerp(settings.brokenSpinSpeed, 1f, share);

        Sprite sprite = null;
        foreach (DamageVisualSettings.CrackStage stage in settings.crackStages)
        {
            if (share <= stage.durabilityShare)
                sprite = stage.sprite;
        }
        cracks.sprite = sprite;
    }
}
