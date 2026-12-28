# 0358. Clean water and the grid join the rival's plan when the town has none

- **Date:** 2026-12-28
- **Status:** Accepted (the owner, option A)
- **Amends:** spec 049 §3.8; ADR 0251 (G21, the council plan)

## Context

The solar park and the hospital need the grid, and the hospital clean water. Under a rival chair only he may order works, and neither was in his plan, so a town that lost its election before it had them could not become a City until the next poll (up to 80 days) or a motion (32 at least). Spec 049 §3.8 promises that a lost election never blocks the City.

## Options

- **A (chosen):** while the town has no clean water or no grid, the water tower and the grid connection stand in his plan just before the solar park. He builds one item a year as before, or you pay the share and it starts at once.
- **B:** leave it; losing the chair costs more, and the promise is false for such a town.

## Decision

Option A. The town's own state decides: a treatment plant counts as clean water, and an item leaves the plan once it stands. A town that has both sees no change.

## Consequences

- No save change: the plan is read from the town each time.
- A plan item that can't start yet says what it waits for, in its own words: *It needs the grid first*, *It needs clean water first*.
- Tests: `RivalTests.City_WithoutWaterOrTheGrid`, `CityViewTests.TheRivalsPlan`.
