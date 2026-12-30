# Beasts and their powers

Four beys, after the Four Symbols of Chinese mythology. Before each match a random player picks one, then the other picks
from the rest.

## Using a power

- A hidden gauge fills with the distance the bey travels, whatever moved it, except while its power is at work.
- With a full gauge, hold the bey for 2 seconds and release. The power lasts until the bey stops or is grabbed again.
- Releasing sooner launches normally and keeps the gauge. A hit cancels the hold and keeps it too.
- It all shows on the bey, to both players. A faint aura appears when the gauge is nearly full and breathes once it
  is. Wind gathers on a held bey. As the power is unleashed the beast flares up over the bey, and flames and wind
  stay until the power ends. `BeyPowerView` draws this, tuned in `BeyFeelSettings`.

Two looks for an unleashed power can be compared in play: press V, or the button at the top left (`PowerLookSwitch`).

- **New:** the beast's coiled seal is inked over the bey and breaks into cut-paper pieces (`BeastSeal`), and a powered
  bey leaves its beast's trail (`BeastTrail`): scale serpent, claw rake, flame tail or shell stones.
- **Old:** the beast spirit with a shock ring, then wind and spikes around the bey.

Once one is chosen, remove the switch and the other look. `Tools/Art/seals.py` draws the seals.

| Beast | Power | Starting value |
|---|---|---|
| Dragon | Launches faster | 115% launch speed |
| Tiger | Deals more damage | 125% damage dealt |
| Bird | Keeps its speed off walls and the other bey | 60% of the lost speed given back |
| Tortoise | Takes less damage | 75% damage taken |

## Tuning

- `Assets/Settings/BeastRoster.asset`: the beasts on offer, the distance that fills the gauge and the hold time.
- `Assets/Settings/Beasts/*.asset`: each beast's name, look and power.

A new beast is a new `Beast` asset and `BeyDesign`, added to the roster. A new kind of power is a new value in
`PowerModifiers`, applied where it acts. Online, the host decides when a power starts and what it does.
