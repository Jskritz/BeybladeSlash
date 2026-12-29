# To do

## Getting hit while aiming (saved 2026-11-27, to do after the damage math)

Wanted behaviour:
- A bey being aimed is stationary and takes damage as a stationary bey.
- The hit breaks the aim.
- The hit pushes the bey the same way as any stationary bey.
- Breaking the aim interrupts the touch or hold input. This part needs careful design.

How `DraggableLauncher` works today:
- Pressing on a bey zeroes its velocity once. The bey stays dynamic, so it can still be pushed.
- A hit doesn't cancel the drag. Releasing afterwards still launches the bey.
- The launch direction is measured from where the bey was when the drag started, even if it has moved since.
