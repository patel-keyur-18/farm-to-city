# 0202. Sprint 34 independent review

- **Date:** 2026-12-03
- **Status:** Accepted
- **Sprint:** 34 (US-284 the UI skin, ADR 0200; US-285 the 78 icons, ADR 0201)

## Context

The owner's rule (2026-11-18): once a sprint's stories are built and approved, an independent agent (Opus 5.5, high effort, read only) reviews the whole sprint against its plan in `sprints.md` and spec 033 before the pull request. It checked for anything missed, stale or out of scope. It also checked that every acceptance criterion has a real test, that the icon names resolve, and that no dead code is left. It ran `Sim.View.Tests` (523 passed).

## Findings

The review found no blocker: 6 important findings and 12 minor ones.

### Important (all fixed)

| # | Finding | Fix |
| --- | --- | --- |
| 1 | Two drawn texts were under 4.5:1, and the skin's pairs did not list them: white on `saffron` (the orange **New**, **Needs you** and **If you wait** tags, 2.61:1) and the slider's `amber` caption on cream (2.82:1, the savings and budget sheets) | Both drawn on `saffronInk` (white on it 6.0:1, it on cream 5.1:1). The pairs gain white on `saffronInk`, `sandDark` (the suits tag, 4.70:1) and `redDark`. The test's must-list holds them, and the test refuses a pair listed twice. |
| 2 | STATUS's header still described Sprint 33 | Sprint, branch and last-updated rows now describe Sprint 34 |
| 3 | `UiSkin` read the ribbon's slice with `ToObject<int[]>()`: reflection-based JSON, which breaks the IL2CPP rule, and only a device build would show it | The four entries are read by index |
| 4 | `ribbon.png.meta` was a plain sprite: no mipmaps, bilinear, no ASTC override. It had been imported before the importer's new path compiled. | Reimported in the Editor; the meta now matches every rendered picture (Default, mipmaps, trilinear, ASTC 4×4 on iPhone). Looked at in the Editor afterwards (`docs/art/s34-review-ribbon-mipmapped.png`). |
| 5 | AC-5's test checked only `"icon_…"` literals, so a typo in the new bare `"business"` name would pass | `IconArtTests.EveryAskedIconExists` now resolves every bare `Icon = "…"` in Sim.View against `SheetPresenter.Thumbnail`'s cases, the sprites and `IconBank`'s fallbacks. Broken once with `"busines"`: caught. |
| 6 | `sprints.md`'s Sprint 34 rows still described the rejected material frames and 77 icons | Reworded to the skin and the 78 icons; the history is kept in the row |

### Minor (fixed unless said)

7. **Spec 033's stale text:**
   - The title is now "a warm glossy interface and realistic icons".
   - The studs question and the cut items for `tab_off` and the Overlays medallion are closed.
   - The word tag's border now reads sand-dark.
   - AC-4's wording now says `OverlaysIcon` is deleted.
8. ADR 0200's goldens row is relabelled AC-12 (it read AC-9).
9. **AC-9 in part:** no away card, confirm card or generic decision card was captured. ADR 0200 now says so, and they are carried to US-286, whose pass covers every card.
10. **F21.4 and `epics.md` now count US-287:** F21.4 at 80 points and E21 at 109, with stories US-273 to US-287. F21.4's header says US-284 and US-285 are done.
11. **`docs/art/inventory.md` is current to US-285:**
    - 583 sprites and 78 icons, with `icon_business` and `icon_overlays` listed;
    - the Overlays picture is no longer drawn in code;
    - the skin and the ribbon are named.
12. The HUD's Businesses comment named the mill's picture; it now names the shopfront.
13. The art check's ballast is 0: every icon is real since US-285.
14. **`ui-skin.json`:** the unused `madder` colour is gone, and so is the duplicated ink-on-cream pair. There were 32 unique pairs as built and 35 now. CLAUDE.md's row for ADR 0200 no longer gives a count.
15. **Dead code removed:**
    - `real_icons.py`'s unused `batch_objs`;
    - the old icons heading in `render.py`, renamed for the portraits.

    `thatch_tiers` and `model_house_v` were already unused on `main`. They are left alone because they are out of this sprint.
16. **Unity's crash-recovery scenes** (`Assets/_Recovery/`, untracked): not committed. They are left on disk for the owner.
17. `IconArtTests.IconFor` copies `IconBank.Good`'s rules. A comment now says so: change both together.
18. **Wording:** the spec's tied bundles now include sorghum and wheat, as ADR 0201 has them. The medallion count reads "5 and the Overlays medallion" in the spec and "6" elsewhere. Both are 78 in total, and both are kept.

### Found while fixing (flagged to the owner)

- **Two sheet headers draw no picture, since before this sprint:**
  - the building-materials sheet (`Icon = "brick"`, Sprint 23);
  - a manager's report (`Icon = "chart"`, Sprint 25).

  Neither name is a case of `SheetPresenter.Thumbnail` or a sprite, so the header shows no picture. A new icon would pass the 6.8 MB cap. **Recommendation:** use pictures that already exist: the brick kiln's for materials and the red ledger (`icon_menu`) for the report. This is a choice of art, so it waits for the owner (US-286's pass is the natural place). The test lists the two names in `NoPictureYet`, so nothing else can join them unnoticed.
- **Not captured in the Editor:** the recoloured tag and caption. The Village bot town shows no **New**, **Needs you** or **If you wait** tag and no slider mark without staging. The contrast test covers both colours.

## After the fixes

- **`dotnet build`:** 0 warnings, 0 errors.
- **Tests:**
  - `Sim.Core.Tests` 975 (not Balance, not Perf);
  - Perf 6, run alone;
  - golden replays 5;
  - `Sim.View.Tests` 523;
  - `Game.Services.Tests` 9;
  - Balance: see the test checklist.

  All passed.
- **Saves:** backed up before the Editor check, restored after it and found identical (only `summary.json` deleted).

## Consequences

- Every text colour the UI draws on a face is in the skin's pairs, so AC-2's test reads them all.
- A misspelt picture name in a view fails a dotnet test.
- US-286 (Sprint 35) also takes the cards not captured here, and the owner's answer on the `brick` and `chart` pictures.
