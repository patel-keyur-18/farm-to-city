# 033. UI restyle: a material interface for the realistic valley

- Status: Approved (the owner, 2026-12-02, at Sprint 32's end); amended 2026-12-03 by US-284's six plan-check gaps (16 frames, toast accents, the letter, the ribbon, picture tiles; Dadi's figure is US-287)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: UI/UX and screens; Art direction; Localisation
- Related ADRs: 0036 (fonts), 0038 (the first look), 0043 and 0044 (the HUD, sheets, text size), 0094 (frame time), 0180 (the UI follows the map), 0188 (portraits), 0194 (this spec's decisions)
- Depends on specs: 008 (the HUD and sheets), 032 (the realistic map)

## 1. Goal

The screens look like they belong to the valley: a sheet is a timber frame round a sheet of paper, a button is enamel under the same warm sun as the map, an icon is a real object or an embossed medallion. Nothing about how the game plays, where a button sits or what a number says changes.

## 2. Scope

**In (the owner's six decisions, 2026-12-02, ADR 0194):**
- **A material look (decision 1, option B):** the colours stay cream, wood and green, and layouts and sizes don't move. Every panel, button, pill and badge becomes a Blender-rendered material (§3.1).
- **The 77 icons (decision 2, option A):** goods and tools as rendered real objects, symbols with no object as small embossed medallions (§3.4). 76 icons are in `sprites.json` today; the Overlays button's picture, drawn in code, becomes the 77th (spec 032 moved it here).
- **The fonts stay (decision 3, option A):** Baloo 2 Bold headings, Noto Sans body. **English only** (the owner, 2026-12-02): no Hindi, no Devanagari font (§3.3).
- **Materials for frames, flat inside (decision 4, option A):** row cards, meters, charts and tables stay flat ink and colour on the paper (§3.2).
- **The order (decision 5, option A):** frames first (US-284), then icons (US-285), then a pass over every screen (US-286), each starting with a preview the owner approves before code (§12).
- **One look for every era (decision 6, option A):** timber and paper from the Homestead to the City. Era themes (F19.3) stay in the backlog; the skin is data, so a later theme is another set of the same textures.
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

### 3.1 The skin: 16 rendered frames

Rendered in Blender (Cycles, the map's sun at 60° and sky fill, no outline, AgX) by `tools/blender/real_ui.py`, one script like the map's, each texture a flat card shown straight on (not tilted). Each is a 9-slice: `style.backgroundImage` with `unitySliceLeft/Right/Top/Bottom` (checked in Unity 6000.3.26f1's `IStyle`). No texture is larger than 512 × 512 (the UI's reference is 1,920 × 1,080, match 0.5, so a phone draws it about 1.2×).

| Texture | Used for | What it is |
| --- | --- | --- |
| `sheet_frame` | every bottom sheet and full sheet | A timber frame with four brass corner studs; a soft outer edge, no outline |
| `card_frame` | toasts, cards (away, confirm), the Why? sheet, the overlay chooser and card, the place bar | The same timber at a smaller border. A toast's kind keeps its colour as a flat 4-unit accent line on the paper just inside the timber (Codex and story green, milestone saffron; gap 2, 2026-12-03) |
| `paper_face` | inside every frame, and Dadi's letter on its own | A tileable sheet of cream paper with a faint fibre; contrast with ink text ≥ 4.5:1 (§3.5). The letter is paper only, with today's flat 4-unit sand edge and no timber (gap 3, 2026-12-03) |
| `ribbon` | a sheet's title | A madder-red cloth ribbon (`0x8F2B1E`, cream title 7.5:1), 9-slice so it fits the title and grows if it wraps; 76 units tall inside today's 84-unit header; the subtitle stays on the paper; cards have none (gap 5, 2026-12-03) |
| `button_primary` | `ActionLook.Primary` | Deep green enamel (the face is `0x3F7D20` family so a white title passes 4.5:1) |
| `button_secondary` | `ActionLook.Secondary`, the picture tiles (Store, People, setting choices) and the overlay chooser's rows | Sand-coloured brass, dark ink title. A chosen tile gets a flat 4-unit gold ring; a muted chooser row uses `button_disabled`; a tile's count uses `badge`; the detail line under a tile's title is a darker brown that passes 4.5:1 (today's wood on cream is 4.38:1; gap 6, 2026-12-03) |
| `button_danger` | `ActionLook.Danger` | Red enamel, white title |
| `button_disabled` | a button that can't be pressed | Grey stone (disabled controls are exempt from the contrast rule, as in WCAG) |
| `pill` | cash, time, store, the town pill, the alert count, the guide's nudge and banner | Dark timber (cream or gold text) |
| `disc` | the round HUD buttons: Businesses, Orders, People, Menu, Overlays, Alerts; a sheet's back button | A sand brass-rimmed disc |
| `disc_red` | Alerts while something is urgent | The same disc in red enamel; the alert count stays on the dark `pill` timber so it doesn't merge (gap 1, 2026-12-03) |
| `disc_green` | Overlays while open | The same disc in green enamel (gap 1) |
| `badge` | the numbers on a button | A red enamel stud |
| `tab_on`, `tab_off` | Workers/Town and every tab row | A tab in the frame's timber, lit and dim |
| `help_ring` | the round ? and the close button's ring | A brass ring |

- **Pressed:** as today (scale 0.95), plus the face drops 4 units. No pressed textures, no shader.
- **Text:** no outline anywhere (the two outlined titles today were there because white on `0x79C84A` is 2.1:1). A button's title gets `textShadow` of a 2-unit dark engraving.
- **Colours:** the palette in `UiKit` moves into the skin's data (§4). No colour is written elsewhere in the UI code.

### 3.2 What stays flat

| Part | Look | Why |
| --- | --- | --- |
| Row cards | A paper tile with a soft inner edge; the card's tint says its kind as today | The numbers beside it are the lesson |
| Meters | Flat bar, thin edge, the same fill colours | Readable at a glance |
| Charts (trend, pie) | Flat colours on the paper | Same |
| Tables and rows | Ink on paper, hairlines | Same |
| Stars | The star medallions (§3.4) | They are icons |

### 3.3 Fonts

Baloo 2 Bold (headings) and Noto Sans Regular and Bold (body) stay; no font file is added or removed. Spec 008 §3.2's rule that every layout leaves room for longer text stays, because translations are not the only reason for it (text size 125%). The GDD's localisation line and F19.1 say English only; the string tables stay.

### 3.4 Icons

| Kind | Count | Look |
| --- | --- | --- |
| Goods | 33 (`icon_good_*`) | The real thing, rendered with the map's crop and fruit materials, three-quarter view on a clear background, a soft contact oval |
| Tools, animals and objects | 28 (`icon_animal_*`, basket, bell, borewell, cart, channel, codex, coin, compost, deed, drip, fertiliser, flame, gear, letter, megaphone, menu, orders, pump, sack, sapling, savings, scroll, seed, solar panel, spray) | A rendered object: a brass bell, a brass cog, a silver coin, the cattle in portrait pose |
| Medallions | 15 (7 weather, 3 stars, happiness, health, population, shield, close) | A round embossed brass or enamel medallion with the mark in relief, one silhouette so the set reads as a family at 56 units |
| Overlays button | 1 (new) | A medallion with the layers mark; replaces the code-drawn picture |

Sizes stay: 256 × 256 each (the biggest is drawn at 96 units, about 115 px on the iPhone 13, so 256 is 2.2× what is shown); 6.6 MB by `sprites.json`'s count for the 76 today, about 6.7 MB for the 77 after (the Overlays medallion adds 0.09 MB). `IconBank` names stay; the 76 files are replaced in place.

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
| The skin | 16 textures, none over 512 × 512; by `sprites.json`'s rule (w × h × 4/3) at most 5 MB. Icons about 6.7 MB. The UI adds at most 5 MB to the sprites' 262 MB at Sprint 33's end (target 320). |
| Draw calls | A sheet is a handful of 9-slice panels; `RenderStats` at the three views and with a sheet open reports growth over 10% |
| The phone | p95s are read at the next Development build the owner asks for; none is built without his word |

## 4. Data

**New art files:** `Resources/Art/Ui/*.png` (the 16 frames) and `Resources/Art/Ui/ui-skin.json`:

| Field | Type | Notes |
| --- | --- | --- |
| `frames[].name` | string | One of the 16 in §3.1 |
| `frames[].w`, `h` | int | Pixels, at most 512 |
| `frames[].slice` | [left, top, right, bottom] | 9-slice borders in pixels (0 where it doesn't slice) |
| `frames[].look` | string | `material` once rendered (the old files carry none) |
| `colours` | map | The palette's names and hex (cream, ink, wood, green …) read by `UiKit` |
| `pairs[]` | list | The text colour and the face colour each text style sits on, for the contrast test |

**Icons:** `sprites.json` rows for the 77 icons gain `"look": "material"`.

**Changed code (presentation only):** `UiKit` reads the skin; `Panel`, `Pill`, `MakeButton`, the badge and tab builders use frames; `HudPresenter`, `SheetPresenter` and the `GameRoot.*` cards stop writing colours and radii. `Sim.View` gains `UiSkin` (reads `ui-skin.json`; pure, so it is tested by `dotnet test`).

**State:** none. No `content/` change, no save change.

## 5. Commands and events

None: presentation only.

## 6. Decision card

No player decisions.

## 7. UI

Anatomy of a sheet (unchanged layout, new materials):

```
+==[sheet_frame: timber, brass studs]===============================+
| [portrait/icon]  ~~~[ribbon: Your people]~~~          (help_ring X) |
|  paper_face                                                         |
|  [tab_on Workers] [tab_off Town]                                    |
|  Care of your fields today ........ Good   (help_ring ?)            |
|  +---- row card: paper tile, flat ----+  +---- row card ----+       |
|  | [icon] Hire labourers  11 free     |  | [icon] Build hut |       |
|  +------------------------------------+  +------------------+       |
|  [button_primary  Hire ]        [button_secondary  Not now ]        |
+=====================================================================+
```

HUD: `pill` for time, cash and store; `disc` + icon + `badge` for Businesses, Orders, People, Menu and Overlays; `button_primary` for Collect all. Each story's preview is an exact-looking artifact (1280 × 720, the game's palette, the real draw scale), tested in headless Chromium, and shows only what the game draws.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The 16 frames of §3.1 are rendered, no larger than 512 px, each with its slice borders, and the manifest matches the files. | `UiSkinTests.EveryFrameIsRenderedAndSliced` (new, Sim.View.Tests) |
| AC-2 | Every text colour paired with a face colour in the skin has contrast ≥ 4.5:1. | `UiSkinTests.EveryTextPairPasses` |
| AC-3 | The skin's frames take at most 5 MB (w × h × 4/3) and the 77 icons at most 6.8 MB. | `UiSkinTests.SkinMemoryUnderBudget` |
| AC-4 | The 77 icons are rendered (`look` is `material`), 256 × 256, and the old ones are gone. | `IconArtTests.EveryIconIsMaterial` |
| AC-5 | Every icon name the game asks for (goods ids, weather, stars, and every `"icon_…"` literal in the UI and `Sim.View`) exists in the manifest. | `IconArtTests.EveryAskedIconExists` |
| AC-6 | No colour literal (`Painter.Hex(`, `new Color(`, a `style.backgroundColor` or `color` set from one) is written in the UI's code outside `UiKit` and the skin. | `UiSkinTests.NoColourOutsideTheSkin` |
| AC-7 | No button title has a text outline. | `UiSkinTests.NoTextOutline` |
| AC-8 | Every sheet `SheetLayoutCheck` opens (86 in the Village bot town) lays out with no overlap or cut-off at text sizes 80, 100 and 125%. | Editor: `SheetLayoutCheck` (0 problems) |
| AC-9 | The HUD, every sheet family, a toast, a card, the letter, the away card, the Why? sheet and the veil are captured and look as in the approved previews; every tap opens what it did. | Editor: scripted touch and captures (Unity layout, no dotnet test) |
| AC-10 | A pressed button shows the press. | Editor: scripted touch and a capture |
| AC-11 | `RenderStats` at the three views and with a sheet open grows at most 10% against the last reading, or the growth is reported. | `Game.Editor.RenderStats` |
| AC-12 | Nothing in the game's rules, content or saves changes. | The golden replay tests |
| AC-13 | The fonts are Baloo 2 Bold and Noto Sans; no Devanagari font is in the project. | `UiSkinTests.FontsAreTheEnglishSet` |

Each test is broken on purpose once to see it fail, as in spec 032.

## 9. Balancing hooks

None.

## 10. Open questions

- Whether 9-slice textures stay crisp at a phone's fractional UI scale (about 1.2×) on the 3-pixel corner studs: looked at in US-284's preview and the Editor at 1.19 and 1.0; if not, the studs move into the frame's inside instead of the border.
- Whether `textShadow` blurs on iOS at small sizes: checked in the Editor, and on the phone at the next Development build.
- The half-built shop pictures that are faint in lists (F21.4 backlog): US-286 puts a paper plate behind small list pictures; the owner sees it in the preview.

## 11. Cut first

1. US-286's extra pass on the guide's nudges and toasts' small variants (keep the frames).
2. The `tab_off` texture (use `tab_on` dimmed).
3. The medallion for the Overlays button (keep today's code-drawn one).

## 12. The plan

| Sprint | Story | Points |
| --- | --- | --- |
| 34 | **US-284 the material frames:** `real_ui.py` and the 16 frames; `UiSkin`; `UiKit`, the HUD and every builder on the skin; preview first; Editor pass on the HUD and ten key sheets | 8 |
| 34 | **US-285 the 77 icons:** 33 goods, 28 objects, 15 medallions and the Overlays button; preview first | 6 |
| 35 | **US-286 the pass over everything:** every sheet, toasts, cards, the letter, the away card, the guide, the Why? sheet; contrast; text sizes; the faint list pictures; `SheetLayoutCheck`; `RenderStats` with a sheet open | 5 |

19 points over Sprints 34 and 35, with each sprint's end (checklist, independent review, pull request). Each story: plan check, preview approved, renders and code, the named tests, an Editor tour by scripted touch, then the owner's review. Sprint 35 also holds the phase's last Development build for the p95s, if the owner asks.
