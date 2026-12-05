# 033. UI restyle: a warm glossy interface and realistic icons for the realistic valley

- Status: Approved (the owner, 2026-12-02, at Sprint 32's end). Amended 2026-12-03: US-284's six plan-check gaps, then **the owner's review of Preview 37 and 38 (ADR 0200): today's glossy look kept and recoloured (A), not material frames; the ribbon is the one rendered piece; the HUD's cards stay as today; its round buttons' words on cream tags (W3)**. Dadi's figure was US-287 (§3.8), dropped by the owner at Preview 42 on 2026-12-04 (ADR 0204)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: UI/UX and screens; Art direction; Localisation
- Related ADRs: 0036 (fonts), 0038 (the first look), 0043 and 0044 (the HUD, sheets, text size), 0094 (frame time), 0180 (the UI follows the map), 0188 (portraits), 0194 (this spec's decisions)
- Depends on specs: 008 (the HUD and sheets), 032 (the realistic map)

## 1. Goal

The screens look like they belong to the valley: today's glossy cream-and-wood look in deeper, sun-baked colours that sit with the realistic map, a madder ribbon on each sheet's title, and icons that are real objects or embossed medallions. Nothing about how the game plays, where a button sits or what a number says changes.

## 2. Scope

**In (the owner's six decisions, 2026-12-02, ADR 0194):**
- **Today's glossy look, recoloured (decision 1 as amended, ADR 0200):** decision 1 chose rendered materials (option B); the owner saw them in Preview 37 and chose instead to keep today's glossy, code-drawn look with today's thin borders, recoloured deeper to sit with the realistic map (Preview 38, recolour A). Layouts and sizes don't move. The one rendered piece is the madder ribbon behind a sheet's title (§3.1).
- **The 78 icons (decision 2, option A):** goods and tools as rendered real objects, symbols with no object as small enamel medallions, weather and stars rendered as themselves (§3.4, US-285 gaps 1 to 3). 76 icons were in `sprites.json`; the Overlays button's picture, drawn in code, became the 77th (spec 032 moved it here), and a business icon the 78th (the owner at Preview 39: the Businesses button showed the mill).
- **The fonts stay (decision 3, option A):** Baloo 2 Bold headings, Noto Sans body. **English only** (the owner, 2026-12-02): no Hindi, no Devanagari font (§3.3).
- **Flat inside (decision 4, option A):** row cards, meters, charts and tables stay flat ink and colour (§3.2).
- **The order (decision 5, option A):** frames first (US-284), then icons (US-285), then a pass over every screen (US-286), each starting with a preview the owner approves before code (§12).
- **One look for every era (decision 6, option A):** the same palette from the Homestead to the City. Era themes (F19.3) stay in the backlog; the skin is data, so a later theme is another palette.
- **Everything the player sees on a screen:** the HUD, every sheet (86 in the Village bot town), toasts, cards, the letter, the away card, the guide's nudges, the Why? sheet, the veil.

**Out** (and where it goes instead):
- **The map and its pictures** (spec 032). The map's "!" balloons, the padlock and the sale sign, the weather's look and effects are US-281 and US-282 in Sprint 33.
- **The developer panel:** Development builds only; it stays plain.
- **Layout, wording and behaviour of any screen.** The strings, the formats, the *Why?* rows and the tap paths stay as they are.
- **Hindi, and any other language** (the owner, 2026-12-02): F19.1 is dropped (§3.3). The string tables stay: every text is in them and they are tested.
- **Era themes** (F19.3): backlog.
- **New shaders, lights or particles in Unity.** The skin is 9-slice textures, `textShadow` and plain style properties. No sim, content-balance or save change; goldens do not move.
- **Two pop-ups drawn over each other** (found at US-277): a layering bug, still in F21.4's backlog after the art.

## 3. Rules

### 3.1 The skin: today's glossy look, recoloured (ADR 0200)

The shapes, sizes, borders (5 units, 9 at the bottom), gloss band and press are today's (spec 008 §3.2). The colours move into the skin (`ui-skin.json`, §4) and deepen to Preview 38's recolour A:

| Name | Was | Now | Used for |
| --- | --- | --- | --- |
| `cream` | `#FFF3D1` | `#F6EBD0` | every panel's face (parchment) |
| `wood` | `#8A5A2B` | `#7A5230` | panel borders, subtitles and secondary text (walnut) |
| `woodBar` / `woodDark` | `#6B4423` / `#4A3320` | `#5A3A1E` / `#3A2412` | the HUD's cards |
| `green` / `greenDark` | `#79C84A` / `#3F7D20` | `#468528` / `#2C5A16` | primary buttons (white title 4.5:1, was 2.1:1), meters, open Overlays |
| `red` / `redDark` | `#E8604C` / `#8F2B1E` | `#B8432F` / `#7A2416` | danger buttons, badges, urgent Alerts (white 5.4:1, was 3.4:1) |
| `sand` / `sandDark` | `#F3C777` / `#9A6A2A` | `#E9C27A` / `#9A6A2A` | secondary buttons and the round HUD buttons (ink 7.0:1) |
| `warn`, `codexGreen`, `saffronInk`, `muted`, `detail` | — | `#A8380A`, `#24684A`, `#9A4F0C`, `#6E6858`, `#6B4A2A` | text that failed 4.5:1 on cream before or after the recolour: warnings, the Codex and story kickers, the milestone kicker (was saffron, 2.4:1), the letter's footer (was 3.5:1), a picture tile's detail |

The ribbon is the one rendered piece, by `tools/blender/real_ui.py` (Cycles, the map's sun at 60° and sky fill, AgX, no outline; its face tuned and graded to its target and measured into the skin):

| Texture | Used for | What it is |
| --- | --- | --- |
| `ribbon` | a sheet's title | Madder cloth (`#8F2B1E`, cream title 7.0:1) with notched tails and a gold zari line; 512 × 152, a 9-slice [64, 0, 64, 0] at 2 px a unit (`unitySliceScale` 0.5), 76 units tall, growing if a long title wraps; the subtitle stays on the panel; cards have none (gap 5). An amber warning sheet (spec 027 §7) keeps its amber title instead |

- **The round HUD buttons' words (Preview 38, W3):** each on a cream tag with a sand-dark border across the disc's bottom edge, ink (9:1), the picture lifted 8 units; the state colours are today's (urgent Alerts red, open Overlays green).
- **The HUD's cards:** today's design and sizes (the owner took none of Preview 38's five compact designs), in the new colours.
- **Picture tiles and the overlay chooser:** today's look (gap 6's enamel tiles were not taken with the glossy look); a tile's detail in `detail`.
- **Toasts and Dadi's letter:** today's look; the letter is paper with its thin sand edge (gap 3); a toast's kind is its border's colour (gap 2 needs no accent line without timber).
- **Pressed:** as today (scale 0.95). No pressed textures, no shader.
- **Text:** no outline anywhere. A white title gets a 2-unit dark engraving (`textShadow`, no blur).
- **Colours:** every colour the UI draws is named in the skin; no other UI code writes one (AC-6).

### 3.2 What stays flat

| Part | Look | Why |
| --- | --- | --- |
| Row cards | Flat, the card's tint says its kind as today | The numbers beside it are the lesson |
| Meters | Flat bar, thin edge, the same fill colours | Readable at a glance |
| Charts (trend, pie) | Flat colours on the paper | Same |
| Tables and rows | Ink on cream, hairlines | Same |
| Stars | The rendered brass stars (§3.4) | They are icons |

### 3.3 Fonts

Baloo 2 Bold (headings) and Noto Sans Regular and Bold (body) stay; no font file is added or removed. Spec 008 §3.2's rule that every layout leaves room for longer text stays, because translations are not the only reason for it (text size 125%). The GDD's localisation line and F19.1 say English only; the string tables stay.

### 3.4 Icons

| Kind | Count | Look |
| --- | --- | --- |
| Goods | 33 (`icon_good_*`) | The real thing, rendered with the map's crop and fruit materials, three-quarter view on a clear background, a soft contact oval. Processed goods in what they are sold in: milk in the steel can, curd in a clay pot, ghee in a brass pot, paneer as a block on a steel plate, atta, bran and cattle feed in an open jute sack, rasgulla and laddoo on a thaal, pav on a tray, rusk stacked, straw, green fodder, berseem, sorghum and wheat as tied bundles |
| Tools, animals and objects | 29 (`icon_animal_*`, basket, bell, borewell, business, cart, channel, codex, coin, compost, deed, drip, fertiliser, flame, gear, letter, megaphone, menu, orders, pump, sack, sapling, savings, scroll, seed, solar panel, spray) | A rendered object: a brass bell, a steel cog, **a gold coin** (the owner at Preview 39: gold, not silver). The owner's picks from three each (Preview 39, second round): **the store (`icon_sack`) three jute sacks stacked (T2)**, **savings two stacks of gold coins with a green shoot (S2)**, **businesses a little shopfront with a striped awning (B1, `icon_business`, the HUD button, the Menu row, the hub and every "businesses in general" picture; the mill's own rows keep the mill)**. The cattle full body in three-quarter view from the map's own models (US-285 gap 4, A: the bullock's hump, the buffalo's bulk and the cow's patches tell them apart at 40 units) |
| Weather | 7 (`icon_weather_*`) | **Rendered realistic weather, no disc** (US-285 gap 1, B): a sun, soft clouds, rain streaks, rime, lightning, on a clear background at today's size, so the HUD's time card keeps its look (ADR 0200) and the mark is not shrunk to fit a disc (40 of 72 units) |
| Stars | 3 (`icon_star_0` to `_2`) | **Rendered brass stars, no disc** (US-285 gap 2, B): solid polished gold, faded pale matt brass, empty a dark star pressed in; full size, so a rating row at 34 units still reads as stars, not coins |
| Medallions | 5 (happiness, health, population, shield, close) | A round enamel disc with a cream rim and the mark in relief (the markers' look, ADR 0196), one silhouette so the set reads as a family. **Health is a green cross on cream enamel** (US-285 gap 3, A): the red cross on white is the protected Red Cross emblem |
| Overlays button | 1 (new) | A medallion with the layers mark; replaces the code-drawn picture |

Sizes stay: 256 × 256 each (the biggest is drawn at 96 units, about 115 px on the iPhone 13, so 256 is 2.2× what is shown), **except the business icon at 224 × 224** (US-285 gap 5, A: 78 at 256 would be 6.82 MB, over the 6.8 MB cap; 224 is still 1.9× what is shown). 77 × 256 × 256 × 4/3 + 224 × 224 × 4/3 = 6,795,264 bytes, **6.80 MB**. `IconBank` names stay; the 76 files are replaced in place. Buffalo and cow milk draw the milk can (they had no icon and fell back to the sack).

### 3.5 Contrast and size

| Rule | Behaviour |
| --- | --- |
| Contrast | Every text colour the skin pairs with a face colour is at least 4.5:1 (WCAG relative luminance); disabled controls are exempt |
| Text size | 80, 100 and 125% (ADR 0044) hold on every sheet with no overlap or cut-off |
| Hit areas | Unchanged: no button is smaller than today |
| Safe area, 16:9 to 21:9 and 4:3 | Unchanged |

### 3.6 Memory and frame time

| Rule | Behaviour |
| --- | --- |
| The skin | One texture (the ribbon, 512 × 152, 0.10 MB by `sprites.json`'s rule w × h × 4/3); the cap stays 5 MB. Icons 6.80 MB (78). |
| Draw calls | `RenderStats` at the three views and with a sheet open reports growth over 10% |
| The phone | p95s are read at the next Development build the owner asks for; none is built without his word |

### 3.7 The pass over every screen (US-286's plan-check gaps, the owner, 2026-12-04)

| Gap | Chosen |
| --- | --- |
| 1. Map pictures faint in lists | **A:** a paper plate behind every map picture in a list (§10) |
| 2. Locked picture tiles (`SetEnabled(false)` drew the whole tile at half opacity, its reason about 2:1) | **A:** the tile face and edge at full strength in grey tones, the picture faded to about 45%, the title in `muted`, the reason in `detail` at full strength (a new pair in the skin, ≥ 4.5:1); taps stay off |
| 3. The yard sheet says nothing (no rows since Phase 1) | **A:** left as it is (content, not look; §2 keeps wording and layout); F21.4's backlog |
| 4. What to cut first | **A:** §11's order, with a never-cut list |
| 5. The overlay chooser's text faint (found in the pass: a subtitle `wood` on `sand` 4.05:1 at size 22, the muted row `greyDark` on `grey` 2.1:1) | **A:** subtitles in `ink` (6.98:1); the muted row takes gap 2's locked look (`lockedFace`, a `grey` edge, the name in `muted`, the reason in `detail`, 6.04:1); both pairs in the contrast test |
| 6. The overlay key covers the Businesses button (centred before US-267 added a fourth round button) | **A:** the key anchored left, just past Collect all, ending before the round buttons; same height and look; the tap card's rule unchanged; **and while an overlay is up, People, Orders and Businesses step aside** (Sprint 35's review, the owner at Preview 43, ADR 0205: inside the iPhone 13's safe area the key still covered Businesses at 100% and two buttons at 125%) |
| 7. A long title wraps to two lines at 125% (only "Borrow from the Village moneylender", 2 sheets; readable, nothing cut, AC-8 passes) | **A:** left as it is |

### 3.8 Dadi beside her letter (US-287's plan-check gaps, the owner, 2026-12-04): withdrawn

**Dropped (the owner, 2026-12-04, at Preview 42; ADR 0204): "it does not look good or how I intended."** Nothing below was built; the letter stays paper only with no figure. Kept as the record of the plan check.

The letter stays paper only; Dadi (Kamla, the `elder_f` model) is drawn beside it, waist-up, with one of four faces picked by the page.

| Gap | Chosen |
| --- | --- |
| 1. Which face on which page | **A:** **warm** welcome, comeBack, firstReturn; **explaining** garden, household, firstSale, longCrop, sellOrStore, seasonReport, labour, firstOrders, truckAway, cattle and the four season pages (they teach what to sow); **proud** firstPick, firstFieldHarvest, hamlet, village, township; **concerned** pest, borrowing, sick. A chapter not in the table shows warm. |
| 2. Size and place | **A:** left of the page, 300 × 470 units, standing on the safe area's bottom edge (the waist cut on the screen's edge), facing right toward the page; under the page (the paper wins if they touch), taps pass through. On the iPhone 13 (2,119 units wide, about 118 of safe area) 284 units are clear, so she reaches at most 16 into the page's 44-unit padding, never its text; the text size never changes her. |
| 3. Pose and look | **A:** four full renders of one body, `elder_f` with round gold-wire spectacles so she is Dadi, not a town elder: warm with hands folded at the waist, explaining with the hand nearer the page raised to the shoulder, palm open toward the text, proud with hands clasped at the chest, concerned with a hand at her cheek |
| 4. Motion and reading again | **A:** she comes in with the page (a 40-unit slide from the left and a fade, the page's 0.3 s through `Tweens`, so reduced motion is covered), leaves with it, shows on a re-read from Menu → Dadi's letter too; no idle motion |
| 5. Tests and the preview | **A:** AC-18 to AC-21; four renders prototyped outside the repository and shown on the letter at the iPhone 13's proportions (Preview 42) before the pose code and UI code |

Memory: four pictures at 384 × 600, about 1.2 MB (w × h × 4/3 each, about 0.31 MB). Found, not changed (§2 keeps wording): a neighbour family is also named Kamla (`neighbour.kamla`, parcel nn4); it stays as it is (ADR 0204).

## 4. Data

**New art files:** `Resources/Art/Ui/ribbon.png` and `Resources/Art/Ui/ui-skin.json`:

| Field | Type | Notes |
| --- | --- | --- |
| `frames[].name` | string | The rendered pieces of §3.1 (the ribbon) |
| `frames[].w`, `h` | int | Pixels, at most 512 |
| `frames[].slice` | [left, top, right, bottom] | 9-slice borders in pixels (0 where it doesn't slice) |
| `frames[].look`, `face` | string | `material` once rendered; the face's measured colour (`#RRGGBB`) for the contrast test |
| `colours` | map | Every colour the UI draws, by name and `#RRGGBB(AA)` (cream, ink, wood, green, the veils, the banners' tints, the pie slices …), read by `UiKit` |
| `pairs[]` | list | The text colour and the face colour each text style sits on, for the contrast test |

**Icons:** `sprites.json` rows for the 78 icons gain `"look": "material"`.

**Changed code (presentation only):** `UiKit` reads every colour from the skin and draws the ribbon and the word tags; `HudPresenter`, `SheetPresenter`, `OverlayPresenter` and the `GameRoot.*` cards stop writing colours. `Sim.View` gains `UiSkin` (reads `ui-skin.json`; pure, so it is tested by `dotnet test`).

**State:** none. No `content/` change, no save change.

## 5. Commands and events

None: presentation only.

## 6. Decision card

No player decisions.

## 7. UI

Anatomy of a sheet (unchanged layout and shapes, new colours, the ribbon):

```
+--[cream panel, 5-unit walnut edge]----------------------------------+
| [portrait/icon]  >[ribbon: Your people]<              (red X disc)   |
|  22 living here · 1 of 2 hands' huts                                 |
|  [green glossy Workers]          [sand glossy Town]                  |
|  Care of your fields today ........ Good   (?)                       |
|  +---- tile: creamDark, sand edge ---+  +---- tile ----+             |
|  | [icon] Hire labourers  11 free    |  | Build a hut  |             |
|  +-----------------------------------+  +--------------+             |
+----------------------------------------------------------------------+
```

HUD: today's cards in the new colours; the round buttons with their words on cream tags; Collect all in the new green. Each preview is an exact-looking artifact (1280 × 720, the game's palette, the real draw scale), tested in headless Chromium, and shows only what the game draws.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The rendered pieces of §3.1 (the ribbon) are rendered, no larger than 512 px, each with its slice borders, and the manifest matches the files. | `UiSkinTests.EveryFrameIsRenderedAndSliced` (new, Sim.View.Tests) |
| AC-2 | Every text colour paired with a face colour in the skin has contrast ≥ 4.5:1. | `UiSkinTests.EveryTextPairPasses` |
| AC-3 | The skin's frames take at most 5 MB (w × h × 4/3) and the 78 icons at most 6.8 MB. | `UiSkinTests.SkinMemoryUnderBudget` |
| AC-4 | The 78 icons are rendered (`look` is `material`), 256 × 256 (the business icon 224), and the old ones are gone (no icon code left in `render.py`, the Overlays picture drawn from `icon_overlays`, `SpriteBank.OverlaysIcon` deleted). The health medallion carries no red cross. | `IconArtTests.EveryIconIsMaterial` |
| AC-5 | Every icon name the game asks for (goods ids, weather, stars, and every `"icon_…"` literal in the UI and `Sim.View`) exists in the manifest. | `IconArtTests.EveryAskedIconExists` |
| AC-6 | No colour literal (`Painter.Hex(`, `new Color(`, a `style.backgroundColor` or `color` set from one) is written in the UI's code outside `UiKit` and the skin. | `UiSkinTests.NoColourOutsideTheSkin` |
| AC-7 | No button title has a text outline. | `UiSkinTests.NoTextOutline` |
| AC-8 | Every sheet `SheetLayoutCheck` opens (86 in the Village bot town) lays out with no overlap or cut-off at text sizes 80, 100 and 125%. | Editor: `SheetLayoutCheck` (0 problems) |
| AC-9 | The HUD, every sheet family, a toast, a card, the letter, the away card, the Why? sheet and the veil are captured and look as in the approved previews; every tap opens what it did. | Editor: scripted touch and captures (Unity layout, no dotnet test) |
| AC-10 | A pressed button shows the press. | Editor: scripted touch and a capture |
| AC-11 | `RenderStats` at the three views and with a sheet open grows at most 10% against the last reading, or the growth is reported. | `Game.Editor.RenderStats` |
| AC-12 | Nothing in the game's rules, content or saves changes. | The golden replay tests |
| AC-13 | The fonts are Baloo 2 Bold and Noto Sans; no Devanagari font is in the project. | `UiSkinTests.FontsAreTheEnglishSet` |
| AC-14 | Every map picture in a list (picture tiles, a row's picture, a card's choice) sits on a paper plate; icons, portraits and stars stay bare (§3.7 gap 1). | `ListPictureTests.PlateOnlyForMapPictures`, `ListPictureTests.ListsDrawPicturesOnThePlate` |
| AC-15 | A locked picture tile is drawn at full strength on `lockedFace` with its picture faded, its title `muted` and its reason `detail` (≥ 4.5:1) (§3.7 gap 2). | `ListPictureTests.LockedTileKeepsItsReason`, `UiSkinTests.EveryTextPairPasses` |
| AC-16 | The overlay chooser's names and subtitles are `ink` on `sand`, and a layer not open yet is drawn locked (§3.7 gap 5). | `OverlayLookTests.ChooserTextIsReadable` |
| AC-17 | The overlay key is anchored left past Collect all, People, Orders and Businesses step aside while it is up, and it ends before Menu and Close on the iPhone 13 and a 16:9 screen at 80, 100 and 125% (§3.7 gap 6, ADR 0205). | `OverlayLookTests.KeyClearsTheRoundButtons` |
| ~~AC-18~~ | ~~Every chapter in `content/onboarding.json` has one of Dadi's four faces, as §3.8 gap 1's table; an unknown chapter shows warm.~~ (withdrawn: US-287 dropped, ADR 0204) | — |
| ~~AC-19~~ | ~~Her four pictures exist at 384 × 600 with a clear background, together ≤ 1.3 MB.~~ (withdrawn: US-287 dropped, ADR 0204) | — |
| ~~AC-20~~ | ~~She is drawn beside the letter, never on it: a sibling of `LetterPage` (the paper holds no picture), taps ignored, on the safe area's bottom edge; at the iPhone 13's width her right edge stays inside the page's padding.~~ (withdrawn: US-287 dropped, ADR 0204) | — |
| ~~AC-21~~ | ~~She comes and goes with the page's tween (reduced motion covered) and shows on a re-read from the Menu.~~ (withdrawn: US-287 dropped, ADR 0204) | — |

Each test is broken on purpose once to see it fail, as in spec 032.

## 9. Balancing hooks

None.

## 10. Open questions

- ~~Whether 9-slice textures stay crisp on the 3-pixel corner studs~~: closed, no studs (the material frames were not taken, ADR 0200); the ribbon's 9-slice looked crisp in the Editor at 1.0 and 1.19.
- Whether `textShadow` blurs on iOS at small sizes: checked in the Editor, and on the phone at the next Development build.
- ~~The half-built shop pictures that are faint in lists (F21.4 backlog)~~: closed at US-286's plan check (gap 1, A, the owner, 2026-12-04): a paper plate (a round `creamDark` disc with a thin `sand` edge) behind every map picture in a list (buildings, stalls, machines, places); icons, portraits and stars stay bare; no size changes; the owner sees it in the preview.

## 11. Cut first

1. US-286's extra pass on the guide's nudges and toasts' small variants (keep the frames; they are in the skin's colours since US-284).
2. The disabled button's reason that leaves one word on its own line (US-286 finding 4, polish).

**Never cut** (US-286 gap 4, A, the owner, 2026-12-04): gaps 1 and 2 (§3.7), the away, confirm and generic decision cards carried from Sprint 34 (ADR 0202), AC-8 at 80, 100 and 125%. (US-287, Dadi beside her letter, was on this list until the owner dropped it, ADR 0204.)

Closed: ~~the `tab_off` texture~~ and ~~the Overlays medallion~~: no longer cuttable (no tab textures were made, ADR 0200; the medallion is built, ADR 0201).

## 12. The plan

| Sprint | Story | Points |
| --- | --- | --- |
| 34 | **US-284 the skin:** `UiSkin`, every colour in the skin, today's glossy look recoloured (A), the ribbon (`real_ui.py`), the HUD's word tags, contrast; previews first (37 material, not taken; 38 recolour and HUD options); Editor pass on the HUD and ten key sheets | 8 |
| 34 | **US-285 the 78 icons:** 33 goods, 29 objects (the business icon added at Preview 39), 7 weather, 3 stars, 5 medallions and the Overlays medallion (five gaps closed 2026-12-03); Preview 39 approved | 6 |
| 35 | **US-286 the pass over everything:** every sheet, toasts, cards, the letter, the away card, the guide, the Why? sheet; contrast; text sizes; the faint list pictures; `SheetLayoutCheck`; `RenderStats` with a sheet open | 5 |
| 35 | ~~**US-287 Dadi beside her letter**~~: dropped at Preview 42 (the owner, 2026-12-04, ADR 0204) | ~~3~~ |

19 points over Sprints 34 and 35 (US-287's 3 dropped, ADR 0204), with each sprint's end (checklist, independent review, pull request). Each story: plan check, preview approved, renders and code, the named tests, an Editor tour by scripted touch, then the owner's review. Sprint 35 also holds the phase's last Development build for the p95s, if the owner asks.
