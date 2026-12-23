# 0287. US-325 plan check: farmland that pays

- Date: 2026-12-23
- Status: Accepted (the owner, 2026-12-23, four gaps closed one per message, A each)
- Deciders: the owner; Claude
- Related: spec 037 §3.6, ADRs 0013, 0055, 0091, 0175, 0226

## Context

Spec 037 §3.6 left four points that the code could not follow as written.

## Decision

1. **Vegetables** are the green ones: radish, spinach, coriander, methi, amaranth, okra and green peas (`population.json` `basket.vegetables`), not everything in `vegShares`: potato keeps its own basket row and fruit is not a vegetable. In season means its field crop can be sown this season; spinach and coriander (garden greens) are in season all year. The 0.15 kg is split among those in season by their `vegShares`.
2. **Orders past the crops in season:** only 5 to 7 field crops can fill an order in a season, so once each has one, a second round starts and a crop can get two.
3. **A field's crop income** is its harvest at the trader's price on the day it is cut, less the seed, fertiliser and spray put into that crop, counted in the season it is cut; wages are not taken off. A crop cleared before a harvest counts its cost as a loss. Saved seed costs what the trader would have paid for it. Kept from the Township (when land has a value), this season and last only.
4. **The milk round's hours** count the households the milk reaches (litres sold ÷ what a household drinks), one hour per 30, rounded up. This replaces the spec's "an hour a day per 100 L".

Smaller calls (Claude):

- The evening round never fills past what you put out; its sources are the morning's (your store or businesses, then the market). A Manual cap limits what comes from you, across both rounds; it never limited the market.
- Orders grow with every resident (your households and the old village).
- The milk round runs at the 6:00 collection, after your home and your businesses, the dearest milk first; its hours come from the same daily work as the animals'. The dairy farm's milk is not part of it.
- The town's loose milk is `basket.milkLitresPerRealDay` 0.25 (spec 014's basket, now in content).

## Consequences

Town demand for radish and spinach about halves at the same town size; methi, okra, amaranth and peas gain buyers. Spray is counted with fertiliser, as the books group them. Save schema 39. A new game's town-sale figures differ from Sprint 47's; the balance pass measures them.
