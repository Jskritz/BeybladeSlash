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

## Steps on this branch

Commit subjects are listed in order. `git log --oneline main..collision-rework` shows their hashes.

1. **Add collision playtest harness, baseline results and change log.** No game changes.
2. **Use Unity's own bounce for beyblade collisions.**
   - New `Assets/SpecialMaterials/BeybladeBounce.physicsMaterial2D`: bounciness 0.85, friction 0.
     It is assigned to the solid collider (radius 1.95) in `Character.prefab`.
   - `ExplosionBounce` no longer overwrites velocities. Its old settings (table above) were removed.
     The old override lines stay in `MainGame.unity` and do nothing.
   - Saving the prefab also dropped five unused `CharacterStatus` fields
     (minDurabilityLoss 1, maxDurabilityLoss 20, durabilityLossScale 15, minSpeed 0.003, maxSpeed 1).
3. **Save pending Unity 6000.3 upgrade settings.** Not part of the rework. Unity wrote these on the first scene save.

   | Minimum version | Old | New |
   |---|---|---|
   | Android API | 23 | 25 |
   | iOS and tvOS | 13.0 | 15.0 |
   | macOS | 11.0 | 12.0 |

4. **Use continuous collision detection on both beyblades.** Discrete to Continuous on the prefab.
   The Discrete override on `Character` in the scene was removed.
   The scene's stored mass went from 1.131 to 1.075, which is the auto mass the game already used.
5. **Detect damage from the collision instead of trigger overlap.** After step 4 some hits did no damage.
   `TriggerContact` keeps the same damage rule but runs on collision, using speeds from before the physics step.
   Damage values are within about 2% of the baseline.
6. **Restore the impact pause without losing the bounce.** New `ClashSettings` script and
   `Assets/Settings/ClashSettings.asset`, used by both beys.
7. **Add an adjustable clash rebound and boost with an energy limit.**

## Clash settings (`Assets/Settings/ClashSettings.asset`)

| Setting | Starting value | What it does |
|---|---|---|
| pauseDuration | 0.075 | Seconds both beys freeze on impact |
| cooldown | 0.3 | Seconds before another clash can pause them |
| minImpactSpeed | 1 | Slower hits bounce with no pause, rebound or boost (new threshold; the old script had none) |
| rebound | 0.4 | Throws the attacker back off the bey it hits |
| boost | 0.15 | Extra push apart for both |
| maxEnergyKept | 0.9 | Limit on energy after rebound and boost (highest allowed: 0.95) |

Set `rebound` and `boost` to 0 for Unity's plain bounce.
`maxEnergyKept` only limits what rebound and boost add. It never slows a plain bounce,
and the total after a clash is never above the total before it.
Because of that limit, raising rebound or boost mostly changes how the beys split the energy
once a hit has reached the limit.

Bounciness is in `BeybladeBounce.physicsMaterial2D`. Change it with Play mode stopped.

Record the values you try here:

| Date | pause | rebound | boost | maxEnergyKept | bounciness | How it felt |
|---|---|---|---|---|---|---|
| 2026-11-27 (start) | 0.075 | 0.4 | 0.15 | 0.9 | 0.85 | not yet judged |
## Results (speeds of A / B just before and just after impact)

See `results/baseline.txt` and `results/step-clash-boost.txt`. In the final run, total energy never rose
between moving samples in any of the 24 runs, and both long runs ended at 0.02 speed.
The four runs added in step 7 (`hit_still_mirror`, `chase_near_17_14`, `settle_*`) have no baseline.

## Not changed or not tested

- Launching, relaunch rules and the aiming arrow are unchanged. The tests do not use mouse input.
- The pause still zeroes speed while frozen. `DraggableLauncher` reads that as "stopped",
  so after a clash that pauses them, both beys can be grabbed again at any speed. The old script did the same.
- Interpolation is still off.
- The spark effects have not been judged by a person, or tried on a phone.

## Clash spark effects

Undo point: tag `before-clash-sparks`. To remove the sparks, `git revert` the commit
**Add clash spark effects**. It also holds the pause change to 0.085.

- `Assets/Effects/Clash/`: three textures generated in code, three materials (URP 2D unlit), `ClashSparks.prefab`.
- `ClashSparks` object added to `MainGame`. Draws above the beys (sorting order 10 to 12).
- `Assets/Settings/SparkSettings.asset`: size, count, speed, lifetime and colour. Changes apply to the next clash,
  also in Play mode. Spark streak length is on the `Sparks` renderer in the prefab (Length Scale 3.2, Speed Scale 0.065).
- `ExplosionBounce.Clashed` now passes contact point, contact normal and impact speed.
- Hits below `ClashSettings.minImpactSpeed` and hits during the clash cooldown show no effect.
- Wall hits show a smaller spray of sparks with no flash or pause (`Wall hits` in `SparkSettings`).
- Checked: staged clashes at impact speeds 37, 10 and 2 in Play mode; no console errors.
  `results/step-clash-sparks.txt` has the same speeds and damage as `step-clash-boost.txt`.
  The pause lasts 5 physics steps instead of 4 because of the 0.085 setting.
