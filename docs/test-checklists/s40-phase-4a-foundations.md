# Sprint 40 build: Phase 4A's foundations (money at City scale, the backlog bugs, the memory gauge, the Town ring)

> **Draft, written in Sprint 39** so the memory gauge's steps are ready before Sprint 40 starts (its Definition of Ready). The story rows are completed when Sprint 40's stories are built and Editor-checked.

- **Build:** the Sprint 40 Development build (US-300), after US-298 and US-299
- **Device:** iPhone 13, iOS version: (to fill)
- **Tested by / date:** (to fill)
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
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | |
| 2 | (US-299 rows, written when built) | | | |
| 3 | Pan to every edge of the map at every zoom | The camera stops at today's edge (the Township ring's), as before; no new land, estate or river shows | | |
| 4 | Developer panel → frame check at the default view and at the farthest zoom, **art check off** | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms (ADR 0094). Write both p95s down | **Device only** | |
| 5 | **Memory, art check off.** Run from Xcode (Product → Run on the phone). Open your town, wait 30 s at the farthest zoom. In Xcode's Debug navigator (⌘7) select **Memory** | Write down the gauge's figure (MB). The app is not closed by iOS | **Device only** | |
| 6 | **Memory, art check on.** Developer panel → **Art check** on, quit and reopen from Xcode; wait about 10 s (all 581 pictures load), then 30 s at the farthest zoom; read the gauge again | Write down the figure. The memory line in the panel says "581 pictures" and the ballast. The app is not closed by iOS | **Device only** | |
| 7 | If the gauge isn't shown or looks wrong: Xcode → Open Developer Tool → **Instruments** → **VM Tracker** (and **Allocations**) on the running app, art check on | Write down *Dirty Size* and *Resident Size* for IOSurface / IOAccelerator (the graphics memory) and the total | **Device only** | |
| 8 | Frame check again with the art check on (default view and farthest zoom) | The same limits as row 4 | **Device only** | |
| 9 | Turn the art check off again (quit and reopen) | The memory line says "art check off" | **Device only** | |
| 10 | Developer panel → **Golden replays** | ALL PASS | **Device only** | |

**What to report:** the four figures (memory off and on, both p95s), anything iOS closed or warned about, and any row that failed. The figures set 4A's art budget (ADR 0198 is closed with them; specs 036 and 037 §12 get their MB).

## Tests

(Filled when the sprint's stories are built: every test project, as each sprint's checklist.)
