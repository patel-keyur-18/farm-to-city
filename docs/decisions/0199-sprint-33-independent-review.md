# 0199. Sprint 33 independent review

- **Date:** 2026-12-03
- **Status:** Accepted (owner rule 2026-11-18: an independent review before the pull request)
- **Sprint:** 33 (`sprint/33-art-finish`): US-281, US-282, the phase's Development build

## Context

An independent agent (Opus 5.5, high effort, read-only) reviewed the whole sprint (`main..HEAD`) against `sprints.md`, F21.4, spec 032 §3.13, §3.14 and AC-1 to AC-39, spec 008 §3.12, and ADRs 0196 to 0198.

- **Build and tests:** `dotnet build` gave 0 warnings; Core 975, View 514 and Services 9 passed.
- **Checked clean:** no sim, rule, save or golden change; no shader, light or particle system added; nothing forbidden committed.
- **Art data checked clean:** all 581 manifest rows have PNGs of matching size; the import settings are the same for all 20 new files; the size table matches.
- **Code checked clean:** the oval, hatch, fire, `MapPulse` and weather code is correct; both `#if` branches of `ArtCheck` compile.

## Findings and what was done

No blocker. Two important and ten minor findings, all fixed:

1. **Important: AC-2's test was never written.** AC-2 promised `Game.Editor.RenderedArtCheck` for this sprint.
   - **Fix:** written as a dotnet test so CI runs it: `RenderedArtTests.EveryNameSpriteBankAsksForIsRendered`.
     - Every fixed name in a `Rendered(...)` or `Exactly(...)` call in `Game.Presentation` has a row in `sprites.json`.
     - Every row has its PNG at its size, and every PNG has its row.
     - Names made from content stay with the category tests.
   - Comparisons inside a call (`goodId == "school"`) are not names; the first run caught five of them, so the scan leaves them out.
   - Broken once (the `sign_sale` row removed): caught.
   - Spec 032 AC-2 now names it.
2. **Important: `docs/art/inventory.md` was stale.** It still listed the single `fire_flames`, and the six marks and the rime as drawn in code.
   - **Fix:** sections J and K and the category table are current to US-282.
3. **Minor: AC-37's out-of-step promise had holes.** A house and a business of the same id burned in step, because of `Math.Abs` on the negated business key.
   - **Fix:** `FireFlicker` starts a business one frame later. Spec AC-37 and ADR 0197 §2 now state the exact rule: ids 8 apart share a start, with 8 frames.
   - A house-and-business pair is added to the test, which was broken once without the offset: caught.
4. **Minor: AC-39's test checked only some fields of the four unchanged weathers.**
   - **Fix:** `UiContentTests.WeatherLookIsTheApprovedOne` now compares all seven weathers, every field, with the approved values. Broken once by changing rain's streak speed: caught.
5. **Minor: stale text in the developer panel and code comments.**
   - The Art check section still spoke of stand-ins. `ArtCheck.On`, `GameRoot`, the hatch comment ("red stripes") and `SpriteBank.RenderedNames` (it cited the never-written Editor check) were also stale.
   - **Fix:** all reworded.
6. **Minor: stale or inconsistent docs.**
   - **STATUS:** the sprint row's point split; the "Last updated" row; View 512 against 514.
   - **F21.4:** the Status line; the US-281 row; the memory projection (251 MB). ADR 0196 and 0197 still gave "280/290 MB with icons at 8×", which spec 033 ruled out; spec 033 said "250 MB".
   - **`sprints.md`:** row 33 had no done or approved notes.
   - **Spec 032:** the fire's reduced-motion "today" note; §4 Data lacked the `weatherLook` retune; the 528 `pixelsPerUnit` sentence; the marker width (0.17 against 0.18).
   - **Checklist:** row 16 and the iOS version were blank.
   - **ADR 0198:** its first step doubted the counter, though its own graphics-driver rise points to real memory.
   - **Fix:** all corrected.

## Consequences

- Every acceptance criterion of spec 032 that this sprint touched maps to an automated test, each broken once.
- The sprint's end goes on: every test project (Balance included), then the pull request.
