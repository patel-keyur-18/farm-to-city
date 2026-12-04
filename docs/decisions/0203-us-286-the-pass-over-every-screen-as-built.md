# 0203. US-286 the pass over every screen as built

- **Date:** 2026-12-04
- **Status:** Accepted (the owner approved US-286 on 2026-12-04)
- **Spec:** 033 §3.7, AC-8 to AC-12, AC-14 to AC-17

## Context

US-286 is Sprint 35's first story (spec 033 §12, 5 points): a pass over every screen in the Sprint 34 skin. It covers every sheet, the toasts, the cards (the away, confirm and generic decision cards carried from Sprint 34 by ADR 0202), the letter, the Why? sheet, contrast, the three text sizes and the faint pictures in lists. Art and UX only: no sim, rule, balance or save change.

The plan check found four gaps. The pass itself, run by scripted touch in the Village bot town, found three more.

## The owner's decisions

| Question | Chosen |
| --- | --- |
| Gap 1: map pictures faint in lists (2026-12-04) | **A: a paper plate** (a round `creamDark` disc with a 3-unit `sand` edge, 12 units wider than the picture) behind every map picture in a list. Icons, portraits and stars stay bare. |
| Gap 2: locked picture tiles drawn at the theme's half opacity, their reason about 1.6:1 (2026-12-04) | **A:** the tile at full strength on a new `lockedFace` (`#E6E0D0`) with a `grey` edge, the picture faded to 45% (its plate stays solid), the title in `muted`, the reason in `detail` (6.04:1); taps stay off |
| Gap 3: the yard sheet says nothing (2026-12-04) | **A:** left as it is; a backlog item in F21.4 (content, not look) |
| Gap 4: what to cut first (2026-12-04) | **A:** spec 033 §11's order, with a never-cut list |
| Preview 40 (2026-12-04) | Approved: "approved, build it" |
| Gap 5: the overlay chooser's text faint (found in the pass, 2026-12-04) | **A:** subtitles in `ink` (6.98:1; `wood` was 4.05:1 at size 22); a layer not open yet takes gap 2's locked look (`greyDark` on `grey` was 2.1:1) |
| Gap 6: the overlay key covers the Businesses button (found in the pass, 2026-12-04) | **A:** the key anchored left, just past Collect all, ending before the round buttons |
| Gap 7: "Borrow from the Village moneylender" wraps to two lines at 125% (found in the pass, 2026-12-04) | **A:** left as it is (readable, nothing cut, the only title that wraps) |
| Preview 41 (2026-12-04, https://claude.ai/artifact/887eSNhZ14cvmFNTHqREQv) | Approved: "approved, build it" |
| US-286 (2026-12-04) | Approved as built |

## As built

1. **`Sim.View.ListPictures.Plated(name)`:** a sprite whose name starts with `icon_` or `portrait_` is drawn for the UI and stays bare; any other is a map picture and sits on the plate.
2. **`UiKit.ListPicture(sprite, size)`** draws the picture (contain-fit) and, for a map picture, the plate behind it. `SheetPresenter.PictureButtons`, `WithIcon` and `Card`'s choices draw their pictures through it.
3. **`UiKit.Locked(tile, title, reason, picture)`** draws a locked tile: `lockedFace`, a 4-unit `grey` edge, every child's opacity set back to 1 (the default theme draws a disabled element at half opacity), the picture alone at `LockedPictureOpacity` 0.45, the title `muted`, the reason `detail`. `PictureButtons` calls it for a tile that isn't enabled.
4. **`ui-skin.json`:** the colour `lockedFace` and the pair `detail` on `lockedFace`, in `UiSkinTests`' must-list.
5. **`OverlayPresenter`:** the chooser's names and subtitles in `ink`; a muted row drawn by `UiKit.Locked` (it keeps its tap, which opens its key with the reason, as before). The key's container is anchored at `KeyLeft` (425 units: Collect all ends near 413), aligned to the start, no longer stretched and centred.

## Measured

- **`SheetLayoutCheck`:** 86 sheets, 0 problems at 80%, 100% and 125%; every capture looked at (contact sheets).
- **Editor check by scripted touch** (Village bot town copy; the Township reached on the developer panel for the overlays). Captures are in `docs/art/s35-286-*.png`:
  - the HUD, Menu, Store, the Businesses start sheet and Equipment with plates and locked tiles, at 80% and 125% too;
  - the import decision card, the godown confirm card, the Let go hold card, the budget card, the Why? card, the away card (after *Away +1 day*), Dadi's letter, the "Saved." toast, the alerts sheet;
  - a pressed button (AC-10): it shrinks while held;
  - the overlay chooser, the Land value key with an acre's card, and the Crime key.
- **`RenderStats`** (fresh session, Village bot town): no metric grew over 10%.

  | View | Draw calls |
  | --- | --- |
  | All | 1,181 |
  | Village | 640 |
  | Farm | 205 |
  | All, with a sheet open | 1,323 |

- **`SpriteSizeCheck`:** 0 problems.
- **Tests:** `ListPictureTests` (AC-14, AC-15), `OverlayLookTests` (AC-16, AC-17), `UiSkinTests.EveryTextPairPasses`; each broken once and caught. Sim.Core.Tests 975, Sim.View.Tests 528, Game.Services.Tests 9 and Perf 6 pass.
- **Saves:** restored identical after every run.

## Known limits (told to the owner)

- **Not captured:** an event card (none rolled in the runs; events are random) and the town veil (it needs a second town). Both were built and checked in earlier sprints and are unchanged.
- **Cut (spec 033 §11, item 1):** the nudges' and toasts' extra pass.
- **Cut (spec 033 §11, item 2):** the disabled button's reason that leaves one word on a line.
- **Stale wording, flagged:** the Crime overlay's key says it "lights up with the Town life update", which shipped in Phase 3 (spec 026). A string change, outside this pass (§2 keeps wording).
- **The locked title** reads 4.21:1 (`muted` on `lockedFace`), as approved in Preview 40 and 41; it is large bold text, where the bar is 3:1.
- **The key's room:** at the Editor's 16:9 view the key has about 12 units to spare on each side; the iPhone 13 is wider.

## Consequences

Every map picture in a list sits on a plate. A locked tile, or an overlay not open yet, keeps its reason readable. The overlay key no longer hides a HUD button. No rule, content or save changed, so the golden replays do not move.
