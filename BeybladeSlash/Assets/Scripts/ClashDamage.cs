using UnityEngine;

// The damage each bey takes in a hit. In the comments, X is either bey and Y is the other.
// All inputs are from just before impact. The tuning values are in DamageSettings.
public static class ClashDamage
{
    // directionAB is the unit vector from the centre of A to the centre of B
    public static void Calculate(DamageSettings settings, Vector2 velocityA, Vector2 velocityB,
                                 Vector2 directionAB, out float damageA, out float damageB)
    {
        damageA = 0f;
        damageB = 0f;

        // INPUTS
        //   alongX = velocityX . directionXY    speed toward Y, negative when moving away
        //   cosX   = alongX / speedX            0 if X is stationary
        float alongA = Vector2.Dot(velocityA, directionAB);
        float alongB = Vector2.Dot(velocityB, -directionAB);
        float cosA = Cosine(alongA, velocityA.magnitude);
        float cosB = Cosine(alongB, velocityB.magnitude);

        // PUSH
        //   pushX = max(0, max(alongX, 0) * aimX + min(alongY, 0))
        //   The last term takes away the speed at which Y is retreating
        float pushA = Push(settings, alongA, cosA, alongB);
        float pushB = Push(settings, alongB, cosB, alongA);

        // CLASH
        //   Only the stronger push counts, so the two speeds never add up
        float strongerPush = Mathf.Max(pushA, pushB);
        float weakerPush = Mathf.Min(pushA, pushB);
        if (strongerPush <= 0f)
            return;

        float clash = settings.maxDamage *
            Mathf.Pow(Mathf.Min(1f, strongerPush / settings.fullDamageSpeed), settings.clashCoefficient);

        // DEFENSE
        //   balance goes from 0 (one-sided) to 1 (equal pushes)
        //   headOn goes from 0 (not facing each other) to 1 (straight into each other)
        float balance = weakerPush / strongerPush;
        float defense = Mathf.Pow(balance, settings.defenseCoefficient);
        float headOn = Mathf.Max(cosA, 0f) * Mathf.Max(cosB, 0f);

        // DAMAGE
        //   Both formulas give the same result when balance is 1, so damage doesn't jump
        //   when the other bey becomes the stronger one
        float share = settings.headOnDamageCoefficient;
        float weakerDamage = clash * (1f - (1f - share) * defense * headOn);
        float strongerDamage = clash * defense *
            (share + (1f - share) * (1f - headOn) * Mathf.Pow(balance, settings.balanceCoefficient));

        // CUTOFF
        weakerDamage = Cutoff(settings, weakerDamage);
        strongerDamage = Cutoff(settings, strongerDamage);

        bool aIsStronger = pushA >= pushB;
        damageA = aIsStronger ? strongerDamage : weakerDamage;
        damageB = aIsStronger ? weakerDamage : strongerDamage;
    }

    private static float Cosine(float along, float speed)
    {
        return speed > 0.0001f ? Mathf.Clamp(along / speed, -1f, 1f) : 0f;
    }

    private static float Push(DamageSettings settings, float along, float cos, float otherAlong)
    {
        return Mathf.Max(0f, Mathf.Max(along, 0f) * Aim(settings, cos) + Mathf.Min(otherAlong, 0f));
    }

    // aimX: the share of X's push that counts at its angle (see the TUNING note in DamageSettings)
    //   u    = clamp((cosX - cos(aimZeroAngle)) / (cos(aimFullAngle) - cos(aimZeroAngle)), 0, 1)
    //   aimX = u^2 * (3 - 2u)               the standard S-curve (smoothstep)
    private static float Aim(DamageSettings settings, float cos)
    {
        float cosFull = Mathf.Cos(settings.aimFullAngle * Mathf.Deg2Rad);
        float cosZero = Mathf.Cos(settings.aimZeroAngle * Mathf.Deg2Rad);

        // With no room between the two angles there is no curve, only a cut at aimFullAngle
        if (cosFull - cosZero < 0.0001f)
            return cos >= cosFull ? 1f : 0f;

        float u = Mathf.Clamp01((cos - cosZero) / (cosFull - cosZero));
        return u * u * (3f - 2f * u);
    }

    private static float Cutoff(DamageSettings settings, float damage)
    {
        return damage < settings.minDamage ? 0f : damage;
    }
}
