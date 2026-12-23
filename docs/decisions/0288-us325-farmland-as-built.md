# 0288. US-325 as built: farmland that pays

- Date: 2026-12-23
- Status: Proposed (waits for the owner's review of US-325)
- Deciders: Claude (as built); the owner (Preview 50)
- Related: spec 037 §3.6, ADR 0287 (plan check)

## Decision

- Town buying: the 0.15 kg of vegetables is split over the green ones in season (`population.json`). Supermarket orders 4 + 1 per 100 residents up to 8, greens 1 + 1 per 250 up to 2, a second round when crops in season run out.
- Evening round (`shops.json` `eveningRoundHour` 16): each vegetable stall keeps the day's two rounds (`StallRound`, on the business), shown as a note on each topped-up good and in that good's *Why?*.
- Milk round (`livestock.json` `milkRound` 1.30, 30): `SetMilkRound`; a row on the shed sheet. The shed's "the co-op paid" leaves out the round's litres; the away card counts the round's extra.
- Field takings: kept from the Township, this season and last (`FarmState.Fields`); two rows in the land value *Why?*, the plot at the acre's price less the change-of-use fee, not shown on inherited land. A field with a crop on it now has the land value row too.
- Save schema 39, each new state hashed once used. Events `StallEveningBuy`, `MilkRoundSold`.

One wording differs from Preview 50: a round switched on says "On · next round at 6:00" (not "first"), so it stays true on a morning with nothing to sell.

## Checked

Unit and view tests; `GateTests.FlatsExploits` on 200 seeds (the round with nobody to drink it earns nothing; flats nobody rents only cost); Editor by scripted touch (stall notes and *Why?* with store and mandi, the shed's three states and *Why?*, field *Why?* bought and inherited); `SheetLayoutCheck` 141 sheets at 80, 100 and 125% clean. No new art. Render reading flags draw calls +13% against US-319's: a different test town (91 residents, more houses), not art.

Balance (supermarket share of sales, milk round's gain, the evening round's stars) is measured at the sprint's end.
