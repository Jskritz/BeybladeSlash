# Visuals

All art is original, drawn by `Tools/Art/generate_art.py` (Python with Pillow and numpy).
Change the script and run it to redraw. Unity keeps the import settings.

## How a bey is drawn

- `BeyView` draws and animates a bey from plain data (`BeyMotion`, `Launch`, `Impact`). It never reads
  input or physics, so a bey simulated on another device can use it unchanged.
- `BeyViewDriver` feeds it from the bey simulated on this device.
- `Assets/Settings/BeyFeelSettings.asset` tunes spin, wind-up lean, squash and effects. It changes looks only,
  and changes made in Play mode are kept.
- Each `Assets/Settings/*Design.asset` holds one bey's look and no gameplay values.
- `BeyPowerView` shows the power on the bey: light and wind gather while it is held, burst when ready, and stay
  while the power is at work. It is tuned in `BeyFeelSettings`.

The blade tips reach 8% past the solid collider, set by the scale of `CharacterVisual` in `Character.prefab`.

## The win window

`Assets/Prefabs/WinWindow.prefab`, run by `MatchEndScreen`. Two shutters close over the arena, a copy of the
winning bey is carried from where it was to the podium, and a draw sends a tumbleweed once past the empty podium.
Timing and layout are fields on the prefab. It only reads the match, so each device plays it on its own.
