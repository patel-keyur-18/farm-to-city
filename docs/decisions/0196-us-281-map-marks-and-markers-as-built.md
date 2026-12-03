# 0196. US-281 the map's code-drawn pictures and markers as built

- **Date:** 2026-12-03
- **Status:** Accepted (the owner approved US-281 on 2026-12-03; Preview 35's picks on 2026-12-03)
- **Spec:** 032 §3.13, AC-1, AC-34, AC-35

## Context

US-281 is Sprint 33's first story (spec 032 §12). The plan check went through every picture `SpriteBank` drew at runtime with `Painter` at 132 px a unit and the code that draws each: the contact oval, the selection ring, the lit acre (also used, tinted red, with a red ring for the kiln's smoke acres), the overlay's smoke hatch and the guide arrow. At the default zoom (844 phone px an acre) the ring and lit acre were stretched 6.4× (9.6× at the closest); the oval's four stepped rings showed as bands; no animal stood on an oval, though ADR 0183 and spec 032 §3.3 promise one.

## The owner's decisions

| Question | Chosen |
| --- | --- |
| How to draw the marks at 8× (2026-12-02) | **B: pre-rendered once** as PNGs at 1,056 px a unit (drawing the ring in code at 8× needs a 170 MB buffer) |
| Ovals under animals (2026-12-02) | **A: an oval under every animal**, sized to its footprint |
| The guide arrow (2026-12-02) | **B: a material Blender piece**, gold on a cream rim, like spec 033's |
| After Preview 34 (2026-12-02) | Redesign six things: the ring ("thin, faded, a highlight, not a solid line"), the lit acre, the kiln's smoke acres, the guide arrow and the "warning arrow" ("small, must not obstruct") and the overlay hatch |
| The "warning arrow" (2026-12-02) | It is the spoil "!" balloon: **all three markers redesigned together**, moved here from US-282 (US-281 3 points, US-282 2) |
| Preview 35 (2026-12-03) | **Ring A, lit acre A, kiln smoke A, hatch B, markers A, arrow A** |

## As built

1. **Flat marks:** `tools/blender/marks.py` (PIL, supersampled) draws `mark_oval` (1 × 0.5 units, one smooth fade, mean opacity 0.18 against the old 0.20), and on the acre's old 140 × 74 frame at 8× (1,120 × 592, pivot centre): `mark_ring` (a thin feathered cream line, about two-thirds opaque at its middle), `mark_lit` (a white glow from the edge, a soft edge line and a faint wash, tinted green by the map), `mark_smoke` (a grey veil and a soft red line in their own colours) and `mark_hatch` (a smoky red-grey veil and a red glow inside the edge; the hatch mesh's UVs stay).
2. **Pieces:** `tools/blender/real_marks.py` renders `mark_arrow` (the old outline, bevelled gold `0xD08A00` on a cream rim, 116 × 152 px, 0.11 units wide, pivot at the tip) and `marker_ready`, `marker_spoil`, `marker_pest` (green, amber and red enamel discs with a white tick, "!" and beetle on a cream rim, 208 × 208 px, pivot on the bottom edge). Every picture is pixel-identical to Preview 35's pick (the arrow, rendered at its own size, within 1 level of the preview's scaled one).
3. **Code:** `SpriteBank`'s Painter marks became `Rendered` lookups, loaded as quads (`FullRect`, as Painter made them: the default tight mesh made an oval 141 triangles). `KilnSmoke` is one untinted renderer an acre (was a red-tinted lit acre plus a red ring). The arrow draws at scale 1 (`ArrowScale` gone). The ring's pulse and the ghost's green and red tints are unchanged. Only the Overlays button's picture is still drawn in code (spec 033's US-285).
4. **Ovals under animals:** `Sim.View.Views.ContactOvals` (standing 0.24, lying 0.28 of the one-unit oval); `MapPresenter.OvalUnder` puts one as a child of each cattle animal (so a heifer's is at her 0.7, and a change of pose resizes it) and of the farmsteads' and edge farmsteads' cow and buffalo.
5. **AC-1:** the markers and arrow shrink on purpose; `SpriteSizeCheck.Resized` judges only their anchor across, and each stands on its foot where the old one's foot was placed. The six `mark_` rows (the old Painter frames) were added to `docs/art/sprite-world-sizes.json`.

## Measured

Rendered sprites (calculated from `sprites.json`, w × h × 4/3, not measured on the phone): **254.3 MB** (from 249.9; the marks 4.5 MB). Projected at the end of the redesign: about 260 MB (spec 033 keeps its icons at 256 px and adds at most 5.1 MB of frames; target 320).

`RenderStats` (fresh session, Village bot town, after the quad fix): the whole map and the village view grew under 10%; the farm view flagged triangles +14% (7,271 to 8,302). An A/B with the pre-story code and art, the same window and town, read farm triangles 8,290 old against 8,292 new (all 51,351 against 51,383; draw calls +10 on the whole map, the animals' ovals), so the flag is the town's crops since US-280's reading, not this story.

**Editor check:** real ready and spoil markers on fields and beds, the ring, lit acres (placing a house), the kiln's smoke acres (placing a kiln: 5 renderers for 5 acres), the hatch, the arrow, the cattle's and farmsteads' ovals; seven weathers (the dev look picker), night (20:36, frost) and a festival day (Harvest Mela). Set by script because the bot town lacked them: the hatch's smoke (no kiln), the arrow (a static copy: the guide is off in a year-3 town), the cattle (shed and three animals bought by command), the festival (the Editor's copy moved to the Township by `DebugNextEra`). `SpriteSizeCheck` 0 problems; `SheetLayoutCheck` 100 sheets, 0 problems. Saves restored identical.

## Known limits (told to the owner)

- The pest marker was not seen in play; it is placed by the same code as the other two.
- On a farmstead a neighbour's tall crop can hide the cow and her oval (US-280's note).
- Frame time on the phone is not re-read until the phase's build.

## Tests

| AC | Test |
| --- | --- |
| AC-1 (size and anchor; the markers and arrow resized) | `Game.Editor.SpriteSizeCheck` (`Resized` broken once: the spoil marker reported) |
| AC-34 (every mark at 8×, the acre marks at the old frame, the arrow and markers at their size and pivot) | `MarkArtTests.EveryMarkIsRenderedAt8xAtItsSize` (a wrong frame and a 4× marker each caught) |
| AC-35 (an oval under every animal picture, no wider than it) | `MarkArtTests.EveryAnimalHasAnOval` (the tethered cow without one, a lying oval too wide, each caught); Editor captures for where it is drawn |
| AC-9 | the golden replay tests (no sim, rule, balance or save change) |

## Consequences

- US-282 is now effects and the weather's look only (2 points, Could).
- Spec 033's medallions can share the markers' enamel-disc look.
