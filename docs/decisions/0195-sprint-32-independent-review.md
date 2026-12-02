# 0195. Sprint 32 independent review

- **Date:** 2026-12-02
- **Status:** Accepted
- **Spec:** 032, 033

## Context

The owner's rule: before the pull request, an independent agent (Opus 5.5, high effort, read-only) reviews the whole sprint against its plan. Sprint 32 held US-278 (your farm), US-279 (your businesses and stalls), US-280 (the village and town) and spec 033 (the UI restyle, written only). The reviewer read `main...HEAD` (33 commits), the plan, specs 032 and 033, ADRs 0190 to 0194, the inventory, the tests' bodies and the code that draws the pictures.

## What it found

**No blocker.** Nothing in `sim/Sim.Core`, `content/`, save code, `ProjectSettings` or `Assets/_Recovery` changed. Every deleted picture (13 + 42 + 38) is gone from code, tests, manifests and size tables. Every named test exists and would fail if its rule broke (none is a tautology). Spec 033's counts (14 textures; 33 + 28 + 15 = 76 icons plus the Overlays button = 77; 8 + 6 + 5 = 19 points) and its Unity claims (`unitySlice*`, `textShadow`) check out. 18 findings, all fixed:

| # | Finding | Fix |
| --- | --- | --- |
| 1 | Spec 033's icon budget failed by its own figures (77 icons at 256² are 6.73 MB, the AC said 6.7) | AC-3 says 6.8 MB; §3.4 says about 6.7 MB after |
| 2, 15 | STATUS stale: last updated, "next ADR 0193", spec 033 "waits for review" | Brought up to date; the owner approved the spec at the sprint's end |
| 3 | F21.4 had no US-280 task line, "started" on US-279, the old 292/312 MB projection | Added and corrected (251 MB, icons stay 256 px) |
| 4 | F21.4 points (58) and epics disagreed with US-284 to US-286 | F21.4 is 77 points (spec 032 + 033); the epics row and E21 total (106, the sum of its four features) follow |
| 5 | Hindi was still promised in specs 008, 009, 029, F08.3, the epics, `StringTable.cs`, ADR 0036 and the CLAUDE.md row | Each says English only (ADR 0194); ADR 0036 and its row note the amendment |
| 6 | sprints.md said spec 033 was "being written" | Fixed |
| 7 | The farm's picture count said 38 in some places, 39 in the spec and test | 39 stills (the farm's 37 and the village haystack and charpai) plus 12 canal frames everywhere |
| 8 | Inventory section F counted 50 and "stores and shelter (4)" for 49 and 3; line 3 said uncompressed | Corrected |
| 9 | `FarmArtTests.NeverDrawnPicturesAreGone` didn't check the size table | The assertion added, as in the business and village tests |
| 10 | The co-op dairy's milk can and the banyan were unstated exceptions to AC-30's rule | Named in spec 032 §3.12 and ADR 0193's test table |
| 11 | Two stories claimed the Overlays button's picture | It is US-285's (spec 032 §12, F21.4 US-281, inventory) |
| 12 | Spec 033 §3.1 pointed at a size column that did not exist | The sentence now says no texture is over 512 × 512 |
| 13 | ADR 0194 said 5.1:1 for `0x3F7D20` (5.04) | 5.0:1 |
| 14 | "86 sheets" varies by town (89 and 93 in US-279) | "Every sheet `SheetLayoutCheck` opens (86 in the Village bot town)" |
| 16 | Spec 032 §10 still listed spec 033 as open | Closed |
| 17 | `Assets/_Recovery/` is untracked and not ignored | Left as the owner's rule is "never commit it" and "never `git add -A`"; named in the pull request |
| 18 | AC-30's dotnet test covers the view layer only | Said in ADR 0193 |

## Consequences

- The test checklist is `docs/test-checklists/s32-art-town.md`.
- Every test project is run after the fixes; the results are in the checklist and the pull request.
