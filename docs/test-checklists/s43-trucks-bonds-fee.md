# Sprint 43 build: trucks, the bus company, the town's borrowing and the market fee

> The Development build and its device checks wait for the end of Phase 4A (owner, 2026-12-13). Spec 044 (who works the plough and the tractor) is approved and not coded: nothing of it is in this build.

- **Build:** the Sprint 43 code, from branch `sprint/43-trucks-bonds-tax` or `main` once merged
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 34. Your town loads as it was, with no debt and no market fee.

## What this build changes

- **Haulage and your truck company (US-161).** A rice and oil mill, brick kiln and construction firm pay to have goods carried, dearer on a bad road. Your truck company carries your own loads first and for less, then the town's, then outside.
- **The bus company (US-307).** From the Town: tick the roads it serves, set the fare; homes near a served road reach the school, clinic, square and shops as if next door.
- **The town borrows (US-166).** Works of 1,00,000 or more can be paid by a development loan (a bond from 3,00,000), with a credit rating; debts are paid before the departments. The district holds its grants back while the town has more than a year's income.
- **The market fee (US-308).** 0 to 2% on stall sales, staples free, paid by shoppers on top.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost | | PASS (Editor, 2026-12-25) |
| 2a | Developer panel → the Town. Read the *Your Town* card | A bus company, borrowing, the market fee and the estate and land are listed | | PASS (Editor, 2026-12-25) |
| 2b | Found a truck company on an estate plot; let a day pass | The depot and truck appear; the sheet shows the day's legs and what each earned | | PASS after a fix (Editor, 2026-12-25) |
| 2c | With a rice mill or kiln and the truck: open the mill's sheet | A *Haulage* row; with your truck it costs less than hired; its *Why?* names the road | | PASS after a fix (Editor, 2026-12-25) |
| 2d | Store → mandi trip with up to 4,000 kg | Your truck is offered in place of the hired trolley when it has a leg | | PASS (Editor, 2026-12-25) |
| 3a | Found a bus company (commercial parcel); Settings | Roads as rows; an unbuilt west or east road is greyed, "Build this road first." | | PASS (Editor, 2026-12-25) |
| 3b | Serve the village lane; open an acre beside it → land value *Why?* | "Near a road your buses serve" | | PASS (Editor, 2026-12-25) |
| 3c | Change the fare | Riders and the season's figure move; the chosen fare is gold | | PASS (Editor, 2026-12-25) |
| 4a | Tap the water tower plot | *How to pay*: town money, loans by term, the bond greyed with its reason | | PASS (Editor, 2026-12-25) |
| 4b | Borrow over 16 seasons | A card with this close's part, a full season, the total; then the treasury's *Debt* tab | | PASS (Editor, 2026-12-25) |
| 4c | *Debt* tab → the rating's *Why?* | Four parts with their points | | PASS (Editor, 2026-12-25) |
| 4d | Let a season close; the town's books | *Borrowing and repaying* on cash flow; loans owed under *What the town has* | | PASS after a fix (Editor, 2026-12-25) |
| 4e | With more than a year's income in the treasury | *This season* says "No grant this season" and why | | PASS (Editor, 2026-12-25) |
| 5a | Taxes and policies → the market fee slider to 2% | What it would raise, the price of a cup, how much less sells; *Undo* | | PASS (Editor, 2026-12-25) |
| 5b | Next season: your tea stall's Settings and Today | What a shopper pays; the fee held for the town | | PASS (Editor, 2026-12-25) |
| 5c | The town's books → Market fees → *Why?* | Each payer by name | | PASS (Editor, 2026-12-25) |
| 6 | Text size 80% and 125% on the borrow card, the *Debt* tab, the bus settings and the Taxes sheet | Nothing cut off or overlapping | | PASS (Editor, 2026-12-25) |
| 7 | Frame check at the default view and at the farthest zoom, art check off | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% over 25 ms (ADR 0094) | **Device only** | **PASS** (the owner, 2026-12-25; ADR 0319). Farthest zoom: main p95 4.62 ms, GPU p95 7.50 ms, 60.0 fps, 0.00% over 25 ms. Default view: passed, figures not given |
| 8 | Developer panel → **Golden replays** | ALL PASS | **Device only** | **PASS** (2026-12-25, ADR 0319): ALL PASS |

**What to report:** any row that failed, both p95s, and anything that reads wrong on a screen.

## Tests

Recorded in the pull request: Sim.Core.Tests (Balance included), Sim.View.Tests and Game.Services.Tests. Editor by scripted touch; `SheetLayoutCheck` 116 sheets clean at 80, 100 and 125%.
