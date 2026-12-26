# 0330. The lender takes your cash first, then only as much as the debt

- Date: 2026-12-26
- Status: Accepted (owner, option A). Amended by ADR 0331: the savings deposit and the businesses' cash are taken too, before any land
- Related: spec 005 §3.9 (amended: AC-25 changed, AC-38 and AC-39 added), spec 016 §3.10 (amended), ADR 0009, ADR 0038
- Found by: the Phase 3 Editor check, F5

## Context

When a final notice ran out, foreclosure took every parcel the founder had bought and closed every business not on inherited land, whatever the debt. It never looked at the founder's cash. In the mature town the construction firm owed 75,250 coins and had missed two payments while the founder held 35 lakh: the bank took 7 parcels, a family house and all 10 businesses, and 53 people left.

Spec 005 contradicted itself. §3.9 said to stop once the debt is covered; AC-25 said to take every parcel. The cash left alone was also a loophole: a founder could stop paying and sit on it.

## Options

- **A. Your cash first, then only as much as the debt** (recommended).
- B. Keep it: missing the notice costs everything bought.

## Decision

Option A. When the notice's 24 live hours run out:

1. **Cash.** What is overdue (the missed instalments and the interest run up) is taken from the founder's own cash, in loan id order. A business's loan is paid from the business's cash first and the rest on the founder's guarantee, as capital put in. A loan paid up is active again; with none left in default, that is all.
2. **Foreclosure,** when the cash was not enough. A business whose own loan is still in default is closed, and what it still owes becomes the founder's loan. Then, one at a time and only until the founder's loans are covered: bought parcels in id order with all that stands on them, the businesses on land that isn't the founder's (a pitch, a leased plot), animals, bought machines, and produce in the store. The rest is as before: the bank is repaid first, what is still owed is written off, the founder's loans are closed and the score is set to 350.

The notice, its 24 hours and the score lost for the missed payments and the default are unchanged. The savings deposit was left out here; ADR 0331 takes it after the cash.

The player is told: the bell's final notice says how long is left, what is overdue and what is taken first; a toast says what left the cash; a card says what a foreclosure sold.

## Consequences

- A rich founder no longer loses a town to one firm's missed instalments. Bankruptcy is less frightening for them, and unchanged for one with no cash.
- A business's overdue loan can now be paid where the notice sends the player: *Repay* on its loan's row, from the business's cash, with *Put in* beside it (the review found no way to pay one).
- Fewer defaults end in foreclosure: in 50 runs of the strategic defaulter 26 default and 6 are foreclosed; the rest are paid from the farm's cash. The recovery gate therefore runs 360 seeds, not 120, to have enough foreclosures to judge (61: all profitable again within 2 seasons, 55 back at the Hamlet's conditions within 48 days).
- A new event, `OverdueTaken`. No save change.
- The golden replay `005-credit.json` keeps its commands and has a new hash.
- Tested by `ForeclosureTests.CashFirst` and `OnlyAsMuchAsTheDebt`, `BusinessTests.Guarantee_BeforeForeclosure` and `Phase3FindingsTests.F5_FinalNotice`; the balance set at 200 seeds is rerun on the branch.
