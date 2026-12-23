# 0284. US-319 plan check: the hotel and tourism promotion

- Date: 2026-12-23
- Status: Accepted (the owner)
- Deciders: the owner; Claude
- Related: spec 043 §3.4 and §10 G4, G12; spec 017 (shops), spec 028 §3.7 (the restaurant), spec 039 §3.3 (the roads)

## Gaps closed

1. **What travellers spend besides a room.** Every traveller who stops (about 40 a real night, about 900 a game day, +60% with tourism promotion) **eats one meal and drinks one tea** in town. Your restaurant and tea stall share them with the village's and town's stalls by the shops' score, as they share townspeople, and capacity caps each. Tourism therefore helps before you own a hotel. (Not: only your hotel's guests spend.)
2. **How many choose the hotel.** **Each size fills about the same share of its rooms**, about 45% at 600 a night with an average head; a cheaper rate or more stars fill more, 900 less. So a bigger hotel earns more. Spec 043's own example (65% full) would have earned about 1,30,000 against its 20,000 to 60,000 target.
3. **A newcomer's food cart has a limit.** **At most 30 meals an hour** (the town dhaba 60, your kitchen 30), in `shops.json`; its tea and vegetable carts stay without one. Before, travellers left unmet demand, a meals cart opened and took all of it: in one test town a restaurant served 608 meals a season and lost 4,401 with travellers, 768 and +134 without. With the limit it serves about 1,000 and makes about 8,000. Amends ADR 0095's newcomer.

## Settled without a question

- Travellers stop from the Town, only while the main road is paved, times its bus factor by condition (1, 0.85, 0.7, 0.55).
- A guest night is one traveller's room for one of the 22 nights a game day stands for; a traveller not in your hotel sleeps at the dharamshala. Guests are among the 900: no one is counted twice.
- The hotel is one, on a commercial plot, a crewed business: sizes 8, 16 and 24 rooms with a head (hired, or you) and 4, 8 and 12 posts.
- Occupancy, the dharamshala's share and the building's cost are tuned by the economy model to the 20,000 to 60,000 target.
- Crowding: families within the square's reach lose 2 happiness points while tourism promotion runs.
