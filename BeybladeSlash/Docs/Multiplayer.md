# Online play

Two players, one of them hosting. Netcode for GameObjects, connected through Unity Relay with a join code. The browser build is covered in [Web.md](Web.md).

## Playing

- The game opens on the start menu. Nothing runs behind it: no clock, no grabbing.
- **Host** shows a join code and waits. The other player types it and presses **Join**, and the pick of beasts opens for both.
- **Play alone** skips hosting and gives you both beys, for playtesting.
- There is no way back to the menu except by closing the game. If the other player leaves or the connection drops,
  you return to it with a message. A game that crashed rather than closed takes about 30 s to be noticed.
- To test with two copies on one computer, give one of them a profile: `BeybladeSlash.exe -profile second`.

## Who does what

| | Host | Joining player |
|---|---|---|
| Physics, damage, clock, beast picks, gauges, result | runs them | shows what the host sends |
| Own bey | `DraggableLauncher` calls `BeyLauncher` | `DraggableLauncher` sends grab and release to the host |
| Drawing | local simulation | about 0.05 s behind the newest snapshot, to stay smooth |

- Each device runs its own countdown. The joining player's is shortened by the time the last pick took to
  arrive, so both start at the same moment. The host refuses grabs until its own is over.
- The host checks every command: a bey can only be grabbed below the speed threshold, and only by its owner.
- A hit from the other bey cancels a hold. A release still launches, on top of the movement from the hit, if the
  player let go no later than `BeyLauncher.hitReleaseGrace` (0.1 s) after seeing the hit. The joining player's release
  carries the host time on their screen, so network delay doesn't count against them. It must arrive within 1 s.
- A release during the impact pause waits for it to end.
- Positions go out every physics step (unreliable). Damage, clashes, wall hits and the result go as reliable
  events, stamped with host time so that the joining player sees them when the beys reach that spot.
- Nothing about the aim's direction or strength is sent until release.

Code is in `Assets/Scripts/Online`. The scene has one extra object, `NetworkMatch`. The start menu is
`Assets/Resources/StartMenu.prefab`, added at start-up. A loaded match waits until it is told
which beys are played on this device, which
`GameManager` does once both beasts are picked.
Then it counts down three seconds, and nobody can grab before "GO".
