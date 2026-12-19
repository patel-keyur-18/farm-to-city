# 0246. US-309 the highway junction as built

- Status: Accepted (owner approval of the story pending; Preview 31 approved 2026-12-17)
- Date: 2026-12-17
- Deciders: Claude; the owner (Preview 31)
- Related: spec 040 §3.5, ADRs 0226, 0242, 0245

## Context

Spec 040 §3.5 (US-309): the Town's first big work, paid for by a bond (US-166), brings the `highway` price tier (0.50 a kg) to the trader.

## Decision

- **Rules** (`HighwayRules`): offered only in the Town era and with the main road (road 0) built and paved (`RejectReason.MainRoadNotPaved`); the council's share is 30% (3,60,000, ADR 0245), commissioned like any utility (`CommissionWorks`) with *How to pay* rows (share, loan, bond, gift); 8 days to build as a job; `HighwayOpened` when done.
- **The tier:** `RoadRules.TransportPerKg` uses the highway tier once the junction is built, still times the main road's condition. Its saving shows as the *Gain* row (last season's earnings through the road, scaled to the new price).
- **Terminal fees:** 12,000 a season at year-zero prices (indexed), posted at the close from Cash to the new account `TerminalFees` (4657). The treasury counts them as its own income, so the borrowing limit and the rating read them.
- **State:** `PoliticsState` inside `TownshipState` (hashed only once used) holds the junction's status, job and cost. Save schema 35 (Sprint 44's state only; the poll, chair and bond lots join it in US-163 and US-164). The schema 35 fixtures are written at the sprint's end, once the whole state is in.
- **Screens:** the council hall's section, a *Highway junction* row on the main road's last acre (`highway_terminal`) and the junction's own acre (`highway_gantry`), the sheet (cost, carting before and after, gain, fees, status, earned), the confirm card, the away row, the trader's *Why?* line (`why.price.highway`), one *Why?* for the sheet. Two pictures (1.1 MB computed of the 25 MB budget), drawn as full-rect quads (a tight mesh of the gantry's lattice cost +5.5% triangles).
- **Bug found by the replays:** the tier line read the road's content before checking the road was built, which threw in the frozen golden content (no township). It now returns early.

## Consequences

- `HighwayTests` (5), `HighwayViewTests` (4), two sheets added to the *Why?* coverage.
- Editor by scripted touch (`docs/art/s44-309-*.png`): `SheetLayoutCheck` 134 sheets clean; render statistics unchanged within 10% (village, farm and all-map readings).
- `SchemaHasFixture` fails until the sprint's end by design (schema 35 fixtures).
- Not in this story: expressways; trucks using the terminal as a stop (spec 039).
