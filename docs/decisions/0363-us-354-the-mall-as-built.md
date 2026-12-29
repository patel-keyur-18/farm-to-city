# 0363. US-354 the mall as built

- **Date:** 2026-12-29
- **Status:** Accepted with the story (the owner approved Preview 86, the wall, the highway plot and its rent the same day)
- **Related:** ADR 0341 (§7), 0290 (let shops), 0355 and 0356 (the college's and the hospital's plots), 0352 (the solar park), 0362 (two acres); spec 051 §3.1 to §3.4

## Decided by the owner on Preview 86

1. **A plot of its own by the highway**, in place of two commercial acres of yours: between the grid station and the college's plot (tiles 397 and 398). The spec's rule only asked that the plot touch a road somewhere, so the preview's mall stood among fields and faced one. It now stands nowhere else, takes no farmland and needs no change of use.
2. **The plot is rented from the town** (A): 6,000 coins a season at first-year prices, 2.5% of the land's worth as on the estate, from the mall's own cash at the close to the treasury (its *Pitch rents*). Closing the mall gives the plot back. Buying it with the mall for 2,40,000 was not chosen.
3. **A low wall closes it on every side** but for a way in and a way out for cars, both in front, with a ramp from each to the highway. Nothing is parked in front of a gate.

## As built

1. **A business with no head and no crew**: its units are its size's capacity (12, then 20), so founding, enlarging, books, sale and insurance need no rule of their own. The second floor is added only to a mall that stands, in 72 hours.
2. **Rents come at the season's end**, for the hours each shop was open with the lights on. The hours the grid or the solar park was stopped cost you the rent of those hours. Its page looks ahead: the rents to come, the season's costs and what is left.
3. **A list of names, not a card a unit.** Eight on the opening day with both big tenants first, then up to three a season, no trade twice before each has had its turn. The names stay while you are away, and over a close that comes within a day of the opening.
4. **Small shops go to the second floor first**, so the ground floor stays free for a supermarket.
5. **The supermarket and the food court take a plain 15%** of the customers of the shops that sell the same, while the mall is open (about 13 in 100 of a day's), wherever it stands. By spec 017's score it was between 1% and 37%, by the acre. The rest choose among the other shops as before. The offer says in coins what your own shops would earn less, from their last season.
6. **Families spend 40% of their unstitched clothing money and 20% of their leisure money there** (the spec's first figures, 50% and 30%, gave rents a third too high in two test towns).
7. **No event of a business falls on it** (strikes, breakdowns, inspections): nobody of yours works there. It stays open on a festival's day.
8. **Pictures:** three (one floor, two, being built) and the plot's sign, 7.4 computed MB, and eight trade icons, 0.7 MB; the icons' memory limit goes to 8.4 MB. Shop names are made up.
9. **Save schema 45** also holds the mall's tenants, the names asking and the mall's share of the shops' customers; `schema45-city.ftc` freezes a City with the mill and the mall.

## Measured

| | |
| --- | --- |
| A full mall in a City of 1,500, a season, before wear and tax (8 seeds) | 74,409 coins; pays for itself in 13.4 seasons |
| The best mix against twelve small shops | 1.20 |
| Units taken at 1,500 people with two floors | 18 of 20; at 2,300 all 20 |

`GateTests.MallTargets` on 200 seeds decides whether a number moves.

## Fixed with it

- The Town page's row for a house with empty flats had a number and no *Why?*.
- The Town playtest town uses seed 1: with cotton to sell, the practice player of seed 3 is a Town before day 224.
