# 0341. Phase 4B plan check: the City half

- **Date:** 2026-12-27 (started)
- **Status:** Draft. The gaps are being closed with the owner, one per message; nothing below is decided until it is listed under *Decisions*
- **Related:** ADR 0226 (the two halves; 4B's outline), 0266 to 0269 (the Town gate and its day), 0231 (traffic), 0313 (the 20% rule at year 12), 0314 (the playtest runs beside 4B), 0335 (bigger city buildings), 0340 (the art budget, 240 MB)

## Measured before the first question (2026-12-27)

Bot towns on `main`'s rules, run past the Town in a throwaway program (not in the repository). Residents by day:

| Town | Seeds | Day 224 | Day 288 | Day 352 | Day 480 |
| --- | --- | --- | --- | --- | --- |
| `TownBot` as it is (stops developing at the Town) | 3 | 416 to 455 | 447 to 463 | 450 to 480 | 404 to 435 |
| With the water tower, plan widened on its own land only | 2 (seed 1 shown) | | 630 | 674 | |
| An active mayor: tower, treatment plant, all seven lanes, plan widened over every plot it may | 2 (seed 1 shown) | 448 | 557 | 719 | 1,068 |
| The active mayor, families 9 times as often, builders up to 4 plots a season | 2 (seed 1 shown) | 501 | 665 | 856 | 1,202 |

- **The best town grows by about 3 people a day** (2.8 from day 320 to 480). At that pace, carried forward in a straight line, 1,500 people come at about day 635 and 3,000 at about day 1,170.
- **Two limits.** A family comes about every 18 hours whatever the town's size (`population.json` `flows.familyEveryHours`), and builders buy one plot a season (`township.json` `zoning.parcelsPerSeason`). Raising both hardly helped: with every plot by a road used up, builders only add floors, two houses a close.
- **Land with no road.** Builders take only a plot that touches a road and has water. In the bot's town 33 or 34 of the 48 or 49 planned plots had neither or only one, so families were turned away while land stood empty. With every lane built, 126 of the map's 324 farm acres outside the inherited land and the estate touch a road: at 8 families an acre and about 4 people a family, room for about 4,000 people, with no farmland left there.
- **Speed.** The simulation took about 5 ms for a game hour at 1,000 residents on the Mac (two runs at once), so about 0.4 s for 72 hours away. The phone at this size is not measured.

## Gaps

1. The City's gate: how many people, and the day it is aimed at
2. How the town grows: families coming, the builders' pace, plots with no road
3. The City's largest size (20,000 today), cohorts, the map's rings and the villages past its edge
4. The college, the hospital and the power plant: who builds and pays, what each does
5. Apartment blocks
6. The City's businesses: which are built, which wait
7. Shares
8. Trade with other cities, and specialisation
9. Districts and town identity
10. Traffic (US-328)
11. The villa, your children at college, and the smaller carried items (bigger halls and playgrounds, bills for drains and waste, local cement and timber, hill crops, solar and wind, US-333 to US-335)
12. 4B's exit gate, the 1,000-seed run, and the archetypes at year 12 (1.299, ADR 0313)
13. The specs, stories, points, sprints and the art shares (240 MB)

## Decisions

None yet.
