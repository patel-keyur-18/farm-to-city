# 0320. The treasury's first page says what comes in, what goes out and what is left

- Date: 2026-12-25
- Status: Accepted (owner, Preview 62, option A)
- Related: spec 021 §7 (amended), ADR 0114, ADR 0115, ADR 0117
- Found by: the Phase 3 Editor check, A1, A2, A21, B1 to B5

## Context

On a phone the treasury opened on a banner, two lines, three picture buttons and the tabs, with no money row in view, and the same block repeated above *Budget* and *Town life*. *Money in* listed only the grants, pitch rents and gifts, though the close also counts the taxes, fees and sorted waste: a fresh Township read 19,755 in and 26,548 out, and still "Covered, 6,202 to spare". A town losing 1,29,000 a season read only "lasts about 2 seasons".

## Options

- **A. Three figures first** (recommended): comes in, goes out, left over; one sentence on the next close; then every row (Preview 62).
- B. Keep the page, mend the sums and add one row with the same figures; the lists stay below the fold.

## Decision

Option A.

1. The tabs stand under the title, as on a business. *Town money, never yours* is in the line under the title.
2. *This season* opens on three tiles, each with its *Why?*: **Comes in a season**, **Goes out a season**, and **Left over** (green) or **Loses a season** (red).
3. One sentence says how the next close goes: every bill paid; paid, but from savings, and for how many seasons; or short, by how much, and which departments go without.
4. When the sentence is a warning, the town planner speaks about that and says what would stop it. Otherwise she keeps her note on the last close, about the department most over its budget.
5. *Money in* and *Money out* list every source and department with their totals. Rows, totals and tiles add up to the coin. What comes once (gifts, land-use fees, a work your firm won) stands apart under *Once only, this season* and is in no season figure.
6. One line of three buttons on every tab: *Taxes and policies*, *The town's books*, *Give to the town*.
7. The grants are named *District grant for every resident* and *District grant for the clinic* on the screens; specs keep "untied" and "tied".

## Consequences

- `TreasuryRules.Income` gives a season's income by source; `ExpectedIncome` is its total, unchanged in value. No rule, number or save changes.
- Tested by `TreasuryViewTests` (`Sheet`, `FiguresAddUp` over every situation, `Sheet_Short`, `Sheet_Savings`) and `TreasuryAdvisorTests.Notes`.
- A list that gets shorter while scrolled no longer shows blank: every kept scroll stops at the last row (finding A3).
