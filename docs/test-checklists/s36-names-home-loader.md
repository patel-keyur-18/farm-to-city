# Sprint 36 build: names, the loader, the founder's home and people indoors

- **Build:** the Phase 3.5 Development build (Sprint 38), made and installed by the owner on 2026-12-06 (commit not given). The Editor rows were checked earlier by scripted touch.
- **Device:** iPhone 13, iOS version: not given
- **Tested by / date:** Device rows: the owner, 2026-12-06 (Sprint 38 build, ADR 0221). The Editor rows were checked from 2026-12-04 to 2026-12-05 by scripted touch: your own town (US-288, US-289), a Village bot town with dev time travel (US-290) and the playtest Village town (US-291).
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app: Menu → Settings → **Export**. Keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 27 (names and the home). Your town loads as it was; it asks you to name the founder and the town once.

## What this build changes (story by story)

- **Names (US-288, ADR 0208).** A card asks for the founder's name and the town's (2–16 letters; a die suggests a town name) before Dadi's first letter, and once when an older town loads. Her letter opens "My dear {name}". The town's name sits on the time card, the switch card and notifications. Each name can be changed once more for a price (the founder 5,000, the town 20,000, both following prices), then it is set for good.
- **The loader (US-289, ADR 0209).** No "Made with Unity". The app opens on a launch image, then a farm-to-city panorama with a bullock cart moving along the bar and a wisp of smoke. A long absence is caught up in 6-hour slices behind the bar, then the away card. Switching towns, opening the second town and importing use the same loader.
- **The founder's home (US-290, ADR 0210).** You and your family → *Your home*: the hut becomes a khaprail house (Hamlet, 45,000, 24 h), a pucca house (Village, 1,40,000, 48 h, cheaper with your kiln's bricks) and a haveli (Township, a building project of about 3,50,000, 96 h). Each step gives more store, rest and garden beds; the pucca and haveli add Livability. Scaffolding stands round the old home while it is built. The home is taxed by its step and can burn (insurable), but is never seized.
- **People indoors (US-291, ADR 0211).** At night (19:00–7:00) everyone goes in, except an open shop's people and a festival crowd. In light rain families go in and work goes on; in a storm, heavy rain, the heatwave's midday and a frost morning everyone goes in, labourers from other villages wait by your home's front, and two of your animals lie in the shed's bays. By day families come out by their doors (mornings, evenings, now and then by day) and sometimes walk to a well or a shop. People walk to their door and fade; with Reduced motion they just go in.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | The launch image, then the panorama loader with the cart; your town as it was, nothing lost | | Editor ✓ (`s36-289-cold-1.png`) |
| 2 | The naming card at load | Both names asked; a name with a number says "Letters only"; time waits while the card is up; Start closes it | | Editor ✓ (`s36-288-load-card.png`, `s36-288-letters-only.png`) |
| 3 | You and your family → rename the founder; Settings → Your towns → rename the town | The price shown and paid; after it "Name set for good"; the town's name on the time card | | Editor ✓ (`s36-288-rename-founder.png`, `s36-288-rename-town.png`, `s36-288-set-for-good.png`, `s36-288-named-timecard.png`) |
| 4 | Settings → New game (only on a town you can lose, e.g. the second town) | The naming card first, then "My dear {name}" | | Editor ✓ (`s36-288-new-game-card.png`, `s36-288-letter.png`) |
| 5 | Leave the app closed a day or more, then open it | The loader's bar fills in slices, then one away card | | Editor ✓ (`s36-289-away-1.png` to `-4`) |
| 6 | Settings → Your towns: switch towns, with Reduced motion on and off | The loader each time; the smoke still with Reduced motion | | Editor ✓ (`s36-289-switch-1.png`, `s36-289-switch-smoke.png`, `s36-289-town2-1.png`) |
| 7 | From the Hamlet: You and your family → *Your home* → Build | A tap card; the price paid; scaffolding on the map; "Ready …"; after 24 h the khaprail drawn and the row updated | | Editor ✓ (`s36-290-1` to `-5`, `s36-290r-1`, `-2`) |
| 8 | From the Village: the pucca; from the Township: the haveli | Pucca 48 h; the haveli waits for its materials, then the masons; each step drawn | | Editor ✓ (`s36-290-6` to `-13`, `s36-290r-3` to `-10`) |
| 9 | The home's *Why?* rows, the Chronicle, the Livability *Why?* | Store, rest, beds, book value or the price made up; a Chronicle line per step with its picture; "Your haveli 5.0 points" | | Editor ✓ (`s36-290r-6` to `-8`, `-12` to `-15`) |
| 10 | Watch the map through an evening (16:00 to 21:00) | Families out by their doors at 17:00, now and then someone walks to a shop; after 19:00 only stall keepers and their customers; after 20:00/21:00 nobody | | Editor ✓ (`s36-291-e-errand-*.png`, `s36-291-f-1937-*.png`, `s36-291-g-2138-*.png`) |
| 11 | Morning (7:00–10:00), clear and on a frost morning | Families by their doors, some walking to a well; on frost nobody till 8:00 | | Editor ✓ (`s36-291-h-0739-sun.png`, `s36-291-i-0741-frost.png`, `s36-291-j-0841-frost.png`) |
| 12 | Light rain, then a storm (Developer panel → Weather look if none comes) | Rain: families in, the fields worked; storm: nobody out, labourers from other villages by your home's front, two animals in the shed's bays, machines parked | | Editor ✓ (`s36-291-k-0842-rain.png`, `s36-291-b-storm-yard.png`, `s36-291-c-storm-shed.png`) |
| 13 | Heatwave at 13:00 | Nobody out but the sheltering labourers; the herd in the shed | | Editor ✓ (`s36-291-d-heat-1333.png`) |
| 14 | Settings → Reduced motion on, then a storm | People go in at once, no fades | | Editor ✓ (`s36-291-l-storm-reduced.png`) |
| 15 | Judge the loader and the walking in and out on the real screen | The panorama sharp, the cart smooth; the fades look natural, nobody pops | **Device only** | Owner ✓ 2026-12-06 |
| 16 | The launch image when the app starts cold | The farm-to-city image, no Unity logo, no white flash | **Device only** | Owner ✓ 2026-12-06 |
| 17 | Developer panel → frame check at the default view | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms | **Device only** | Owner ✓ 2026-12-06 (under the limits; figures not given) |
| 18 | Developer panel → **Golden replays** | ALL PASS (the new fields are hashed only once used) | **Device only** | Owner ✓ 2026-12-06 |

## What to report

- Anything about your town that changed after the update (money, fields, people), and whether the naming card came once.
- A name the card refused that you think it should take, or one it took that it shouldn't.
- The home: a step you couldn't build when you expected to, or a price that looks wrong.
- On the map: anyone standing outside at night (other than an open shop or a festival), or someone popping in or out instead of walking and fading.
- The frame-check numbers and the golden replays' result, if you run them.

## Tests

(2026-12-05; filled at the sprint's end)

| Project | Result |
| --- | --- |
| `dotnet build` | 0 warnings, 0 errors |
| `Sim.Core.Tests` (with Balance and Perf) | 1,066 passed (37 min, after the review's fixes) |
| `Sim.View.Tests` | 541 passed (after the review's fixes; the three new checks each failed on their mutant) |
| `Game.Services.Tests` | 9 passed |
| `SpriteSizeCheck` | 0 problems (US-290) |
| `SheetLayoutCheck` | 81 sheets, 0 problems at 80, 100 and 125% (US-290) |
| `RenderStats` | US-290 whole map 1,059 draw calls, nothing over 10%; US-291 1,343 on a different town (the playtest Village; flagged against US-290's Township, not a growth) |
