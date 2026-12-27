# 0341. Phase 4B plan check: the City half

- **Date:** 2026-12-27 (started)
- **Status:** Accepted (the owner, 2026-12-27: every gap closed one per message, the plan approved). **§3 superseded by ADR 0342 (about 2,500 people, not 5,000)**
- **Amends:** ADR 0226 (§3.7 apartment blocks and outgrowth villages, the City's day in §4, 4B's businesses in §9, 4B's outline and exit gate), ADR 0231 (traffic placed), ADR 0313 (the 20% rule at the City's day); the GDD's eras, businesses, identity, performance budget and roadmap
- **Related:** ADR 0226 (the two halves; 4B's outline), 0266 to 0269 (the Town gate and its day), 0231 (traffic), 0313 (the 20% rule at year 12), 0314 (the playtest runs beside 4B), 0335 (bigger city buildings), 0340 (the art budget, 240 MB)

## Measured before the first question (2026-12-27)

Bot towns on `main`'s rules, run past the Town in a throwaway program (not in the repository). Residents by day:

| Town | Seeds | Day 224 | Day 288 | Day 352 | Day 480 |
| --- | --- | --- | --- | --- | --- |
| `TownBot` as it is (stops developing at the Town) | 3 | 416 to 455 | 447 to 463 | 450 to 480 | 404 to 435 |
| With the water tower, plan widened on its own land only | 2 (seed 1 shown) | | 630 | 674 | |
| An active mayor: tower, treatment plant, all seven lanes, plan widened over every plot it may | 2 (seed 1 shown) | 448 | 557 | 719 | 1,068 |
| The active mayor, a family every 2 hours | 2 (seed 1 shown) | 501 | 665 | 856 | 1,202 |

- **The best town grows by about 3 people a day** (2.8 from day 320 to 480). At that pace, carried forward in a straight line, 1,500 people come at about day 635 and 3,000 at about day 1,170.
- **What holds growth back, found by changing one number at a time** (the active mayor, seed 1; residents on day 480 unless said):

  | Changed | Result |
  | --- | --- |
  | Nothing | 1,068 |
  | A family every 7 h (18 today), or a road at every plot, or both | 1,081 to 1,149: about 3 homes more a season in each |
  | Three times the district's daily building materials (2,000 bricks, 30 cement, 30 timber, 600 steel today) | 1,023 |
  | **Both: a family every 7 h and three times the materials** | **1,500 people on day 347**, 2,144 on day 480 |
  | The same, four builder upgrades a close and a road at every plot | 1,500 on day 330 |
  | Both growing with the town, from the Town only (×1 at 350 people, ×2 at 700, ×3 at 1,050) | **1,500 people on day 415 and day 393** (2 seeds), 1,988 and 2,321 on day 480. (A first run read about 1,000: the test program gave steel in the wrong unit, so no house could be raised to flats) |
  | The same, twice as steep (×2 at 500 people, ×3 at 650) | 1,500 on day 379 and day 349 |

- **So there are three limits, met in this order:** building materials and arriving families (either one alone changes nothing), then land: plots with a road and water. Land value (1.15 for flats) hardly matters: it stopped 2 to 18 of about 200 builders' houses.
- **The ordinary bot is stopped by land first:** 33 or 34 of its 48 or 49 planned plots lack a road, water or both, while families are turned away. With every lane built, 126 of the map's 324 farm acres outside the inherited land and the estate touch a road.
- `zoning.parcelsPerSeason` does nothing above 1 (`ZoningRules.Close` stops after one plot a season).
- These are single towns, not a balance run; the spec that sets the numbers measures them on 200 seeds.
- **Speed.** The simulation took about 5 ms for a game hour at 1,000 residents on the Mac (two runs at once), so about 0.4 s for 72 hours away. The phone at this size is not measured.

## Gaps

1. The City's gate: how many people, and the day it is aimed at
2. How the town grows: families coming, the builders' pace, plots with no road
3. The City's largest size (20,000 today), cohorts, the map's rings and the villages past its edge
4. The college, the hospital and the power plant: who builds and pays, what each does
5. Apartment blocks
6. The City's businesses: which are built, which wait
7. Shares
8. Trade with other cities, and specialisation
9. Districts and town identity
10. Traffic (US-328)
11. The villa, your children at college, and the smaller carried items (bigger halls and playgrounds, bills for drains and waste, local cement and timber, hill crops, solar and wind, US-333 to US-335)
12. 4B's exit gate, the 1,000-seed run, and the archetypes at year 12 (1.299, ADR 0313)
13. The specs, stories, points, sprints and the art shares (240 MB)

## Decisions

1. **The City's gate: 1,500 residents (the GDD said 3,000), aimed at about day 400** (gap 1, the owner, 2026-12-27; option B). A Township starts at about 80 people and a Town at 350, so about four times more each step; Township to Town takes about 135 days and Town to City about 140. The town must gain about 7 people a day after the Town, a bit over twice today's best. The college, the hospital and the power plant stay in the gate. The City grows on past 1,500.
2. **Families and building materials grow with the town, by themselves** (gap 2, the owner, 2026-12-27; option A). From the Town on, families come more often and the district sends more bricks, cement, timber and steel a day as the residents grow; the eras before keep today's numbers. Your kiln's bricks still come on top, and pull (approval and reputation) still speeds or slows arrivals. The Town page gains one line saying what holds growth back now (families, materials, or no plot with a road and water). The formula is set in its spec, from a start of about: a family every 12 h and 3,000 bricks a day at 500 people, every 6 h and 6,000 at 1,000. These start figures reach the target in the measurements above. The land limit is closed with gap 5.
3. *(Superseded by ADR 0342 the same day: about 2,500 people, so that most fields stay.)* **The City grows to about 5,000 people, and every one of them is real** (gap 3, the owner, 2026-12-27; option B; the GDD said 20,000). No statistical cohorts for new people (US-160 as planned is dropped; the old village's cohort stays), no new map ring and no villages past the edge: about 1,600 families at 14 an acre need about 115 of today's 324 farm acres. 4B's exit test becomes 5,000 people at 60 fps on the iPhone 13 and 72 hours away caught up in 2 seconds.
   - **The risk:** the simulation slows faster than the town grows. One test town took 2.8 ms a game hour at 1,270 residents, 7.4 at 1,906 and 17.7 at 2,538 (the Mac, the bot's own play included): 72 hours away is about 1.3 s at 2,538, and about 5 s at 5,000 if it goes on the same way. A Must story early in 4B finds and mends the cause. If it can't be held to 2 seconds, the number comes back to the owner.
   - **More names** (the owner's wish the same day): many more real-world names, so that a person's name does not repeat too much. Today there are 20 men's and 20 women's first names and no family names (`people.json`), so in a town of 450 about 11 people share each name. How: decision 4.
4. **Names: about 300 men's and 300 women's first names and about 150 family names, all real Indian names from many regions** (the owner, 2026-12-27; option B). No two people living in the town share a full name.
   - A household shares its family name; a bride takes her husband's when she moves in (ADR 0070). People already in a town keep their first names and get a family name at load (of two alike in one family, the younger gets a new first name: spec 048 N2); the founder's, the wife's and the children's chosen names stay.
   - Cards, letters and lists show the full name; small spaces the first name. Previewed before any UI code.
   - A family name never decides a job, income, trait or place, and is never tied to a caste in any text; widely shared names only, and no famous person's full name.
5. **The district builds the college, the hospital and the power plant for a share from the town** (gap 4, the owner, 2026-12-27; option A), as the secondary school, police and fire station (ADRs 0262, 0270): the treasury's or your gift, borrowing allowed, the district pays the staff, the town pays the upkeep. The college trains local teachers, doctors and engineers; the hospital treats far more than the clinic; the power plant feeds the City's larger businesses. Prices are set in their spec on 200 seeds. A first guess is a 40% share of 20, 25 and 30 lakh, 30 lakh in all: two fast-growing test towns held 30 to 40 lakh at 1,500 people and saved about 1 lakh a season.
6. **Two more floors on today's flats: four storeys, 8 flats a house, 16 families an acre** (gap 5, the owner, 2026-12-27; option B). It replaces ADR 0226 §3.7's apartment blocks. The sitting families stay; you raise your houses and builders raise theirs; it opens with the Town and needs water, drains and electricity. 1,600 homes then need about 100 acres; with every lane built, 124 acres in the plan touch a road. The look is previewed first, because a taller house hides more of the map behind it. Decision 3's 14 families an acre becomes 16.
7. **Four big City businesses: the textile mill, the mall, the IT firm and the export house** (gap 6, the owner, 2026-12-27; option A).
   - The textile mill comes with cotton as a new crop: cotton to cloth, bought by the tailor, the shops and other cities. The mall is owned by you and let shop by shop. The IT firm hires college graduates. The export house sells cloth, rice, oil and packed food to other cities (gap 8).
   - They must be large employers: every business of today at full size gives about 120 jobs, against about 750 working-age adults at 1,500 people. First guesses: 50 to 100, 40 and 40 jobs; the sizes grow with the City and are set in the specs.
   - After launch, not in 4B: the furniture factory (the carpenter covers it), the bank, the hospital chain (the private clinic), the logistics hub (the truck company), franchises and loyalty schemes. The GDD's City row follows.
8. **A small, simple share market** (gap 7, the owner, 2026-12-27; option A): about six made-up regional companies, a price once a day, a dividend each season from some. Prices follow the game's own events (a poor Monsoon, a recession), each with a *Why?*. Never bought with borrowed money. On average a little better than the savings deposit, and no money loop (tested). The lesson is spreading your money.
9. **Season contracts with three made-up cities** (gap 8, the owner, 2026-12-27; option A), through the export house. A city offers a fixed amount a season for a year at a price agreed at signing; one or two offers a close, each showing what you made last season. Kept, its trust and its next offers grow; short, you pay the difference and trust falls. A contract runs while you're away. What each city wants differs, so the trust you build becomes the City's speciality.
10. **The City earns an identity; there are no districts** (gap 9, the owner, 2026-12-27; option A). At the end of each year the game reads what the town really did and gives it one title (cloth, farm, learning, green, trade are first ideas), shown under its name, with one small bonus and a *Why?* that says what earned it and how near the next is. It can change. Districts leave the design: land use, the buffer rule and town-wide taxes already do their work.
11. **Simple traffic on the six named roads** (gap 10, the owner, 2026-12-27; option A; US-328): each road is clear, busy or jammed by the people and businesses along it. A jam costs trucks more and slows buses; more buses or widening the road to an avenue clears it. One word and one reason on the road's sheet; never a sudden change, never while you're away.
12. **Public buildings are enlarged where they stand, and only two of the smaller items come in** (gap 11, the owner, 2026-12-27; option A).
    - **Enlarging** (a Must; needed for 5,000 people as decided here, for 2,500 since ADR 0342, in at most two steps): the clinic serves 400 people today, the community hall 600, the police station 800, the water treatment and sewage plants 1,500, the secondary school 120 pupils and the playground 150 children. Each grows in steps on its own plot; no second buildings (ADR 0334).
    - **In:** your own children at the college, who can come home a doctor, teacher or engineer; the power plant is a solar park.
    - **After launch:** the villa, local cement and timber works, more hill crops, town bills for drains and waste, and US-333 to US-335 (tractor hire as a business, owning a cold store, sharecropping, breed improvement, pensions, town-wide strikes). By the same rule, the other lines older specs left to 4B: selling a flat (spec 038), outside factories that may leave (042), wind and waste power (042), resorts, contract farming, climate change and trade-union politics (043), intercity buses (F17.2).
    - **Placed:** cotton ginning is part of the textile mill (spec 050); the college, hospital and solar park join the rival chair's plan (spec 041) in spec 049.
13. **4B's exit gate** (gap 12, the owner, 2026-12-27; option A for the playtest).
    - **The owner's playtest is 4 weeks** on a Release build, from a saved town about two weeks before the City, so a full game year (16 days) of contracts and one title are seen. It has no sprint number; Phase 5 starts beside it (as ADR 0314).
    - 5,000 people (2,500 since ADR 0342) at 60 fps on the iPhone 13 (ADR 0094's limits), 72 hours away in under 2 seconds, memory within ADR 0340.
    - The bots reach the City at a median of about day 400, never stuck.
    - ADR 0016's 20% rule holds at the City's day too (1.299 at year 12 today, ADR 0313), and no money loop, on 1,000 seeds.

## The plan (gap 13, approved by the owner, 2026-12-27)

126 points, 123 of them after Sprint 52. At most 2 specs a sprint, each approved a sprint before its code.

| Spec | Covers | Written in |
| --- | --- | --- |
| 047 Growing to a City | speed at 5,000, families and materials by the town's size, four storeys, enlarging | S52 |
| 048 Names | first and family names | S52 |
| 049 The City's gate | the college, the hospital, the solar park, your children at college, the unlock | S53 |
| 050 Cotton and the textile mill | the crop, the mill | S54 |
| 051 The mall and the IT firm | | S54 |
| 052 The export house and season contracts | | S55 |
| 053 Shares, the City's title and traffic | | S56 |

| Sprint | Stories (points) | Total |
| --- | --- | --- |
| S52 | US-340 pictures (3), done | 3 |
| S53 | US-343 speed at 5,000 people (5) · US-344 families and materials grow with the town, and the line that says what holds growth back (5) · US-347 names (5) | 15 |
| S54 | US-345 two more floors (8) · US-346 public buildings enlarged (8) · US-350 the solar park (5) | 21 |
| S55 | US-348 the college (8) · US-349 the hospital (5) · US-351 your children at college (3, Should) · US-338 the City unlock (5, was 3) | 21 |
| S56 | US-352 cotton (3) · US-353 the textile mill (8) · US-354 the mall (8) | 19 |
| S57 | US-355 the IT firm (5) · US-356 the export house (5) · US-168 season contracts (5) · US-328 traffic (5, was 3; Should) | 20 |
| S58 | US-357 shares (5, Should) · US-165 the City's title (3, Should) · US-358 exploit checks and balance (8) · US-359 the Editor check, the playtest town and the builds (5) | 21 |
| beside Phase 5 | US-360 the City playtest (3) · US-361 tune and decide the gate (3) | 6 |

- US-160 (cohorts) is withdrawn; US-343 takes its place.
- US-358 begins by splitting the 1,000-seed run into parts that fit CI: a job stops after 350 minutes, and 200 seeds to year 8 already take about 5 hours in four jobs.
- **Cut first if 4B runs over:** US-357, US-328, US-165, US-351, in that order. The rest is never cut.
- **Art shares** of ADR 0340's 240 MB: floors 15, enlarged buildings 40, the gate's three buildings 40, the four businesses 80, avenues 10, kept back 55.
