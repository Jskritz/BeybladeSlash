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

    // Change durability based on a speed value (negative speed will heal)
    public void ChangeDurability(float speed)
    {
        float loss = Mathf.Abs(speed);
        durability -= loss;
        durability = Mathf.Max(0f, durability);

        Debug.Log($"Changing durability by {loss} (from speed {speed})");

        if (durability <= 0f)
        {
            GameManager.GameOver(this.gameObject);
        }
    }
}