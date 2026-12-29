using UnityEngine;

public class CharacterStatus : MonoBehaviour
{
    [SerializeField, Tooltip("Special power gauge")]
    private float specialPowerGauge = 0f;

    [SerializeField, Tooltip("Durability")]
    private float durability = 100f;

    [SerializeField, Tooltip("Beyblade type")]
    private BeybladeType beybladeType = BeybladeType.Balance;

    // Properties to access private fields if needed
    public float SpecialPowerGauge { get => specialPowerGauge; set => specialPowerGauge = value; }
    public float Durability { get => durability; }
    public BeybladeType BeybladeTypeValue { get => beybladeType; }

    // How much of the starting durability is left, from 0 to 1
    public float DurabilityShare => maxDurability > 0f ? durability / maxDurability : 0f;

    private float maxDurability;
    private bool durabilityLocked;

    private void Awake() => maxDurability = durability;

    // Stops any further damage, e.g. once the match is over
    public void LockDurability() => durabilityLocked = true;

    // Raised on every durability change with the bey and the amount lost, which can be zero
    public static event System.Action<CharacterStatus, float> DurabilityLost;

    // Shows a change decided by the device that runs the match
    public void SyncDurability(float loss, float remaining)
    {
        durability = remaining;
        DurabilityLost?.Invoke(this, loss);
    }

    // Takes the damage away from the durability. The sign of the value is ignored.
    public void ChangeDurability(float damage)
    {
        if (durabilityLocked)
            return;

        float loss = Mathf.Abs(damage);
        durability -= loss;
        durability = Mathf.Max(0f, durability);

        Debug.Log($"{name} takes {loss:0.0} damage");
        DurabilityLost?.Invoke(this, loss);
    }
}