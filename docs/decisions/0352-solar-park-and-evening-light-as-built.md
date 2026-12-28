# 0352. US-350 the solar park and US-362 light after 20:00 as built

- **Date:** 2026-12-28
- **Status:** Accepted with the stories (the owner approved Preview 79, with the park cut to three acres, before the code)
- **Related:** ADR 0341 (§5 the district builds for a share), 0347 (light after 20:00), 0337 (the homes' bills), 0338 (big repairs), 0253 (a rival's published plan); spec 049 §3.1, §3.4, §3.10

## As built: the solar park

1. **Three acres,** (12, 19) to (14, 19), not five. The owner, at Preview 79: five acres ran off the top of the screen, and a player must see where the park starts and ends. A sign stands on the acre by the gate until it is built, then posts and crates, then one long park in three pictures.
2. **The district builds it in 96 hours** for 40% of 10,00,000. It is an ordinary work of the treasury, so town money, gifts, loans, bonds, the regional grant and a rival chair work with no rule of their own. It needs the grid and the Town.
3. **30% off electricity** for everything of yours on the grid (the mills, the food plant, the pumps, the evening light) and for the homes. Diesel and cooking fuel cost the same.
4. **Spare power** is a fifth of what is left of 1,00,000 a season. Power used is counted at the full price, whatever was paid for it, so the cheaper price never makes the use look smaller. Businesses that use more than the park makes still pay the lower price for all of it, and the page says that the grid brings the rest.
5. **It stops** when Utilities is under half paid or the grid stops: full prices, nothing sold, and a banner that says which.
6. **The college's and the hospital's ground** isn't kept yet. An older save takes the map's ground by itself, so Sprint 55 can add both plots with their buildings.

## As built: light after 20:00

7. **By the hour:** 50, or 100 for the restaurant and the hotel, times the price index and the power's strength on that acre. The hotel burns light all night while it takes guests. A business that buys power by the kilo has no evening light to pay.
8. **Paid at the close** from the business's cash, in its books as *Electricity after 20:00* (an account of its own since ADR 0354). The town takes it on the homes' electricity line, whose note names your share.
9. **On screen** (Preview 79): each choice of hours says *light 200* or *no light* before you choose, with one line below; the restaurant says it under *Sittings*, the hotel on a row of its own. The *Why?* multiplies out: an hour, the dark hours a day, the days in a season.
10. **Save schema 43** holds the park's build, the power used this season and last, and each business's light not yet paid.

## Not built as the spec first said

The power row on the Town page (spec 049 §3.4) is the treasury's *Spare solar power* line, as Preview 79 showed it.

## Measured

| | Result |
| --- | --- |
| 1,500 people, a developing mayor who builds the park (8 seeds) | median day 389, 372 to 412; no town spent below zero |
| The hotel at 8, 16 and 24 rooms with its light, a season | 52,480, 1,43,160 and 2,34,490 |
| The kirana, bakery, shops, plant and dairy farm | inside their targets |
| The 1,253-person test town: a rice and oil mill and a flour mill | save about 1,13,000 a season; its homes' bills bring 8,940 less; nothing is left to sell |
| Five pictures | 4.7 computed MB of Phase 4B's 240 (ADR 0340) |
