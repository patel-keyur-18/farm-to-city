# 0388. Builders pay the house tax, and the town pays for its streets

- **Date:** 2027-01-01
- **Status:** Accepted (the owner, 2027-01-01: builders pay the full tax; Previews 102, 103 and 104 approved, 200 coins a home; few lamps among the houses and in the old village, the roads and the public buildings as in the preview, the school and the playground with one each)
- **Related:** ADR 0109 and 0117 (taxes), 0122 and 0128 (builders), 0235 (a pucca house taxed as one building), 0108 (the treasury's departments), 0349 (big buildings), 0374 (the 20% rule); specs 021, 022 and 024 amended; US-373

## Context

The houses builders put up paid the town nothing ("the builder's tax is not modelled", spec 024 §3.2). In a town of 1,100 people builders own 280 of the 324 homes, so few homes carried the town. Nothing the town pays for grew with the number of its homes either.

## Options

1. **Leave it.** Simple, but not how a town works: whoever owns a house pays its tax.
2. **Builders pay, nothing else changes.** At 1,100 people the town's income would rise by about three quarters.
3. **Builders pay, and every home's street costs the town something.** Chosen: both are true of real towns, and the two nearly balance while a town is small.

## Decision

1. **Builders pay the house tax on every house they own**, by your rule: the same value, rate, 15% limit and a bill for each flat. The office collects its share, straight into the treasury at each close, from the Township. Your bill and your tenants' are unchanged.
2. **The town pays 200 coins a home a season**, at first-year prices, for street lights and cleaning (`streets` in `treasury.json`, `perHome`). Every home that pays the house tax counts: yours with your own, the builders' and the old village's; a flat is a home, and an empty one counts.
3. **It is Roads' last line.** A road's own upkeep and resurfacing are paid first, so no road cracks for a lamp.
4. **The pages say who pays what** (Previews 102 and 103): the tax page's line, the treasury's House tax and Roads rows, and both *Why?*s.
5. **The lamps stand on the map** (Preview 104): along every paved road of the town and the village lane from end to end, one side and then the other; by the public buildings, once anything stands on their plots; among the houses, wherever they are built, so that none is further than two acres from a lamp and every group of them has one beside it, the oldest house first so that lamps stay put as the town grows; and a few in the old village's streets. Other dirt roads stay dark until they are paved, and the highway is lit by the district, at no cost to the town and however Roads is paid (the owner, the same day). (First built with lamps only within three acres of a home: in the owner's own young town, whose houses stand between the fields, the paved main road had none. Changed the same day.) They are lit from 19:00 to 6:00, and as many stay dark as Roads goes short of its money. An avenue's own lamps are lit the same way. It is a picture only: no state, no effect on happiness or safety, and no tie to the power grid, whose current is part of the 200 coins.

## Why 200

Six test Townships left alone for two years: with no street cost the middle one gains about 99,000 in its second year, at 120 a home about 62,000, at 200 about 38,000 and the worst loses 6,000, at 250 two of the six lose about 20,000. 200 also takes back what the builders' tax brings a town of 300.

## Consequences

- The town's savings, counted in seasons of its costs, stay about where they were.
- The house tax is no longer paid mostly by you, so its top rate costs you less than it brings. `CityGateTests.TopHouseTax_BuysNothingForYou` checks that a mayor who keeps it there gets neither rich nor a City sooner.
- No save change. Towns from before begin at their next close.

## The 200-town check (2027-01-01, run 53096685937)

- **A mayor who keeps the house tax at its limit** ends 4% poorer than one who leaves it alone (1.34 crore against 1.40), his City comes 7 days sooner (day 387 against 394) and his people are as happy (83.0). The town saves twice as much. So the top rate is no free win for him.
- **The town's savings** at the usual rate: 7.7 seasons of its costs at 1,000 people, 11.9 at the end.
- **The ways of playing a City** stay within 1.07 of each other (ADR 0016 allows 1.20).
- **A young Township left alone for two years** has less to spare: the typical one saves 9,000 in its second year (54,000 before), 30 of 200 lose money (none before), the worst 16,000 with 2,57,000 saved. In all 200 the doctor stays, nobody leaves the old village and every service holds 85% or more. The owner kept 200 a home (2027-01-01): a small town is tight but safe, and the mayor has a reason to look at the budget. `GateTests.TownshipSolvent` allows the worst town 20,000 (10,000 before). The six towns under "Why 200" were too few to show this.
- **With no tax at all and no builders**, a town's people are now 2.8 points less happy than with the usual rates (0.3 before), as its services waste away sooner. One town of 200 kept 14 of the founder's families where it had kept 15, the other 199 the same. `TaxGateTests.EveryTaxAtZero` compared only the worst town of each side; it now compares the typical town, and lets the worst lose one family more.
