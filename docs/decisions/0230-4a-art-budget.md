# 0230. The phone's memory read, and 4A's art budget

- **Date:** 2026-12-10
- **Status:** Accepted (the owner, 2026-12-10: option A, with more than the 80 MB first proposed). **§3's guard was reached on 2026-12-25 (56 MB): ADR 0319**. §1 and §4 replaced for Phase 4B by ADR 0340 (240 MB); §2 and §3 stand
- **Closes:** ADR 0198 (the sprite memory gap)
- **Related:** ADR 0094 (frame time), 0180 (the realistic art), 0226 §8 (measure first, then budget); US-300; specs 036 and 037 §12

## Context

ADR 0198 left the sprite memory gap open until Xcode's memory gauge was read. The owner read Sprint 40's Development build on the iPhone 13 (iOS 27.2.1) at the farthest zoom:

| Reading | Art check off (Hamlet town) | Art check on (Village town) |
| --- | --- | --- |
| Xcode memory gauge | 976 MB | 1.61 GB |
| Graphics driver (developer panel) | 554 MB | 1,168 MB |
| Main thread p95 | 7.43 ms | 6.18 ms |
| GPU p95 | 10.40 ms | 7.51 ms |
| Frames over 25 ms | 0.42% | 0.59% |
| fps | 59.9 | 59.7 |

All frame readings pass ADR 0094. Golden replays: ALL PASS. iOS neither warned nor closed the app.

- **The gap is real memory.** The 603 pictures are 271 MB computed (w × h × 4/3, ASTC 4×4) and 436 MB by the game's count. Loading them all raised the gauge by about 670 MB: **at least 2.5 MB on the phone for each computed MB.** The two runs were different towns, so the ratio is approximate.
- **The ceiling.** Apple publishes no per-app limit. A 4 GB iPhone appears to close an app at about 2,100 MB. That figure comes from reports on the iPhone 12 (developer.apple.com/forums/thread/688973), so for the iPhone 13 it is an inference.
- **Headroom** with every picture loaded: about 450 MB.
- `SpriteBank` keeps every picture once shown and never releases one, so a long session in a large town moves toward the art-check-on figure.

## Decision

1. **4A's new pictures may total 120 computed MB** (about 300 MB on the phone), all specs together. The worst case is then about 1.95 GB, about 150 MB under the inferred ceiling.
2. **The ceiling is measured, not inferred, from the next build.** The developer panel's memory line shows what iOS will still give the app (`os_proc_available_memory`, a small iOS plugin; shown only in the developer panel).
3. **The guard.** At each 4A device build the owner reads that line with the art check on. Under **150 MB spare**, no more art is added until ADR 0198 §2's levers are applied (the river at 8 frames, the ground at ASTC 6×6, the hills at 6×), each with the owner's word, or ADR 0226 §8's release rule frees enough.
4. **Shares,** estimates each spec may move between with the total held: spec 036 10 MB, spec 037 20 MB, specs 038 to 044 90 MB together.
5. **No lever now.** US-300.T4 is not triggered.

For scale: today's business, village and home buildings together are 36 MB computed, and a new business building is about 0.55 MB a picture. The budget limits how many pictures, not how detailed each is: new art is rendered at the same resolution as today's.

## Consequences

- ADR 0198 is closed.
- 4B starts with little headroom and will likely need the levers or the release rule. Its plan check reads the gauge first.
- Open, not part of the budget: **the frame times have grown.** ADR 0198's rerun read main p95 3.45 to 3.47 ms and GPU 6.71 to 6.75 ms (a Village town); this build reads 6.18 and 7.51 ms on a Village town and 7.43 and 10.40 ms on a Hamlet town, against limits of 8.3 and 11 ms. It passes, with far less margin. The cause is not measured: the map's 768 tiles (ADR 0229) are one candidate, Sprints 34 to 37 added work too, the towns differ, and this reading was run from Xcode. The owner takes the readings as passing (2026-12-10): no extra read now. The next device build's p95s are compared with these; if they rise again, they are profiled before 4A adds more to the map.
