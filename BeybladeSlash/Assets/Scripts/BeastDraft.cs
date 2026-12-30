// The pick before a match: one player chooses a beast, then the other chooses from the rest.
// Plain data, so that the device that runs the match can send it to the other.
public struct BeastDraft
{
    private const int NotYet = -1;

    public int firstSlot; // the player who picks first
    public int firstPick; // beast index, or -1 until made
    public int secondPick;

    public static BeastDraft Open(int firstSlot) =>
        new BeastDraft { firstSlot = firstSlot, firstPick = NotYet, secondPick = NotYet };

    // The player whose turn it is, or -1 once both have picked
    public int ChooserSlot => firstPick == NotYet ? firstSlot : secondPick == NotYet ? 1 - firstSlot : NotYet;

    public bool IsDone => ChooserSlot == NotYet;

    // The beast that player picked, or -1
    public int PickOf(int slot) => slot == firstSlot ? firstPick : secondPick;

    // False if it isn't that player's turn or the beast can't be had
    public bool TryPick(int slot, int beast, int beastCount)
    {
        if (slot != ChooserSlot || beast < 0 || beast >= beastCount || beast == firstPick)
            return false;

        if (firstPick == NotYet)
            firstPick = beast;
        else
            secondPick = beast;
        return true;
    }
}
