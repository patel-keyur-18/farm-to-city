# 0349. One big building of 16 flats on an acre, not two tall houses

- **Date:** 2026-12-28
- **Status:** Accepted (the owner, at Preview 72; every rule closed one per message)
- **Supersedes:** ADR 0341 §6 (two more floors on each house of flats)
- **Amends:** spec 047 §3.3, §3.4, §5 and its criteria; the GDD's building upgrades
- **Related:** ADR 0131 and 0235 (pucca, the tax per flat), 0342 (most fields stay), 0340 (art), spec 037 §3.3 (the move out)

## Context

Preview 72 showed ADR 0341's four-storey houses on the real map, two on an acre. The owner: "two buildings looks too much crowded", and asked for one big building with the same 16 families. Both were drawn and measured in the 2,338-person test town, with every acre raised:

| | Buildings cover, against today | The least seen of any one |
| --- | --- | --- |
| Two tall houses | about 45% more | 79% |
| One big building | about 15% more | 92% (as today) |

## Decision

1. **One building of four storeys and 16 flats** fills the acre: four flats a floor round one stair, one courtyard.
2. **The families move out during the work** and come back, as in every upgrade (spec 037 §3.3). Two houses can't become one block with everyone at home. Refused: they stay and nothing is lost.
3. **The price has the demolition in it:** 4,98,400 from two houses of flats, not 3,98,400. It earns 4.3% a season; a new acre with two houses earns about 3.8%.
4. **Any acre of yours where a house may stand:** 6,88,200 with one house of flats, 8,78,000 on an empty acre. Refused: only acres with two houses, which made the player build a house to pull it down.
5. **An acre with a shop-house is left as it is**, two storeys. A shop under the big building can come later.
6. **Builders** do the same on an acre where both houses are their own flats.

Worked out from these, for the owner to confirm with the spec's text: a kutcha house gives nothing back towards the price; the labour quarters are left out.

## Consequences

- An acre still holds 16 families, so ADR 0341's room for the City stands.
- A bigger step for the player than two more floors on one house: about 5 lakh, not 2, and some rent lost.
- One picture in place of two for each tall acre: fewer sprites to draw.
- The shop-house's two more floors (spec 047 AC-5) are dropped.
