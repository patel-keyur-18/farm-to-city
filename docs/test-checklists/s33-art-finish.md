# Sprint 33 build: the map's marks and markers, the fire, signs and weather (the phase's Development build)

- **Build:** Development, `Game.Editor.BuildCli.IosDevelopment`, from commit `e95d92da` (2026-12-03), `Builds/iOS` deleted first. **This is the phase's device build:** use it for this list and for the "Device only" rows of `s30-art-land.md`, `s31-art-people.md` and `s32-art-town.md`.
- **Device:** iPhone 13, iOS version: not given
- **Tested by / date:** the owner, 2026-12-03 (two runs: the second with the phone cool and Low Power Mode off). Read in ADR 0198; the owner accepted the rows not read and the memory gap as open.
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app: Menu → Settings → **Export**. Keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This sprint changes no save, no rule and no content number except the weather's look. Your town loads as it is.

## What this build changes (story by story)

- **The map's marks and markers (US-281, ADR 0196).** A soft oval under every animal; the selection ring a thin feathered line; the lit acre a green glow; the kiln's smoke acres a grey veil with a soft red line; the overlay's smoke hatch a smoky red veil; the ready, spoiling and pest markers small enamel discs (about half the old balloon); the guide arrow small and gold.
- **Effects, signs and the weather's look (US-282, ADR 0197).** A fire flickers (8 rendered frames, 10 a second; two fires out of step) with dark soft smoke; the for-sale and padlock signs are weathered boards; frost on the ground is crisp hoar frost; cloud shadows are cloud-shaped; rain is finer; the heatwave is warm and harsh (no pale wash) and frost keeps its colour.
- **Reduced motion (Settings):** the fire, the markers, the selection ring, the guide arrow and the placing ghost now stay still (before, they kept moving).
- **The art check (developer panel, Development builds only, off by default):** when on, the next launch loads every one of the 581 real pictures (the most a player can ever hold, about 262 MB) plus 5 MB standing in for spec 033's UI. The memory line in the frame check shows both.
- **Every map picture is now realistic.** The HUD, sheets and icons are the old UI until Sprints 34 and 35 (spec 033): expected, not a bug.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | Editor ✓ (a copy of the Village bot town) |
| 2 | Look at your cattle and a neighbour's cow | A soft oval under each animal, none wider than the animal | | Editor ✓ (`s33-281-cattle-ovals.png`) |
| 3 | Tap a field; place a house; place a kiln; open the coverage overlay | Thin ring; green lit acres; the kiln's smoke acres grey with a soft red line; the hatch a smoky red veil | | Editor ✓ (`s33-281-*.png`) |
| 4 | Look at ready, spoiling and pest markers | Small discs standing on what they mark, not covering it | | Editor ✓ (ready and spoil; **the pest marker was not seen in play**) |
| 5 | A fire on a building (an event) | Flames flicker, smoke rises; by day, at night and on a festival's day | | Editor ✓ (`s33-282-fire*.png`, `s33-282-festival-fire.png`). **The fire was set by script: the test town had none** |
| 6 | Settings → reduced motion on, then look at a fire, ready markers and a selected field | Nothing loops: the flames hold one frame, markers and ring stay still | | Editor ✓ (`s33-282-fire-reduced.png`; markers and ring read still) |
| 7 | An acre for sale; the cattle yard's padlock sign (before the Hamlet) | Weathered boards; the coin and padlock readable | | Editor ✓ (`s33-282-sale-close.png`, `s33-282-lock-close.png`; the padlock board was a copy put by script) |
| 8 | Each weather (developer panel → Weather look ▸) | Sun warm; cloudy with cloud-shaped shadows; rain and storms finer; heatwave warm, not milky; frost crisp with its colour | | Editor ✓ (`s33-282-w-*.png`) |
| 9 | Judge the fire, signs, markers and weather on the real screen | Believable at the opening zoom; markers don't hide the crop | **Device only** |Not reported |
| 10 | Developer panel → frame check at the default view and at the farthest zoom, **art check off** | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms (the device check read 2.03%) | **Device only** |**PASS** at the farthest zoom: main p95 3.45 ms, GPU p95 6.75 ms, 0.00% over 25 ms, 60 fps, graphics driver 565 MB (the default view not read) |
| 11 | Developer panel → **Art check** on, quit and reopen; wait about 10 s; frame check at the default view and farthest zoom | Same limits as row 10; the memory line says "581 pictures" and a ballast of about 5 MB | **Device only** |**PASS** on the rerun at the farthest zoom (phone cool, Low Power Mode off): main p95 3.47 ms, GPU p95 6.71 ms, 0.00%, 60 fps; 581 pictures, 427 MB; ballast 5 MB; graphics driver 1,119 MB. The first run, phone warm or in Low Power Mode, was capped at 30 fps (FAIL) |
| 12 | Xcode's Memory gauge with the art check on | Write the app and graphics figures down (sprites about 262 MB at most; 320 MB is a target). The app must not be closed by iOS | **Device only** |Not read. Not closed by iOS. **Open (ADR 0198):** the in-game count 427 MB against 262 MB computed |
| 13 | Play 20 minutes with the art check on | No heat warning, no growing stutter, no crash | **Device only** |Not reported |
| 14 | Look closely at fine detail (thatch, wheat, people's faces, the signs) | ASTC softness acceptable: no blocky smears | **Device only** |Not reported |
| 15 | Developer panel → **Golden replays** | ALL PASS (no sim change) | **Device only** |**ALL PASS** (72 h away advance 0.7 ms) |
| 16 | Turn the art check off again (quit and reopen) | The memory line says "art check off" | **Device only** |Done in the rerun: the art-check-off reading came after the on one (`art check off` on its memory line) |

If row 10 or 11 reads more than 1% of frames over 25 ms, say so: the hitches are found before the pull request (F21.4).

## Tests

(2026-12-03, after the independent review's fixes, ADR 0199; tests picked by category as in Sprint 32)

| Project | Result |
| --- | --- |
| `dotnet build` | 0 warnings, 0 errors |
| `Sim.Core.Tests` (not Balance, not Perf) | 975 passed |
| `Sim.Core.Tests` Perf (alone) | 6 passed |
| `Sim.Core.Tests` Balance | 69 passed (37 min; run before the review's fixes, which touch only `Sim.View`, its tests and the Unity side) |
| `Sim.View.Tests` | 515 passed |
| `Game.Services.Tests` | 9 passed |
| Goldens | unmoved (no golden file or `Sim.Core` change); ALL PASS on the phone |
| `SpriteSizeCheck` (at US-282) | 0 problems |
| `SheetLayoutCheck` (at US-282) | 89 sheets, 0 problems |

## Render statistics (Editor, the Village bot town, art check off; `docs/planning/render-stats.json`)

| View | US-282 draw calls | US-282 triangles |
| --- | --- | --- |
| The whole map | 1,342 | 49,300 |
| The village | 658 | 23,840 |
| The farm | 180 | 6,842 |

No metric grew over 10% against US-281's reading.

## What to report

The frame-check lines (both p95s, fps, the share over 25 ms and the memory line) for rows 10 and 11, Xcode's memory figures, anything that looks toy-like, a marker that hides what it marks, a fire or marker still moving with reduced motion, a red line on the console (send its top line), a stutter, heat, or a town that no longer loads.
