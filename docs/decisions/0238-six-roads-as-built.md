# 0238. The six roads as built (US-306)

- Status: Accepted (owner approval of Previews 13 and 16, 2026-12-13; the story review passed 2026-12-13)
- Date: 2026-12-13
- Deciders: Keyur Patel (the previews; option A for the tiles), Claude
- Related: spec 039 §3.1–§3.3, ADR 0226, ADR 0230, ADR 0236
- GDD sections: City building, Governance and public finance

## Context

US-306 turns the town's six roads into something you pave and keep up: a petition, upkeep, a renewal every 8 seasons, wear, *Repair now* and what a condition changes. Haulage, trucks and buses (US-161, US-307) come in Sprint 43.

## Decision

1. **State (save schema 33).** `RoadsState` holds each road's status (unpaved, waiting for the district, being built, paved, being repaired), condition, renewal clock, a held step and its petition's job. It is made at load and at each hour by `RoadWayRules.Mend`: the main road is paved once the link road stands (its clock starts then, or at the load of an older save), the estate road once the town has reached the Town.
2. **Petition.** `PaveRoad`: the treasury pays any unbuilt gravel lane sections of the road in full, then 30% of the paving (the district sanctions it after 4 days, then masons build it) or all of it (it starts at once). The paving is a council build (`pave_road`: 200 bricks, 8 bags and 3 mason-days an acre, 6 hours an acre and at least 24), drawn from the trader's daily stock.
3. **Budget lines.** Each paved road has an upkeep line and a renewal line in Roads (the main road's upkeep is the link road's own line). A renewal is on the budget from the season before it falls due until it is paid; within Roads the renewal overdue longest is paid first.
4. **Wear.** After Roads is paid, a road whose upkeep or due renewal was not paid in full drops one step (paved, worn, potholed, gravel, never below). A close that falls while you are away holds the step (`Held`); it lands once at your return, and a close that paid cancels it. A paid renewal, or *Repair now* (the treasury pays the renewal, 24 hours), brings the road back to paved and restarts the clock. Paid upkeep alone does not mend a worn road.
5. **Effects.** Land value beside a paved road +5%, worn +3% (a part named "surface" in the land value); the trader's carting on the main road ×1.00, 1.12, 1.25, 1.40 by condition. The haulage and bus factors exist (`HaulageFactor`, `BusFactor`) for US-161 and US-307.
6. **Fix the road.** A ninth petition topic: families within `petitionReach` (2, in `roads.json`) acres of a paved road at potholed or gravel.
7. **Screens (Preview 13).** The council hall lists the six roads, each with a button to its sheet; tapping any acre of a road opens the same sheet (on a lane acre the lane's own sheet comes first); *Petition* and *Pay in full* are rows with their own buttons, then the tap-to-spend card; the worn sheet has a banner and *Repair now*; the town planner speaks a season before a renewal (`roadDue`); the away card names a road that wore and why.
8. **Art (Preview 16, option A).** Worn and potholed tiles, five shapes each, ten pictures, about 14.7 computed MB of the 20 MB spec 039 gives its art. A paved road worn all the way down draws as the dirt road.

## Consequences

- Save schema 33 (the roads, a build's road, the road petition's quiet).
- Balance (`GateTests.Roads`): six paved roads cost about 9,550 a season; a left-alone town paid Roads in full at all 859 closes read over 16 seeds and 20 years; paving and repair never pay you.
- US-161 and US-307 add the haulage and bus parts of spec 039 AC-6 and AC-13.
- The memory left for 4A's other art is about 105 computed MB of ADR 0230's 120, less the mills and firm's 12.
