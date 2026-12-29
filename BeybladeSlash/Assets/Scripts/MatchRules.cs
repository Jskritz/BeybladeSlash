using System.Collections.Generic;

// Decides when a match ends. Holds no state, so whichever device has authority can run it.
public static class MatchRules
{
    // durabilities holds one entry per player slot
    public static MatchState Evaluate(MatchState state, float duration, IReadOnlyList<float> durabilities)
    {
        if (state.IsOver)
            return state;

        int standing = 0;
        int lastStanding = 0;
        for (int i = 0; i < durabilities.Count; i++)
        {
            if (durabilities[i] > 0f)
            {
                standing++;
                lastStanding = i;
            }
        }

        // A knockout counts even if it lands as the time runs out
        if (standing < durabilities.Count)
        {
            state.outcome = standing == 1 ? MatchOutcome.Win : MatchOutcome.Draw;
            state.winner = lastStanding;
        }
        else if (state.elapsed >= duration)
        {
            state.outcome = MatchOutcome.Draw;
        }

        return state;
    }
}
