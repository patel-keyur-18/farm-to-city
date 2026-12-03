# 0200. US-284 the UI skin as built: today's glossy look recoloured

- **Date:** 2026-12-03
- **Status:** Accepted (the owner approved US-284 on 2026-12-03)
- **Spec:** 033 §3.1, §3.2, §3.6, §4, §7, AC-1 to AC-3, AC-6, AC-7, AC-13; amends ADR 0194's decision 1

## Context

US-284 is Sprint 34's first story (spec 033 §12, 8 points). ADR 0194's decision 1 chose a warm material UI: 14 rendered frames (timber, paper, cloth) with flat insides. The plan check (2026-12-03) closed six gaps one per message and raised the frames to 16 (`disc_red`, `disc_green`). `tools/blender/real_ui.py` rendered the 16 frames, and Preview 37 showed them against today's screens.

The owner rejected the material frames after Preview 37. The borders were too thick, the HUD's words were hard to read, and the owner preferred today's glossy look, recoloured to suit the realistic map. Preview 38 showed recolours, HUD card ideas and HUD word treatments.

## The owner's decisions

| Question | Chosen |
| --- | --- |
| Plan-check gaps 1 to 6 (2026-12-03) | Recorded in spec 033 and STATUS; gap 4 became US-287 (Dadi beside her letter, Sprint 35); gap 5 the madder ribbon (B) |
| Preview 37, the material frames (2026-12-03) | **Not taken:** borders back to today's thickness (toasts, Why?, confirm cards, Your people), HUD words readable, keep the glossy look recoloured |
| Preview 38: sheets, cards and buttons (2026-12-03) | **A: deeper and sun-baked** |
| Preview 38: HUD cards (2026-12-03) | **As today** |
| Preview 38: HUD button words (2026-12-03) | **W3: a cream tag** |
| US-284 (2026-12-03) | Approved as built |

## As built

1. **The skin:** `unity/FarmToCity/Assets/Resources/Art/Ui/ui-skin.json` holds:
   - every UI colour by name (core, buttons and accents, tinted boxes, veils, 14 pie slices), recoloured to A: cream `#F6EBD0`, wood `#7A5230`, ink `#4A3320`, green `#468528`, red `#B8432F`, sand `#E9C27A`, among others;
   - the text-on-face pairs the contrast rule checks: 32 as built (one was listed twice), 35 after the sprint's review added the orange tag, the suits tags and the slider's caption (ADR 0202);
   - the rendered frames: only `ribbon` (slice 64, 0, 64, 0; face `#8F2B1E`), and `unitPx` 2.
2. **`Sim.View.Views.UiSkin`** parses the file (pure C#, so `dotnet test` checks it): colours by name, a frame's measured face as a colour, WCAG luminance and contrast, memory by w × h × 4/3. An unknown name throws.
3. **`UiKit`** reads every colour from the skin at first use. No colour literal is left in `Presentation/Ui/*.cs` or the `GameRoot` partials; the veil fields are renamed `VeilTint*` (`Veil()` is a method).
4. **The ribbon:** `tools/blender/real_ui.py` now renders `ribbon.png` only (512 × 152, madder cloth with a zari edge). `UiKit.Ribbon` 9-slices it behind every sheet's title with a cream Baloo 2 title; the amber event sheet keeps a plain heading.
5. **Text:** no outlines anywhere. White titles on green and red buttons are engraved (a 2-unit dark shadow, no blur) and pass 4.5:1 without one.
6. **The HUD:** cards as today; each round button's word sits on a cream tag (`UiKit.WordTag`, sand-dark edge, ink text); the festival banner green on pale green, the disaster banner in the event colours.
7. **Fixes found on the way:** the fertiliser chips' effect text wraps, so no chip overflows at 125%; the art check's ballast for the UI is 0.1 MB (was 5.1 MB; 0 since US-285, ADR 0202).
8. **The 14 material frames are not in the game.** Preview 37's renders were never committed. Spec 033 §3.1, §3.6, §4, §7, AC-1 and the GDD are amended.

## Measured

- **Memory:** the skin's frames 512 × 152 × 4/3 = **0.10 MB** (budget 5 MB). Sprites, calculated from `sprites.json`: about **262.2 MB** (262.1 before), so ADR 0198's open gap is not made worse.
- **`RenderStats`** (fresh session, Village bot town): all and village flat. Farm draw calls +15% and visible sprites +14%: the pre-story code in the same window read the same (farm 207 and 218, all 1,333), so it is the town's state, not the story. With a sheet open: 1,337 against 1,333 draw calls, triangles +4%.
- **`SpriteSizeCheck`:** 0 problems. **`SheetLayoutCheck`:** 86 sheets, 0 problems at 80%, 100% and 125%.
- **Editor check (scripted touch):** the HUD in seven weathers, at night, on a festival day, with reduced motion, at 125%; ten key sheets; Why?; a toast; the letter; the pressed state (scale 0.95 while held). Captures in `docs/art/s34-284-*.png`. Saves restored identical.

## Known limits (told to the owner)

- No confirm card, away card or generic decision card was captured (AC-9 in part): none could be opened in the bot town without spending or waiting. They are carried to US-286, whose pass covers every card.
- Points stay at 8, though only one picture is rendered.

## Tests

| AC | Test |
| --- | --- |
| AC-1 (the rendered frames, at most 512 px, sliced, the manifest matching the files) | `UiSkinTests.EveryFrameIsRenderedAndSliced` (broken once: caught) |
| AC-2 (every text pair ≥ 4.5:1) | `UiSkinTests.EveryTextPairPasses` (broken once: caught) |
| AC-3 (frames ≤ 5 MB, icons ≤ 6.8 MB) | `UiSkinTests.SkinMemoryUnderBudget` (broken once: caught) |
| AC-6 (no colour outside the skin) | `UiSkinTests.NoColourOutsideTheSkin` (broken once: caught) |
| AC-7 (no text outline) | `UiSkinTests.NoTextOutline` (broken once: caught) |
| AC-13 (Baloo 2 and Noto Sans, English only) | `UiSkinTests.FontsAreTheEnglishSet` (broken once: caught) |
| AC-12 | the golden replay tests (no sim, rule, balance or save change) |

## Consequences

- The skin is data, so a later era theme (F19.3) is another palette in the same file.
- US-285 (the 78 icons, ADR 0201) follows; the icon medallions may share the enamel-disc look (ADR 0196).
- US-286 (the pass over every screen, Sprint 35) starts from this palette.
