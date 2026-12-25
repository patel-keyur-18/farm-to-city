# Sprint 46 build: the secondary school, becoming a Town, police and fire, treatment and sewage

> No Development build this sprint (owner, 2026-12-21, ADR 0262). The device checks wait for the end of Phase 4A. This list is for the Editor now and the device later; rows marked *Device only* need the phone.

- **Build:** the Sprint 46 code, from branch `sprint/46-secondary-school-town-unlock` or `main` once merged
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 37. Nothing is lost.

## What this build changes

- **The secondary school (US-313).** From the Township the town pays 40% and the district builds and staffs it. Teenagers who can read attend; after 4 years they earn 20% more outside.
- **Becoming a Town (US-104).** 350 residents, the secondary school, 35 jobs in town (counted once there are 350 people) and two seasons in surplus. The Council button, the Mayor title and a letter from Dadi.
- **Police and fire stations (US-314).** From the Town. The district builds and staffs them; the town pays 40% and the upkeep. Police stand the watchman down; a bigger town has more crime. A fire within 1,500 m of the fire station does 15% instead of 35%.
- **Treatment and sewage plants and the river (US-315).** From the Town, by the river. The district runs them. The water tower and drains, if built, stand by. The river turns murky or foul with untreated sewage and factory waste.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost | | PASS (Editor, 2026-12-25) |
| 2 | Township: tap the spare public plot east of the village | The secondary school plan with *Commission* and *Give the share* | | PASS (Editor, 2026-12-25) |
| 3 | Menu → Letter → *Becoming a Town* | Four rows with "n of target"; jobs says "counts from 350 people" before then; each ? in words | | PASS after a fix (Editor, 2026-12-25) |
| 3b | *Becoming a Town*: tap the ? on *Jobs in town*, scroll down | "n of 35", jobs by kind, who is still looking, and what a business you don't own would employ (a rice and oil mill: 6 to 20) | | PASS after a fix (Editor, 2026-12-25) |
| 4 | Become a Town (developer panel, *Next era*) | The letter *A Town*, the title Mayor, the Council button in the bottom row | | PASS (Editor, 2026-12-25) |
| 5 | Town: tap the two station plots | Police by the village, fire station east of it; each sheet's numbers have a ? | | PASS (Editor, 2026-12-25) |
| 5b | A station plot when the town is short of money | Rows below for your gift, loans and a bond | | PASS (Editor, 2026-12-25) |
| 6 | Commission the police station | A confirm card with the town's cash, the district's 4 days and the Safety budget line; a building site on the map | | PASS (Editor, 2026-12-25) |
| 7 | Open police station | Constables, reach, people served, crime now and without police; the watchman's sheet says *stood down* | | PASS (Editor, 2026-12-25) |
| 8 | Open fire station, *Show the reach* | "n of n buildings"; the Coverage overlay with five services (none, 1 or 2, 3, 4, all 5) | | PASS (Editor, 2026-12-25) |
| 9 | Town: tap the treatment and sewage plots by the river | The plant's cost, upkeep, who runs it, the grid need, and the usual borrowing rows below | | PASS (Editor, 2026-12-25) |
| 10 | Build the grid, then both plants (developer panel time travel) | Sites, then the plants on the river bank; the water tower's sheet says *Standing by* | | PASS (Editor, 2026-12-25) |
| 11 | Sewage plant, *See the river* | The town hall's Town life tab, scrolled to *The river*: quality, what goes in today, where it heads, what it costs | | PASS (Editor, 2026-12-25) |
| 12 | A fire on a building near the fire station | The card says the fire station came and the bill is smaller | | PASS (Editor, 2026-12-25) |
| 13 | Away for a day after a station or plant opens | The away card says it opened; a river change is named | | PASS (Editor, 2026-12-25) |
| 14 | Text size 125% in Settings, then the new sheets | Nothing cut off | *Device only* | **PASS** (the owner, 2026-12-25; ADR 0319) |

## Known

- The Town's pace: the bots reach it at about day 260 (ADR 0269); the Town playtest starts from a town at about day 245.
- Village-view triangles rose by 38% at the last Editor reading (that town also had 22 more days of building); compare frame times on the phone at the next build.

## Report

For anything wrong: the row number, what you saw, and a screenshot.
