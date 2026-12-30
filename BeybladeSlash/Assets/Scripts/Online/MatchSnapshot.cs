using Unity.Netcode;
using UnityEngine;

// What the host sends every physics step
public struct MatchSnapshot : INetworkSerializable
{
    public double time;   // host time
    public float elapsed; // match clock
    public BeySnapshot[] beys;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref time);
        serializer.SerializeValue(ref elapsed);
        serializer.SerializeValue(ref beys);
    }
}

public struct BeySnapshot : INetworkSerializable
{
    public Vector2 position;
    public float angle;
    public bool canGrab;
    public bool frozen; // held still by the impact pause
    public float powerGauge;
    public float powerCharge;
    public bool powered;

    public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
    {
        serializer.SerializeValue(ref position);
        serializer.SerializeValue(ref angle);
        serializer.SerializeValue(ref canGrab);
        serializer.SerializeValue(ref frozen);
        serializer.SerializeValue(ref powerGauge);
        serializer.SerializeValue(ref powerCharge);
        serializer.SerializeValue(ref powered);
    }
}
