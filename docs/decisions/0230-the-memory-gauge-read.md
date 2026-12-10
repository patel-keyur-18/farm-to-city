# 0230. The memory gauge read; ADR 0198 closed

- Status: Proposed (the readings are recorded; the 4A art budget in §3 waits for the owner)
- Date: 2026-12-10
- Deciders: the owner (readings), Claude
- Related: ADR 0198 (the open sprite-memory question, closed by this), ADR 0094 (frame limits), ADR 0221 (the gauge deferred), ADR 0226 §8 (the budget), ADR 0229
- Specs: 036 §12, 037 §12

## Context

US-300: the Sprint 40 Development build on the iPhone 13 (4 GB), read by the owner on 2026-12-10.

## Readings

| Run | Town | Xcode memory gauge | Panel: total / graphics driver | Main p95 | GPU p95 | Over 25 ms | fps | Result |
| --- | --- | --- | --- | --- | --- | --- | --- | --- |
| Art check off | Hamlet, year 2 | 976 MB | 218 / 554 MB | 7.43 ms | 10.40 ms | 0.42% | 59.9 | PASS |
| Art check on (603 pictures, 436 MB) | Village, year 15 | 1.61 GB | 221 / 1,168 MB | 6.18 ms | 7.51 ms | 0.59% | 59.7 | PASS |

Golden replays: ALL PASS. The 72 h away advance: 0.7 ms. iOS did not close the app. The two runs are different towns, so they are not like for like.

## Decision

1. **ADR 0198 is closed: the memory is real and the app fits.** With every picture loaded (the most a long session can hold) the gauge reads 1.61 GB. Loading them all raised the graphics driver by about 614 MB for 436 MB as the game counts them, about 1.4 MB on the phone for each MB counted.
2. **Headroom.** Apple publishes no per-app limit. Developers report iOS closing apps on 4 GB iPhones at about 2,098 MB, so there is about 450 MB (about a fifth) to spare at the worst. Treat the figure as approximate.
3. **4A's art budget (proposed): at most 100 MB of new pictures, as the developer panel counts them** (436 to at most 536 MB), shared by specs 036 to 044. At 1.4 MB on the phone each, the worst case stays near 1.8 GB, about 300 MB under the reported limit. No art is cut now; ADR 0198 §2's levers (the river at 8 frames, the ground at ASTC 6×6, the hills at 6×) stay in reserve.
4. **Re-read the gauge** with the art check on in the phase's last build, or sooner if iOS warns or closes the app.

## Noted: the main thread has grown

The last recorded main p95 was 3.47 ms (Sprint 33, a Village town, ADR 0198); this build reads 6.18 ms on a Village town and 7.43 ms on a Hamlet town, against a limit of 8.3 ms. It passes, but the margin has halved or worse. The cause is not measured: the map's 768 tiles (ADR 0229) are one candidate, Sprints 34 to 37 added work too, and the towns differ. To be profiled before 4A adds more to the map.
