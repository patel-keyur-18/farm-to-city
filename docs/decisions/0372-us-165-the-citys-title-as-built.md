# 0372. US-165 the City's title as built

- **Date:** 2026-12-30
- **Status:** Accepted; the owner approved Preview 92 with the goals and the build (2026-12-30)
- **Related:** ADR 0341 (§10), 0364 (you choose when several goals are reached), 0145 (the environment score), 0355 (graduates), 0368 (season contracts); spec 053 §3.4

## Decided by the owner

1. **The farms' year is counted by what the crops and fruit sold for** (spec 053 G11), not by weight: an acre of potatoes weighs six times an acre of wheat.
2. **The goals,** set from six City bots: Weavers 3,00,000 m of cloth (was 1,50,000), Farms 8,00,000 coins, Learning 220 graduates and 90% of people reading (was 40 and 80%, which every town passed in its first year; **300 and 95% since ADR 0374**), Green an environment score of 80, Trade 1,00,00,000 coins (was 30,00,000).
3. **It stands on the Town page only,** as its first line, not on the weather page (the spec named both).

## As built

1. **When.** At the end of a Winter that ends a whole game year of the City. A City younger than that begins to count next Spring, and its page says the real day. The year is read after the town's scores of that close.
2. **Coins are kept at first-year prices,** the goals too, and both are shown at today's: a year of dear goods does not reach a goal by itself.
3. **A choice** keeps what each title was earned with, as the new year has begun by then. A title that was not reached again ends at Winter's close; one that was stays until you choose. Not chosen by the next close, the first of the list is taken: the title held, else the furthest past its goal, then the table's order.
4. **Where each gift acts,** and its *Why?* names the title there: the wholesaler's price for your mill's cloth (not a contract's); the trader's price for crops and fruit; every family's happiness, the old village's too, and the wait between two families (on top of the town's pull and its limits); the chance of a sick day; the hotel's guests; the prices of an offer shown and signed while the title is held.
5. **What the trader pays is never more than an import costs.** With 3% more, a dear crop close to the highway would have sold for more than the market's ceiling; the ceiling now stays at or above it.
6. **Told** by a banner as a new era's, the Chronicle (each year), a row in that year's Almanac, the away card and the bell (a choice until it is made; a Winter with no title for a day, with the nearest).
7. **Choosing takes one tap,** with no card: it costs nothing, and the page says what each gives.
8. **Save schema 47,** in the same `schema47-city.ftc`.

9. **An older City loaded partway through a year** counts its cloth, sales and contracts from that day, so its first title year reads low once.
10. **Words that stay true:** the wholesaler pays more for your cloth (a contract keeps its own price), and a full City of 2,500 is not promised more families.

## Found on the way

- **The Almanac counted the labour you hire as money earned.** A season report keeps expenses below 0, and the year's labour was added without turning the sign, so a crop's profit was too high by twice its share of the wages and could wrongly be the year's best return. Fixed, with a test on a real close (`AlmanacTests.HiredLabourIsSpent`). Only the Almanac's words used it; no money moved.

## Measured

- Goals: in their first City year six bot towns had 163 to 189 graduates, in their second 189 to 227; 87 to 100% could read; the environment score stood at 67 without works against smoke; three fields sold about 2,70,000 coins of crops a year.
- `CityWaysTests.WaysAndTitles` (ADR 0374): in the City's second year a founder who goes for Weavers, Trade, Green or Farms mostly has it, and one who goes for none has none. It is not a count of what a mixed crowd of players would hold: the test chooses who goes for what.
