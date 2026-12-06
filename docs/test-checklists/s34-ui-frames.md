# Sprint 34 build: the UI's skin and the 78 icons

- **Build:** the Phase 3.5 Development build (Sprint 38), made and installed by the owner on 2026-12-06 (commit not given). The Editor rows were checked earlier by scripted touch.
- **Device:** iPhone 13, iOS version: not given
- **Tested by / date:** Device rows: the owner, 2026-12-06 (Sprint 38 build, ADR 0221). The Editor rows were checked on 2026-12-03 in a copy of the Village bot town (scripted touch).
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app: Menu → Settings → **Export**. Keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This sprint changes no save, no rule and no content number. Your town loads as it is.

## What this build changes (story by story)

- **The UI's skin (US-284, ADR 0200).** Every sheet, card and button keeps today's glossy shape and thin borders, recoloured deeper and sun-baked:
  - parchment cream;
  - a walnut border;
  - a leaf-green button with a white title, softly engraved (no outline);
  - brick red;
  - sand.

  Each sheet's title sits on a madder cloth ribbon. The HUD's cards are as before. The round buttons' words (Businesses, Orders, People, Menu, Overlays) sit on small cream tags. Every text colour is at least 4.5:1 on what it sits on.
- **The 78 icons (US-285, ADR 0201).** Every icon is now a realistic picture.
  - **Goods:** the real thing, with processed goods in what they are sold in. Milk is in its can, curd in a clay handi, atta in an open sack.
  - **Weather:** a glowing sun and soft clouds, with no disc.
  - **Skill stars:** brass, gold when sure.
  - **Six enamel medallions:** happiness, health (a green cross), population, the shield, close, and the Overlays button.
  - **Other icons:**
    - a gold coin;
    - three stacked sacks for the store;
    - coins with a green shoot for savings;
    - a little shopfront for Businesses (the HUD button, the Menu row and the hub; the mill's own rows keep the mill).
- **Fixed:** buffalo and cow milk showed a sack; they now show the milk can.
- **Fixed by the sprint's review (ADR 0202):** the orange **New**, **Needs you** and **If you wait** tags and the savings and budget slider's caption are a darker orange, so they read at 4.5:1; the sheet ribbon is imported with mipmaps (smoother edge on the phone); the Building materials sheet shows the brick kiln and a manager's report the red ledger (both had no picture).

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | Editor ✓ (a copy of the Village bot town) |
| 2 | Look at the HUD | Today's cards; the gold coin, the stacked sacks, the population and happiness medallions; the round buttons' words on cream tags, easy to read over the map | | Editor ✓ (`s34-285-hud.png`, `s34-284-hud.png`) |
| 3 | Watch the weather change through the day (or the developer panel's weather look) | Each weather's icon on the time card: sun, cloudy, rain, heavy rain, storm, heatwave, frost; no disc | | Editor ✓ (`s34-285-w-*.png`; **the icons were set by script**) |
| 4 | From the Township: the Overlays button | An enamel medallion with two layers; "Close" while an overlay is up | | Editor ✓ (`s34-285-w-sun.png`; **shown by script: the test town is a Village**) |
| 5 | Open Your people, the Store, Money and loans, the savings deposit, the Businesses hub and the crop calendar | The ribbon title; the new icons in rows and picture buttons; skill stars gold and pressed-in; nothing spills | | Editor ✓ (`s34-285-*.png`, `s34-284-*.png`) |
| 6 | Press and hold a green button | It presses in; releasing opens what it opens | | Editor ✓ (`s34-284-pressed.png`) |
| 7 | Settings → Text size: Small, Normal, Large | Every sheet fits at each size | | Editor ✓ (`SheetLayoutCheck` 86 sheets, 0 problems at 80/100/125%; `s34-285-hud-80.png`, `s34-285-hud-125.png`) |
| 8 | At night, and on a festival's day | The UI reads the same; the festival banner green on pale green | | Editor ✓ (`s34-285-night-festival.png`, `s34-284-festival-banner.png`; set by script) |
| 9 | Settings → reduced motion on | Nothing in the UI moves differently from before | | Editor ✓ (`s34-285-reduced-menu.png`) |
| 10 | A confirm card (a budget, a sale) | The cream card with today's thin border, the buttons recoloured | | **Not captured in the Editor** (none could be opened in the test town without spending) |
| 11 | Judge the colours and icons on the real screen, by day and at night | The UI sits with the realistic map; text readable in sunlight; thin goods (okra, maize, wheat) recognisable in small lists | **Device only** | Owner ✓ 2026-12-06 |
| 12 | Developer panel → frame check at the default view | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms | **Device only** | Owner ✓ 2026-12-06 (under the limits; figures not given) |
| 13 | Developer panel → **Golden replays** | ALL PASS (no sim change) | **Device only** | Owner ✓ 2026-12-06 |

## Tests

(2026-12-03; filled at the sprint's end)

| Project | Result |
| --- | --- |
| `dotnet build` | 0 warnings, 0 errors |
| `Sim.Core.Tests` (not Balance, not Perf) | 975 passed |
| `Sim.Core.Tests` Perf (alone) | 6 passed |
| `Sim.Core.Tests` Balance | 69 passed (34 min) |
| `Sim.View.Tests` | 523 passed |
| `Game.Services.Tests` | 9 passed |
| Goldens | 5 passed, hashes unchanged |
| `SpriteSizeCheck` | 0 problems (US-285) |
| `SheetLayoutCheck` | 86 sheets, 0 problems at 80, 100 and 125% (US-284 and US-285) |
| `RenderStats` | no metric over 10% (US-285: all 1,308, village 619, farm 191, with a sheet 1,312 draw calls) |
