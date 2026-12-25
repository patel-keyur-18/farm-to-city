# 039. Roads and transport: petitions, upkeep and wear, haulage, trucks, the bus company

- Status: Approved (owner, 2026-12-11; G1 to G16 closed one per message; amended by Sprint 43's review, ADR 0244)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: City building, Businesses, Governance and public finance, Roadmap (Phase 4A)
- Related ADRs: 0226 (§10.5 petitions, §10.6 upkeep and wear, §10.7 roads do work, §13 tenders), 0231 (traffic moves to 4B), 0116 (the link road), 0162 (the tempo's legs), 0129 (materials), 0230 (the art budget)
- Depends on specs: 021 (the treasury, departments), 023 (the link road and the road tier), 025 (gravel lanes, materials, masons), 036 (the ring, the estate, the bus stand and truck stop, land uses), 038 (the crew, the mill)
- Amends: spec 023 §3.3 (the main road wears), spec 025 §3.4 (lanes can be paved), spec 038 §3.3 (haulage; the wholesaler's share), spec 026 (a *Fix the road* petition)
- Stories: US-306 (the six roads, 8, S42), US-161 (haulage and truck transport, 7, S43), US-307 (the bus company, 5, S43). US-328 (traffic) moves to 4B (ADR 0231)

## 1. Goal

The town's six roads become something you build and keep up: a good road makes goods cheap to move and a bus useful, a neglected one shows in every book that hauls on it.

**Lesson:** infrastructure is bought once and paid for for ever; skipping maintenance is a cost that arrives later and elsewhere.

## 2. Scope

**In:** the six roads and paving petitions (§3.1); upkeep, renewal, wear and repair (§3.2); what a road's condition changes (§3.3); haulage (§3.4); truck transport (§3.5); the bus company (§3.6).

**Out** (and where it goes instead):
- Traffic and its overlay: 4B (ADR 0231).
- New roads drawn by the player, avenues, bridges: not in 4A.
- The highway tier and its bonds: spec 040 (US-309). The highway is the district's: it never wears and costs nothing.
- Your construction firm paving a road: by tender only (spec 041); until then masons or the district's gang.

## 3. Rules and formulas

Money is `long` in 1/100 coin, indexed by `MarketRules.Indexed`; quantities are `long`; factors are `Fixed`; every division rounds down. Every number is content and a starting value the bots measure.

### 3.1 The six roads and paving (G1, US-306)

| Road | Where (32 × 24 frame) | Acres | Today |
| --- | --- | --- | --- |
| Main road | row 17 across the map, and the link to the highway (column 15, rows 18–19) | 34 | a track; paved by the link road petition (spec 023, unchanged) |
| Village lane | column 18, rows 9–16 | 8 | a dirt road |
| Farm road | column 15, rows 14–16 | 3 | a dirt road |
| West road | column 6, rows 9–16 | 8 | gravel lane sections the treasury builds (spec 025) |
| East road | column 25, rows 11–16 | 6 | gravel lane sections |
| Estate road | column 30, rows 13–16 and 18–19 | 6 | comes with the estate at the Town, already paved by the district |

- **Petition to pave** (council hall, from the Township), one road at a time. Full cost an acre: 200 bricks, 8 bags of cement and 3 mason-days, about **7,800** at base prices. Two ways: **the district's share** (the council pays **30%**, from the treasury by `CommissionWorks` or your gift; the district sanctions it in 4 days) or **pay in full** from the treasury and start at once. Gravel sections not yet built are added to the cost.
- **Building:** masons or the gang, materials from the day's supply, hours = acres × 6, at least 24.
- The main road keeps spec 023's petition, share and price.

### 3.2 Upkeep, renewal, wear (G2, US-306)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Routine upkeep | A paved road's line in the Roads department each close | acres × 50 (main: 1,500 as today) |
| Renewal | Every **8 seasons** (2 game years) from paving or the last renewal: resurfacing, a line in the Roads budget at that close. Only **open** acres count: the main road is 26 acres before the Town and 34 after (G9) | acres × **800** |
| Warning | A season ahead: the budget sheet and the road list it with its cost; the town planner says so | |
| Paid | Automatically with the department (spec 021's order); within Roads, the longest overdue first, then the table's order | |
| Wear | A road whose upkeep or due renewal is unpaid at a close drops **one step**: Paved, Worn, Potholed, Gravel. Never below gravel, never two steps a close | |
| Away | A close that falls while you are away does not wear a road then: the step is **held** and lands at your next live moment, with the road named and why. At most one step a road however many closes were missed; a later close that paid what was owed cancels it (a close is at midnight, so most fall while you are away) | |
| Repair now | From the road's sheet: pay the renewal (treasury or your gift); 24 h; back to Paved, the renewal clock restarts | |
| A town left alone | Pays nothing for roads it never paved; the main road's renewal is within its budget (checked, AC-13) | |

All six paved cost the town about 10,000 a season on average (upkeep and renewal).

### 3.3 What a road's condition changes (US-306)

| | Paved | Worn | Potholed | Gravel (or never paved) |
| --- | --- | --- | --- | --- |
| Haulage and truck running cost | × 1.00 | × 1.25 | × 1.50 | × 2.00 |
| Bus trips a day | × 1.00 | × 0.85 | × 0.70 | × 0.55 |
| Land value on acres along it, added to spec 024's road part | +0.05 | +0.03 | 0 | 0 |
| Main road only: the trader's transport cost a kg (spec 023) | 1.00 | 1.12 | 1.25 | 1.40 |

- Nothing is worth less than today because of this: unpaved roads read as now (a never-paved main road stays the track's 1.50; 1.40 is a paved one worn back to gravel).
- At Potholed or worse, families along the road raise a **Fix the road** petition (spec 026).
- A road's sheet shows its condition, what it costs a season, the next renewal and who hauls on it.

### 3.4 Haulage (G4, US-161)

Only businesses that move bulk pay a **Haulage** line, daily:

| Business | What is moved | Hired rate on a paved route |
| --- | --- | --- |
| Rice and oil mill | grain it brings in (the wholesaler's lorry fetches the output) | 0.35 a kg |
| Brick kiln | bricks sold (3 kg each) | 0.35 a kg |
| Hardware store | goods it brings in | 0.35 a kg |
| Construction firm | tools and gang to site | 10 a mason-day |

- A business's **route** is the acres from it to the highway by the named roads; its factor is the average of §3.3's haulage factor over them (an unnamed or highway acre counts 1.00).
- The villagers' own grain at the mill pays no haulage.
- **Your own truck** does a load at **0.8** of the hired rate: your business saves a fifth and the truck company earns the rest (§3.5). It carries what fits in its legs left that day, and a hired lorry takes the rest at the hired rate (ADR 0316).
- **The mill's figures:** so that a mill on paved roads still earns spec 038's targets, the wholesaler pays **0.961** of the market price (spec 038 said 0.95; re-measured on paved roads over 200 seeds in US-161.T4: small 65,600, medium 1,78,800, large 3,10,400 a season). On gravel a small mill pays about 28,000 a season more.

### 3.5 Truck transport (G3, US-161)

From the Township, a depot on an **industrial** parcel that is ready (a road; spec 036 §3.4). One company.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Trucks | 1 to 5, each with a driver filled by the crew rule (spec 038 §3.1). **No head** (G10): the company runs on its drivers, a truck with no driver does not move, and the sheet reads "Runs on its drivers" | price 1,60,000, 48 seasons, upkeep 1.5% a season; driver 27,000 |
| Legs | One load of **4,000 kg** an hour from **7:00 to 19:00**, so up to 12 legs a truck a day | |
| Cost a leg | Diesel and wear × the route's factor | 400 |
| Work, in order | 1. your own loads (the mill, kiln, store, firm; your mandi loads), at 0.8 of the hired rate per kg (0.28 a kg), while that is cheaper than hiring (G3); 2. other town hauls; 3. outside hauls | automatic |
| Your mandi loads (G11) | A farm mandi trip may go by your truck: one load up to **4,000 kg** (the cart takes 2,000) for one leg's cost (400 × the main road's factor) instead of the cart hire (1,000 a load), one leg of that hour counted toward the 12. The trip still takes 6 hours, 0.5 h of the founder and the 3% commission. A truck busy or without a driver: the load goes by cart or hire as today | |
| Pay | Town haul: your **rate** a leg (four presets 1,200, 1,400, 1,600, 1,800); outside: 1,200. Your own businesses pay 0.28 a kg whatever rate you set | |
| Town hauls a day (G12) | what the town's other haulers move, **across all your trucks**: **5, 4, 3 or 2 legs** at the rate 1,200, 1,400, 1,600 or 1,800. Extra over outside work a day: legs × (rate − 1,200) = 0, 800, 1,200, 1,200. The sheet says "The town offers 3 legs a day at 1,600" with a *Why?* | usual 1,400 |
| Shown | The company's sheet: today's legs by kind, what each earned, what the roads cost; each *Why?* | |
| Target | Per truck a season, with a hired driver, at the usual rate: 5,000–9,000; a mill of your own also saves a fifth of its haulage (about 5,600 a season, small). Transport is a thin business: payback about 13 to 18 seasons. Counted on a **bought** plot (owner, 2026-12-16): a leased plot's rent comes on top (one truck then earns about 4,050), and the plan card shows it | |

The tempo stays as it is (spec 028 §3.6).

### 3.6 The bus company (G5, US-307)

From the Town, an office on a **commercial** parcel; buses wait at the bus stand.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Buses | 1 to 4, each with a driver (crew rule) | price 1,50,000, 48 seasons, upkeep 1.5% a season; driver 27,000 |
| Routes | You tick which of the six roads the buses serve; each route runs from the bus stand by the main road. The fleet's trips are split equally among the ticked roads and each needs **at least 4 a day**: one bus covers up to 4 roads, two cover all 6 (G13). A road's trips are slowed by its own condition | 4 |
| Trips | 16 a bus a day × §3.3's bus factor (the route's worst road); 40 seats | diesel 100 a trip |
| Riders | A resident within 2 acres of a served road rides once a day; the old village lives along the village lane (G14), so it rides and benefits when that road is served; highway travellers at the stand add 300 a day; capacity (the fleet's trips × seats, pooled over its roads) caps them | |
| Commuters (G15) | A worker of one of your **estate** businesses whose home is **far** from it rides there and back (two fares instead of one) when the estate road is served and the home is within 2 acres of a served road; the family is a little happier. Workers who live near walk | **more than 1 km** (10 acres) between the home and the business (G16); the happiness it adds is content, starting at 3 points |
| Fare | Your choice, four presets around **20**; a dearer fare loses riders as shops do (spec 017's rule) | |
| **What it does** | For a home within 2 acres of a served road, the school, clinic, square and shops count as **100 m** away (reach, customer choice, the needs they meet); acres within 2 of a served road gain **+0.05** land value | |
| Shown | The sheet: riders by route, empty seats, homes brought within reach; a bus on the map on its road | |
| Target | One bus, hired, at the usual fare: 5,000–12,000 a season (payback about 10 to 18 seasons); its worth is as much what it does for the town | |

**As built (ADR 0244):** your own businesses' loads of a day share your truck's legs (a second leg only when the day's kilos pass 4,000); a bus is given only roads whose sections are all built; a shop off the map is not brought near by a bus; a price asked of the truck changes nothing.

## 4. Data

| Definition | Field | Notes |
| --- | --- | --- |
| `roads.json` (new) | `roads` (id, tiles, upkeepPerAcre, renewalPerAcre), `paveCostPerAcre`, `councilShare` 0.30, `sanctionDays` 4, `renewalSeasons` 8, the condition factors | §3.1–§3.3 |
| `businesses.json` | `haulage` rates; `truck_company`; `bus_company`; `wholesaleShare` 0.961 (ADR 0240) | §3.4–§3.6 |
| `treasury.json` | the Roads department's per-road lines | §3.2 |
| strings | road names, conditions, petitions, haulage, trucks, buses | previewed first |

**State** (the schema current in Sprint 42 for the roads and Sprint 43 for the businesses; each hashed once used; older saves load with every road as today and the main road paved if the link road was built, its renewal clock starting at the load):

| Entity | Field |
| --- | --- |
| `TownshipState` | per road: condition, paved at, renewal due, step held, petition and build state |
| `Business` | trucks, rate; buses, served roads, fare |

**Processing order:** at the close, the treasury pays Roads (upkeep, due renewals), then wear is applied from what was unpaid, then land values are read; 6:00 drivers filled; each open hour hauls and legs; bus riders counted at midnight.

## 5. Commands and events

| Command | Parameters | Rejections | Effect |
| --- | --- | --- | --- |
| `PaveRoad` | road, share or full, gift or treasury | before the Township; already paved; building; cash | the petition or the build |
| `RepairRoad` | road, gift or treasury | not worn; building; cash | the repair |
| `EnlargeBusiness` (another truck or bus), `SetTruckRate` | | none; five already; cash | |
| `EnlargeBusiness`, `SetBusRoads`, `SetBusFare` | | before the Town; four already; a road not built; cash | |

As built, one vehicle is not sold on its own (the whole company can be).

Events: `RoadSanctioned`, `RoadPaved`, `RoadRenewed`, `RoadWorn` (road, step, why). Consumers: the books, notifications, the Chronicle ("The village lane is paved"), the Codex (*Why upkeep never ends*), petitions.

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Pave a road | 30% now with a wait, or all of it | cheaper haulage, land value | upkeep and a renewal for ever | stop funding it; it wears to gravel |
| Fund renewal | the renewal | the road stays paved | less for other departments | any budget |
| Buy a truck | 1,60,000 | your hauls at cost, hauling income | a job in town | sell |
| Choose bus roads | diesel and drivers | far homes within reach | land value and shop custom move | any day |

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code: **Preview 13** a road's sheet, the pave petition and *Repair now*, the budget's Roads rows; **Preview 26** the truck company's sheet and the Haulage line; **Preview 27** the bus company's sheet and routes (renumbered in Sprint 42: 14 and 15 were taken by the hardware store and the construction firm; 16 is the road tiles; 17–25 are specs 042 and 043's).

```
+-- Village lane · Paved ---------------------------------+
| Upkeep 400 a season                              (?)    |
| Renewal 6,400 due in 3 seasons                   (?)    |
| Hauling on it: rice mill, brick kiln             (?)    |
| Worn, it would cost your mill 5,600 more a season (?)   |
+---------------------------------------------------------+
```

*Why?* on every number: a road's cost, share and condition; each renewal; a business's haulage and its route's factor; truck legs and earnings; bus riders, fare and who is brought within reach.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | `roads.json` names six roads with these tiles, none on the highway | `RoadWayTests.Six` |
| AC-2 | A share petition charges 30% and builds after 4 days; paying in full starts at once; unbuilt lane sections are charged | `RoadWayTests.Petition` |
| AC-3 | Upkeep is paid each close and a renewal every 8 seasons, warned a season ahead | `RoadWayTests.Renewal` |
| AC-4 | Unpaid, a road drops one step a close, not below gravel, and a close while away holds one step that lands at the next live moment, cancelled if a later close paid | `RoadWayTests.Wear`, `RoadWayTests.HeldWhileAway` |
| AC-5 | *Repair now* restores Paved and restarts the clock | `RoadWayTests.Repair` |
| AC-6 | Condition changes haulage, bus trips, land value and the trader's cost as §3.3; nothing is lower than before the spec on an unpaved road | `RoadWayTests.Effects`, `RoadWayTests.NothingLost` |
| AC-7 | A potholed road raises *Fix the road* | `RoadWayTests.Petitioned` |
| AC-8 | Only the mill, kiln, store and firm pay haulage, by their route's factor; your truck charges 0.8 of the hired rate | `HaulageTests.Who`, `HaulageTests.Route`, `HaulageTests.OwnTruck` |
| AC-9 | A truck takes your loads, then town hauls, then outside, at most 12 legs a day, its driver filled by the crew rule | `TruckTests.Order`, `TruckTests.Legs` |
| AC-10 | Riders and fares as §3.6; capacity caps them; worn roads cut trips | `BusTests.Riders`, `BusTests.WornRoad` |
| AC-11 | A home within 2 acres of a served road reads 100 m to the school, clinic, square and shops, and its acre gains 0.05; not otherwise | `BusTests.Reach`, `BusTests.LandValue` |
| AC-12 | An older save loads with its roads as they were | `MigrationTests.Roads` |
| AC-13 | On 16 seeds (ADR 0238): a town left alone still breaks even; the mill, truck and bus targets; no money loop (your truck hauling for your own businesses, zero-time pairs); skipping road upkeep is never cheaper than doing it (ADR 0226 A7), with the bots away over every night | `GateTests.Roads` (Balance) |
| AC-14 | Every sheet at 80, 100 and 125% text, every number with a *Why?* | `SheetLayoutCheck`, `WhyTests.EveryNumberHasWhy` |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| Roads' cost to the treasury | about 10,000 a season with all six paved | affordable at the Town's surplus goal |
| Mill profit on paved roads | spec 038's targets | |
| Skipping upkeep | costs more than it saves within 4 seasons for a town with a mill | never cheaper (A7); accepted for a small mill, which roughly breaks even once the dearer carting of its crops is counted (owner, 2026-12-16, ADR 0241) |
| Truck, bus | §3.5, §3.6 | a miss comes to the owner |
| Brick kiln and firm | haulage takes about 21,000 a season from a kiln selling 20,000 bricks on a paved road (double with no road) and 2,400 from a small firm; their earlier targets are re-measured | the trader pays the kiln 97% (was 90%): hired payback about 7.8 seasons, run by you 4.4 (owner, 2026-12-16) |

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Which roads (2026-12-10) | A: the six roads already on the map, each named, paved whole by one petition, each with its own condition and upkeep: the main road (district road), the village lane, the farm road, the west road, the east road, the estate road. The highway is the district's: it never wears and costs nothing. Nothing new is drawn |
| G2 When a renewal falls due (2026-12-10) | A: the Roads budget pays it by itself; warned a season ahead with the cost road by road; unfunded, that road wears one step a season, and the budget screen and the road's page say why; funding it or **Repair now** on the road brings it back |
| G3 How trucks get work (2026-12-10) | A: by themselves: your own loads first (mill, shops, farm, mandi) when your truck is cheaper than hiring, then the town's businesses, then outside hauls; the sheet shows the day's trips, what each earned and what the roads cost it; you choose the number of trucks and the rate |
| G4 Who pays haulage (2026-12-10) | A: only businesses that move bulk (the rice and oil mill, the brick kiln, the hardware store, the construction firm) get a **Haulage** line; a worse road makes it dearer (gravel about double paved); your own truck does it for less; shops and the bakery pay nothing; figures set so that on paved roads the mill still earns spec 038's targets |
| G5 What a bus does (2026-12-11) | A: from the bus stand, on the roads you choose; a home near a bus road reaches the school, clinic, square and shops as if next door (happier homes, custom for shops, land along the route worth more); you earn the fares; more routes and buses cost drivers and fuel; a bad road slows them |
| G6 Traffic (2026-12-11) | A: **move traffic and its overlay (US-328) to the City half, 4B.** A town of about 500 with a few trucks and buses doesn't jam, and limits set low enough to make it happen would be unrealistic; roads already matter through wear and haulage. Frees 3 points in Sprint 49 |
| G7 Wear and midnight closes (2026-12-11, found by Sprint 40's independent review) | A: a season ends at midnight on the phone's clock, so a road that never wore at a close while away would almost never wear. The missed step lands when you next open the game, one step at most; still warned a season ahead |
| G8 The truck's day and the targets (2026-12-11, found by Sprint 40's independent review) | A: trucks work 7:00 to 19:00 (the 8–18 day held 10 loads, not 12; real trucks start early). Prices and fares stay; the targets drop to what they allow: a truck 5,000–9,000 a season, a bus 5,000–12,000 (one full bus all day makes at most about 12,400) |
| G9 The main road's locked acres (2026-12-11, Sprint 42 plan check) | A: a renewal counts open acres only: 26 (20,800) before the Town, 34 (27,200) after; the 8 acres at the map's ends are locked and unseen until the Town ring opens. Routine upkeep stays 1,500 |

| G10 Who runs the truck company (2026-12-13, Sprint 43 plan check) | A: no head; it runs on its drivers (a dispatcher at 36,000 would make one truck lose about 30,000 a season) |
| G11 Mandi loads (2026-12-13) | A: your truck takes your farm's mandi loads first, up to 4,000 kg, for one leg's cost instead of the cart hire; the trip is unchanged |
| G12 What your rate does (2026-12-13) | A: four presets, the dearer the fewer town legs (5, 4, 3, 2 a day for all your trucks); outside work fills the rest; your own businesses pay 0.28 a kg whatever the rate |

| G13 How many roads a bus covers (2026-12-16) | B: you tick roads, each needs at least 4 trips a day, so one bus covers up to 4 and all six need a second bus (one bus on all six would hand every home the benefit for one driver) |
| G14 Does the old village ride (2026-12-16) | A: the old village lives along the village lane: it rides and gets the nearby benefit when that road is served |
| G15 Your estate workers on the bus (2026-12-16, the owner's idea) | B, far workers only: they pay the fare there and back and their families are a little happier; workers who live near walk; no change to business profits. The founder's family is left out (they never work on the estate) |
| G16 What counts as far (2026-12-16) | A: more than 1 km from the worker's home to the business they work at |

**Notes from the plan check (no owner decision):** the hardware store's haulage line comes with US-316 in Sprint 47 (the store is not built yet), so US-161 charges the mill, kiln and firm; the truck and bus pictures share spec 039's 20 MB with the roads' 14.7 MB, so the sprint's art may take its few extra MB from the 90 MB shared by specs 038 to 044 (ADR 0230 §4).

**Open (set when building):** the previews; content figures where the bots miss a target.

## 11. Cut first

1. Town hauls for your truck (your own loads and outside only).
2. The four fare and rate presets (the usual only).
3. Land value along a bus road.
4. *Fix the road* petitions.

Never cut: the six roads, wear and repair, haulage, the truck, the bus's reach.

## 12. Art budget (ADR 0226 §8, ADR 0230)

| Picture | Facings | States |
| --- | --- | --- |
| Worn and potholed road tiles (paved and gravel exist) | per road shape | |
| The truck depot | 2 | being built, open |
| The bus company's office | 2 | being built, open |
| A bus | 2 | |
| The bus stand and truck stop, replacing the stand-ins | 1 each | |

About 20 new pictures. **Budget: 20 MB computed** of 4A's 120 MB; the truck reuses the truck's pictures.
