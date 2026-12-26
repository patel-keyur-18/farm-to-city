# Sprint 42 build: the Township's employers and roads (rice and oil mill, construction firm, six roads)

> Written at the end of Sprint 42. Specs 042 (industry and pollution) and 043 (town services and growth) are written and approved in this sprint but not coded: nothing in them is in this build.

- **Build:** the Sprint 42 Development build, from branch `sprint/42-employers-and-roads`
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 33 (the mill, the firm, the six roads' state). Your town loads as it was; nothing is lost. Roads start in good condition.

## What this build changes (story by story)

- **The rice and oil mill (US-304).** From the Township: a business that mills your paddy into rice and presses your mustard into oil (it never takes grain a contract still needs; a daily setting says how much of your own grain it takes, 500 kg by default); a crew with a head miller; sizes small, medium, large; strikes and benefits like your other crewed businesses.
- **The construction firm (US-305).** A business with a mason-day pool that builds your projects and the builders' homes; **Build to sell** (a house you build to sell, with its margin, sold to a family at the close or *Let it instead*), with a "For sale" sign on the house while it waits for a family.
- **Six roads (US-306).** The main road, village lane, farm road, west road, east road and estate road. Petition the council to pave one (the treasury pays 30%, you pay nothing; sanction takes 4 days); the treasury pays upkeep and the renewal every 8 seasons; roads wear: worn then potholed. A potholed road beside your households can be petitioned as *Fix the road*. *Repair now* fixes it in 24 hours. Land value and the main road's carting follow the road's condition. New art: worn and potholed road tiles.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | PASS (Editor, 2026-12-25) |
| 2a | Township town: Store/Businesses → found the rice and oil mill (small) on your industrial parcel | The card shows cost, crew, what it makes; the mill appears on its plot, going up, then open with smoke while it works | | PASS (Editor, 2026-12-25) |
| 2b | Store shows Paddy beside Rice. Open the mill's sheet: set *your grain a day* and *buy only while it pays*; let a day pass | The mill takes your paddy up to the setting (not grain a contract needs), rice and oil appear in its stock, the sheet shows today's split and its books show a sale | | PASS after a fix (Editor, 2026-12-25) |
| 2c | Enlarge the mill to medium | A building step shows, the new picture appears when done | | PASS (Editor, 2026-12-25) |
| 3a | Found the construction firm | Yard picture; its sheet shows the mason-day pool and the builders' queue | | PASS after a fix (Editor, 2026-12-25) |
| 3b | Start a house build with the firm | The build card has the firm's line (it supplies the mason-days); the project completes on time | | PASS after a fix (Editor, 2026-12-25) |
| 3c | Build to sell: build a house to sell, wait for it to finish | A "For sale" sign stands on it while it waits; the card shows the margin; a family buys it at the close, or tap *Let it instead* | | PASS after a fix (Editor, 2026-12-25) |
| 3d | Let the firm's pool run short | The firm falls back as its card says; nothing is lost | | PASS (Editor, 2026-12-25) |
| 4a | Council hall → **Roads** | Six roads listed, each with surface (dirt, paved), condition and the next due date | | PASS after a fix (Editor, 2026-12-25) |
| 4b | Open the village lane, tap **Petition** | The petition card shows the treasury's 30% share, the 4-day sanction; one line of buttons | | PASS (Editor, 2026-12-25) |
| 4c | Let the sanction pass (Developer panel → next day, four times) | The lane is drawn paved on the map; the road's sheet says paved | | PASS (Editor, 2026-12-25) |
| 4d | Let seasons pass until a road wears (or Developer panel) | Tiles change to worn, then potholed; an away row says which road wore (the planner's note is for renewals) | | PASS (Editor, 2026-12-25) |
| 4e | Tap the worn road → **Repair now** | A card with the cost; after 24 hours the road is good again | | PASS (Editor, 2026-12-25) |
| 4g | A potholed road beside your households, next close | A *Fix the road* petition appears; promise it, then repair | | PASS (Editor, 2026-12-25) |
| 4f | Open any road's *Why?* | In words: upkeep, wear, the land value part "surface" | | PASS (Editor, 2026-12-25) |
| 5 | Text size 80% and 125% on the roads list, the petition card and the mill's sheet | Nothing cut off or overlapping | | PASS (Editor, 2026-12-25) |
| 6 | Frame check at the default view and at the **farthest zoom** over the Town ring, art check off (profiles the Town ring's off-screen sprites, ADR 0229) | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms (ADR 0094). Write both p95s down | **Device only** | **PASS** (the owner, 2026-12-25; ADR 0319). Farthest zoom: main p95 4.62 ms, GPU p95 7.50 ms, 60.0 fps, 0.00% over 25 ms. Default view: passed, figures not given |
| 7 | **Memory, art check on.** Developer panel → **Measure frame time** and read its memory line; or run from Xcode and read the Memory gauge after 30 s at the farthest zoom | The line says "iOS will still give N MB". Under 150 MB means no more art (ADR 0230 §2). Write down N | **Device only** | **Read** (2026-12-25, ADR 0319): **56 MB** left with the art check on, under the guard of 150 MB. No new art until the memory work is done |
| 8 | Developer panel → **Golden replays** | ALL PASS | **Device only** | **PASS** (2026-12-25, ADR 0319): ALL PASS |

**What to report:** both p95s, the memory figure, anything iOS closed or warned about, any row that failed, and anything that looked wrong on a road tile (the worn and potholed tiles are new art).

## Tests

Recorded in the pull request: Sim.Core.Tests (Balance included), Sim.View.Tests and Game.Services.Tests all pass. Editor by scripted touch; `SheetLayoutCheck` 112 sheets clean at 80, 100 and 125%.
