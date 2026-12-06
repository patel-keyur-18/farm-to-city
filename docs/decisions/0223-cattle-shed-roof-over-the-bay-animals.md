# 0223. The cattle shed's roof is drawn over the animals lying in its bays

- **Date:** 2026-12-06
- **Status:** Accepted (the owner's bug report, 2026-12-06; the owner reviews the captures)
- **Spec:** 034 §3.4 (people and animals indoors), ADR 0211, ADR 0189 (the animals), ADR 0191 (the cattle yard)

## Context

In a storm, heavy rain, the heatwave's midday or a frost morning two of the herd lie in the shed's two open bays (ADR 0211). The shed is one picture, and the animals in the bays were drawn on top of all of it, so a buffalo and a cow sat in front of the roof and pillars and hid the left end of the shed. The owner's bug: the animals should be half inside and half outside, and the shed should be fully visible.

## Decision

1. **A second picture of the shed: `cattle_shed_front`**, only the tin roof and the three front pillars, rendered with the same camera as the whole shed (`real_farm.py` `model_shed("front")`, framed on `cattle_shed`'s bounds with `hold_frame`): 652 × 538 px, the same anchor, so it lies exactly on the whole shed. The bricks fall as they do in the whole shed (the same random sequence). Its pillars read slightly brighter than the whole shed's, because the roof's shade on them is not baked.
2. **Draw order.** The whole shed stays where it was. Animals in a bay are drawn above it (shed + 2 and + 4), and `ShedFront` is drawn above them (shed + 6), only while the shed is built. The animals' lower halves show through the open front and their heads and forelegs out past the pillars; the roof and pillars cover the rest.
3. **Animals outside the shed** keep their order, except one that would land between the shed and its front picture (the one lying in front of the shed's left end): it goes above the front picture, because it is nearer the camera than the pillar.
4. **Both sheds** (the cattle acre and the second shed on a field) get the front picture. It pops with the shed when the shed is finished, takes the day's tint, and goes with the second shed.
5. No sim or save change; the animals' places are unchanged.

## Checks

- In the Editor on the playtest Village town with a shed, a buffalo and a cow (scripted touch for the cards, the storm from the developer picker): the storm view and the fine-weather view captured (`docs/art/fix-shed-bays-storm.png`, `fix-shed-bays-storm-close.png`, `fix-shed-bays-day.png`); the first fine-weather capture showed the front-left pillar over the buffalo lying in front of the shed, which led to decision 3.
- `FarmArtTests.EveryFarmPictureIsRenderedAt8x` lists the new picture (now 40 + 12); `FarmArtTests.ShedFrontLiesExactlyOnTheShed` checks it shares the shed's canvas and anchor in the manifest and the size table (it failed when the pivot was changed, then passed).
- Rendering statistics (the same town as US-291's reading): draw calls 1,343 to 1,344; the front picture alone is +1 draw call, +1 sprite and about +160 triangles. About 0.3 MB more sprite memory (computed, ASTC 4×4).

## Consequences

- `docs/art/inventory.md` and the size table list the new picture (cattle yard 14).
- A person or prop standing at the shed's depth between its two pictures can be covered by the roof; none is placed there today.
