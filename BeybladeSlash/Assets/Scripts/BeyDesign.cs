using UnityEngine;

// How one bey looks. It holds no gameplay values, so any look can go on any bey.
[CreateAssetMenu(fileName = "BeyDesign", menuName = "Beyblade/Bey Design")]
public class BeyDesign : ScriptableObject
{
    public Sprite body;

    [Tooltip("The body smeared by rotation, faded in as the spin gets fast")]
    public Sprite blur;

    [Tooltip("White silhouette of the body, flashed on impact")]
    public Sprite flash;

    [Tooltip("Colour of the aura, trail and wind-up sparks")]
    public Color energyColor = Color.white;
}
