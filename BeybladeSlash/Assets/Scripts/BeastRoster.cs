using UnityEngine;

// The beasts on offer. A beast's place in this list is what is sent between devices.
[CreateAssetMenu(fileName = "BeastRoster", menuName = "Beyblade/Beast Roster")]
public class BeastRoster : ScriptableObject
{
    public Beast[] beasts;

    [Tooltip("Distance a bey travels to fill its gauge, in world units. A full pull travels about 20.")]
    [Min(1f)] public float powerChargeDistance = 40f;

    [Tooltip("Seconds a bey with a full gauge must be held for its launch to carry the power")]
    [Min(0.1f)] public float powerHoldTime = 1.5f;

    // An index from another device can't be trusted to be in range
    public Beast Get(int index) => beasts[Mathf.Clamp(index, 0, beasts.Length - 1)];
}
