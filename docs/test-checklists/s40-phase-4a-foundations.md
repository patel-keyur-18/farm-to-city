# Sprint 40 build: Phase 4A's foundations (money at City scale, the backlog bugs, the memory gauge, the Town ring)

> Written in Sprint 39 (the memory gauge's steps) and completed in Sprint 40 when US-298, US-299 and US-301 were built and Editor-checked.

- **Build:** the Sprint 40 Development build (US-300), after US-298, US-299 and US-301, from branch `sprint/40-phase-4a-foundations`
- **Built from:** commit `34336a33` (Development build, 2026-12-10; the Xcode project is in `unity/FarmToCity/Builds/iOS`; the unsigned Release compile check says BUILD SUCCEEDED)
- **Device:** iPhone 13, iOS 27.2.1
- **Tested by / date:** the owner, 2026-12-10 (rows 4 to 8 and 10; the art-check-off and art-check-on frame readings are from two different towns)
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 29 (the Town ring, locked until the Town). Your town loads as it was.

## What this build changes (story by story)

- **Money at City scale (US-298).** Nothing you can see, unless your net worth is very large: the money panels and advisors keep working past about 2 crore coins.
- **The backlog bugs (US-299):** the season's story and the milestones never cover each other; townspeople don't queue at the brick kiln; a tap high on a building opens that building; the newcomer's cart has its own tap; the Crime overlay's key says it is read at the first close.
- **The Town ring (US-301):** the map is 32 × 24 acres, but the new ring stays locked and out of view until the Town (the camera stays inside today's edge). Nothing of your town changes.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | PASS (Editor, 2026-12-25) |
| 2a | Let a season change while you play (or Developer panel → next season) | The season's story card and the milestone toast never show at the same moment; each waits for the other | | PASS after a fix (Editor, 2026-12-25) |
| 2b | Watch the brick kiln (once you have one) while people walk about | Nobody queues at the kiln's door | | PASS (Editor, 2026-12-25) |
| 2c | Tap the roof of a tall building (the flour mill) | The building's sheet opens, not the field behind it | | PASS (Editor, 2026-12-25) |
| 2d | Tap the newcomer's cart (its umbrella), once a newcomer has opened | The square's sheet opens | | PASS (Editor, 2026-12-25) |
| 2e | Overlays → Crime, before the first season close of a Township town | The key reads "Read at the first close"; after a close it shows the live key | | PASS (Editor, 2026-12-25) |
| 3 | Pan to every edge of the map at every zoom | The camera stops at today's edge (the Township ring's), as before; no new land, estate or river shows | | PASS (Editor, 2026-12-25) |
| 4 | Developer panel → frame check at the default view and at the farthest zoom, **art check off** | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms (ADR 0094). Write both p95s down | **Device only** | **PASS** (2026-12-10, Hamlet town): main p95 7.43 ms, GPU p95 10.40 ms, 59.9 fps, 0.42% over 25 ms |
| 5 | **Memory, art check off.** Run from Xcode (Product → Run on the phone). Open your town, wait 30 s at the farthest zoom. In Xcode's Debug navigator (⌘7) select **Memory** | Write down the gauge's figure (MB). The app is not closed by iOS | **Device only** | **976 MB** (Xcode gauge); panel: total 218 MB, graphics driver 554 MB; not closed by iOS |
| 6 | **Memory, art check on.** Developer panel → **Art check** on, quit and reopen from Xcode; wait about 10 s (all 603 pictures load), then 30 s at the farthest zoom; read the gauge again | Write down the figure. The memory line in the panel says "603 pictures" and the ballast. The app is not closed by iOS | **Device only** | **1.61 GB** (Xcode gauge); panel: total 221 MB, graphics driver 1,168 MB, 603 pictures 436 MB, ballast 0; not closed by iOS |
| 7 | If the gauge isn't shown or looks wrong: Xcode → Open Developer Tool → **Instruments** → **VM Tracker** (and **Allocations**) on the running app, art check on | Write down *Dirty Size* and *Resident Size* for IOSurface / IOAccelerator (the graphics memory) and the total | **Device only** | Not needed: the gauge showed |
| 8 | Frame check again with the art check on (default view and farthest zoom) | The same limits as row 4 | **Device only** | **PASS** (Village town): main p95 6.18 ms, GPU p95 7.51 ms, 59.7 fps, 0.59% over 25 ms |
| 9 | Turn the art check off again (quit and reopen) | The memory line says "art check off" | **Device only** | **PASS** (the owner, 2026-12-25; ADR 0319) |
| 10 | Developer panel → **Golden replays** | ALL PASS | **Device only** | **ALL PASS** (001, 003, 004, 005); 72 h away advance 0.7 ms |
| 11 | At the next build: Developer panel → **Measure frame time** | The memory line starts "iOS will still give N MB" (added after this build, US-300.T5). Under 150 MB means no more art (ADR 0230 §2). **Close** stays inside the card | **Device only** | **Read** (2026-12-25, ADR 0319): **56 MB** left with the art check on, under the guard of 150 MB. No new art until the memory work is done |

**What to report:** the four figures (memory off and on, both p95s), anything iOS closed or warned about, and any row that failed. The figures set 4A's art budget (ADR 0198 is closed with them; specs 036 and 037 §12 get their MB).

## Tests

Every test project passes: Sim.Core.Tests 1,092, Sim.View.Tests 570, Game.Services.Tests 9. Editor by scripted touch, with captures in `docs/art/s40-299-*.png` and `s40-301-*.png`; `SheetLayoutCheck` 77 sheets, 0 problems; render statistics +0.6% (1,145 against 1,138 draw calls).
