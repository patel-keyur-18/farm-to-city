# 0285. US-319 as built: the hotel and tourism promotion

- Date: 2026-12-23
- Status: Accepted (the owner, 2026-12-23)
- Deciders: Claude (as built); the owner (Preview 49)
- Related: spec 043 §3.4, ADR 0284 (plan check), spec 017 (shops and newcomers), spec 028 §3.7 (the restaurant), spec 039 (the roads)

## Decision

- `hotel`, last in `businesses.json`: one, on a commercial plot, a crewed business of 8, 16 or 24 rooms (5, 9 or 13 posts), a hired head or you, a manager allowed. Checkout (12:00) pays last night's rooms and buys their linen, water and power. State (`HotelState`, save schema 38, hashed once a hotel exists): yesterday's nights and takings, this season's nights.
- Travellers (`TravellerRules`): about 40 a real night (912 a game day) from the Town while the main road is paved, times its bus factor, +60% under tourism promotion. Each eats one meal and drinks one tea, shared by the shops' score.
- Tourism promotion is the seventh policy (8,000 a season, indexed): +60% travellers; homes within 500 m of the square lose 2 happiness points. Its sheet shows what it brings and what it costs.
- `SetClinicFee` (ADR 0283) is now `SetFeePreset`: the clinic's fee and the hotel's rate.
- A newcomer's food cart cooks at most 30 meals an hour (ADR 0284 gap 3).

## Measured (16 seeds, a normal season, events cleared)

A season's profit, median: 8 rooms 53,000 (payback 6.8 seasons), 16 rooms 1,44,200 (4.6), 24 rooms 2,36,570 (4.0). A new hotel at 2½ stars plans less (about 37,000 for 8 rooms). Building and closing at once loses 1,44,000: no money loop.

**Watch:** in a town with only the hotel, one breakdown day takes most of an 8-room season (9,320). The engine puts every business event on the only business there is. Checked again in the sprint's 200-seed pass.

## Found in the Editor and fixed

- An open hotel read "Closed now · opens at 6:00" after checkout.
- The founding cards of the hotel, the clinic and the dairy farm lacked the "Ready in N days" line their previews showed.
- "Your towns" showed a missing string for the Town era.
- A worker about to leave lost the warning: their skill and traits wrote over it (all businesses, since ADR 0082).
- The hotel's and dairy farm's cost read "Building and machine".

## Render and layout

Hotel pictures: three sizes and each being built. The hotel costs no measurable triangles (18,099 with it, 18,146 without, the village view). The readings' rise over US-317 (+40 to +88% triangles, draw calls +5%) is the test town's crops and season. `SheetLayoutCheck`: 116 sheets at 80, 100 and 125% of text size, no problems; the hotel's research, plan, today, books and settings and the policies sheet checked one by one (the crawl opens three of a kind, so it never reaches the hotel's own), with its *Why?*, founding, enact and add-rooms cards. The founding card scrolls 9 px at 125%.

**Correction:** the first pass recorded 80% as checked; the tap had missed and it ran at normal size. It was rerun.

## Second Editor pass (by touch)

The no-road and no-hotelier warnings, *Hire* to the board, the dear rate chosen, tourism enacted and repealed, rooms added twice (16 and 24 on the map), and the building-site picture. One fix: with no road the sheets read "about 0"; now "0 a day" and "0".
