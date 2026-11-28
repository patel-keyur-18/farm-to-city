# Sprint 31 build: the realistic people, animals, vehicles and machines

- **Build:** none yet. **No Development build is made until the owner asks.** This list is for the phase's next Development build (Sprint 33, or earlier if the owner asks); until then every row below is checked in the Editor. Use it with `s30-art-land.md`.
- **Before that build:** the art check's memory ballast must be recomputed from `sprites.json`, or it counts the new art twice (F21.4, "The phase build's tasks").
- **Device:** iPhone 13, iOS version: ____
- **Tested by / date:** ____
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building; `Builds/iOS` is deleted first.

## Before you install: keep your town safe

1. In the old app: Menu → Settings → **Export**. Keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This sprint changes no save, no rule and no content number. Your town loads as it is.

## What this build changes (story by story)

- **People and portraits (US-276).** Every kind of person is redrawn with realistic 6-head bodies, standing, walking and working. Everywhere the screens name a person they show a portrait. The word "People" on its button is easier to read. A story pop-up about a person who is gone shows a scroll.
- **Animals, vehicles and machines (US-277).** Buffalo, cows and bullocks (standing, eating, lying), your neighbours' tethered cow and buffalo, the plough team, the tractor (now open, with a bar behind the seat), the tempo, the trader's truck and the supermarket's van. A man walks behind the plough at work, and a driver sits on the working tractor.
- **Pictures only:** the ploughman and the driver aren't your people. Hiring or assigning them is for after all the art.
- **A mix until Sprints 32 and 33 (expected, not a bug):** houses with scaffolding and pucca houses, other buildings and stalls, the cattle shed and what stands around it (mangers, water trough, straw stack, compost pit, silage pit, chaff cutter) are still in the old art, and so are the weather's look, effects and markers. The HUD, pop-up screens and icons come with spec 033.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | Editor ✓ (a copy of the Village bot town) |
| 2 | Watch your hands and labourers walk to a field, work and walk home | The same person standing, walking and hoeing; no change of style | | Editor ✓ (`s31-276-labourers.png`, `s31-276-hoeing.png`) |
| 3 | Watch townspeople, children and elders; go by the school | The new bodies; tap the school and its panel opens | | Editor ✓ for townspeople and the school's panel (`s31-276-farm.png`, `s31-276-school-sheet.png`). **Pupils in the school yard and an elder walking were seen only as renders** |
| 4 | Open People, hire somebody, open the Town tab, a family and its tree | A portrait beside every person; none missing or cut | | Editor ✓ (`s31-276-people-sheet.png`, `s31-276-hire-sheet.png`, `s31-276-family-tree.png`). Also open a business's Owners sheet (Township): a portrait for you and each owner, the deed for an empty place (`s31-review-owners.png`, `OwnerViewTests.Owners_Show_Portraits`) |
| 5 | Look at the People button at text sizes 100% and 125% | The word "People" sits on the line of "Orders" and "Menu", clear of the portrait | | Editor ✓ (`s31-276-people-button.png`) |
| 6 | Wait for a story pop-up | The person's portrait, or a scroll if they are gone | | Editor ✓ with both pop-ups raised by script (`s31-276-story-scroll.png`, `ChronicleViewTests.Toast_PictureIsAlwaysThere`) |
| 7 | Open your cattle yard by day, then at night | Buffalo and cows stand or eat by day and lie at night; each kind can be told apart | | Editor ✓ (`s31-277-cattle-yard.png`, `s31-277-night-yard.png`). **A young cow wasn't captured** |
| 8 | Look at your neighbours' acres | Their tethered cow and buffalo are in the new style | | Editor ✓ (`s31-277-neighbours.png`) |
| 9 | With a plough, watch it work a growing field by day | A man the size of your people walks behind the bullocks | | Editor ✓ (`s31-277-plough.png`, `EquipmentViewTests.Map`) |
| 10 | Tap the ploughman, on his head and on his legs | His field's panel opens (he isn't a person you can open). A tree standing in front of him takes the tap, as anywhere | | Editor ✓ (`s31-review-ploughman-tap.png`) |
| 11 | With a tractor, watch it work, then look at night | A driver on the open tractor at work; nobody on it when parked | | Editor ✓ (`s31-277-tractor.png`, `s31-277-parked.png`). The parked tempo overlaps the trolley, as before |
| 11a | On a festival's day, look at your fields | No plough or tractor at work and no ploughman; the tractor stays parked, the bullocks rest | | Editor ✓ for the plough (`s31-review-festival.png`, `EquipmentViewTests.Map`) |
| 12 | Watch the trader's truck and the supermarket's van come and go; tap each | New style; the Store and Orders open | | Editor ✓ for the look (`s31-277-road.png`). **The truck driving in wasn't captured, and the taps weren't repeated this sprint (no tap code changed)** |
| 13 | Menu → Equipment | The new machine pictures. The plough team is faint at row size (say if it bothers you) | | Editor ✓ (`s31-277-equipment.png`) |
| 14 | After a season change, watch the pop-ups | **Known bug, not fixed:** a story pop-up and the milestones pop-up can be drawn over each other (fix after the art work, F21.4) | | Seen in the Editor |
| 15 | Judge the art on the real screen: faces, the new people's slimness, the cattle at the opening zoom, the ploughman beside his bullocks | People and animals can be told apart at the opening zoom | **Device only** | |
| 16 | Developer panel → frame check, default view and farthest zoom, art check off | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms (the device check read 2.03%) | **Device only** | |
| 17 | Xcode's Memory gauge | Write the sprite and app figures down (sprites are computed at about 212 MB now; 320 MB is a target) | **Device only** | |
| 18 | Play 20 minutes | No heat warning, no growing stutter, no crash | **Device only** | |
| 19 | Developer panel → **Golden replays** | ALL PASS (no sim change) | **Device only** | |

## Tests (2026-11-28, after the independent review's fixes, ADR 0190)

| Project | Result |
| --- | --- |
| `Sim.Core.Tests` (not Balance, not Perf) | 975 passed |
| `Sim.Core.Tests` Perf (alone) | 6 passed. A first run straight after the other tests, on a busy machine, failed some of the 20 ms guards (22 to 34 ms); on the quiet machine all pass, budget unchanged (no `Sim.Core` change in this sprint) |
| `Sim.Core.Tests` Balance | 69 passed |
| `Sim.View.Tests` | 478 passed |
| `Game.Services.Tests` | 9 passed |
| Goldens | unmoved (no golden file or `Sim.Core` change) |

## Render statistics (Editor, the Village bot town, art check off; `docs/planning/render-stats.json`)

| View | Draw calls (Sprint 30 end → Sprint 31 end) | Triangles (Sprint 30 end → Sprint 31 end) |
| --- | --- | --- |
| The whole map | 1,357 → 1,199 | 49,589 → 45,984 |
| The village | 611 → 614 | 21,132 → 21,267 |
| The farm | 220 → 221 | 7,536 → 7,623 |

Nothing grew over 10%. The whole map's town was generated afresh and stands in a different state, so its drop isn't put down to the new art.

## What to report

Anything that looks wrong or toy-like beside the rest, a person or animal that is the wrong size or floats off its spot, a portrait that is missing or cut, a man left standing where no machine works, a tap that opens the wrong thing, a red line on the console (send its top line), a stutter, or a town that no longer loads.
