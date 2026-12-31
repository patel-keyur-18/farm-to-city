# 0384. The furthest zoom shows about six acres

- **Date:** 2026-12-31
- **Status:** Accepted (the owner, 2026-12-31, with a screenshot: "Far away zoom I dont want to cover whole map, that is fine. attached screenshot, that much faraway zoom is good enough")
- **Related:** spec 032 §3.4 (amended); ADR 0125 (the old cap), 0380 (choosing a watchman's post); US-369

## Context

The map could be zoomed out to about 13.5 acres across the iPhone's screen. The owner's screenshot shows 6.1 (an acre is 414 of its 2,532 pixels) and is as far as they want to go. Zooming in is fine as it is.

## Decision

1. `camera.furthestAcresAcross` in `content/ui.json` is 6.1 (4 to 16, never closer than the default view). It holds in every town, on the plain map and on the overlays.
2. **While you choose a place on the map** (a hut, a house, a business, a shed, a watchman's post) you may still zoom out as far as before. The page for a watchman's post shows the homes a kilometre around it, which is about 15 acres each way. When you have chosen, or go back, the view returns inside the furthest zoom.

## Consequences

- A town saved further out opens at the furthest zoom. No save change.
- Fewer pictures are drawn at once, so the map's most crowded view is lighter on the phone.
- An overlay (land value, coverage, pollution) shows about six acres at a time; the rest is seen by dragging the map.
