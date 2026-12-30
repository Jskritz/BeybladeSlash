using System;
using System.Collections.Generic;
using UnityEngine;

// Plays the host's match back a moment late, so that movement stays smooth when packets arrive
// unevenly. Events wait for the same moment, so that sparks appear where the beys are drawn.
public class SnapshotPlayback
{
    private const double MaxDrift = 0.5; // further off than this, jump instead of catching up
    private const float CatchUpRate = 2f;

    private readonly List<MatchSnapshot> snapshots = new List<MatchSnapshot>();
    private readonly Queue<(double time, Action play)> events = new Queue<(double, Action)>();
    private double clock;

    // Seconds shown behind the newest snapshot
    public double Delay { get; set; } = 0.05;

    // The host time currently being shown
    public double Clock => clock;

    // Snapshots can arrive out of order, and an old one is of no use
    public void Add(MatchSnapshot snapshot)
    {
        if (snapshots.Count == 0 || snapshot.time > snapshots[snapshots.Count - 1].time)
            snapshots.Add(snapshot);
    }

    // Events must be scheduled in the order they happened
    public void Schedule(double time, Action play) => events.Enqueue((time, play));

    // Moves the clock on, plays the events now due and gives the two snapshots around this moment
    public bool Advance(float deltaTime, out MatchSnapshot from, out MatchSnapshot to, out float blend)
    {
        from = to = default;
        blend = 0f;
        if (snapshots.Count == 0)
            return false;

        double target = snapshots[snapshots.Count - 1].time - Delay;
        clock += deltaTime;
        if (Math.Abs(target - clock) > MaxDrift)
            clock = target;
        else
            clock += (target - clock) * Mathf.Min(1f, deltaTime * CatchUpRate);

        while (events.Count > 0 && events.Peek().time <= clock)
            events.Dequeue().play();

        while (snapshots.Count > 1 && snapshots[1].time <= clock)
            snapshots.RemoveAt(0);

        from = snapshots[0];
        to = snapshots.Count > 1 ? snapshots[1] : from;
        if (to.time > from.time)
            blend = Mathf.Clamp01((float)((clock - from.time) / (to.time - from.time)));
        return true;
    }
}
