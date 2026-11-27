using UnityEngine;

// Tuning for the damage formula in ClashDamage.
// Values changed while the game is playing are kept after Play mode stops.
[CreateAssetMenu(fileName = "DamageSettings", menuName = "Beyblade/Damage Settings")]
public class DamageSettings : ScriptableObject
{
    [Header("Clash: clash = maxDamage * min(1, strongerPush / fullDamageSpeed) ^ clashCoefficient")]
    [Tooltip("Most damage one hit can do, such as a full speed hit on a stationary bey")]
    [Min(0f)] public float maxDamage = 40f;

    [Tooltip("Push that reaches maxDamage. Faster pushes do no more damage.")]
    [Min(0.1f)] public float fullDamageSpeed = 20f;

    [Tooltip("Exponent of the speed curve. 1 is a straight line. Higher makes soft hits weaker.")]
    [Min(0.1f)] public float clashCoefficient = 1.5f;

    // TUNING: these two angles control how angled hits and grazes lose damage. Change them freely.
    // The angle is between a bey's movement and the line from its centre to the other bey's centre.
    //   up to aimFullAngle     the whole push counts (the dot product still lowers it with the angle)
    //   between the two        the push fades out on an S-curve
    //   from aimZeroAngle on   the push counts for nothing
    // With 60 and 90, a hit on a stationary bey registers up to about 75 degrees at speed 20,
    // and just under 70 degrees at speed 10. Slower hits stop sooner because of minDamage.
    // Setting both to 90 removes the fade and leaves only the dot product.
    [Header("Aim: fades out the push of angled hits")]
    [Tooltip("Degrees. The fade starts here. Keep it at or below aimZeroAngle.")]
    [Range(0f, 90f)] public float aimFullAngle = 60f;

    [Tooltip("Degrees. The push counts for nothing from here. Lower makes grazes weaker.")]
    [Range(0f, 90f)] public float aimZeroAngle = 90f;

    [Header("Defense: how much meeting a hit protects a bey")]
    [Tooltip("Exponent of defense = balance ^ defenseCoefficient. Lower rewards a weak defense more.")]
    [Min(0.1f)] public float defenseCoefficient = 0.7f;

    [Tooltip("Share of the clash each bey takes in an even head-on. Higher makes head-ons hurt more.")]
    [Range(0f, 1f)] public float headOnDamageCoefficient = 0.2f;

    [Tooltip("Exponent of balance in the stronger bey's damage. It matters only for angled hits. " +
             "Higher means the two damages come together later, closer to equal pushes.")]
    [Min(0.1f)] public float balanceCoefficient = 4f;

    [Header("Cutoff")]
    [Tooltip("A bey takes no damage if its result is below this")]
    [Min(0f)] public float minDamage = 2f;
}
