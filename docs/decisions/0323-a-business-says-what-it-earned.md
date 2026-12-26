# 0323. A business's first page opens on what it earned, the season's pay and its profit so far

- Date: 2026-12-26
- Status: Accepted (owner, Preview 64, option A)
- Related: spec 016 §7 (amended), ADR 0174, ADR 0320
- Found by: the Phase 3 Editor check, B16 and B17

## Context

A business's first page said what it made and its cash, never whether it earned or lost. Its profit was on *Books*, below the fold. Wages for the whole season are paid when it starts, so every business with staff stands far below zero for days: a flour mill read −15,678 on its second day after a season that ended at +35,132, and nothing said why.

## Options

- **A. Three figures on top** (recommended): earned this season, the season's pay, profit so far, and one line on how it stands (Preview 64).
- B. One row on top: the profit so far, with a note that the pay is out.

## Decision

Option A, on the *Today* page of every open business.

1. **Earned this season** is what came in less each day's costs. **The season's pay** (*Pay and rent* with a rented pitch or plot, *The season's rent* when nobody is paid) is what went out ahead. **Profit so far** is the first less the second, and is the profit on *Books*. The three add up to the coin, and each has its *Why?*.
2. The line says, in this order: that nobody works there; what it earned or lost today; what is still to cover and the days left, that it is covered, or that you run it yourself; and how last season ended (its plan, in its first season).
3. Colour: green once pay and rent are covered. Below zero it stays plain, because every season starts there. Red only when it loses money before its pay (from the season's second day), when nobody works there, or when pay is still to cover on the last day.

## Consequences

- No rule, number or save changes: `BusinessEarnings` reads the business's own ledger.
- The profit's *Why?* counts milk sales, feed and vet with sales and goods, and carting with the running costs; they stood under "Marketing, bad debts, tax and losses".
- Tested by `BusinessEarningsTests` (every business of every situation, and the line's cases).
