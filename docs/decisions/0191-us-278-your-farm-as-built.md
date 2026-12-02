# 0191. US-278 your farm as built

- **Date:** 2026-12-01
- **Status:** Accepted (the owner approved US-278 on 2026-12-01; the before/after preview, Preview 31, was reviewed on 2026-11-29)
- **Spec:** 032 §3.10, AC-1, AC-22, AC-23, AC-24

## Context

US-278 is the first story of Sprint 32 (spec 032 §12, 6 points): your houses, sheds, stores and water, with the whole cattle yard. The plan check went through every farm picture and the code that draws it: 36 old pictures were drawn, 10 old ones never.

## The owner's decisions (2026-11-29)

| Question | Chosen |
| --- | --- |
| Pictures the game never draws | **Delete all 13** (`haystack`, and the e, n and w facings of `family_house`, `pucca_house` and their `_building` pictures) |
| Which water moves | **Only the canal.** The channels, the dry canal and the pump pours stay still |
| Preview 31 | "Everything looks good", with the three changes below |
| The solar panels | **On roofs:** the well pump's on the founder's hut, the borewell's on its pump room |
| The old brown things beside the houses | `village_haystack` and `village_charpai` **redrawn now** (moved from US-280) and moved off the houses |
| The founder's hut is too basic for a founder | **Backlog until all the art is done:** its own spec, upgrading hut, pucca house, grand haveli (F21.4, "After the redesign") |

The owner's answer to the last question was taken as the word to put the previewed pictures in the game. The owner was told, and approved the story as built.

## As built

1. **Renderer:** `tools/blender/real_farm.py`, every model at the old one's place and held to its recorded frame (`render_real.py`). 39 still pictures (the farm's 37 and the village haystack and charpai, spec 032 AC-22) and the canal's 12 frames at 8×. The 13 never drawn are deleted with their manifest rows and size-table rows.
2. **The canal flows** as the river does: 12 frames at 10 a second, reduced motion holds frame 0. `WaterFlow.FrameName` picks the frames only for `ground_water`, `edge_water` and `canal_x`, so `canal_x_dry` and the channels stay still.
3. **Roof panels:** `solar_panel` is now a flat roof mount with no legs or post, placed on the hut and the pump room (`MapPresenter.Irrigation`).
4. **A fault found by the Editor check, and fixed:** a tap on a roof panel would have opened the tree place or the acre behind it. `PickRoofPanel` makes it open what the panel lies on (*You and your family*, or the borewell's field).
5. **Beside the houses:** a homestead acre keeps the shade tree and the charpai, on the open front between the courtyards. No haystack there: at full size it fits nowhere clear of two houses.
6. **Art check:** the stand-ins for the family and pucca houses are gone. `village_house_` still stands in until US-280.

## Known limits (told to the owner)

- Pucca houses, the three half-built pictures, the full straw stack and the full compost pit don't occur in the test town. Their pictures were put on the real map pieces by script, with the game's refresh paused, and captured. Normal play never showed them.
- The cold store's sheet needs rented space in a Township and wasn't opened by touch.
- A tap high on a tall building (the top of the hut's roof, the cattle shed, the tube-well) opens what lies behind it or nothing. This is the old tap code, unchanged by this story.
- On a neighbour's farmstead the new haystack partly covers the old village house. US-280 sets that layout when it redraws the house.

## Measured (the Editor, the Village bot town; `docs/planning/render-stats.json` "US-278…")

| View | Draw calls | Triangles | Visible sprites |
| --- | --- | --- | --- |
| Whole map | 1,354 | 50,117 | 1,705 |
| Village | 608 | 21,532 | 724 |
| Farm | 217 | 7,821 | 228 |

The village and farm views grew no metric over 10% against US-277's readings. **The whole map is over: draw calls +13% (from 1,199) and visible sprites +14% (from 1,492).** Today's counts are within 3 of the US-273 to US-275 readings (1,357 draws, 1,708 sprites; triangles +1% on US-275's 49,589), so it is put down to the state the bot town stands in. That is a comparison with history: old and new art were not read on the same town.

Rendered sprites, calculated from `sprites.json` and not measured on the phone: about **224 MB** (from 212). The canal's frames add about 4.8 MB loaded in play. Projected at the end of the redesign: about 290 MB with the icons as today, about 310 MB with the icons at 8× too (target 320).

**Editor check:** `SpriteSizeCheck` 0 problems (frames within 3.6%, anchors within 0.0035 units); `SheetLayoutCheck` 86 sheets, 0 problems. By scripted touch and captures: the yard, the canal flowing and still under reduced motion, the dry Summer canal, the roof panels and their taps, the house plots, the cattle yard, a neighbour's farmstead, a festival day, and the cattle shed's and Store's sheets. Saves restored identical. Captures: `docs/art/s32-farm-*.png`.

## Tests

| AC | Test |
| --- | --- |
| AC-1 (size and anchor) | `Game.Editor.SpriteSizeCheck` |
| AC-22 (every drawn farm picture at 8×, the 13 gone) | `FarmArtTests.EveryFarmPictureIsRenderedAt8x`, `NeverDrawnPicturesAreGone` |
| AC-23 (only the river and canal move) | `WaterFlowTests.OnlyTheRiverAndTheCanalInWaterFlow`, `EveryWaterFrameIsRenderedAtOneSizeAndPivot`, `ReducedMotionHoldsFrameZero` |
| AC-24 (roof panels and the charpai) | Editor: scripted touch and captures |
| AC-8 | this ADR, Preview 31 and the readings |
| AC-9 | the golden replay tests (no sim, rule, balance or save change) |

## Consequences

- US-280 no longer renders `village_haystack` or `village_charpai`. It still sets the neighbour farmstead's layout and removes the art check's `village_house_` stand-in.
- The founder's house upgrades are a game rule with a save change: their own spec after all the art. Their pictures and the roof panel's place on the new roofs come then.
- The cattle yard's padlock sign stays old art until US-282.
