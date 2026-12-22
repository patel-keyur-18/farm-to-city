# ADR 0272: US-314 as built, the police station and the fire station

Date: 2026-12-22. Status: accepted (built; owner's review of the story pending). Plan check: ADR 0270. Reach and place: ADR 0271. Preview 42.

## As built

- `StationRules` (sim): commissioned by `CommissionWorks` from the Town, the treasury's 40% share, built in 96 h; state in `TownshipState.Stations` as
  `DistrictBuildState` (the secondary school's class, renamed), save schema 37, hashed once used. Numbers in `town.json` `police`, `fire`, `crimeSize`.
- Police: stands the watchman's post down (no wage, no upkeep, no effect), gain 0.8 in reach at the Safety condition. From the Town crime gets +1 per
  10 residents above 350, at most +30.
- Fire: a fire in reach does 15% (lerped by the Safety condition), the water tower's halving on top; `FireStruck.Station`.
- Screens: plot, building and open sheets, confirm card with a green note above the guard (`ConfirmCardVm.Note`), *Why?* on every row, *Show the reach*
  (opens the Coverage overlay), five services on that overlay from the Town, the watchman's stood-down sheet, the away card, the Codex card
  *Police and fire* (the 38th), the fire card's "The fire station came."
- Art: six pictures from `real_village.py`. Plots: police tile 340, fire tile 301.

## Found on the way

- Preview 42's fire plot covered no farm building (ADR 0271).
- *Borrow what the limit allows* clipped at 125% text on the tower and drains plots (from US-166): now *Borrow up to the limit*.

## Measured

- `GateTests.Services` (4 seeds): treasury sound, no unpaid department, happiness about 4 points higher with both stations, approval higher.
- `SheetLayoutCheck` 109 sheets at 80, 100 and 125%: 0 problems.
- Render statistics: the two stations add 2 draw calls and 60,000 screen pixels; the story's recorded row flags triangles +11% and screen pixels +33%, which
  were already there before the stations were built in the same Editor run (town state and a larger Game view).
