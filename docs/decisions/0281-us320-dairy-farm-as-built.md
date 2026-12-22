# 0281. US-320 as built: the dairy farm

- Date: 2026-12-22
- Status: Accepted (the owner, 2026-12-22)
- Deciders: Claude (as built); the owner (Preview 47)
- Related: spec 043 §3.5, ADR 0280 (plan check), spec 038 §3.1 (crews)

## Decision

- `dairy_farm` is a crewed business (herdsman and 1 to 3 milkers) on an agricultural field, 1 to 3 sheds of 8. `DairyFarmRules` and `DairyFarmState` (the sheds' animals and the last morning); save schema 38, hashed once a farm exists. `FoundBusiness` and `EnlargeBusiness` carry the animal (new command tags `FoundDairy`, `EnlargeDairy`).
- The farm's morning runs with the milking: the season's vet, the day's feed from the farm's cash, dung sold, then the milk goes to your tea stall, dairy and plant after your herd's, the rest to the co-op.
- With nobody hired, or the crew unpaid, nothing moves: no feed, no milk. A flood or fire stops sales but the animals still eat.
- Animals are kept at cost on the farm's books; closing sells them at their sell share, a buyer takes them at book.
- Screens as Preview 47: research with a row for each herd, the plan, the founding card, the farm's day, *Add a shed*, every number with a *Why?*. Art: one, two or three open sheds with cattle (six pictures).

## Measured

- Hired herdsman, today's prices, 16 seeds (the farm has no chance in it): 8 cows 52,482 a season (payback 13.3), 8 buffaloes 35,462 (25.4), 24 cows 2,17,447 (9.7).
- Buffaloes pay back slower than ADR 0280's 12 to 20 seasons. Not changed: the research sheet shows it and the player chooses.
- Building and closing at once loses 1,60,000 of net worth: no money loop.

## Render

The farm's picture is 76 triangles. Triangle counts are up 12 to 32% on the last reading with draw calls and sprites flat: the town's crops at a later season.
