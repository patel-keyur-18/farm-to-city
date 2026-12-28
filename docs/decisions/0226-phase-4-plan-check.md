# 0226. Phase 4 plan check: two halves with a Town gate, nine Town specs in 1-week sprints, density before sprawl, land uses and an industrial estate, roads you petition for and maintain, elections you can lose, a narrow opening in the wall, and the Town gate

- Status: Accepted (owner, 2026-12-09: fifteen gaps decided one at a time, the plan approved the same day)
- Date: 2026-12-09
- Deciders: Keyur Patel
- Amended by: ADR 0230 (4A's art budget), 0340 (4B's), 0231 (traffic moves to 4B), **0341 and 0342 (4B planned: about 2,500 people, no cohorts, no apartment blocks, no districts)**
- Amends: ADR 0019 (rolling-wave specs: the cadence below replaces "all of a phase's specs in its first sprint"); ADR 0057 and ADR 0107 §1 (2-week sprints; Phase 4 returns to ADR 0025's 1-week sprints); ADR 0107 §5 (the Town and City pace); ADR 0108 (the wall between the wallets, opened narrowly); ADR 0122 (zoning: land uses, the boundary, industrial zones); ADR 0131 (the pucca house holds four families); ADR 0136 §3 and ADR 0222 §3 (the third shed and the carried backlog placed); spec 014 (the employment rate becomes *Jobs in town*); the GDD's eras table, *Player journey and eras*, *Businesses*, *City building*, *Governance and public finance*, *Events* and *Roadmap*
- Superseded in part by: none. ADR 0227 (elections can be lost) is decided alongside and supersedes ADR 0004
- Related: ADR 0016 (the balance rule), 0025 (sprints), 0052 (the map grows by era), 0064 (map layouts previewed), 0094 (frame time), 0106, 0171 and 0222 (phases closed), 0107 (the Phase 3 plan check this one follows), 0116 (the link road's share), 0120 (the Township's pace), 0143 (a guard around each system), 0180 (the realistic art), 0198 (the sprite memory gap)
- GDD sections: as amended above

## Context

Phase 3.5 closed on 2026-12-06 (ADR 0222) and the owner gave the word to plan Phase 4 on 2026-12-09. Before any Phase 4 spec or code, the Phase 4 scope was checked against the GDD, every ADR and spec that promises something "for Phase 4" or "backlog", and the code on `main` after PR #51. As it stood:

- Phase 4's feature files (F17.1–F17.3, F18.1–F18.5, US-104) held 10 stories at 46 points, every one "From the spec".
- About 45 "Phase 4" promises sat in ADR 0107 §13–§15, specs 012–035 and the feature files' "Not in Phase 3" lines, most with no story.
- The map is 24 × 18 acres (432), homes go 2 an acre, builders take 1 acre a season, a household is about 5 people, the old village is a cohort of 30 households (`content/township.json`). The Town era runs from 500 to 3,000 people and the City to 20,000.
- The Township is reached at a median of day 101 with credit and day 134 saving (ADR 0120); the GDD said the City takes 4–6 months.
- Spec 014's employment rate divides town jobs by every adult aged 18–59; the Town gate asks 85%, yet the GDD lists industry among the Town's *new* systems.
- `Fixed` is Q32.32 (`sim/Sim.Core/Maths/Fixed.cs`): money in hundredths converted to it throws above about 2.1 crore coins, and a system that throws is skipped (ADR 0143). F21.4's backlog had found it in `Hub.Band` and `AdvisorWatch.Holds`.
- `SpriteBank` loads each picture when first shown and keeps it. With all 581 pictures loaded the phone's app used 1,119 MB (ADR 0198); Xcode's memory gauge was never read.
- Cotton is not a crop (`content/crops.json`).
- Carried: the F21.4 backlog, who works the plough and the tractor (spec 032 §3.9), the memory gauge, every phase's part B (ADR 0222 §3).

Fifteen gaps came out of it, each closed with the owner one per message.

## Decisions

1. **Two halves with a Town gate (G1).** Phase 4 runs as **4A Town** and **4B City** under the one milestone `Phase 4 · Town & City`. 4A builds the Town era and ends with its own playtest gate (§15). 4B's specs are written in 4B's first sprint, using 4A's measured population, frame time and memory, and 4B ends with the "20,000 at 60 fps" gate.

2. **1-week sprints, 2 specs each (G2).** From Phase 4 on, sprints are 1 week (ADR 0025), each with at most 2 specs to review, each spec approved a sprint before its code (as ADR 0057 and 0107 §1 did, but in 1-week sprints). This replaces ADR 0019's "all of a phase's specs in its first sprint" as the standing rule; CLAUDE.md says so. About 20–25 points a sprint.

3. **Density before sprawl, farmland between (G3).**
   1. **Build up.** The pucca house is two storeys with **2 families a floor and a shared terrace**: 4 families a house, 8 an acre at 2 houses an acre (today 2). Each floor's rent follows realistic rents; **the first floor carries a small premium** (light, air, less dust, and safety from Phase 4's river floods, which harm the ground floor's goods only), its own row in the rent's *Why?*; the number is content, set in spec 037.
   2. **Builders add a floor before they take a new acre**, where land value and utilities allow. **You keep control:** you can always build a house (or, in 4B, an apartment block) on a new acre of your own.
   3. **Farmland stays agricultural.** Every field is the agricultural zone; homes go only on residential acres inside a **town boundary**; changing an acre's use costs a **change-of-land-use fee** to the treasury (India's CLU charge). The boundary widens only by your choice.
   4. **Shop-houses** (Should): a shop below and a family above, on the bazaar road.
   5. **Farmland that pays** (Should): a bigger town buys more vegetables and milk, supermarket orders grow with the town, and local prices follow demand and supply (ADR 0013, checked to scale in spec 037); the land value *Why?* shows a field's crop income beside its building value.
   6. **The map grows a ring at the Town unlock** (24 × 18 to about 32 × 24, 768 acres; tile ids unchanged; the layout previewed first, ADR 0064), and more rings for the City in 4B.
   7. **4B:** apartment blocks of 3–4 storeys, one to an acre, for 12–16 families; outgrowth villages past the map's edge counted in the City's population (the census's urban agglomeration). 4,000 City households at 12–16 a block need about 250–330 acres: 4B sizes the rings and the outgrowths from 4A's numbers.

4. **The pace (G4).** The **Town at a median of day 150–180 with credit** (about 30 weeks saving) and the **City at day 250–300** (game year 16–19). The GDD's span of play becomes "about 8–10 months". ADR 0107 §5's Town and City figures are superseded. A miss comes to the owner with its numbers.

5. **Jobs in town (G5).** Spec 014's employment rate becomes **Jobs in town = town jobs ÷ the labour force**: adults 18–59 who seek work (not students, not those keeping the home by choice, not the retired). The Town's bar stays **85%**; outside day labour is not a job here. To give the jobs, **small agro-processing opens at the Township** (a rice and oil mill: paddy to rice and bran, mustard to oil and cake), and so does the **construction firm** (§9), each employing 5–20 people from crops and work the town already has. Big industry (the food plant) stays with the Town.

6. **The rest of the Town gate (G6).**
   1. **Population 500 counts every resident:** your people and family, the old village's cohort and builders' households. The household gates (the Village's 5, the Township's 15) stay your own.
   2. **The secondary school is built like the clinic:** the district builds it for a council share (the treasury's, or your gift), pays its teachers, and takes pupils who finished primary school. It starts the road to locally trained professionals (ADR 0011).
   3. **A budget surplus is 2 closes in a row with a surplus and every department paid in full**, counted after debt payments once bonds exist. Starving a service never passes it.

7. **`Fixed` at City-scale money (G7).** A Must story in 4A's first code sprint (S40), before any Town money is built: every place money or a quantity enters `Fixed` is audited; money stays `long`, money × rate goes through the 128-bit helpers (`Wide`); a **rich-town balancer test** (net worth 50 crore, a 20,000-person treasury, a crore bond) runs game years with zero `SystemFailed` and the ledger exact; golden replays stay bit-identical below the old limit.

8. **Art and memory: measure first, then budget (G8).** Xcode's memory gauge is read in 4A's first device build (S40), art check on and off, closing ADR 0198 with the true figure. Every spec carries an **art budget** (its pictures and their computed MB); symmetric buildings use 2 facings mirrored; a picture a town no longer shows (demolished or upgraded, nowhere else on the map) is released by a tested view rule; every art story is previewed first as an artifact in the realistic style (ADR 0180). **Set (ADR 0230, 2026-12-10):** 120 computed MB for all of 4A's new pictures, with 150 MB of the phone's memory kept spare.

9. **The businesses 4A builds (G9).**

   | Priority | Businesses |
   | --- | --- |
   | Must | Rice and oil mill (agro-processing, from the Township) · construction firm (masons and materials; builds for you, builders and the council, and develops floors: the GDD's "real estate developer") · truck transport · the bus company · the food processing plant (the Town's first factory, on an industrial acre with power) |
   | Should | Hardware store · private clinic · hotel with the tourism promotion policy · dairy farm with the third shed · one manager for several businesses (a holding) |
   | Could | Tailor, carpenter, tractor hire as a business, owning a cold store, sharecropping, breed improvement, pensions and provident fund, town-wide strikes |
   | 4B | Cotton (a new crop), the cotton gin and textile mill; the furniture factory (a timber chain); franchises; loyalty schemes and chains; the City's businesses |

10. **Land uses, the industrial estate and roads (G10).**
    1. **Land uses:** agricultural (every field by default), residential (inside the boundary), industrial, and commercial shop-houses on the bazaar road. An acre has one use; a change costs the CLU fee.
    2. **An industrial estate of about 12–16 acres in the Town ring,** downstream on the river and downwind of the town, walled with a gate, opened by the district with the ring (as a state industrial corporation does); you buy or lease a plot there to found a factory, the mill, the construction yard or the truck depot. Your own acre can be zoned industrial if it passes the buffer rule.
    3. **The buffer rule:** an industrial acre never touches a residential acre; a road, a tree belt or farmland lies between. The zoning card says why an acre is refused; smoke and noise fall with distance on the overlay.
    4. **A plot is ready** when it has a road, power and water; its card shows the checklist and what to do for each.
    5. **Roads between areas are petitioned, each one:** you file a petition at the council hall; the district sanctions it in a few days for a council share (the treasury's or your gift), as the link road (ADR 0116); or the treasury pays the full cost and skips the wait. The construction firm or masons build it with bricks and cement over days.
    6. **Upkeep:** a small routine bill each season in the Roads budget, and a **renewal every 2 game years**, warned a season ahead. Skipped, a road wears a step a season (paved, worn, potholed, gravel): trucks cost more, buses run slower, land value along it falls, townspeople petition "Fix the road". Never sudden, never while you're away.
    7. **Roads do work:** truck and bus costs per kilometre follow each road's condition, so logistics shows in every business's books; congestion comes later as the town grows.

11. **Elections from the Town's founding (G11).** The first council election is held about a season after the Town forms; the Township's record (happiness, jobs, taxes, petitions kept) sets it. Then every 5 game years (80 days). Approval is shown live, with "If the election were today: supportive / neutral / hostile" and a *Why?*. 4A's playtest reaches the first election.

12. **Elections can be lost (G12).** Decided in **ADR 0227**, which supersedes ADR 0004: you lose the chair for the term when the vote share falls below half; a named rival chair (a tax-cutter, a builder or a populist) governs by the same rules and a published council plan, so the City is never blocked; in opposition you keep everything personal; you come back at the next election or by a no-confidence motion after 2 game years.

13. **The wall, opened narrowly with tenders (G13).** Amends ADR 0108.
    - **Allowed:** council works that also benefit you (roads, reach, rezoning), each card showing your share of the benefit; council contracts to your businesses **only through a tender** at the lowest bid, disclosed as a related-party deal.
    - **Never:** the treasury paying you cash, subsidies to your own businesses, or buying from you outside a tender.
    - A **conflict score** builds with each yours-heavy decision and fades with time; a seeded **scandal** (a newspaper story, an approval drop, at worst a district inquiry that holds a grant back a season) can follow, and feeds the next election. The game never preaches.
    - A favour-myself bot is never over 20% above a fair one on median net worth, and loses elections more often (§15 A7; restated as "at least as often", ADR 0313).

14. **The carried backlog (G14).** Sprint 40 does the `Fixed` audit (§7), the F21.4 bugs (the two pop-ups drawn over each other, townspeople queuing at the kiln, taps high on tall pictures, the Crime overlay's stale line) and the first device build with the memory gauge (§8). The yard sheet, the nudges' and toasts' pass and the disabled button's reason are a Should story later in 4A. **Who works the plough and the tractor** is spec 044, Should, the last of 4A (it amends spec 013; its questions are settled in that spec). A woman founder and family members hired for a wage stay backlog (ADR 0207, 0213).

15. **The Town gate, 4A's exit (G15).** As Phases 1–3's, parts A and B.
    - **A1 Pace:** the bots reach the Town at a median of day 150–180 with credit and about 30 weeks saving; every order of the goals reachable, never stuck.
    - **A2 Playtest:** the bot plays to about day 140, a few weeks before the Town; the town is shown to the owner first; a Release build; the owner plays 4 weeks, reaches the Town and sees its first election, or the log and diary show why not.
    - **A3** A session each day, the diary's reason more than "testing" on most.
    - **A4** No blocker: ADR 0047's list, plus a road's condition unshown, a tender undisclosed, an election result unexplained, a bond's payment unseen.
    - **A5** The owner explains from the screens why approval moved and how the election went, what a bond costs the services, and what pollution does to land value.
    - **A6** Build health: both frame-time p95s on the phone (main 8.3 ms, GPU 11 ms), memory within the budget set from §8's gauge, golden replays, CI green.
    - **A7** No exploits: ADR 0016's archetype rule on 200 seeds to game year 12 (run in the background, like the Core tests; judged at year 8 for 4A, ADR 0313); 4A's checks: a favour-myself bot within 20% of a fair one and losing more elections; no money loop through bonds or tenders; zero-time loops over every new command pair; skipping road upkeep never cheaper than doing it; a competent bot loses at most about 1 election in 10; §7's rich-town test; and every earlier check (never stuck, an exact ledger, bounded prices).
    - **Part B**, before Launch: fresh players explain why an election went as it did and what a bond costs, unprompted.
    - **A part A miss:** tuned in content with the bots re-run, or a rule change brought for approval; 4B's code waits, its spec writing may go on.
    - The 1,000-seed run (ADR 0107 §11) moves to 4B's gate, to about game year 19.
    - The standing rule holds: never defer to the device what the Unity Editor can check (ADR 0107 §11).

## The specs

| Spec | Covers | Written in | Code from |
| --- | --- | --- | --- |
| 036 The Town: the gate, the secondary school, the Town ring, land uses and the industrial estate | US-104 (Town), US-301, US-302, US-313; §3.3, §3.6, §5, §6, §10.1–§10.4 | S39 | S40 |
| 037 Houses upward: the two-storey pucca, floor rents, builders' floors; shop-houses, farmland that pays, the bungalow | US-303, US-323, US-324, US-325; §3 | S39 | S41 |
| 038 The Township's employers: the rice and oil mill, the construction firm, the hardware store | US-304, US-305, US-316; §5, §9 | S40 | S42 |
| 039 Roads and transport: petitions, upkeep and wear, trucks, the bus company, traffic | US-306, US-161, US-307, US-328; §10.5–§10.7 | S40 | S42 |
| 040 Public finance II: bonds and loans, the credit rating, the highway tier, sales tax, the tax ceiling, town bonds for you | US-166, US-308, US-309, US-163 | S41 | S43 |
| 041 Elections and conduct: council mood, losing, the rival chair, no-confidence, protests and votes, tenders and scandal | US-164, US-310, US-167, US-311; §11–§13, ADR 0227 | S41 | S44 |
| 042 Industry and pollution: the food plant, power need, pollution and noise, pollution limits, treatment and sewage plants, recycling | US-162, US-312, US-315, US-330 | S42 | S45 |
| 043 Town services and growth: police and fire, the private clinic, scholarships, floods and the embankment, recession, the hotel and tourism, the dairy farm, the holding, the Coulds | US-314, US-317 to US-322, US-329, US-333 to US-335 | S42 | S46 |
| 044 Who works the plough and the tractor | US-326 | S43 | S49 |

## New and re-pointed stories

| Story | Title | Feature | Points | Priority | Sprint |
| --- | --- | --- | --- | --- | --- |
| **US-298** | `Fixed` at City-scale money, and the rich-town test | F20.1 | 5 | Must | S40 |
| **US-299** | The F21.4 bugs (two pop-ups, the kiln queue, taps on tall pictures, the Crime line) | F21.4 | 5 | Must | S40 |
| **US-300** | The first device build and the memory gauge | F20.1 | 3 | Must | S40 |
| **US-301** | The Town ring | F15.5 | 5 | Must | S40 |
| **US-302** | Land uses, the town boundary, the CLU fee, the industrial estate and the buffer rule | F15.3 | 8 | Must | S41 |
| **US-303** | The two-storey pucca house, floor rents, builders' floors | F15.8 | 8 | Must | S41 |
| **US-304** | The rice and oil mill | F12.8 (new) | 8 | Must | S42 |
| **US-305** | The construction firm | F12.8 | 8 | Must | S42 |
| **US-306** | Roads between areas: petitions, upkeep, renewal and wear | F15.5 | 8 | Must | S42 |
| US-161 | Truck transport | F17.2 | 5 | Must | S43 |
| **US-307** | The bus company | F17.2 | 5 | Must | S43 |
| US-166 | Bonds, municipal loans and the credit rating | F18.4 | 5 → 8 | Must | S43 |
| **US-308** | Sales tax and the tax ceiling | F15.2 | 3 | Should | S43 |
| **US-309** | The highway tier | F15.5 | 3 | Must | S44 |
| US-163 | Town bonds for you | F18.1 | 5 → 3 | Should | S44 |
| US-164 | Elections and the council mood | F18.2 | 3 → 8 | Must | S44 |
| **US-310** | Losing: the rival chair, opposition and no-confidence | F18.2 | 8 | Must | S44 |
| US-167 | Tenders, the conflict score and scandal | F18.4 | 3 → 5 | Should → Must | S45 |
| **US-311** | Protests and council votes | F18.2 | 3 | Should | S45 |
| US-162 | The food processing plant and power need | F17.3 | 5 → 8 | Must | S45 |
| **US-312** | Pollution and noise, pollution limits, the pollution overlay | F17.3 | 5 | Must | S45 |
| **US-313** | The secondary school | F15.6 | 5 | Must | S46 |
| US-104 | The Town unlock (the City's half becomes a 4B story) | F09.4 | 3 → 8 | Must | S46 |
| **US-314** | Police and the fire station | F15.6 | 5 | Must | S46 |
| **US-315** | The treatment and sewage plants | F15.4 | 5 | Should | S46 |
| **US-316** | The hardware store | F12.8 | 3 | Should | S47 |
| **US-317** | The private clinic | F12.8 | 5 | Should | S47 |
| **US-318** | River floods, the embankment, recession | F16.1 | 5 | Should | S47 |
| **US-319** | The hotel and tourism promotion | F12.8 | 5 | Should | S47 |
| **US-320** | The dairy farm and the third shed | F13.1 | 5 | Should | S47 |
| **US-321** | One manager for several businesses (a holding) | F12.6 | 5 | Should | S48 |
| **US-322** | Scholarships and locally trained professionals | F14.1 | 5 | Should | S48 |
| **US-323** | The founder's bungalow | F15.8 | 3 | Should | S48 |
| **US-324** | Shop-houses | F15.3 | 5 | Should | S48 |
| **US-325** | Farmland that pays | F15.3 | 3 | Should | S48 |
| **US-326** | Who works the plough and the tractor | F13.2 | 5 | Should | S49 |
| **US-327** | The yard sheet, the nudges' and toasts' pass, a disabled button's reason | F21.4 | 3 | Should | S49 |
| **US-328** | Traffic and the traffic overlay | F17.2 | 3 | Should | S49 |
| **US-329** | The tailor and the carpenter | F12.8 | 5 | Could | S49 |
| **US-330** | Recycling | F15.4 | 3 | Could | S49 |
| **US-331** | The 4A exploit checks and balance | F20.1 | 5 | Must | S50 |
| **US-332** | The Town playtest town and the Release build | F10.4 (new) | 3 | Must | S50 |
| **US-333** | Tractor hire as a business, owning a cold store | F13.2 | 5 | Could | S50 |
| **US-334** | Sharecropping and breed improvement | F15.3 | 5 | Could | S50 |
| **US-335** | Pensions and provident fund, town-wide strikes | F11.4 | 5 | Could | S50 |
| **US-336** | The Town playtest | F10.4 | 3 | Must | S51–S54 |
| **US-337** | Tune and the Town gate decision | F10.4 | 3 | Must | S51–S54 |
| **US-338** | The City unlock | F09.4 | 3 | Must | 4B |

US-160 (cohorts), US-165 (identity), US-168 (trade with other cities) and the City's half of F18.1 (shares) stay 4B's, sized when 4B's specs are written. **4A totals 237 points** (S40 18, S41 16, S42 24, S43 21, S44 22, S45 21, S46 23, S47 23, S48 21, S49 19, S50 23, S51–S54 6 plus fixes). Every story carries its own art within §8's budget, previewed first.

**If 4A runs over,** cut every Could first (US-329, US-330, US-333, US-334, US-335), then Should in this order: US-328, US-322, US-323, US-325, US-324, US-319, US-317, US-320, US-321, US-316, US-326, US-311, US-163, US-308. **Never cut:** US-298, the ring and land uses, floors, the rice and oil mill, the construction firm, roads, trucks and buses, bonds, elections and losing, tenders and scandal, the food plant and pollution, the secondary school, the Town unlock, police and fire, the exploit checks, the playtest.

## What Phase 3 promised to Phase 4, traced

Every "Phase 4" line in ADR 0107 §13–§15, specs 012–035 and the feature files is a 4A story above or a named 4B item:

| Promise | Where |
| --- | --- |
| Bonds, public debt, credit rating; the highway tier | US-166, US-309 |
| Elections, council mood, protests, council votes; the tax ceiling and policy slots by mood | US-164, US-310, US-311, US-308 |
| Conflicts of interest and scandal | US-167 |
| Sales tax | US-308 |
| Tourism promotion; pollution limits | US-319; US-312 |
| Industrial and mixed-use zones; more than 2 homes an acre | US-302, US-324; US-303 |
| Villas, row houses, apartments | the two-storey pucca US-303, the bungalow US-323; the villa and apartments 4B |
| Noise, pollution beyond the generator's smoke, traffic, the pollution and traffic overlays | US-312, US-328 |
| Paved roads and avenues inside the town, congestion | US-306, US-328 |
| Treatment and sewage plants, recycling | US-315, US-330 |
| Solar or wind power, a power plant | 4B (the City's gate) |
| Steel, cement and timber made in the town; a construction firm | the hardware store US-316 sells them, the firm US-305; local cement and timber 4B |
| Police, fire station, secondary school | US-314, US-313 |
| A second doctor, the hospital | the private clinic US-317; the hospital 4B (the City's gate) |
| Scholarships, education bonds, locally trained professionals | US-322 |
| College; the scholarship child who returns as a doctor; your children at college | 4B |
| River floods (the embankment), recessions | US-318 |
| Hardware store, private clinic, tailor, carpenter, construction company, trucks | US-316, US-317, US-329, US-305, US-161 |
| A manager of several businesses, a holding | US-321 |
| Franchises, loyalty schemes and chains | 4B |
| Pensions and provident fund; town-wide strikes | US-335 |
| Hotels and highway travellers for the restaurant | US-319 |
| The third shed and the dairy farm (ADR 0136); breed improvement | US-320; US-334 |
| A tractor-hire business; owning a cold store | US-333 |
| Sharecropping | US-334 |
| Other hill crops | 4B |
| The Town and City homes (bungalow, villa) | US-323; the villa 4B |
| The 1,000-seed run | 4B's gate |
| F21.4's backlog; the memory gauge; the plough and tractor | US-299, US-327; US-300; US-326 |
| Part B for Phases 1–3 | before Launch (unchanged) |

Left with no phase on purpose: a woman founder, family members hired for a wage (backlog, ADR 0207, 0213).

## 4B, outlined (its specs are written in 4B's first sprint)

Cohorts to 20,000 and the City's rings (F17.1, US-160); apartment blocks; outgrowth villages; the City gate (a college, a hospital, a power plant; US-338); districts and town identity (F18.3, US-165); trade with other cities (F18.5, US-168); shares (F18.1); the City's businesses, cotton and the textile mill, the furniture factory, franchises and loyalty schemes; the villa; your children at college; the 1,000-seed run to about game year 19; the "20,000 at 60 fps on the reference phone" gate.

## Consequences

- The GDD, `epics.md` (the Phase 4 row in two halves with the Town gate; F12.8 and F10.4), the feature files, `sprints.md` (Sprints 39–54) and `STATUS.md` carry these decisions in this commit; CLAUDE.md's table gains ADRs 0226 and 0227, its rolling-wave line follows §2, and ADR 0004's row points to 0227.
- Specs 014 (*Jobs in town*), 013 (the plough and tractor, in spec 044), 022 (sales tax, the ceiling), 024 (land uses, density) and 025 (utilities II) are amended by the Phase 4 specs that touch them, each said in the spec.
- Save schemas from 29 as stories need them, each with a migration and a fixture.
- Every balance number named here is a starting value in content, measured with the bots in its spec; a miss comes to the owner with its numbers.
- Sprint dates in `sprints.md` stay planned dates; the owner's review sets the real pace.
