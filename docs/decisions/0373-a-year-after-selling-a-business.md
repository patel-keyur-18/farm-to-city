# 0373. After selling a business you open no other of its kind for a year

- **Date:** 2026-12-30
- **Status:** Accepted; the owner decided the rule and approved Preview 93 and the build (2026-12-30)
- **Related:** ADR 0158 (what a business is worth, and selling it), 0164 (no price without books), 0016 (the 20% rule), 0341 (4B's exploit checks); amends spec 028 §3.3 and §3.4; US-358

## Context

US-358's City founder sold every business once it had a year's books and built the same kind again. A buyer pays 3 to 6 times a year's profit, usually about three times what a new one costs, and nothing stopped the next one. Over eight towns he was **49% richer** after four game years than the same founder who kept his businesses. ADR 0016 allows 20%.

| Against keeping them, after the City's day | 1 year | 2 | 3 | 4 | 5 | 6 |
| --- | --- | --- | --- | --- | --- | --- |
| No wait | 1.23 | 1.35 | 1.31 | 1.49 | 1.42 | 1.49 |
| One year (chosen) | 1.27 | 1.14 | 1.04 | 1.08 | 0.93 | 1.07 |

The figures are eight towns' on single days, so they swing. **Over one whole round of his (seasons 9 to 16): 1.36 with no wait (8 towns); with a year's, 1.14 over 24 towns and 1.09 over the next 24.** Much of the lead is the sale itself: net worth counts a business you keep at what it holds, not at what a buyer would pay. A two-year wait was tried on the mill, the mall and the IT firm only: the seller ended 19% behind, so selling was never worth it.

## Decision (the owner)

1. **For one game year (4 seasons, 16 real days) after a sale you open no other business of that kind.** The buyer asks it, as real buyers do (a non-compete promise). `exit.json` `waitSeasons`.
2. **Every kind of business,** from the Township on, not the City's only.
3. **Every sale:** listed, rushed, or a rival's or regional buyer's offer taken. A listing you cancel and a business you close down ask nothing.
4. **A branch counts for its kind:** those you have go on; no new one opens for the year.

## As built

1. One check, in founding itself (`BusinessRules.Found`, `SoldRecently`), so no page or command goes round it: an acre, a pitch, a shop-house, the town's plots, a branch.
2. The kinds sold and when are kept by themselves (`ExitState.Sold`): the cards of past sales keep only the last eight. Save schema 47. A sale made before this rule asks nothing.
3. **Said before you sell** (Preview 93): the first line under *Sell it*, a line above the buttons of a buyer's offer, and the note of the card you hold, where large text doesn't push it out of view.
4. **Said while you wait:** the receipt; the kind's tile on *Businesses* (greyed, and still opens); its page, with every plan button waiting; a branch; a shop-house; the town's plots; *Start buses* on a road's page.
5. *Why a year?* explains it.

## Consequences

- `CityWaysTests.ResellingPaysNoBetterThanKeeping` plays it over four game years and holds a whole round of his to 20%.
- A founder who sells his only textile mill leaves his export house without cloth for a year. The sale's card already warns of it (spec 052 §3.7).
- **Branches first** (Sprint 58's review): a founder may open a branch when the wait ends and sell the year-old one, and so never stop trading. Only small kinds have branches. Measured over 8 towns: 1.05 to 1.12 of keeping, no better than plain reselling, so the rule stays as it is.
