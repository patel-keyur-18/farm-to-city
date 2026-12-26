# Sprint 49 build: machine operators, the yard sheet, the tailor and carpenter, recycling

> No Development build this sprint. The device checks wait for the next one. This list is for the Editor now and the device later; rows marked *Device only* need the phone.

- **Build:** the Sprint 49 code, from branch `sprint/49-machines-yard-crafts-recycling` or `main` once merged
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 40. Nothing is lost.

## What this build changes

- **Who works the machines (US-326).** The plough and the tractor each need one operator: you, a hand, or a hired ploughman or driver. An old town's machines work on for one season.
- **The yard and small fixes (US-327).** Store, well and bed rows each with one button; a greyed button says why.
- **Tailor and carpenter (US-329).** Two village trades.
- **Recycling (US-330).** A yard beside the collection post, from the Town.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was; a machine you own says to name who works it | | PASS (Editor, 2026-12-25) |
| 2 | Menu → Equipment → *Choose* | Rows for you, each hand, a hired driver; the cost is shown before you press | | PASS after a fix (Editor, 2026-12-25) |
| 3 | Drive it yourself; then give it to a hand | Your or their hours go down on the fields | | PASS (Editor, 2026-12-25) |
| 4 | Buy a machine and pick *Decide later* | It stands parked, with a note | | PASS (Editor, 2026-12-25) |
| 5 | Hire a driver; wait for a close | Wage paid; *Change* shows what letting them go costs | | PASS (Editor, 2026-12-25) |
| 6 | Tractor hired out to neighbours | Acres follow the operator's spare hours; "Does it pay?" says the same | | PASS (Editor, 2026-12-25) |
| 7 | Open the yard | Each row has one button | | PASS (Editor, 2026-12-25) |
| 8 | Village: start a tailor and a carpenter | Plan, build, hire; they sell pieces and earn a little | | PASS (Editor, 2026-12-25) |
| 9 | Town: collection post → *Build the recycling yard* | Cost, card, building picture, then bays and bales | | PASS (Editor, 2026-12-25) |
| 10 | Every new sheet at 125% text | Nothing clipped | | PASS (Editor, 2026-12-25) |
| 11 | Play 10 minutes in the Town | Smooth, no heat or memory warnings | Device only | **PASS** (the owner, 2026-12-25; ADR 0319) |

## Report

For each row: pass, or what you saw instead (a screenshot helps).
