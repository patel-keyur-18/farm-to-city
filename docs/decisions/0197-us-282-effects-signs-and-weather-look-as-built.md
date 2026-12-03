# 0197. US-282 effects, signs and the weather's look as built

- **Date:** 2026-12-03
- **Status:** Accepted (the owner approved Preview 36 and US-282 on 2026-12-03)
- **Spec:** 032 §3.14, AC-1, AC-36 to AC-39; 008 §3.12

## Context

US-282 is Sprint 33's second story (spec 032 §12, 2 points, Could). The plan check found four map pictures still in the old art (`fire_flames`, `fire_smoke`, `sign_sale`, `sign_locked`). It also found that the weather's rime and cloud shadows were textures made in code (the rime 256 px at 128 a unit, stretched 6.6× on the phone; the cloud a round blob). The weather's grades had been set in October for the flat art. And the fire's squash kept moving with reduced motion on.

## The owner's decisions

| Question | Chosen |
| --- | --- |
| The fire (2026-12-03) | **B: 8 rendered frames at 10 a second**, each fire out of step; the squash goes |
| The weather's look (2026-12-03) | **B: rendered textures and retuned grades**, all 7 weathers shown today against new before going in; no new shader, light or particle |
| The signs (2026-12-03) | **A: the same boards made realistic**: weathered wood, a painted gold coin, a brass padlock |
| Preview 36 (2026-12-03) | Approved as shown (https://claude.ai/artifact/Qidfwpk2wXzV7XfphVigKJ) |
| The markers, ring, arrow and ghost moving with reduced motion, found in the Editor check (2026-12-03) | **A: fixed in this story** |

## As built

1. **Effects and signs:** `tools/blender/real_effects.py` renders:
   - `fire_flames_0` to `_7`: 798 × 676 px with one pivot. Each is an emission-only teardrop of tongues and licks, with noise sampled on a circle so frame 7 leads into frame 0. They are rendered with the Standard view transform, because AgX paled the orange.
   - `fire_smoke`: soft dark puffs.
   - `sign_sale` (0xB39668 boards with a painted coin) and `sign_locked` (0xA58F6C boards, a brass padlock and a steel shackle).

   Each is held to its old frame and anchor: frames within 1%, anchors within 0.001 units. The single `fire_flames` picture is deleted.
2. **The fire:** `Sim.View.Views.FireFlicker` picks the frame: `floor(t × 10) + (id mod 8) × 3`, plus one for a business (its key is its id negated), modulo 8. Fires whose ids are under 8 apart show different frames, and so do a house and a business of the same id; ids 8 apart share a start (8 frames). *(Corrected at the sprint's independent review, ADR 0199: the first rule, `|key mod 997| × 3`, put a house and a business of the same id in step.)* Reduced motion holds frame 0 and the smoke still. `MapPresenter` swaps the sprite each frame at the old 0.75 scale.
3. **The weather's textures:** `tools/blender/marks.py` draws:
   - `weather_rime`: a seamless 2-unit tile of hoar needles and glints, with a patchy bloom; 1,056 px at 528 a unit.
   - `weather_cloud`: a one-unit cloud shape, 512 px.

   Both load as quads. The rain's streak is 4 × 64 (was 4 × 32) and tapers at both ends; the splash ring is 32 px with its near half brighter. They are the same sprites and particle systems as before.
4. **The grades** (`ui.json` `weatherLook`):
   - **Heatwave:** multiply (1.0, 0.82, 0.6) at 0.25, no pale wash (was 0.2), haze 0.06 (was 0.34), saturation 0.9, brightness 1.08.
   - **Frost:** multiply (0.82, 0.88, 0.96) at 0.3, wash 0.04 (was 0.24), saturation 0.82 (was 0.68), brightness 1.02, rime 0.95 (was 0.55).
   - **Cloudy:** cloud shadows 0.3 (was 0.22).
   - **Unchanged:** sun, rain, heavy rain and storm.
5. **Reduced motion on the map:** `Sim.View.Views.MapPulse` holds each loop still at its resting look: the ready markers' bob, the selection ring's pulse (a steady 0.85), the guide arrow's bob and the placing ghost's breathing. Spec 008 §3.12 always promised a static marker.
6. **`SpriteSizeCheck`:** a recorded base counts as seen when only its frames are rendered (`fire_flames` for `_0` to `_7`). The size table gains the two `weather_` rows (the old textures' world sizes).

## Measured

Rendered sprites, calculated from `sprites.json` (w × h × 4/3), not measured on the phone: **262.1 MB**, from 254.3. Of that, the flames and smoke are +5.8 MB, the signs +0.2 MB and the weather textures +1.8 MB. Projected at the end of the redesign: about 267 MB (spec 033 keeps its icons at 256 px and adds at most 5.1 MB of frames; target 320). The phone's own count reads higher (ADR 0198).

`RenderStats` in a fresh session (Village bot town): no metric grew over 10% in any of the three views (all 1,342 draw calls and 49,300 triangles; village 658 and 23,840; farm 180 and 6,842).

**Editor check:**
- All seven weathers with the grades read from `ui.json`, plus frost and rain at the closest zoom.
- The fire by day, at the closest zoom and at night (21:00). It flickered through frames 3, 5, 6, 7, 0 across reads, and held `fire_flames_0` (with the smoke unmoved between captures) with reduced motion on.
- Both signs at the closest zoom.
- A festival day (Harvest Mela, the banyan square) with the fire burning.
- The markers and ring held still with reduced motion (marker height and ring opacity the same across four reads) and moved without it.

Set by script, because the bot town lacked them:
- the fire: a shut-building event effect on the Editor's copy, moved to the Township by `DebugNextEra`
- the padlock sign: a copy of the cattle yard's, which stands only before the Hamlet
- the festival

Other checks:
- `SpriteSizeCheck`: 0 problems.
- `SheetLayoutCheck`: 89 sheets, 0 problems.
- Saves restored identical.
- Captures in `docs/art/s33-282-*.png`.

## Known limits (told to the owner)

- At night the flames stay bright against the tinted map, as in the preview.
- Frame time on the phone is not re-read until the phase's build.

## Tests

| AC | Test |
| --- | --- |
| AC-1 | `Game.Editor.SpriteSizeCheck` |
| AC-36 (8 flame frames, smoke and signs at 8× within AC-1, one size and pivot, the old picture gone) | `EffectArtTests.EveryEffectIsRenderedAt8x` (a frame's pivot moved: caught) |
| AC-37 (8 frames at 10 a second, out of step; reduced motion frame 0) | `FireFlickerTests.LoopIsEightFramesAtTenOutOfStep` (5 a second: caught), `ReducedMotionHoldsFrameZero` (the hold removed: caught) |
| AC-38 (the rime and cloud rendered at their sizes) | `EffectArtTests.WeatherTexturesAreRendered` (the rime at 1,056 a unit: caught) |
| AC-39 (the approved grades within the loader's bounds) | `UiContentTests.WeatherLookIsTheApprovedOne` (heatwave haze put back to 0.34: caught) |
| Spec 008 §3.12 (static marker, ring, arrow and ghost with reduced motion) | `MapPulseTests.ReducedMotionHoldsStill` (the marker's hold removed: caught), `LoopsMove` |
| AC-9 | the golden replay tests (no sim, rule, balance or save change) |

## Consequences

- Every map sprite is now realistic. Only spec 033's UI icons and frames remain in the old art.
- The two stories' art is done; the phase build's tasks (F21.4) come next.
