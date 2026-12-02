# Sprint 32 build: the realistic farm, businesses, stalls, village and town

- **Build:** none yet. **No Development build is made until the owner asks.** This list is for the phase's next Development build (Sprint 33, or earlier if the owner asks); until then every row below is checked in the Editor. Use it with `s30-art-land.md` and `s31-art-people.md`.
- **Before that build:** the art check's memory ballast must be recomputed from `sprites.json`, or it counts the new art twice (F21.4, "The phase build's tasks").
- **Device:** iPhone 13, iOS version: ____
- **Tested by / date:** ____
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building; `Builds/iOS` is deleted first.

## Before you install: keep your town safe

1. In the old app: Menu → Settings → **Export**. Keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This sprint changes no save, no rule and no content number. Your town loads as it is.

## What this build changes (story by story)

- **Your farm (US-278, ADR 0191).** The founder's hut and family houses, the pucca houses and the scaffolding pictures; the cattle yard (shed and its building, mangers, water trough, straw stack, compost pit, silage pit, chaff cutter); the well, pump, drip, borewell and channels; the canal now flows (12 frames at 10 fps; reduced motion holds one). Solar panels sit on the roof or pump house they power; the village haystack and charpai are redrawn and clear of the houses.
- **Your businesses and stalls (US-279, ADR 0192).** Ten businesses and the shops on the square's three pitches. A chimney smokes only while its business works. A shop being built looks half built, never finished. A tap on any pitch's picture opens the square.
- **The village and town (US-280, ADR 0193).** The village centre's shops and public buildings, the school, clinic, hall and works, the pond, temple and banyan. **The old village's five houses and two wells are drawn** (before, nothing stood there). The main street and side lane are back inside the village centre. A building's screen shows the building you see on the map.
- **Spec 033 (the UI restyle) is written, not built** (ADR 0194): the screens, buttons and icons are unchanged in this build. English only: Hindi is dropped.
- **A mix until Sprint 33 (expected, not a bug):** the map's "!" balloons, the padlock and sale signs, the weather's look and effects, the selection ring and overlays are still the old drawing. The HUD, sheets and icons are the old UI until Sprints 34 and 35.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | Editor ✓ (a copy of the Village bot town) |
| 2 | Look at your house and yard by day and at night | The founder's hut, the house, charpai, haystack and fence clear of each other; the cattle yard's parts all real, nothing cut | | Editor ✓ (`s32-farm-houses.png`, `s32-farm-yard.png`) |
| 3 | Build the cattle shed and a family house; watch them being built | Half-built pictures while building, finished after; no finished picture early | | Editor ✓ (`s32-farm-building.png`). **Pucca houses, the three half-built pictures and the full straw stack and compost pit don't occur in the test town: their pictures were put on by script** |
| 4 | Look at a canal, a channel and a pump at work | The canal flows; channels and the pump's pours stay still; with Settings → reduced motion the canal holds still | | Editor ✓ (`s32-farm-canal.png`) |
| 5 | Look at the solar panels | On the roof or the pump house they power; tap one: it opens that thing, not itself | | Editor ✓ |
| 6 | Look at your businesses by day, at night and in the Monsoon | Smoke only from a chimney that is working; none at night when the business is closed | | Editor ✓ (`s32-biz-open.png`, `s32-biz-night.png`, `s32-biz-festival-monsoon.png`) |
| 7 | Found a shop; watch it being built on your acre and on a pitch | A half-built picture, never an open shop | | Editor ✓ (`s32-biz-building.png`) |
| 8 | Tap each pitch's picture: empty, yours, a rival's cart | The square opens | | Editor ✓ for the empty pitches and with a shop on them (US-279); in US-280 only the empty ones were retapped |
| 9 | Look at the village centre: main street, side lane, square, banyan, pond, temple, tea stall, grocer, dealer, chemist, council hall, dairy co-op, school | Each building faces its street; streets run through the centre only; the cot beside the tea stall is clear | | Editor ✓ (Preview 33, https://claude.ai/artifact/PL49ycjKEtua99QkEh7Uak, and Editor captures) |
| 10 | Pan to the old village (west of the centre) and the highway side | Five houses and two wells, none hiding another | | Editor ✓. **Drawn before the Township too** |
| 11 | Look at your neighbours' four farmstead layouts | Nothing hides a house; on one layout (tile 127) a neighbour's tall crop hides the cow's legs | | Editor ✓ (**known, left as it is**) |
| 12 | Tap all 28 village places low and high on their pictures | Each opens its own sheet with its own picture | | Editor ✓: 55 of 56 the first time; the dealer's low tap missed once, then opened 3 of 3 (cause not known; say if it happens to you) |
| 13 | Open a building's sheet (grocer, tea stall, council hall, an old house, the school plot) | The sheet's picture is the building on the map; an old house shows its own | | Editor ✓ (`VillagePictureTests`, captures) |
| 14 | Build a school, clinic, hall, tower, drains, collection post, generator, grid | Each shows its real picture, not the plot | | Editor ✓ with the pictures put on by script (the test town has not built them) |
| 15 | On a festival's day, look at the village and your fields | People at the venue; nothing hidden by the new pictures | | Editor ✓ (Seed Fair at the banyan, 16 of 16 people) |
| 16 | Judge the art on the real screen: the houses' plaster and brick, the thatch, the canal's water, the shop signs, the old village | Believable at the opening zoom and nothing toy-like beside the rest | **Device only** | |
| 17 | Developer panel → frame check, default view and farthest zoom, art check off | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms (the device check read 2.03%) | **Device only** | |
| 18 | Xcode's Memory gauge | Write the sprite and app figures down (sprites are computed at about 250 MB now; 320 MB is a target) | **Device only** | |
| 19 | Play 20 minutes | No heat warning, no growing stutter, no crash | **Device only** | |
| 20 | Developer panel → **Golden replays** | ALL PASS (no sim change) | **Device only** | |

## Tests

(2026-12-02, after the independent review's fixes, ADR 0195; tests picked by category as in Sprint 31)

| Project | Result |
| --- | --- |
| `Sim.Core.Tests` (not Balance, not Perf) | 975 passed |
| `Sim.Core.Tests` Perf (alone) | 6 passed |
| `Sim.Core.Tests` Balance | 69 passed (27 min) |
| `Sim.View.Tests` | 505 passed |
| `Game.Services.Tests` | 9 passed |
| Goldens | unmoved (no golden file or `Sim.Core` change) |
| `SpriteSizeCheck` (at US-280) | 0 problems |
| `SheetLayoutCheck` (at US-280) | 86 sheets, 0 problems |

Earlier in the sprint the View and Core counts read 503 and 1,040 because that run filtered by test name, not by category; the category filter above is the one Sprint 31 used.

## Render statistics (Editor, the Village bot town, art check off; `docs/planning/render-stats.json`)

| View | Draw calls (US-277 → US-280) | Triangles (US-277 → US-280) | Sprites' screen area (US-279 → US-280) |
| --- | --- | --- | --- |
| The whole map | 1,199 → 1,279 | 45,984 → 50,842 | 26,929 → 30,795 |
| The village | 614 → 638 | 21,267 → 24,224 | 31,284 → 35,774 |
| The farm | 221 → 173 | 7,623 → 7,271 | 38,375 → 41,345 |

The screen-area figure grew 14% against US-279 and was reported. An old-code against new-code run on the same town, in the same window, read draw calls 1,308 → 1,279, triangles +5.2%, screen area −1.6% on the whole map, so the story did not cause it (the Game view's size is the likely cause; inferred, not proven). The town in each reading is a fresh bot town, so a comparison across stories is only a guide.

## What to report

Anything that looks toy-like beside the rest, a building that faces the wrong way or hides another, a tap that opens the wrong thing (say where you tapped, low or high), a picture missing or cut, smoke at night, a half-built shop that looks open, a red line on the console (send its top line), a stutter, or a town that no longer loads.
