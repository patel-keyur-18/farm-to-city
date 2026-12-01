# 0192. US-279 your businesses and stalls as built

- **Date:** 2026-12-01
- **Status:** Accepted (the owner approved US-279 on 2026-12-01; the before/after preview, Preview 32, was approved the same day)
- **Spec:** 032 §3.11, AC-1, AC-25 to AC-28

## Context

US-279 is the second story of Sprint 32 (spec 032 §12, 6 points): your ten businesses and your shops on the square's three pitches. The plan check went through every business picture and the code that draws it, the screens' included: 93 pictures, 51 drawn, 42 never.

## The owner's decisions (2026-12-01)

| Question | Chosen |
| --- | --- |
| Pictures the game never draws | **Delete all 42** (the e, n and w views of seven businesses and of their building pictures) |
| When chimneys smoke | **Only while working** (the painted smoke showed at night, in the Monsoon and with a full yard) |
| Shops that looked finished while being built | **6 new pictures**, so nothing unfinished looks finished |
| Preview 32 | Approved |
| Pitch I's tap, found in the Editor check | **Fix it in this story** |

## As built

1. **Renderer:** `tools/blender/real_business.py`, every picture held to its recorded frame. 57 pictures and 2 smoke pictures at 8×; 8 new rows in `docs/art/sprite-world-sizes.json`. The 42 never drawn are deleted with their manifest rows and size-table rows. The bakery oven's painted glow and the sweet stove's painted flame went with the painted smoke (named in Preview 32's report).
2. **Smoke** is a still picture modelled at its chimney's own place, drawn at its building's position. `BusinessVm.Smoke` says when: the kiln while it can fire; your restaurant, on your own acre only, while it serves. No shader or particle.
3. **Nothing unfinished looks finished:** `BusinessVm.Picture` picks the picture. A shop being built on your acre shows its half-built picture, one on a pitch the pitch's set-up frame; the screens show the acre's half-built picture.
4. **Pitch taps (the owner's fix):** a tap on a pitch's picture (empty, yours or a newcomer's) opens the square. Before, the village buildings' wide tap circles reached over pitch I: the open vegetable stall there opened the village tea stall, and the school at its foot. `MapPresenter.PickPitch` is checked before the village buildings.

## Known limits (told to the owner)

- Where pitch I stands in front of the village tea stall, near the tea stall's lower right, a tap now opens the square.
- The Editor scenes were set up by script: test cash, the Township era, extra land, 12 businesses founded, the kiln and restaurant set as run by you, a rival added.
- A restaurant stays open, and smokes, on a festival's day: the rules count it as a food shop.
- The acre businesses' lower middles can open a fruit tree that stands in front (the dairy's guava, the restaurant's mango low down). Left as it is: the tree is in front.

## Measured (the Editor, the Village bot town; `docs/planning/render-stats.json` "US-279…")

The village view was flagged against US-278's reading (draw calls +18%, visible sprites +19%). **The old code on the same town the same hour read 714 draw calls and 858 sprites against 719 and 858**; the whole map 1,402 against 1,407, the farm 188 against 193. So the growth is the town's state; US-279 adds about 5 draw calls a view.

Rendered sprites, calculated from `sprites.json` and not measured on the phone: about **236 MB** (from 224). Projected at the end of the redesign: about 270 MB with the icons as today, up to about 293 MB with the icons at 8× too (upper bounds; target 320).

**Editor check:** `SpriteSizeCheck` 0 problems (57 pictures: frames within 4.5%, anchors within 0.004 units); `SheetLayoutCheck` 0 problems (89 sheets while building, 93 open). Captures of being built, open, night, a festival's day, the Monsoon and a rival cart: `docs/art/s32-biz-*.png`. Taps by scripted touch on every business, pitch and the rival cart, being built and open; after the fix, every pitch tap opens the square and the village tea stall, school, banyan, pond and temple open from their own pictures. Saves restored identical.

## Tests

| AC | Test |
| --- | --- |
| AC-1 (size and anchor) | `Game.Editor.SpriteSizeCheck` |
| AC-25 (every drawn business picture at 8×, the 42 gone) | `BusinessArtTests.EveryBusinessPictureIsRenderedAt8x`, `NeverDrawnPicturesAreGone` |
| AC-26 (smoke only while working) | `BusinessPictureTests.KilnSmokesOnlyWhileItCanFire`, `RestaurantSmokesOnlyWhileServingOnYourAcre` |
| AC-27 (nothing unfinished looks finished) | `BusinessPictureTests.NothingBeingBuiltLooksFinished` |
| AC-28 (smoke on its chimney, no overlaps, taps) | Editor: scripted touch and captures |
| AC-8 | this ADR, Preview 32 and the readings |
| AC-9 | the golden replay tests (no sim, rule, balance or save change) |

AC-25 to AC-27's rules were each broken on purpose and the tests caught every one.

## Consequences

- To the backlog (F21.4, "After the redesign"): taps high on a tall picture open what lies behind it, and the rival cart has no tap of its own; townspeople queue at the kiln as at the mill; a net worth above about 2.1 crore coins overflows `Fixed` (met only with oversized test cash); the half-built tea and vegetable stalls' small pictures are faint in lists (spec 033 restyles the screens).
- At US-280: the village charpai stands close behind pitch I; the village tea stall's redrawn frame must keep pitch I clear.
