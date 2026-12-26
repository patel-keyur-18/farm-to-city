# Sprint 44 build: the highway junction, town bonds for you, elections and losing the chair

> The Development build and its device checks wait for the end of Phase 4A (owner, 2026-12-13). Spec 044 (who works the plough and the tractor) is approved and not coded; nothing of it is in this build. Tenders and the favour-myself bot are Sprint 45.

- **Build:** the Sprint 44 code, from branch `sprint/44-highway-bonds-elections` or `main` once merged
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 35. A town that is not yet a Town loads as it was. A Town gets its first poll at the first close a season after it formed.

## What this build changes

- **The highway junction (US-309).** Once the main road is paved, the council offers the junction: the district builds it in 8 days, the trader's carting falls to the highway rate, and the town earns terminal fees.
- **Town bonds for you (US-163).** You can buy lots (10,000 each, at most a quarter of a bond in its first season) in the town's bonds and be paid the coupon. Your lots are on *Your lots*, on the wealth pie and in the books.
- **Elections (US-164).** A poll at the first close a season after the Town, then every 20 seasons. The report card is approval, jobs in town, taxes, departments and scandals, plus a swing. Lost, hostile, neutral or supportive sets the council's mood: policy slots, tax ceilings and a regional grant. The day before and on poll day the code of conduct refuses new works, policies and tax changes. Election day is a half-holiday until 13:00.
- **Losing (US-310).** Under half the vote a rival chair (the tax-cutter, the builder or the populist) governs by the same rules and a published council plan. You keep your farm, businesses and land. You can still give, buy bonds, pay a plan item's share and file a motion of no confidence after 8 seasons. You win the chair back at the next poll or by the motion.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost | | PASS (Editor, 2026-12-25) |
| 2a | Pave the main road; tap the highway acre or the council hall's *Highway* row | The junction's sheet: the council's share, carting before and after, what it earns you, terminal fees, ways to pay | | PASS (Editor, 2026-12-25) |
| 2b | Build it; wait | A progress bar; when built the trader's carting row falls and the fees show | | PASS (Editor, 2026-12-25) |
| 3a | A town bond is issued (build a work of 3,00,000 or more by bond); open the work's sheet | *Your lots* under the bond rows, with the lots you can buy | | PASS (Editor, 2026-12-25) |
| 3b | Buy 3 lots | A card with the price, the coupon and the cash after; *Your lots* shows them | | PASS (Editor, 2026-12-25) |
| 3c | A season closes | The coupon reaches your cash; the lots are on the wealth pie | | PASS (Editor, 2026-12-25) |
| 3d | Sell a lot (hold the red button) | 95% of face plus the coupon earned | | PASS (Editor, 2026-12-25) |
| 4a | Menu → Town → *Town life* tab | *The next election*: if it were today, next poll, council; every number has a *?* | | PASS (Editor, 2026-12-25) |
| 4b | The day before poll day (bell) | "Poll day is tomorrow" with your share | | PASS (Editor, 2026-12-25) |
| 4c | Poll day | Banners say it is the code of conduct; works, policies and tax changes are greyed with the reason; people gather at the council hall until 13:00; stalls stay open | | PASS after a fix (Editor, 2026-12-25) |
| 4d | After the close | The bell says the count is in; *See the count* shows each line with its *?*, then *Thank you* or *Understood* | | PASS after a fix (Editor, 2026-12-25) |
| 4e | A supportive count | The regional grant is a row on a big work's ways to pay and on its card | | PASS (Editor, 2026-12-25) |
| 4f | A hostile count with 3 policies running | Slots 2; you have a season to end one, else the newest ends at the close | | PASS (Editor, 2026-12-25) |
| 5a | A lost count (developer panel to set the town up if needed) | The rival is named with your weakest line and what you keep; *Understood* | | PASS after a fix (Editor, 2026-12-25) |
| 5b | *Town life* tab in opposition | *The chair*, *No-confidence motion*, the way-back share ("100 minus the rival's share plus ... for your name as an employer") | | PASS after a fix (Editor, 2026-12-25) |
| 5c | Council hall | *Chair*, the rival's rates and budget, *The council plan* with *Pay the share*, *File motion* greyed with "in N seasons" | | PASS (Editor, 2026-12-25) |
| 5d | Taxes and policies; the treasury | A banner names the chair; the sliders and *Enact* refuse with "Not yours while ... holds the chair" | | PASS after a fix (Editor, 2026-12-25) |
| 5e | The junction's sheet in opposition | *Town money* greyed; *Pay the council's share yourself* | | PASS (Editor, 2026-12-25) |
| 5f | *Pay the share* | A card (you give, your cash after, the district starts at once, the rival's start still theirs); after paying the work is *Started* | | PASS (Editor, 2026-12-25) |
| 5g | Let a season close | The rival's rates apply from the close after; the away card says what the council did | | PASS (Editor, 2026-12-25) |
| 5h | After 8 seasons with the rival's share under 45 twice and your name as an employer 55 or more | The bell says you can file a motion; the card shows the shares and the bar; filed, it carries at the next close | | PASS (Editor, 2026-12-25) |
| 5i | Win the chair back (poll or motion) | The count or the Chronicle says so; approval 50; a neutral council | | PASS (Editor, 2026-12-25) |
| 5j | Chronicle and Codex | "The chair is lost" and "won back" lines; the card *In opposition* | | PASS (Editor, 2026-12-25) |
| 6 | Text size 80% and 125% on the count, the Town life tab, the council hall, the two cards and the junction's sheet | Nothing cut off or overlapping | | PASS (Editor, 2026-12-25) |
| 7 | Frame check at the default view and at the farthest zoom, art check off | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% over 25 ms (ADR 0094) | **Device only** | **PASS** (the owner, 2026-12-25; ADR 0319). Farthest zoom: main p95 4.62 ms, GPU p95 7.50 ms, 60.0 fps, 0.00% over 25 ms. Default view: passed, figures not given |
| 8 | Developer panel → **Golden replays** | ALL PASS | **Device only** | **PASS** (2026-12-25, ADR 0319): ALL PASS |

**What to report:** any row that failed, both p95s, and anything that reads wrong on a screen. Known and left: the town planner advisor still says "raise the budget" in opposition.

## Tests

Recorded in the pull request: Sim.Core.Tests (Balance and Perf included), Sim.View.Tests and Game.Services.Tests. Editor by scripted touch; `SheetLayoutCheck` 114 sheets clean at 80, 100 and 125%.
