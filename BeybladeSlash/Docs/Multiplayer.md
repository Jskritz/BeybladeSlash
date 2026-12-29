# Online play

Two players, one of them hosting. Netcode for GameObjects, connected through Unity Relay with a join code.

## Playing

- Offline, both beys are yours, as before.
- **Host** shows a join code. Keep practising while you wait; the match starts fresh when the other player joins.
- The other player types the code and presses **Join**.
- To test with two copies on one computer, give one of them a profile: `BeybladeSlash.exe -profile second`.

## Who does what

| | Host | Joining player |
|---|---|---|
| Physics, damage, clock, result | runs them | shows what the host sends |
| Own bey | `DraggableLauncher` calls `BeyLauncher` | `DraggableLauncher` sends grab and release to the host |
| Drawing | local simulation | about 0.1 s behind the newest snapshot, to stay smooth |

- The host checks every command: a bey can only be grabbed below the speed threshold, and only by its owner.
- A held bey launches when released, even if it was hit in between. A release during the impact pause waits for it to end.
- Positions go out every physics step (unreliable). Damage, clashes, wall hits and the result go as reliable
  events, stamped with host time so that the joining player sees them when the beys reach that spot.
- Nothing about an aim is sent until release.

Code is in `Assets/Scripts/Online`. The scene has one extra object, `NetworkMatch`. The corner panel is
`Assets/Resources/OnlineMenu.prefab`, added at start-up.
