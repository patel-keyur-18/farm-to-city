# 0319. The Phase 4A Development build read; device testing closed, new art held

- **Date:** 2026-12-25
- **Status:** Accepted (the owner's report, 2026-12-25). §3 lifted by ADR 0340 (mended and read: 1,307 MB left)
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

**The memory.** With every picture loaded iOS would give 56 MB more, so ADR 0230 §3's guard is reached. Phase 4A added 103 pictures and about 72 computed MB (271 to 343), inside its 120 MB budget. The budget's sum was too hopeful: loading the pictures not yet seen took about 926 MB, at least 2.7 MB on the phone for each computed MB. The pictures keep no second copy on our side (read/write is off on all 706), and the cause was found the same day (see *The cause*).

This is the state after a player has seen every picture in one session, which the art check forces. A played town had 982 MB to spare.

## The cause (found 2026-12-25, with the Release build)

**Most pictures are stored uncompressed.** The import setting asks for ASTC 4×4 (1 byte a pixel), but Unity gives a picture with mipmaps RGBA32 (4 bytes a pixel) unless its sides are powers of two, and says nothing. 604 of the 706 map pictures are RGBA32; the 102 compressed ones are exactly those of 256 × 256 or 512 × 512. Checked on one copied picture: mipmaps on, RGBA32; mipmaps off, ASTC; scaled to a power of two, ASTC. The build's texture file is 1.36 GB.

So every "computed MB" since ADR 0184 assumed a compression that did not happen, ADR 0198's gap was this, and the phone pays about four times the computed figure.

## Decision

1. **Phase 4A's device testing is closed.** Every device-only row of `s40` and `s42` to `s50` carries its result.
2. **The Release build and the playtest go ahead.** Even the worst case ran at 60 fps and iOS did not close the app.
3. **No new picture is added** until the memory is dealt with (ADR 0230 §3).
4. **The fix comes first, in Sprint 52, before any 4B art:** make the pictures really compress, keeping the mipmaps (without them the map shimmers when zoomed out). It is US-340, Sprint 52's first story (F21.4), and 4B's plan check follows it. Unity's own `EditorUtility.CompressTexture` compresses a picture at its own size with its mipmaps, to exactly a quarter (tried in memory on three pictures), so nothing is rendered again, padded or resized: about 343 MB in all, from 1,344. Pictures packed on shared sheets are the fallback. Every kind of picture is looked at again in the Editor and the frame time and memory are read again on the phone. The iOS build then stops on any picture that is not ASTC.
5. **The release rule and the levers** (ADR 0226 §8, ADR 0198 §2) are not chosen now. They come back only if the new reading is still under 150 MB.

## Consequences

- 4B's first art story waits for that fix and a new reading on the phone.
- ADR 0230's budget (120 computed MB, 2.5 MB on the phone for each) is worked out again from the new reading.
- Sprint 51 has only the Release build left.
