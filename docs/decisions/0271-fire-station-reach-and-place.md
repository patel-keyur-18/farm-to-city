# ADR 0271: the fire station reaches 1,500 m and stands east of the village

Date: 2026-12-22. Status: accepted (owner). Amends spec 043 §3.1 (G1's 1,000 m) and Preview 42's placement.

## Context

Preview 42 put the fire station by the highway (tile 402), chosen by look and never measured. Built, it covered none of the home farm's buildings and 8 of
the village's 17 places. An acre is 100 m and distance is counted along rows and columns; no free public acre within 1,000 m covers both the village and the farm.

## Options

- A: reach 1,500 m, as the police station's, on the empty scrub acre east of the village (tile 301).
- B: keep 1,000 m and move there: the village only.
- C: leave it by the highway.

## Decision

A. At 1,500 m from tile 301 every village place and every home acre is in reach. The police station (tile 340) covers 9 of the 10 home acres.

## Consequences

- `town.json` fire `reach` 1500; `map.json` `fire_plot` at tile 301 (village terrain, parcel `ring_centre`); tile 402 is scrub again.
- A measure for later plots: check what a plot's reach covers before previewing it.
