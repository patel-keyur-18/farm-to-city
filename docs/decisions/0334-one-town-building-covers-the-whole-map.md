# 0334. One hall, playground, water tower and set of drains cover the whole map

- Date: 2026-12-27
- Status: Accepted (owner). Amends ADR 0312, spec 023 §3.7, spec 025 §3.1, spec 026 §3.1 and spec 027's fire damage
- Related: ADR 0125, ADR 0128, ADR 0271, ADR 0274

## Context

These four stand on fixed plots, once each. Homes farther than their reach got nothing, and the player had no way to serve them. Measured on the map (acres that can hold homes, 182 in the Township and 330 in the Town):

| Building | Reach | Township | Town |
| --- | --- | --- | --- |
| Drains | 500 m | 24 | 25 |
| Community hall | 1,000 m | 91 | 91 |
| Playground | 1,000 m | 105 | 109 |
| Water tower | 1,500 m | 112 | 158 |

In a test town 14 of the player's 15 homes were outside the drains. The collection post already covered the whole map.

## Options

- A: one building covers the whole map.
- B: second plots. A 500 m reach holds at most 61 acres, so drains alone would need at least 6 for the Town, each with a cost, an upkeep, a map place, a screen and a save change.

## Decision

A. `reach` 100,000 for the four in `township.json`, as the grid and the collection post have. Content and words only; no save change. Their sheets say *The whole town* instead of metres.

The clinic (2,000 m, 175 and 253 acres) and the school (1,500 m, 133 and 172) stay: no home in the saved towns is outside them, and a bus road brings a far home in. The watchman's post, the police and fire stations and the diesel generator keep their reaches.

## Consequences

- One payment serves every family. What is left to limit them is how many people they serve (their capacity): the hall and playground in ADR 0335, the others by their Town plants.
- Builders may build on any acre with a road once the tower works, and a tower halves a fire's damage at every building.
- A festival at the hall lifts every home by the full points; at the square it still depends on the distance.
- The treatment and sewage plants keep their purpose: 1,500 people against 400 and 300, and the river.
- Held by `UtilityTests.TownBuildingsCoverTheMap`. The weekly balance run on `main` checks it at 200 seeds (the owner: no run by hand for this).
