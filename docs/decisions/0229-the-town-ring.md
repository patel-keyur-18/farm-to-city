# 0229. The Town ring as built (US-301)

- Status: Accepted (US-301, Sprint 40; spec 036 §3.1, ADR 0226)
- Date: 2026-12-09
- Deciders: Claude, with the owner's approval of Preview 1 (2026-12-09)
- Related: ADR 0052 and 0125 (the first rings), ADR 0064 (layouts previewed first), ADR 0184 (the ground), ADR 0228 (money out of `Fixed`)
- GDD sections: Player journey and eras (the map grows by era)

## Context

The Town (spec 036) needs room: an industrial estate downstream and downwind of the village, new farmland, the highway through the map. The map grows from 24 × 18 to 32 × 24 acres, locked until the Town, as the Township's ring was (ADR 0125). Preview 1 (an artifact of the game's own renders) was approved with one change: the river looked distorted and unnatural.

## Decision

1. **The ring.** `map.json` is 32 × 24: tiles 0–431 keep their ids, the 336 new tiles follow (432–767, row order, `ringTwoFromId`); the 24 × 18 map stands at (4, 3), the 16 × 12 map at (8, 6); the canal and the district road's list moved with them. 62 parcels `opens: "town"`; `LandRules.Locked` closes them until the Town era (`TownshipRules.TownReached`, an era `town`; none exists before US-104, so the ring stays closed). Two terrains were added, `forest` (the tree belt) and `estate`; the bus stand and truck stop are places on village acres.
2. **The river.** Preview 1 drew the far bank inside the ring and left the valley's edge river north of it, with a stub in the east: two rivers. The old edge river (3 acres, north of the old map) lies exactly on the ring's north rows, so **the river now runs once, as ring acres, across the whole north** and on past the map's ends (`EdgeView` `riverInside`); the far bank beyond row 0 is the edge scenery, which already drew forest and fields there; the pool of the old map **tapers off** at columns 28 to 31 (3, 2, 1, 0 acres below the channel). The highway row moved with the map (row 20), so the edge road continues from it (`MapVm.HighwayRow`), paved like the highway inside.
3. **Saves.** Schema 29: a save before the ring holds 192 or 432 tiles; the rest, and their parcels, are padded from content, closed. The state hash now covers 768 tiles, so the pinned hashes of the schema 25–28 fixtures no longer match (their facts and round trips stand); the golden replays run on frozen content and do not move. Fixtures `schema29.ftc` and `schema29-town.ftc`.
4. **The camera** has three windows: the 16 × 12 map, the 24 × 18 map from the Township, the whole map from the Town; the furthest zoom-out stays 85% of the old window, so cost follows the window (measured +0.6%).
5. **Stand-ins.** The estate's wall (a field fence and hedge gate), the bus stand, the truck stop and the plot signs use pictures the game has; the real ones wait for US-300's memory gauge and the art budget (spec 036 §12).
6. **Meadow.** The ring's land for sale is drawn as meadow with its sign, as the Township ring's is (Preview 1 drew fields; flagged to the owner).

## Consequences

- Every old coordinate in tests moved (+4, +3 for the 24 × 18 frame, +8, +6 for the 16 × 12 map); `TownRingTests` pins the layout and the river.
- The scene holds 3,507 sprites against 2,276 before the ring (+54%); 1,433 are drawn against 1,379 (+4%) and draw calls rose 0.6%. The renderers off screen are not switched off; `RenderStats` now flags the total, and the next device build profiles the main thread (ADR 0230).
- US-302 gives the estate's acres their use, price and plots; US-104 adds the `town` era that opens the ring.
