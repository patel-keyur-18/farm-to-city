# 0225. A business's worker stays at their own business and never takes up a hoe

- **Date:** 2026-12-06
- **Status:** Accepted (the owner's bug report, 2026-12-06; the owner reviews the capture)
- **Spec:** 016 AC-16 (a business's people), 017 §3.4 (the square's pitches), 015 (workers)

## Context

The owner saw the people working your tea stall, sweet shop and vegetable stall behave like farm hands: they swung a hoe, and each walked between the three stalls instead of keeping to one.

## Root cause

Two gaps in the presenter (`MapPresenter`), none in the sim. The sim already puts each worker on exactly one business (`MapView.AddWorker`, `Patrol = [the business's tile]`).

1. **Juggling.** The stalls share the square's tile. `WorkPoint(tile)` called `PitchWork(tile)`, which chose a **random one of your pitches** each time a worker picked a new spot (every 4 to 8 seconds), so a stall's worker walked to another stall's counter.
2. **Hoeing.** The hoe pose was switched off only for tiles in `_businessTiles`, and a shop on a pitch is deliberately not in it (it is drawn with the square). So a stall's worker got the hand's stoop frames at the counter.

## Decision

1. `PersonVm.Business` carries the business a `Worker` person belongs to (0 for everyone else); the presenter keeps it on the person's view.
2. `PitchWork(tile, business)` returns the counter of **that business's own pitch**. Only the founder, who has no business of his own on the map, still gets one of yours at random.
3. The hoe frames are used only when `Business == 0` (and, as before, off any business acre), so no worker of any business hoes.
4. Nothing else changes: farm hands, labourers, the founder and the family move as before. No sim, content or save change; no new picture.

## Checks

- `BusinessViewTests.WorkerOnMap` now asserts the worker's `Business` is the business's id and the founder's is 0.
- Editor, on the playtest Village town with a tea stall, a vegetable stall and a sweet shop on pitches 1 to 3, each with a townsperson hired, read by scripted sampling for 48 s: each worker held one counter spot (three different ones) and no worker's sprite was a `_work` (hoe) frame (`docs/art/fix-stall-workers.png`).
- Not unit-testable: the presenter is Unity code.

## Consequences

- A stall's worker stands at their counter facing the camera or away, as the founder does at his own shop. The mill's and other acre businesses' workers still stroll between three spots in the yard, as before.
