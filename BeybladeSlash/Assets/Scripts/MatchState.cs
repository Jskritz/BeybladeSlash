public enum MatchOutcome
{
    InProgress,
    Win,
    Draw
}

// Everything that describes how far a match has got, as plain data so that it can be sent between devices
[System.Serializable]
public struct MatchState
{
    public float elapsed;
    public MatchOutcome outcome;
    public int winner; // Player slot, only meaningful when the outcome is Win

    public bool IsOver => outcome != MatchOutcome.InProgress;
}
