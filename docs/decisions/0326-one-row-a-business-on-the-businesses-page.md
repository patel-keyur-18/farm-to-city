# 0326. One row a business on the Businesses page

- Date: 2026-12-26
- Status: Accepted (owner, Preview 67, option A)
- Related: spec 030 §3.3 and §7.2 (amended), spec 043 §3.6, ADR 0174, ADR 0323
- Found by: the Phase 3 Editor check, C2

## Context

With nine businesses the hub's first screen showed the totals, *Start a business* and the top of one business. Each took four or five rows (state, warning, profit, today's supply, cash), so no two could be compared, and one that needed you could be several screens down.

## Options

- **A. One row a business, with two buttons on top: *Profit this season* and *Cash*** (recommended).
- B. One list with profit and cash together; *Take out* only on the business's own page.

## Decision

Option A.

1. *Profit this season*: the total, then a row each with its picture, stars, state and worker, profit so far, *Why?* and *See*. Those that need you come first and say what to do. *Start a business* is the last row.
2. Under a profit is what it means, by the one rule of ADR 0323 (`BusinessEarnings.StandingOf`): *pay still to cover*, *pay covered* (green), *pay not covered* on the last day and *losing money* (red).
3. *Cash*: the total, then a row each with its cash, *Why?* and *Take out*. Taking cash out comes back to this page, at the same row.
4. From the Town a third button, *General manager*, holds what stood above and inside the list: who they are, how they are judged, and a row for each business to add or remove (spec 043 §3.6). Added while building: it was not in the preview.
5. Today's supply is only on each business's *Supply* page. Its line on the hub, first on spec 030's list to cut, is gone with its *Why?*.

## Consequences

- No rule or save change.
- Totals add the whole coins shown on the rows, so the page adds up.
- `SheetPresenter.CompactRow` draws the rows (`LineVm.Aside`, `ValueNote`, `ValueTone`, `Total`).
- Tested by `BusinessHubViewTests` and `HoldingViewTests`.
