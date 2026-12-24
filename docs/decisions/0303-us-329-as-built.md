# 0303. The tailor and the carpenter as built

- Status: Accepted (as built, 2026-12-24; waiting for the owner's review)
- Date: 2026-12-24
- Deciders: Keyur Patel
- Related: ADR 0302; spec 043 §3.8, spec 017; US-329; Preview 57

## Context

US-329 built the two shops on the sweet shop's rails.

## Decision

1. **Both are shops** (pitch, own acre or shop-house), with one grade, no newcomers, no khata, no supply or orders tab. Marketing works.
2. **Demand:** the town's from its households' money (the stitched share of clothing; 3% of income on household goods), the village's a set number of pieces a person. Sales are spread over the open hours so a few pieces a day are not lost to rounding.
3. **The tailor** buys a day's cloth from the shop's cash when the shelf runs short. **The carpenter** pays for timber as each piece is made.
4. **A new family** is marked as wanting furniture and orders at the first close its savings cover; its pieces join the next open hour's town demand (ADR 0302).
5. **On screen:** the card shows cloth on the shelf or timber a piece, and the families still saving. A tailor's piece is shown in whole coins with the stitching taking the rest, so the parts add up.
6. **The start list is ordered by era**, so kinds added later sit with their era (types are saved by index and go last in content).
7. **Save schema 40**, with US-326: the move-in pieces, the two kinds' counts and the household's wish, hashed once used.
8. **Art:** ten building pictures (acre, going up, three pitches each) and a cloth icon, `real_business.py` and `real_icons.py`.

## Consequences

- Balance is not tuned. A hired tailor or carpenter loses money until the town has households; the 4,000 to 12,000 target is checked at the sprint's end (`GateTests.Services`, 200 seeds).
- The game now has 86 icons and 21 business kinds.
