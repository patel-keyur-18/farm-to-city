# Sprint 35 build: the pass over every screen

- **Build:** the Phase 3.5 Development build (Sprint 38), made and installed by the owner on 2026-12-06 (commit not given). The Editor rows were checked earlier by scripted touch.
- **Device:** iPhone 13, iOS version: not given
- **Tested by / date:** Device rows: the owner, 2026-12-06 (Sprint 38 build, ADR 0221). The Editor rows were checked on 2026-12-04 in a copy of the Village bot town (scripted touch; the Township reached on the developer panel for the overlays).
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app: Menu → Settings → **Export**. Keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This sprint changes no save, no rule and no content number. Your town loads as it is.

## What this build changes (story by story)

- **The pass over every screen (US-286, ADR 0203).** Every sheet, card, toast, the letter, the away card and the *Why?* sheet were checked in the Sprint 34 skin at the three text sizes. What changed:
  - **Pictures in lists sit on a paper plate.** A building, stall, machine or place shown in a list (picture tiles, a row's picture, a card's choices) has a round cream plate behind it, so pale pictures no longer fade into the sheet. Icons, portraits and stars stay bare.
  - **Locked tiles are readable.** A tile you can't use yet (for example in Equipment or Start a business) is no longer half-transparent. It shows a pale grey face, its picture faded, its title and its reason in full-strength text. Taps on it still do nothing.
  - **The overlay chooser** (from the Township): names and subtitles in dark ink; a layer not open yet (Crime) takes the locked look and still opens its key with the reason.
  - **The overlay key** sits on the left, just past Collect all. While an overlay is up, People, Orders and Businesses step aside, so the key covers no button at any text size; Close brings them back (the sprint's review, ADR 0205).
- **Dropped:** Dadi's figure beside her letter (US-287, ADR 0204). The letter is unchanged.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost, no errors | | Editor ✓ (a copy of the Village bot town) |
| 2 | Menu → Store, Equipment, Businesses → Start a business | Each map picture in a list on its cream plate; icons bare | | Editor ✓ (`s35-286-store.png`, `s35-286-equipment-locked.png`, `s35-286-businesses-start.png`) |
| 3 | A tile you can't use yet (Equipment: the tractor before the Village, a business not open yet) | Grey face, faded picture, its reason readable; a tap does nothing | | Editor ✓ (`s35-286-equipment-locked.png`) |
| 4 | From the Township: the Overlays button | The chooser's text dark and clear; Crime locked-looking, its tap opens its key with the reason | | Editor ✓ (`s35-286-overlay-chooser.png`, `s35-286-overlay-crime.png`) |
| 5 | Pick Land value, then tap an acre; then Close. Again at Settings → Text size: Large | The key on the left past Collect all; People, Orders and Businesses gone while the overlay is up, Menu and Close still there; the acre's card beside the acre; after Close (or opening a sheet) the three buttons are back | | Editor ✓ (`s35-286-overlay-key.png`, `s35-review-key-100.png`, `s35-review-key-125.png`, `s35-review-closed-125.png`) |
| 6 | A decision card, a confirm card (the godown), a hold card (Let go), the budget card, a *Why?* | The Sprint 34 skin, nothing spills, text readable | | Editor ✓ (`s35-286-decision-card.png`, `confirm-card`, `hold-card`, `budget-card`, `why`) |
| 7 | Come back after a day away | The away card, then Dadi's pages one by one | | Editor ✓ (`s35-286-away-card.png`, `s35-286-letter.png`) |
| 8 | Settings → Text size: Small, Normal, Large | Every sheet fits; at Large only "Borrow from the Village moneylender" wraps to two lines (accepted) | | Editor ✓ (`SheetLayoutCheck` 86 sheets, 0 problems at 80/100/125%; `s35-286-equipment-80.png`, `-125.png`, `s35-286-businesses-125.png`) |
| 9 | Press and hold a green button | It presses in; releasing opens what it opens | | Editor ✓ (`s35-286-pressed.png`) |
| 10 | An event card (and, if one rolls, an amber disaster card) | The card in the Sprint 34 skin, nothing spills; a disaster's frame and title amber | | Editor ✓ for an event (`s35-review-event-card.png`, Price boom); **no disaster rolled** (recoloured in Sprint 34, not yet seen) |
| 11 | Settings → Your towns: switch towns | The town veil, its words readable | | Editor ✓ (`s35-review-town-veil.png`; **put up by script**: the test town has no second town) |
| 12 | Judge the plates and locked tiles on the real screen, by day and at night | The plates look like part of the sheet, not stickers; the locked reason reads in sunlight | **Device only** | Owner ✓ 2026-12-06 |
| 13 | Developer panel → frame check at the default view | Main-thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms | **Device only** | Owner ✓ 2026-12-06 (under the limits; figures not given) |
| 14 | Developer panel → **Golden replays** | ALL PASS (no sim change) | **Device only** | Owner ✓ 2026-12-06 |

## What to report

- Any sheet where text spills, overlaps or is hard to read, with the text size you use.
- Any picture in a list that still looks faint, or a plate that looks wrong.
- The frame-check numbers and the golden replays' result, if you run them.

## Tests

(2026-12-04; filled at the sprint's end)

| Project | Result |
| --- | --- |
| `dotnet build` | 0 warnings, 0 errors |
| `Sim.Core.Tests` (not Balance, not Perf) | 975 passed |
| `Sim.Core.Tests` Perf (alone) | 6 passed |
| `Sim.Core.Tests` Balance | 69 passed (32 min) |
| `Sim.View.Tests` | 528 passed |
| `Game.Services.Tests` | 9 passed |
| `SpriteSizeCheck` | 0 problems (US-286) |
| `SheetLayoutCheck` | 86 sheets, 0 problems at 80, 100 and 125% (US-286) |
| `RenderStats` | no metric over 10% (US-286: all 1,181, village 640, farm 205, with a sheet 1,323 draw calls) |
