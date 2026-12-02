# 0194. Spec 033: a material UI, and English only

- **Date:** 2026-12-02
- **Status:** Accepted (the owner answered every question below on 2026-12-02 and approved the spec at Sprint 32's end the same day)
- **Amends:** ADR 0036 (no Noto Sans Devanagari: English only)
- **Spec:** 033

## Context

Spec 032 and ADR 0180 said the whole UI is restyled after the map, in its own spec written in Sprint 32. The map is realistic now; the UI is still flat cream, wood and gloss, so the HUD discs, the Menu book and every sheet look cartoon over it. The plan check (2026-12-02) found: about 4,400 lines of code-first UI, the look held in `UiKit` (24 `MakeButton` calls, 17 `Panel`, 5 `Pill`; 27 colours written elsewhere), 76 icons (33 goods, 7 weather, 36 others, 256 px, 6.6 MB), 86 layout-checked sheets, white button titles on green at 2.1:1.

## The owner's decisions (2026-12-02), one per message

| Question | Chosen |
| --- | --- |
| How far the look moves | **B, a warm material UI:** the same cream, wood and green; every panel, button, pill and badge a Blender-rendered material; layouts and sizes don't move |
| The icons | **A, objects and medallions:** goods and tools as rendered objects; symbols with no object as embossed brass or enamel medallions. 256 px stays (my call: the biggest is 96 units, about 115 px on the iPhone 13) |
| The fonts | **A, keep Baloo 2 and Noto Sans** |
| Language | **English only** ("I don't want Hindi support"): no Hindi; F19.1 is dropped, the GDD's localisation line says English only, no Devanagari font. The string tables stay |
| Where the material look stops | **A, material frames and flat inside:** row cards, meters, charts and tables stay flat ink on paper (14 textures, not about 35) |
| The order | **A, frames, then icons, then a full pass** (US-284, US-285, US-286; 19 points in Sprints 34 and 35) |
| Eras | **A, one look for every era;** F19.3 stays in the backlog |

## Consequences

- Button titles lose the text outline. The faces become deeper enamel so white titles pass 4.5:1 (`0x3F7D20` gives 5.0:1, calculated).
- UI Toolkit's 9-slice (`unitySlice*`) and `textShadow` are in Unity 6000.3.26f1's `IStyle` (checked); no shader, light or particle is needed.
- F19.1 (Hindi) leaves Phase 5; spec 008's "room for longer text" rule stays because of text size 125%.
- Each story starts with a preview of its category that the owner approves before code, as the art stories do.
