# 0289. US-324 plan check: shop-houses

- Date: 2026-12-23
- Status: Accepted (the owner, 2026-12-23, four gaps closed one per message, A each)
- Deciders: the owner; Claude
- Related: spec 037 §3.5, ADRs 0226, 0232, 0235

## Decision

1. **Fit-out:** your shop in a shop-house pays a third of its own-acre building (`shopFitOutShare`); equipment and starting money as usual. The tea stall's building is nothing.
2. **Moving a shop** (pitch or acre to a shop-house, or back to a pitch) keeps the same business: stars, books, cash, stock, worker and profitable seasons. The old building is sold at the closing share, the new fit-out paid from the business's cash then yours, and it is shut for its build hours. (Amends spec 037's "close-and-found".)
3. **Road front:** one of the acre's four sides is a district road, a laid lane, the highway or the village centre (its main street is the bazaar).
4. **House tax:** a shop-house is billed as three equal thirds, two flats and the shop; you pay the shop's bill whether it is yours, let or empty.

Smaller calls (Claude):

- A let shop's rent is set when its tenant comes, after that close's land value; at the lease's end you may raise it within the cap or keep it (a shopkeeper has no income test, so no lower or smaller choice).
- A flood's repair is half a season's shop rent (the flood's stock share) × its strength, taken off the next rent.
- A shop-house goes on a residential or commercial acre; a restaurant never goes in one (spec 037 names four kinds).
- A layout change from a shop-house needs its shop empty (no shop of yours, no tenant, no offer).

## Consequences

Save schema 39 gains the shop's state on the building and the business's house. New refusals `NotRoadFront` and `ShopThere`.
