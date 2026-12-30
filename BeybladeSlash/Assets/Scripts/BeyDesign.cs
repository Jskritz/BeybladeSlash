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

    [Tooltip("The earlier drawing of the beast, to compare with the seal. Stored like the seal.")]
    public Texture2D spirit;

    [Tooltip("The coiled beast inked over the bey. Alpha is the drawing, red is when each part is inked.")]
    public Texture2D seal;

    [Tooltip("The shape a powered bey leaves behind it")]
    public TrailStyle trailStyle;

    [Tooltip("Colour of the aura, trail, wind-up sparks and power")]
    public Color energyColor = Color.white;

    [Tooltip("Heard as the beast appears over the bey")]
    public AudioClip powerSound;
}
