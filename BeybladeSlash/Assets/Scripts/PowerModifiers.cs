using UnityEngine;

// What a beast's power changes while it is active
[System.Serializable]
public struct PowerModifiers
{
    [Tooltip("Speed of the powered launch, as a share of a normal one")]
    [Min(0f)] public float launchSpeed;

    [Tooltip("Damage done to the other bey, as a share of normal")]
    [Min(0f)] public float damageDealt;

    [Tooltip("Damage taken, as a share of normal")]
    [Min(0f)] public float damageTaken;

    [Tooltip("Share of the speed lost to a wall or the other bey that is given back")]
    [Range(0f, 1f)] public float bounceSpeedRecovered;

    public static readonly PowerModifiers None =
        new PowerModifiers { launchSpeed = 1f, damageDealt = 1f, damageTaken = 1f };
}
