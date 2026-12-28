# 0350. US-345 the big building as built

- **Date:** 2026-12-28
- **Status:** Accepted with the story (the owner approved Preview 76 before the code)
- **Related:** ADR 0349 (the decision), 0235 (rents after a divide), 0344 (growth); US-299 (taps on tall pictures); spec 047 §3.3, §3.4

## As built

1. **One command, `PutUpBigBuilding(tile, financing)`,** for an acre with two houses, one or none; its own refusals (`ShopStands`, `StoreysStay`, `HouseForSale`, `WorksUnderWay`, `LandValueLow`, `NoTownWater`, `NoDrains`, `NoElectricity`). The older house commands refuse its layout. The command accepts a home loan for part of it, but no page offers one (the owner, 2026-12-28, ADR 0354).
2. **The price is worked out, not written:** the whole building (`big_building` in the construction kinds) less a new pucca house's materials and masons for each pucca house there, plus 50 mason-days a house taken down.
3. **`floorRent`** (1, 1.08, 1, 0.95) replaces `firstFloorPremium`. A flat's floor is asked of its building (`FlatRules.Floor`), since flat 3 is upstairs in a house and on the ground in a big building.
4. **The books:** the old houses' accumulated wear is written off against their cost, and the building starts on what was left of them and what it cost.
5. **Builders** put them up from the works a close leaves after their kutcha homes, one for every 8 families waiting.
6. **On the map** the building stands in the acre's middle; while it goes up its own site picture stands there and the second house is gone. Of 16 families the ground floor's four are seen in the courtyard. **Every house's picture is now its tap area,** so a tall one is tapped on its roof and a low one in front of it still wins.
7. **The away card says it in one line,** not one for each of 8 or 16 families; a builder's tenants coming home are no longer listed.
8. **Save schema 43** (`Cleared` and `Reused` on a build). Two pictures, about 1.3 computed MB.

## Measured

| | Before | With big buildings |
| --- | --- | --- |
| 1,500 people, a developing mayor (4 seeds) | day 401 | day 388 |
| Farm acres with a house at the largest | 28 to 30% | 16 to 17% |
| Families that left in 14 days in the 2,338-person town, 8 being built at once | 16 | 16 |
| Draw calls at the whole-map view, 91 acres raised | 1,770 | 1,529 |

- **The city bot had no drains,** so its builders were never allowed one; it builds them now. A town without drains keeps its two-storey flats and takes about twice the land: the lesson the feature is for.
- On an acre whose land value and services stand still it earns 4.3 to 5.0% a season, better than a new acre with two houses (3.8%).
- **Growing upward crowds the public buildings.** A town with every service now has about 1,000 people on day 360, not 670, and its hall and playground have room for 52 to 63% of them. That costs 4 to 6 points of happiness, all of it crowding: with room for everyone those towns are the happier ones in each of 4 pairs. US-346 (enlarging) is the answer, in the same sprint; until then `GateTests.Services` compares towns with room on both sides.
