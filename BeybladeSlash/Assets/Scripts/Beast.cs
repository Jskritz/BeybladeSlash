using UnityEngine;

// One of the beys a player can pick: its name, its look and its power
[CreateAssetMenu(fileName = "Beast", menuName = "Beyblade/Beast")]
public class Beast : ScriptableObject
{
    public string displayName;

    [Tooltip("A few words on the power, shown while picking")]
    public string powerSummary;
    public BeyDesign design;
    public PowerModifiers power = PowerModifiers.None;
}
