# 0340. The compressed pictures read on the phone, and 4B's art budget

- **Date:** 2026-12-27
- **Status:** Accepted (the owner, 2026-12-27: option B, 240 MB; 120 MB was recommended)
- **Replaces:** ADR 0230 §1 and §4 (4A's budget and its shares). ADR 0230 §2 and §3 (the panel's reading and the 150 MB guard) stand
- **Lifts:** ADR 0319 §3 (no new picture)
- **Related:** ADR 0094 (frame time), 0198 (the levers), 0226 §8 (measure first, then budget); US-340; spec 032 §3.2

## Context

US-340 made every picture really ASTC 4×4 in the iOS build (608 of 710 were stored at four times their size). The owner read the Development build on the iPhone 13 with the same test town and zoom as ADR 0319, and found that "everything looks good".

| Reading | Limit | Before (ADR 0319), art check off / on | Now, art check off / on |
| --- | --- | --- | --- |
| **iOS will still give** | **150 MB (on)** | 982 / **56 MB** | 1,532 / **1,307 MB** |
| Graphics driver | | 684 / 1,462 MB | 231 / 441 MB |
| Main thread p95 | 8.3 ms | 4.62 / 4.72 ms | 4.07 / 3.95 ms |
| GPU p95 | 11 ms | 7.50 / 7.53 ms | 7.09 / 7.05 ms |
| Frames over 25 ms | 1% | 0.00 / 0.00% | 0.08 / 0.17% |
| fps | about 60 | 60.0 / 60.0 | 59.9 / 60.0 |

- Golden replays: ALL PASS. A 72 h away advance took 1.6 ms.
- The build's texture file is 349 MB (1,360 before), and its data folder 356 MB.
- **The reading is the true worst case.** Loading the pictures the town had not shown took 225 MB, against 926 MB before: a quarter, as the compression predicts. So all 706 were loaded.
- **The panel's own count is wrong.** It says "706 pictures, 101 MB" where they are about 343 MB. The cause is not known. Budgets use the computed size and iOS's own figure, never that count.

Memory no longer limits the art; the size of the app does. Phase 4A's 103 new pictures took about 72 MB, 0.7 MB each. The options were 120 MB (about 170 pictures) and 240 MB (about 340).

## Decision

1. **Phase 4B's new pictures may total 240 computed MB** (width × height × 4/3 bytes, ASTC 4×4 with mipmaps), all specs together.
2. **The guard stands** (ADR 0230 §3): each 4B device build is read with the art check on, and under 150 MB spare no more art is added until the levers or the release rule free enough.
3. **Each 4B spec states its own share** in its art budget section. The plan check sets the shares from the City's list of pictures.
4. **New pictures are allowed again**, each art story previewed first as before (ADR 0180, 0226 §8).

## Consequences

- With the whole budget used, the phone would have roughly 1,045 MB spare in the worst case, and the data folder would be about 596 MB. Both are estimates (about 1.1 MB on the phone for each computed MB).
- The app gets larger to download. Its real download size is not measured; it is looked at before Launch (Phase 5).
- The levers (ADR 0198 §2) and the release rule (ADR 0226 §8) are not needed now.
- An iOS build stops on a picture that is not ASTC 4×4, so the computed size stays true.
- The iPhone 13 is the only phone read. Android is still untested (ADR 0026).
