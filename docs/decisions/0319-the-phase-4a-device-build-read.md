# 0319. The Phase 4A Development build read; device testing closed, new art held

- **Date:** 2026-12-25
- **Status:** Accepted (the owner's report, 2026-12-25)
- **Related:** ADR 0094 (frame time), 0198 (the levers), 0226 §8 (the release rule), 0230 (the art budget and its guard), 0314 (Sprint 51)

## Context

The owner installed the Development build (`da870b14`) on the iPhone 13 and went through `s50-phase-4a-dev-build.md`: "in device everything checks out and looks good so far". The figures below are from his screenshots: the test town `FarmToCity-s50-devcheck.ftc`, farthest zoom, heavy rain.

| Reading | Limit | Art check off | Art check on (all 706 pictures) |
| --- | --- | --- | --- |
| Main thread p95 | 8.3 ms | 4.62 ms | 4.72 ms |
| GPU p95 | 11 ms | 7.50 ms | 7.53 ms |
| Frames over 25 ms | 1% | 0.00% | 0.00% |
| fps | about 60 | 60.0 | 60.0 |
| Graphics driver | | 684 MB | 1,462 MB |
| **iOS will still give** | **150 MB (art check on)** | 982 MB | **56 MB** |

- Golden replays: ALL PASS. A 72 h away advance took 0.7 ms.
- The default view, 125% text, the owner's own town and the 10-minute play passed on his report; no figures were given for the default view.
- Both p95s are below ADR 0230's reading (main 6.18 to 7.43 ms, GPU 7.51 to 10.40 ms), so the growth it asked to watch did not go on. The towns differ, so the size of the drop means little.
- One screenshot shows a building on fire. The save was run forward to check it: the rice and oil mill's fire is a real event of that town, and the flour mill's breakdown beside it draws no flames.

**The memory.** With every picture loaded iOS would give 56 MB more, so ADR 0230 §3's guard is reached. Phase 4A added 103 pictures and about 72 computed MB (271 to 343), inside its 120 MB budget. The budget's sum was too hopeful: loading the pictures not yet seen took about 926 MB, at least 2.7 MB on the phone for each computed MB. The pictures keep no second copy on our side (read/write is off on all 706), so where the rest goes is not known.

This is the state after a player has seen every picture in one session, which the art check forces. A played town had 982 MB to spare.

## Decision

1. **Phase 4A's device testing is closed.** Every device-only row of `s40` and `s42` to `s50` carries its result.
2. **The Release build and the playtest go ahead.** Even the worst case ran at 60 fps and iOS did not close the app.
3. **No new picture is added** until the memory is dealt with (ADR 0230 §3).
4. **How is the owner's choice, still open,** taken in Sprint 52's plan check before any 4B art:
   - **A, the release rule** (ADR 0226 §8; recommended): a picture not shown for a while is let go and loaded again when needed. Memory then follows what the town shows, not everything ever seen. The guard's reading must then come from a big played town, because the art check loads everything by design.
   - **B, the levers** (ADR 0198 §2): ground and edges at ASTC 6×6 save about 51 computed MB, roughly 140 MB on the phone, for slightly softer ground. It helps once, and 4B's art would use it up.

## Consequences

- 4B's first art story waits for that choice.
- Sprint 51 has only the Release build left.
