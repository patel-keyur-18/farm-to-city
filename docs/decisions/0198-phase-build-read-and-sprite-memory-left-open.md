# 0198. The phase's Development build read; the sprite memory gap left open

- **Date:** 2026-12-03
- **Status:** Accepted (the owner, 2026-12-03: "highlight this for now in the document; if it breaks later we will look at it again")
- **Closed by:** ADR 0230 (2026-12-10: the gauge read, 4A's art budget)
- **Spec:** 032 §3.5, §10; F21.4 "The phase build's tasks"

## Context

Sprint 33's Development build (from `e95d92da`) is the phase's device build after every map picture became realistic (US-273 to US-282). The art check was recomputed first (the owner's option B): with the switch on, all 581 real pictures load at launch, the most a player can ever hold, plus a 5.1 MB ballast for spec 033's UI. The owner read it on the iPhone 13 in the Village town, at the farthest zoom.

## Readings

| Run | Main p95 | GPU p95 | Over 25 ms | fps | Graphics driver | Result |
| --- | --- | --- | --- | --- | --- | --- |
| First, art check off | 3.48 ms | 6.76 ms | 0.17% | 60 | 587 MB | PASS |
| First, art check on | 9.56 ms | 7.16 ms | 100% | 30.0 | 1,124 MB | FAIL |
| Rerun (phone cool, Low Power Mode off), art check off | 3.45 ms | 6.75 ms | 0.00% | 60 | 565 MB | PASS |
| Rerun, art check on | 3.47 ms | 6.71 ms | 0.00% | 60 | 1,119 MB | PASS |

Golden replays: ALL PASS. The 72 h away advance: 0.7 ms (budget 2,000 ms).

- **The first art-check-on run** was held at exactly 30 fps with little work in each frame (main 6.26 ms on average). The rerun, with the phone cooled and Low Power Mode off, read 60 fps. So the cap was the phone's state (Low Power Mode or heat), not the game.
- **Frames over 25 ms:** 0.00%. The device check's 2.03% (ADR 0183) is gone.

## The open question: sprite memory

- The game's own count (`Profiler.GetRuntimeMemorySizeLong` over the loaded textures) reads **427 MB** for the 581 pictures. Computed from `sprites.json` it is **262 MB**: w × h × 4/3, at 1 byte a pixel for ASTC 4×4.
- Every one of the 581 imports is ASTC 4×4 on iOS, with mipmaps, not readable and not resized, so the import settings don't explain the gap.
- Loading them all raised the graphics driver by 554 MB.
- 427 MB is over spec 032's 320 MB target, which is a target and not a limit (ADR 0184).
- The phone held it all at 60 fps, and iOS did not close the app.
- **Not read:** Xcode's memory gauge (the true figure), the default view, the 20-minute heat check and ASTC softness on the phone.

## Decision

Leave it open. Nothing is changed now. The gap is recorded in spec 032 §10, F21.4 and the checklist. It is looked at again if the phone shows memory trouble: a warning, iOS closing the app, or stutter as a town grows. It is also looked at before spec 033's frames are added, if that work shows the memory growing past what it adds.

## When it is looked at

1. Read Xcode's Memory gauge (or Instruments' VM Tracker) with the art check on and off. The graphics driver's own rise (565 to 1,119 MB, +554 MB, more than all 581 pictures by either count) already points to real memory rather than a counting error, so start by finding what else each texture costs on Metal (alignment, mip storage, a second copy), not by doubting the counter.
2. If they really do, these are the levers already named in spec 032 and F21.4: the river at 8 frames, the ground at ASTC 6×6, the hills at 6×.

## Consequences

- The phase's frame-time checks pass, art check on and off. No coarser meshes or memory cuts are needed now.
- Each story's memory figure stays the computed one, and this ADR says why that may read low.
