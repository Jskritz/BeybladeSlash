# Beasts and their powers

Four beys, after the Four Symbols of Chinese mythology. Before each match a random player picks one, then the other picks
from the rest.

## Using a power

- A hidden gauge fills with the distance the bey travels, whatever moved it, except while its power is at work.
- With a full gauge, hold the bey for 1.5 seconds and release. The power lasts until the bey stops or is grabbed again.
- Releasing sooner launches normally and keeps the gauge. A hit cancels the hold and keeps it too.
- It all shows on the bey, to both players. A faint aura appears when the gauge is nearly full and breathes once it
  is. Wind gathers on a held bey. `BeyPowerView` draws this, tuned in `BeyFeelSettings`.

As the power is unleashed the beast appears over the bey (`BeastSeal`) and breaks into cut-paper pieces. A powered
bey leaves its beast's trail (`BeastTrail`): scale serpent, claw rake, flame tail or shell stones.

Looks still being compared, stepped through with V or the button at the top left (`PowerLookSwitch`): the earlier
drawings (`Tools/Art/generate_art.py`) or the coiled rings (`Tools/Art/seals.py`), each either inked on or appearing
whole in a flash. Once one is chosen, remove what only the others use.

**Testing value, put back before merging:** `powerChargeDistance` in `BeastRoster.asset` is 2, so one launch fills the
gauge. The real value is 40.

| Beast | Power | Starting value |
|---|---|---|
| Dragon | Launches faster | 115% launch speed |
| Tiger | Deals more damage | 125% damage dealt |
| Bird | Keeps its speed off walls and the other bey | 60% of the lost speed given back |
| Tortoise | Takes less damage | 75% damage taken |

## Sound

A soft hum plays as either gauge fills, and each beast has its own sound as it appears (`BeyDesign.powerSound`).
`BeyPowerView` cues both and `GameSounds` plays them.

## Tuning

- `Assets/Settings/BeastRoster.asset`: the beasts on offer, the distance that fills the gauge and the hold time.
- `Assets/Settings/Beasts/*.asset`: each beast's name, look and power.

A new beast is a new `Beast` asset and `BeyDesign`, added to the roster. A new kind of power is a new value in
`PowerModifiers`, applied where it acts. Online, the host decides when a power starts and what it does.
