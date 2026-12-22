# 0279. US-318 as built: floods, the embankment and recession

- Date: 2026-12-22
- Status: Accepted (the owner, 2026-12-22, with option B: half the stock)
- Deciders: Claude (as built); the owner (Preview 46)
- Related: spec 043 §3.3, ADR 0278 (plan check), spec 027 (the event engine), ADRs 0226 §3.1, 0275

## Context

ADR 0278 closed the gaps. This records what was built and what the measuring showed.

## Decision

- **A flood takes half a business's stock, not all of it** (the owner's pick at review; kiln bricks in the yard too). `events.json` `flood.stock` 0.50; Prepare and the embankment cut it further.
- `FloodRules`: the plain (3 acres from a river tile, not hill or forest), the embankment (a district build on the bank, tile 12, town's share 40%), the strike (ground-floor savings, business stock and shut hours, sown fields, the two river plants).
- The flood and the recession roll on their own in the day's live roll. Save schema 38 (`Township.Embankment`), hashed once used.
- **Recession odds 3% a morning, not 2%.** At 2% it came 0.23 a year (about every 4.3 years); ADR 0278 meant about one in 3. At 3% it measures 0.32 a year. A content value, so no rule changed.
- Screens: the flood and recession cards, the embankment's plot and sheet, the flood water over the low ground, the plain on the coverage overlay (teal), the Codex card *Water comes back* (the 40th), away rows.
- Art: the bank in two stages (being built, standing), one tile long so neighbours meet, and the plot's sign. Flood water reuses the river's picture, see-through.

## Measured (200 seeds)

- Floods 0.30 a year, recessions 0.32 a year.
- A tea stall on the square: a season's profit 1,821 coins (the small test town), a flood with no bank costs 16,097, behind the bank 6,811 (42%). No seed is richer for a flood.

## Against spec 043 §10

- "About a season's profit of one place": a shop still loses more, mostly its shut days. With all the stock lost the tea stall lost 17,229 and a kirana about 59,000; with half, 16,097 and about 41,000 (4 seeds).
- "With the embankment a quarter": savings and crops are cut to a quarter; a shop's shut time is cut to 12 hours, but trade is settled by the day, so it still loses one day of two. Net about 40%.

## Render

Against US-316: whole map and farm views under 10%; village triangles +12%, about 2% of it the bank's art, the rest the town's state (crop stages). Flood water adds about 27 draw calls while it stands (2 days).

## Consequences

- The Editor walk found four faults the tests had missed: the map drew the bank only during a protest, the segments ran across the river with gaps, the sheet had no picture and the card said *Safety* for a Utilities upkeep. All fixed; a map view test now covers the first.
