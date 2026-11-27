# Collision rework: change log

Branch: `collision-rework`. Starting point: tag `before-collision-rework` (same commit as local `main`).

## How to go back

Stop Play mode, save and commit (or discard) any work on this branch, then:

    git switch main

To undo a single step, use `git revert <commit>` with a commit from `git log --oneline main..collision-rework`.
Later steps build on earlier ones, so undo the newest first.

## Step 0: baseline (no game changes)

Values the game used (the `MainGame` scene overrides some `Character.prefab` values):

| Setting | Value in game | Value in prefab |
|---|---|---|
| ExplosionBounce.explosionForce | 20 | 10 |
| ExplosionBounce.maxSpeedForFullForce | 5 | 10 |
| ExplosionBounce.stopDuration (impact pause, s) | 0.075 | 0.2 |
| ExplosionBounce.explosionCooldown (s) | 0.3 | 0.3 |
| ExplosionBounce.minExplosionForce (unused by the code) | 1 | 1 |
| Bey physics material | none (bounciness 0, friction 0.4) | none |
| Rigidbody2D collision detection | Discrete on both beys | `Character` overrides it to Discrete in the scene |
| Rigidbody2D interpolation | None | None |
| Rigidbody2D linear damping | 1 | 1 |

Test files:

- `playtest-harness.cs`: runs scripted collisions in Play mode (it sets velocities directly, so mouse input is not tested).
- `analyze.py`: summarises a result file.
- `results/baseline.csv` and `results/baseline.txt`: the unchanged game.
- `results/test-fix-prototype.csv`: the earlier temporary test (bounciness 0.85, friction 0, no pause, no boost). It has no maximum-speed runs.

Problems seen in the baseline:

- Equal head-on and T-bone hits stop both beys dead.
- Hitting a still or slower bey can multiply the total energy (up to 6.4x).
- Shallow wall hits keep 65% of speed, straight ones 94%, because wall friction turns movement into spin.
- At maximum speed, discrete collision detection lets beys overlap by up to a third of their width.
  In `graze_max` with the clash script suppressed, they pass each other with no bounce at all.
  Their centres cross before the collision is solved.
