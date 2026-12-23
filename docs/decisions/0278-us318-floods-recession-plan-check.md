# 0278. US-318 plan check: floods, the embankment and recession

- Status: Accepted
- Date: 2026-12-22
- Deciders: the owner (option A each, one question per message); Claude
- Related: spec 043 §3.3 and §10 G3, spec 027 (the event engine), ADRs 0226 §3.1, 0262 (stations' town share), 0270 (police and fire), 0275 (the plants' backup)

## Gaps closed (spec 043 §10, G15 to G19)

1. **G15 How far a flood reaches.** The low ground within **3 acres** of the river, not the hills or the forest. On the map this is about 28 farm acres you could buy, 6 of the 10 estate acres and the village's square; your inherited land stays dry. "Within one acre" would have reached only 4 buyable farm acres and the hill orchards.
2. **G16 The town's works on the plain.** The treatment and sewage plants stop for 2 days; the water tower and drains take over where they stand (ADR 0275). No repair bill. With the embankment they keep working. Schools, the clinic, the fire station and other public buildings are unharmed.
3. **G17 What a recession lowers.** Only what you sell: the trader's and the mandi's prices you get and what shoppers spend, 8%. Seeds, materials, wages, rent and loans stay.
4. **G18 The embankment.** The district builds it; your town pays **40%** (2,00,000) as for police and fire; upkeep 3,000 a season; ready in 4 days. One plot on the river bank; it protects all the low ground and is drawn as an earth bank. (The spec had the town pay all 5,00,000.)
5. **G19 How often.** A flood: **10%** each Monsoon morning (about one in 3 game years), rolled on its own, not through the majors' weights. The spec's 3% was about one in 9 years: an embankment nobody would need.

## Settled without a question

- **The roll.** The flood (Monsoon) and the recession (any season but the Monsoon's first day, about one in 3 game years: 2% a morning) are each rolled on their own at the day's live roll, under the engine's mercy rules (grace, cards waiting, one disaster at a time, one major a season, never while away).
- **Ground floor.** Households in a flat above the ground floor lose nothing; a one-family pucca house includes its ground floor and counts as ground floor.
- **Prepare halves each loss**, including the days shut and the plants' stop. **The embankment leaves a quarter** of each (with Prepare, an eighth).
- **Sown fields** lose 20% of the standing crop; insurance pays by spec 027's threshold, unchanged.
- **The stalls on the square** are on the plain, so they flood like any business.
- **Save schema 38** (the sprint's), hashed once used.
