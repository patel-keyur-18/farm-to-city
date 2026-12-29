# 0367. US-356 the export house as built

- **Date:** 2026-12-29
- **Status:** Accepted; the story waits for the owner's review of the build (the owner approved Preview 88 with its own two acres the same day)
- **Related:** ADR 0341 (§7, §9), 0362 (the textile mill), 0363 and 0366 (the town's plots, the same way), 0364 (what waits for you happens when you next open the game); spec 052 §3.1, §3.4

## Decided by the owner on Preview 88

**Two acres of its own by the highway, west of the solar park** (tiles 390 and 391), in place of a commercial acre of yours: a goods hall with docks, a yard with lorries, an office and a gate that nothing stands in. Rented from the town at 6,000 coins a season at first-year prices, for the hours it was open, to the treasury. Closing the house gives the plot back.

## As built

1. **What your mills make is counted from now on**, this season and last, whether or not you have an export house, so the plan can say what each city would take before you spend.
2. **The plan is one page:** each city's first contract, a season that adds up, what your mills keep besides, and the same with full trust. Prices are the average of the year's four seasons. With nothing to sell it says which mill would change that; you may still build it.
3. **Each evening a contract is served first**, before your own shops, the village and the wholesaler: what is missing, spread over the evenings left. The mill is paid the day's market price, the house the contract's less 3%, the same evening, so the house needs no money of its own for goods.
4. **The house stops for nothing but an empty post.** With nobody to run it nothing leaves; the page and the bell say so. Strikes, breakdowns and inspections do not fall on it: its risk is a promise it can't keep.
5. **Its head's skill changes nothing**, because the contracts set the work. The page says any head does it well, so a player need not pay for stars.
6. **No repairs line and no evening light:** it is open 8:00 to 18:00, and needs no power. Wear only (5,00,000 of building, 3,00,000 of docks and lifts).
7. **The cities' trust outlives the house.** Until US-168 there are no offers: the page says how much an offer would be for, and when the cities write.
8. **Pictures:** two and the plot's sign, about 5 computed MB; Phase 4B stands at about 79 of 240.
9. **Save schema 46** goes on: `schema46-city.ftc` now also holds a textile mill, an export house, a contract and a city's trust.

## Measured (2 seeds, a large textile mill, a hired head, first-year coins a season, before wear, tax and the plot's rent)

| The city's trust | Left |
| --- | --- |
| None: a first contract | about 63,000 |
| Full | about 3,05,000 |

Spec 052 expected about 57,000 and 3,00,000. `GateTests.ExportTargets` on 200 seeds decides whether a number moves.

## Fixed with it

- An IT firm short of cash said it "can't buy wheat"; it now says it can't pay its people.
