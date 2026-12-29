# Visuals

All art is original, drawn by `Tools/Art/generate_art.py` (Python with Pillow and numpy).
Change the script and run it to redraw. Unity keeps the import settings.

## How a bey is drawn

- `BeyView` draws and animates a bey from plain data (`BeyMotion`, `Launch`, `Impact`). It never reads
  input or physics, so a bey simulated on another device can use it unchanged.
- `BeyViewDriver` feeds it from the bey simulated on this device.
- `Assets/Settings/BeyFeelSettings.asset` tunes spin, wind-up lean, squash and effects. It changes looks only,
  and changes made in Play mode are kept.
- `Assets/Settings/CrimsonDesign.asset` and `AzureDesign.asset` hold each bey's look and no gameplay values.

The blade tips reach 8% past the solid collider, set by the scale of `CharacterVisual` in `Character.prefab`.
