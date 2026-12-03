# 0201. US-285 the 78 icons as built

- **Date:** 2026-12-03
- **Status:** Accepted (the owner approved US-285 on 2026-12-03)
- **Spec:** 033 §3.4, §4, AC-3 to AC-5, AC-8, AC-11, AC-12

## Context

US-285 is Sprint 34's second story (spec 033 §12, 6 points). Before it, the UI's 76 icons were the toon art from `render.py`, and the Overlays button's picture was painted in code (`SpriteBank.OverlaysIcon`). The plan check found the icons' sizes in the game:
- 96 units at most, about 115 px on the iPhone 13;
- stars at 34 units;
- the weather on the time card at 72 units.

The map's Blender scripts already held most of the parts the icons need.

## The owner's decisions

| Question | Chosen |
| --- | --- |
| Gap 1: the weather on the HUD's time card, which the owner keeps as today (2026-12-03) | **B: rendered realistic weather, no disc**, at today's 72 units (a disc would shrink the mark to about 40 units) |
| Gap 2: the skill stars (2026-12-03) | **B: rendered brass stars, no disc**: solid polished gold, faded pale matt brass, empty pressed in |
| Gap 3: the health icon's red cross on white, the protected Red Cross emblem (2026-12-03) | **A: a green cross on a cream enamel medallion** |
| Gap 4: the cattle (2026-12-03) | **A: full body in three-quarter view, from the map's own models** |
| Preview 39 (2026-12-03) | Approved, with changes: the coin gold, not silver; better savings and store icons; a business icon of its own (the HUD's Businesses button showed the mill) |
| Gap 5: a 78th icon at 256 px is 6.82 MB, over the 6.8 MB cap (2026-12-03) | **A: the business icon at 224 × 224**, all others at 256 |
| Preview 39, second round (2026-12-03) | **The store T2 (three jute sacks stacked), savings S2 (two stacks of gold coins with a green shoot), businesses B1 (a little shopfront with a striped awning)** |
| US-285 (2026-12-03) | Approved as built |

## As built

1. **`tools/blender/real_icons.py`** renders all 78 icons in the realistic scene (Cycles, AgX, the map's sun), framed square with `frame_icon`. Each `sprites.json` row carries `"look": "material"`, and `render.py` never overwrites a row with a `look`.
   - **Goods (33):** the real thing, with a soft contact oval drawn under it. Processed goods are shown in what they are sold in:
     - milk in the steel can;
     - curd in a clay handi, ghee in a brass lota;
     - paneer as a block on a steel plate;
     - atta, bran and cattle feed in an open jute sack;
     - rasgulla and laddoo on a thaal, pav on a tray, rusk stacked;
     - straw, green fodder, berseem, sorghum and wheat as tied bundles.

     The fruit uses the map's fruit materials. The parts come from `real_business.py`, `real_farm.py` and `real_crops.py`.
   - **Objects (29):**
     - the cattle and five map pictures: the pump, borewell, channel gate, trolley and sapling;
     - a gold coin, a steel cog, a brass bell, a red bahi-khata ledger for the Menu, a crate of vegetables for orders;
     - a diya for the flame, a coil of drip line;
     - the store's stacked sacks, savings' coins with a shoot, and the business shopfront.
   - **Weather (7)**, with no disc, and the diya's flame: rendered with the Standard view transform, because AgX pales a bright orange to peach (as the fire, ADR 0197). Clouds are puffs with displacement, rain is glassy streaks, frost is an ice crystal, a heatwave is a red sun over cracked clay, and a storm is a dark cloud with a glowing bolt. A soft glow is drawn around what shines.
   - **Stars (3):** extruded brass plates facing the camera.
   - **Medallions (6):** happiness, health, population, shield, close and the Overlays layers. Each is an enamel disc on a brass rim with the mark in relief.
2. **`render.py`:** the 15 old icon builders and their registrations are deleted (about 680 lines). The portraits keep `frame_icon`.
3. **The game:**
   - `IconBank.Overlays` replaces `SpriteBank.OverlaysIcon`, so the Overlays picture is no longer painted in code.
   - `IconBank.Business` is used by the HUD's Businesses button, the Menu row, the hub and businesses sheets, the Township goal and the business money rows (`"business"` in `Sim.View`). The mill's own rows keep the mill.
   - Buffalo and cow milk draw the milk can; they had no icon and fell back to the sack.
4. **`SpriteSizeCheck`** skips UI icons, which are drawn at a size in UI units, never placed on the map. Their 76 rows leave `docs/art/sprite-world-sizes.json`.

## Measured

- **Icons:** 77 × 256 × 256 × 4/3 + 224 × 224 × 4/3 = **6,795,264 bytes (6.80 MB)**, within the 6.8 MB cap.
- **Sprites, calculated:** 262.22 MB for 583 pictures, against 262.07 MB before. This is not worse against ADR 0198.
- **`RenderStats`** (fresh session, Village bot town): no metric grew over 10%.

  | View | Draw calls |
  | --- | --- |
  | All | 1,308 |
  | Village | 619 |
  | Farm | 191 |
  | All, with a sheet open | 1,312 |

- **`SpriteSizeCheck`:** 0 problems.
- **`SheetLayoutCheck`:** 86 sheets, 0 problems at 80%, 100% and 125%.
- **Editor check by scripted touch.** Captures are in `docs/art/s34-285-*.png`:
  - the HUD, with the seven weathers on the time card and the Overlays medallion set by script (the bot town is a Village);
  - People, Menu, the Businesses hub, the Store, Money, Savings and the crop calendar;
  - 80% and 125% text;
  - night with a festival banner, set by script;
  - reduced motion.
- **Saves:** restored identical.

## Known limits (told to the owner)

- Long thin goods (okra, maize, wheat, straw) fill less of their square than today's art, so they read thinner at 40 units.

## Tests

| AC | Test |
| --- | --- |
| AC-3 (78 icons within 6.8 MB) | `UiSkinTests.SkinMemoryUnderBudget` |
| AC-4 (the 78 rendered, 256 square with the business icon 224, PNGs matching, no icon builder in `render.py`, no Overlays painting, health green) | `IconArtTests.EveryIconIsMaterial` (a row's `look` removed: caught) |
| AC-5 (every good, weather, star and `icon_` literal the game asks for exists) | `IconArtTests.EveryAskedIconExists` (the frost row removed: caught) |
| AC-8 | Editor: `SheetLayoutCheck` (0 problems at 80, 100, 125%) |
| AC-11 | `Game.Editor.RenderStats` (no metric over 10%) |
| AC-12 | the golden replay tests (no sim, rule, balance or save change) |

## Consequences

- Every picture in the game is now rendered realistic.
- US-286, the pass over every screen (Sprint 35), starts from these icons. US-287 adds Dadi beside her letter.
