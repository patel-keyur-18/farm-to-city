# ADR 0274: US-315 as built, the treatment and sewage plants and the river

Date: 2026-12-22. Status: accepted (the owner approved the story, 2026-12-22). Plan check: ADR 0273. Preview 43.

## As built

- Two more utility steps (`UtilityDef.Treatment`, `Sewage`): treasury works with materials and masons, from the Town; the treatment plant needs the grid
  working. A water tower or drains that stand count for nothing and cost nothing while the plant works, and work again when it can't. Capacity 1,500, whole town.
- Treatment: +2 health a season and +0.03 land value everywhere. Sewage: +0.03 land value, drains the town. Both count towards the conflict score.
- The river (`RiverRules`, `TownshipState.River`, save schema 37, hashed once read): from the Town, moves 10 a close towards 100 less sewage and plant effluent.
  Murky or foul: the environment score (−8, −15), bank acres' land value (−0.02, −0.04); foul: canal-watered fields −5%.
- Screens: plot, site and open sheets; the tower's and drains' standing-by sheet; *The river* on the treasury's Town life tab (today's load, the quality from
  the last close); *See the river* scrolls to it; *Why?* on every row; away line; Codex card *A river is downstream of everyone* (the 39th).
- Plots by the river: treatment tile 279, sewage tile 295.

## Differences from Preview 43

- The plot sheets carry the rows every big work has from the Town (borrowing, your firm's bid, your share), below the preview's rows.

## Measured

- `GateTests.Services` (4 seeds, stations and plants): treasury sound, nothing unpaid, river 90 or more; without the plants 30 to 35 (foul).
- `SheetLayoutCheck` 104 sheets at 80, 100 and 125%: 0 problems.
- Render statistics: village view triangles +38%, farm view +14%; the recorded town also has 22 more days of building. Not isolated.

## Decided at review

- The formula (spec 042 §3.6) stays and §9's "foul only in a town of 500 or more" is dropped: untreated sewage and mill effluent can foul a small river, and the player has a fix (in the bot's case drains alone keep it murky; a sewage plant cleans it).
