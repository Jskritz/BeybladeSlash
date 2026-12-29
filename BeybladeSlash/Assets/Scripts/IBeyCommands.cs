using UnityEngine;

// What a player can ask of their bey. Answered on this device when it runs the match, or sent to the host.
public interface IBeyCommands
{
    bool CanGrab { get; }

    // True once a hit has cancelled the hold
    bool IsHoldBroken { get; }

    // Stops the bey and holds it for aiming
    void Grab();

    // Launches a held bey. The drag runs from the release point back to where the bey was grabbed.
    void Release(Vector2 drag);
}
