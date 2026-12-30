using UnityEngine;

// What a bey is doing, as far as its looks are concerned. Plain data, so a bey that is
// simulated on another device can be drawn from the same values.
[System.Serializable]
public struct BeyMotion
{
    public Vector2 velocity;
    public bool isFrozen;        // held still by the impact pause
    public bool isAiming;
    public Vector2 aimDirection; // unit vector of the launch being aimed
    public float charge;         // 0 to 1, how far the launch is pulled
    public float spinFactor;     // 1 when undamaged, lower as the bey wears out
    public float powerGauge;     // 0 to 1, how full the gauge is
    public float powerCharge;    // 0 to 1, how close a hold is to unleashing the power
    public bool isPowered;       // the power is at work
}
