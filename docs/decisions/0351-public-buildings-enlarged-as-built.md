# 0351. US-346 public buildings enlarged as built

- **Date:** 2026-12-28
- **Status:** Accepted with the story (the owner approved Previews 77 and 78 before the code)
- **Related:** ADR 0335 (the hall and the playground had no next step), 0338 (big repairs), 0341 and 0342 (a City of 2,500), 0350 (growing upward crowds the buildings); spec 047 §3.5

## As built

1. **Eight buildings, twelve steps,** written in `town.json`'s `enlarge` as the places each step serves. The rest is worked out when the content loads: each step becomes an ordinary work of the treasury (`community_hall_2`), and a building the town makes itself also gets its materials and mason-days in the same proportion. So cash, gifts, loans, bonds and lots, the regional grant, tenders and a rival chair work with no rule of their own.
2. **The price is exact:** 0.70 of the building's price for as many places. Whole bricks and mason-days leave a little over, which counts as fittings in the materials row.
3. **The clinic, the police station and the secondary school** are the district's builds: no materials from the town's day, done after 96 hours. The clinic can grow from the Township, the rest from the Town.
4. **It goes on serving while it grows.** When the step is done its upkeep and its big repair grow with its price, and its department's budget takes the growth at once, so a service that was paid in full stays so.
5. **Refusals:** `BuildFirst`, `StepBefore`, `BeingEnlarged`, and the usual ones.
6. **A rival chair** takes the next step of a building that is over 100% full, after the published plan, by the same rules. The rival's page lists it, and you can pay its share.
7. **On screen** (Preview 77): how full a building is comes first on its page, in place of its capacity row; the page *Enlarge*; *Too small for the town*, opened from a row on the treasury's first page once a building is 90% full. The recycling yard's row stands first on the collection post's page, since the yard decides how many the post serves.
8. **With a construction firm** its bids are rows on the *Enlarge* page and the green button at the bottom still builds with the town's masons.
9. **On the map** (Preview 78): 14 pictures, 10.9 computed MB of the 40 set aside. While a building is enlarged, bricks, sand and cement stand outside its wall, and the walled ones have scaffolding.
10. **Save schema 43** holds each building's step and the district's work under way.

## Measured

| | Without | Enlarged |
| --- | --- | --- |
| Happiness of the 1,253-person test town (its clinic, hall, secondary school and treatment plant), two and three seasons later | 75.7, 75.7 | 79.2, 79.2 |
| Happiness of a town with every service on day 360 (4 seeds, live sizes), against the same town with none | | 83 to 85, against 79 to 83 |
| 1,500 people, a developing mayor (8 seeds) | | day 393 |

The Town bots now enlarge what is too small, so `GateTests.Services` compares towns at the live sizes again.

## Also in this story

Editor checks run with Unity behind other windows (the owner's rule, 2026-12-28): `TouchDriver.Setup` keeps touches coming without focus.
