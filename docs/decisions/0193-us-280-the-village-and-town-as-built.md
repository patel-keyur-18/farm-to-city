# 0193. US-280 the village and town as built

- **Date:** 2026-12-02
- **Status:** Accepted (the owner approved US-280 on 2026-12-02; the before/after preview, Preview 33, was approved on 2026-12-01)
- **Spec:** 032 §3.12, AC-1, AC-29 to AC-33

## Context

US-280 is the third story of Sprint 32 (spec 032 §12, 6 points): the village centre, the old village and the town's public buildings. The plan check went through every village and place picture and the code that draws them, the screens' included: 77 old-art pictures (57 `village_`, 20 `place_`). 28 `village_` and the 11 `_plot` pictures were on the map; 28 facings were never drawn; the nine other `place_` pictures were only in screens.

Two faults found in the Editor during the plan check: (1) the old village's five houses and two wells asked for pictures that did not exist, so nothing was drawn (spec 025's approved layout has them); (2) since the ring (US-253) `BuildVillage` measured every village tile, so the side lane stood at column 13 and the main street ran across the old village's bare land, against ADR 0061's layout.

## The owner's decisions (2026-12-01)

| Question | Chosen |
| --- | --- |
| The old village's houses and wells | **Draw them** with existing models (the village houses redrawn here, the farm's `well`) |
| The 28 never-drawn facings | **Delete them** (the models stay) |
| The screens' pictures | **A screen shows the map's picture**; the 9 `place_` screen pictures and `village_dairy_s` deleted |
| Preview 33 | Approved |

## As built

1. **Renderer:** `tools/blender/real_village.py`, 39 pictures at 8×, each held to its recorded frame (frames within 0.7%, anchors within 0.001 units). 38 old pictures deleted with their manifest and size-table rows; `render.py` no longer lists them (the models stay).
2. **One source:** `sim/Sim.View/Views/VillagePictures.cs` says what a place draws (`Pieces`), what its screen shows (`Screen`) and where the streets lie (`Streets`). The map and the screens both read it, so a building's screen shows the building the map shows. `SheetVm` names a place's icon from its id; an old house shows its own.
3. **Streets** are measured from the village centre's acres alone (the first map's rectangle), so the main street and side lane are back in the centre, and the ring's acres no longer move them.
4. **Old village:** five houses and two wells are drawn on their acres. They are drawn before the Township too: their ground was always village ground, and a tap opens their place sheet as before.
5. **Layouts:** the village tea stall's cot stands at the back of its acre (pitch I's stall hid it); the farmsteads' props moved to Preview 33's places.
6. `ArtCheck`'s stand-ins went (they were the old art's fallback); its memory ballast stays.

## Measured

Rendered sprites (calculated from `sprites.json`, not measured on the phone): **249.9 MB** (from 236.0). Projected at the end of the redesign: about 251 MB with the icons as today, at most 275 MB with the icons at 8× too (upper bound; target 320).

`RenderStats` at the Village bot town flagged `spritePixels` +14% against US-279's reading (all and village views; the farm view no flag). An A/B with the pre-story code and art, the same window and town, read: draw calls 1,308 to 1,279, triangles 48,330 to 50,842 (+5.2%), visible sprites 1,666 to 1,614, spritePixels 31,283 to 30,795 (−1.6%). So the flag is not from this story; the likely cause is the Game view's size (inferred, not proven).

**Editor check (AC-33):** captures of the village centre, the tea stall, the four farmstead layouts, the old village, the highway side, empty plots, built civic buildings and works (their pictures put on by script: the test town had not built them) and a festival day (Seed Fair, 16 of 16 people at the banyan). Scripted touch: all 28 village places, low (0.35) and high (0.65 of the picture) opened their own sheets with the right picture, 55 of 56 the first time; the dealer's low tap missed once, then opened 3 of 3 (cause not known). The three empty pitches opened the square. `SpriteSizeCheck` 0 problems; `SheetLayoutCheck` 86 sheets, 0 problems. Saves restored identical.

## Known limits (told to the owner)

- On farmstead layout 3 (tile 127) a neighbour's tall crop on the next acre hides the cow's legs, about where the cow stood before. Left as it is.
- Built civic buildings and works were seen only with their pictures put on by script; the touch pass on them was on empty plots. A stall on a pitch was not tapped in this story (US-279 did).
- Frame time on the phone is not re-read until the phase's build (Sprint 33).

## Tests

| AC | Test |
| --- | --- |
| AC-1 (size and anchor) | `Game.Editor.SpriteSizeCheck` |
| AC-29 (every drawn village picture at 8×, the 38 gone) | `VillageArtTests.EveryVillagePictureIsRenderedAt8x`, `RemovedPicturesAreGone` |
| AC-30 (a screen shows its map picture) | `VillagePictureTests.EveryPlaceScreenShowsItsMapPicture` (also scans Sim.View's `"place_…"` literals). It proves the view layer's names line up with `VillagePictures`, the co-op dairy excepted (its sheet shows the milk can) and the banyan (its own panel picture); that `IconBank.Good` and `SheetPresenter.Thumbnail` call `Screen()` is Unity-side, checked in the Editor |
| AC-31 (every place but the spare plot is drawn) | `VillagePictureTests.EveryPlaceButTheSparePlotIsDrawn` |
| AC-32 (streets in the centre) | `VillagePictureTests.StreetsKeepToTheVillageCentre` |
| AC-33 (taps, overlaps, festival day) | Editor: scripted touch and captures |
| AC-8 | this ADR, Preview 33 and the readings |
| AC-9 | the golden replay tests (no sim, rule, balance or save change) |

Each new rule was broken on purpose (streets over every village tile, an old house removed, an old-house icon not its own, `Screen` not mapping, `house_1` unmapped) and the named test failed every time.

## Consequences

- Spec 033 restyles the screens; they already show the map's pictures.
- The tap high on a tall picture opening what lies behind it stays on the backlog (F21.4, "After the redesign").
