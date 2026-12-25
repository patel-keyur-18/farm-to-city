# Sprint 48 build: farmland that pays, shop-houses, the bungalow, the holding, scholarships

> No Development build this sprint. The device checks wait for the next one. This list is for the Editor now and the device later; rows marked *Device only* need the phone.

- **Build:** the Sprint 48 code, from branch `sprint/48-holding-shophouses` or `main` once merged
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 39. Nothing is lost.

## What this build changes

- **Farmland that pays (US-325).** The town eats every green vegetable in season; more supermarket orders as it grows; the vegetable stall tops up at 16:00; a milk round from your shed; a field's land value shows what it earned.
- **Shop-houses (US-324).** A shop below and two flats above, on an acre that fronts a road. Your stall pays no pitch rent there, or you let the shop.
- **The bungalow (US-323).** The founder's next home, from the Town. Every home keeps two garden beds.
- **The general manager (US-321).** From the Town, one manager over 2 to 4 businesses who buys for all of them together.
- **Scholarships (US-322).** From the Town, pay a school-leaver's studies; they come back bonded as a teacher, nurse, engineer or doctor.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost | | PASS (Editor, 2026-12-25) |
| 2 | Orders in a town of a few hundred | More than 4 orders a day, greens among them | | PASS (Editor, 2026-12-25) |
| 3 | Vegetable stall that runs short, after 16:00 | *Topped up at 16:00* says from your store and from the mandi | | PASS (Editor, 2026-12-25) |
| 4 | Cattle shed → Milk round → *Start* | Next morning: litres, money, homes reached and hours of work | | PASS (Editor, 2026-12-25) |
| 5 | A harvested field → land value → *Why?* | Last season's takings beside what the plot is worth to build on | | PASS (Editor, 2026-12-25) |
| 6 | Road-front acre: build or make a shop-house | Only on a road; a shop below and two flats | | PASS (Editor, 2026-12-25) |
| 7 | Put your stall in a shop-house | No pitch rent; the *Why?* shows the road-front draw | | PASS (Editor, 2026-12-25) |
| 8 | Let another shop-house's shop, wait for a close or more | A shopkeeper comes; rent each season; 2 town jobs | | PASS (Editor, 2026-12-25) |
| 9 | Town era: the founder's home → the bungalow | Cost with steel on its own line; materials direct from the district; time shown | | PASS (Editor, 2026-12-25) |
| 10 | The finished bungalow | Its picture; more store and room; two garden beds as before | | PASS (Editor, 2026-12-25) |
| 11 | Hiring board → General manager; hire; add 2 businesses | Their section on *Businesses*; each shows what it gets back | | PASS (Editor, 2026-12-25) |
| 12 | After a close: the manager's report | Money back, their share, each business against the target | | PASS (Editor, 2026-12-25) |
| 13 | At a close in a Town with school-leavers | A card with up to 2 names and marks | | PASS (Editor, 2026-12-25) |
| 14 | Choose a subject | Greyed subjects say why; the confirm card shows cost, bond and cash after | | PASS (Editor, 2026-12-25) |
| 15 | Secondary school → Your students | Seasons left, the next payment, *Stop* asks you to hold | | PASS (Editor, 2026-12-25) |
| 16 | When a student is back | A card: the job, the wage, what changes, who is let go; *Give the job* / *Not now* | | PASS (Editor, 2026-12-25) |
| 17 | *Not now*, then open the hiring board for that job | Your scholar first, with their wage | | PASS after a fix (Editor, 2026-12-25) |
| 18 | Leave a returned scholar without the job for 2 closes | They leave town; the away card says so | | PASS (Editor, 2026-12-25) |
| 19 | Every new sheet at 125% text | Nothing clipped | | PASS (Editor, 2026-12-25) |
| 20 | Play 10 minutes in the Town with the new pictures | Smooth, no heat or memory warnings | Device only | **PASS** (the owner, 2026-12-25; ADR 0319) |

## Report

For each row: pass, or what you saw instead (a screenshot helps).
