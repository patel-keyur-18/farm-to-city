# 043. Town services and growth: police and fire, the private clinic, floods and recession, the hotel, the dairy farm, the holding, scholarships, and the Could stories

- Status: Approved (owner, 2026-12-13; G1 to G11 closed one per message). §3.9 to §3.11 (US-333 to US-335) are unbuilt: cut from Sprint 50 to the backlog (ADR 0308)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: People and the town, Businesses, Governance and public finance, Risk and events, Livestock, Roadmap (Phase 4A)
- Related ADRs: 0226 (§3.1 floods, §9 the Town's businesses), 0141 (events, fire), 0136 (the third shed), 0137 (tractor for neighbours), 0134 (the cold store), 0123 (leasing out), 0230 (the art budget)
- Depends on specs: 012 (livestock), 015 (hiring), 016/017 (businesses and shops), 021/022 (treasury, policies), 023 (civic buildings), 025 (utilities, construction), 026 (town life, crime), 027 (events), 028 (managers, benefits, associations), 036 (the Town), 037, 038 (the crew), 042
- Stories: US-314 (police and the fire station, 5, S46), US-317 (the private clinic, 5, S47), US-318 (floods, the embankment, recession, 5, S47), US-319 (the hotel and tourism, 5, S47), US-320 (the dairy farm and the third shed, 5, S47), US-321 (a holding, 5, S48), US-322 (scholarships, 5, S48), US-329 (the tailor and the carpenter, 5, S49, Could), US-333 (tractor hire as a business, a cold store of your own, 5, S50, Could), US-334 (sharecropping and breed improvement, 5, S50, Could), US-335 (pensions and a provident fund, town-wide strikes, 5, S50, Could)

## 1. Goal

The Town grows services and businesses beyond the first employers: it is kept safe, it has a second doctor and a hotel, it learns to live with floods and bad years, its farms and businesses scale, and its children can become its professionals.

**Lesson:** services have to be built and staffed before the day they are needed; risk is cheaper to prepare for than to repair; scale needs managers, not just money.

## 2. Scope

**In:** one section per story (§3.1–§3.11).

**Out:** a hospital and a hospital chain, the college, resorts, franchises, contract farming, trade unions' politics, climate change, a harvester business (all 4B).

## 3. Rules and formulas

*Each section is written when its gap is closed (§10).*

### 3.1 Police and the fire station (G1, US-314)

Two civic buildings from the Town. The treasury pays a **40% share** and the district builds in 96 hours and **posts and pays the staff**, as for the secondary school (spec 036 §3.6): no hiring, no vacancy, and the staff are not counted as town jobs (ADR 0270).

| Rule | Police station | Fire station |
| --- | --- | --- |
| Place | a public plot in the Town's centre, placed in Preview 42 | the public acre east of the village (tile 301, ADR 0271) |
| Replaces | **the watchman's post** (the next rung of the safety ladder): while the station is open no watchman is paid or counted. Every post that stands carries the station's protection to homes within 1,000 m of it, for its upkeep only (ADR 0380) | new, replaces nothing |
| District price, your town's share | 4,00,000; **1,60,000** | 3,00,000; **1,20,000** |
| Upkeep (the town's) | 6,000 a season | 5,000 a season |
| Staff, the district's | **4** constables | **3** firefighters |
| Reach, capacity | 1,500 m, 800 people | **1,500 m** (a building's own reach, not people; ADR 0271) |
| Effect | crime gain **0.8** (the watchman's 0.5) on the Safety part and `crimeAt` (spec 026 §3.5) | a fire on a building within reach does **15%** of its book value (35% now); the water tower's halving still applies on top (spec 027); a business building shut for 2 days stays shut 2 days |
| Without funding | the upkeep unpaid lowers the Safety condition, and the effect with it | as the police station |
| Shown | both on the coverage overlay, each with its sheet (staff, reach, what it does, *Why?*); a Codex card | |

### 3.2 The private clinic (G2, US-317)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Kind | A business of the Town on a **commercial** parcel (spec 036 §3.2), its own books (spec 016), one doctor hired from the hiring board (a migrant now, a scholarship graduate once §3.7 exists) (you cannot run it yourself) | building 1,80,000, equipment 1,20,000, 48 hours to build |
| Doctor | A worker of kind *doctor*, skill by the board's rules (spec 015) | wage 48,000 a season |
| Capacity, reach | It adds capacity for **250 people** and reaches **1,500 m**; the sickness cut and the health-care need are the public clinic's (spec 023 §3.2), whichever clinic a family uses | 250, 1,500 m |
| Visits and choice | Each person about **1 visit a season**, more when health is low. **About half** go private at the usual fee and an average doctor, if the family's health money can pay (200 draws more, 450 fewer, stars shift it); visits the public clinic (capacity 400) cannot fit come too; the old village counts (ADR 0282) | |
| Fees | Three presets a visit: **200, 300, 450** coins, medicines included; the fee comes out of the household's health money after the chemist's share | 300 |
| Stars | Spec 017's stars (0–5, a tenth a day) by the fee against the reference, the wait and the doctor's skill | |
| Target | Hired doctor, at the usual fee: 8,000 to 25,000 a season; a poor town's clinic may lose money, which the plan shows | measured on 200 seeds |
| Shown | The clinic's sheet (visits, fees, stars, doctor, its books); the founding card names the public clinic's queue and the town's income | |

### 3.3 Floods, the embankment and recession (G3, US-318)

Two events in spec 027's closed list, under its engine: one roll at 6:00, at most two cards waiting, the four mercy rules, a disaster warned `warningHours` (48) ahead and slid to your next live moment while you are away. Never applied while away.

| Rule | Flood | Recession |
| --- | --- | --- |
| When | Only in the **Monsoon**; **10%** each Monsoon morning, rolled on its own (G19), a disaster, warned 48 hours ahead | **3%** a morning (about one in 3 game years; ADR 0279), any season but the Monsoon's first day, lasting **2 seasons** |
| What it hits | The **flood plain**: land within **3 acres** of a river tile, not hill or forest (G15). **Ground-floor families** there lose **10% of their savings** (a flat above the ground floor loses nothing); **shops and businesses** there, the square's stalls among them, lose **half** their stock (ADR 0279) and shut 2 days; **sown fields** lose **20%** of the standing crop (insurance pays only below its 0.80 threshold, spec 027 §3.5); the **treatment and sewage plants** stop 2 days, the old tower and drains standing in (G16); other public buildings are unharmed | What you sell for: the trader's and the mandi's prices and shoppers' spending fall **8%**; seeds, materials, wages, rent and loans stay (G17); no job is lost by the event itself |
| Your answers | Warned: **Prepare** (1,500 flat) halves each loss. Unanswered, the loss is taken in full | Announced when it starts: the card says **Hold cash** (nothing to buy), how long it lasts and what to keep in reserve |
| The embankment | A district-built work on a river-bank plot: **5,00,000**, your town's share **40% (2,00,000)** (G18), upkeep **3,000** a season, ready in 4 days; with it each loss is **25%** of the above (12.5% with Prepare) and the plants keep working; its upkeep line must be paid or it does not count | |
| Shown | The event card (amber for the flood, its countdown), the embankment's sheet, the flood plain on the coverage overlay, a Codex card *Water comes back*; each figure has a *Why?* | |

### 3.4 The hotel and the tourism promotion policy (G4, US-319)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Hotel | A business of the Town on a **commercial** parcel, its own books, three sizes by enlarging: **8, 16, 24 rooms** with **4, 8, 12** posts (the crew rule, spec 038 §3.1) and a head (manager, or you) | building and equipment set by the economy model; the smallest about 3,60,000 together |
| Time scale (G12, owner 2026-12-13) | A season is 4 real days but pays 90 days of wages and costs, so **one game day stands for about 22 nights of stays**, as the rice mill's 20 t a day stands for 22 days of grinding (spec 038 §3.3). A room sells up to **22 nights a game day (90 a season)**; rates stay real. The sheet says *nights sold this season* and a *Why?* explains the scale | 90 nights a season |
| Guests | **Highway travellers who stop**: about **40 a night** (so about 900 a game day) while the main road is paved (× the main road's bus factor: 1, 0.85, 0.7, 0.55, spec 039 §3.3), chosen by price, stars and the wait against the town's **dharamshala** (a fixed rival: 250 a night, no stars). A guest needs a room for a night. The hotel stays open on a festival's day and a poll morning (ADR 0286) | 40 a night |
| Rates | Three presets a night: **400, 600, 900** | 600 |
| Stars | Spec 017's stars by the rate against the reference, the wait and the head's skill | |
| Spending | Every traveller who stops, staying with you or not, eats **one meal** and drinks **one tea** in town, shared between your restaurant and tea stall and the others by the shops' score, capped by capacity (ADR 0284) | |
| Tourism promotion | The **seventh policy**, a line in the Policies department: **8,000** a season; travellers **+60%**; while it runs, the acres within the centre's reach lose **2 happiness points** (crowding); it never pays your own businesses; works with no hotel too (the shops and the restaurant take the travellers) | lag 1 season, repeal wait as the others |
| Target | Hired head, at the usual rate: 20,000 to 60,000 a season for 8 rooms, each size about 45% full (ADR 0284): 16 rooms about 1,50,000, 24 about 2,50,000 | measured on 200 seeds |
| Shown | The hotel's sheet (rooms, nights sold, rate, stars, guests, books); the policy's sheet with what it brings (travellers, spending) against what it costs (the line, the crowding) | |

### 3.5 The dairy farm (G5, US-320; amended by ADR 0280)

A new business, separate from your own two-shed herd (ADR 0136 §3: that herd's two-shed limit stays); its herd is counted in aggregate, not as individual animals.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Kind | `dairy_farm`, on an **agricultural** field of yours (spec 036 §3.2), own books (spec 016), from the Town | |
| Sheds | Sizes by enlarging: **1, 2 or 3 sheds** of **8 animals** each (up to **24**). Cows or buffaloes are chosen when a shed is built and it **arrives full**, one price; sheds may differ | about 1,00,000 a shed, plus its animals at spec 012's prices |
| Milk | A **steady average**: each animal gives its lactation's average every game day (dry spells spread across the herd): a cow about 200 litres (a sixth less in Summer), a buffalo about 140 all year; the plan is the year's average season (ADR 0318) | from spec 012 |
| Staff | A **herdsman** as the head (hired from the board, or you) and **1, 2 or 3 milkers** (the crew rule, spec 038 §3.1) by size | head 30,000, post 18,000 |
| Feed | Bought each morning at market price (green fodder, straw, feed, averaged over dry spells); no fields of the farm are tied to it | |
| Vet | One **vet and vaccine** line a season at your own herd's average cost; no random sickness | about 360 an animal |
| Sales | Milk goes where your herd's goes: your **tea stall**, your **dairy**, your **food plant**, then the **co-op**, all at the co-op price; your herd's milk goes first and the farm fills what is still needed; the trader buys no milk | |
| Dung | Sold each morning to neighbouring farmers at the compost price, farm income | about 1,700 an animal a season |
| Targets | One shed of cows, hired herdsman, usual prices: 30,000 to 55,000 a season; payback 12 to 20 seasons | measured on 200 seeds |
| Not here | Breed improvement is §3.10; your own herd keeps its two sheds | |

### 3.6 The holding (G6, US-321)

| Rule | Behaviour | Default |
| --- | --- | --- |
| What it is | A **general manager** over **2 to 4** of your businesses. Each keeps its own hired worker or crew (ADR 0164's "a manager is the business's one worker" holds for an ordinary manager; a holding's businesses are not managed in that way) | |
| What he does | **Buys for all of them together** (ADR 0294): what each business buys from outside since it joined (market and neighbours' goods, the commission agent's grain, fuel, power, supplies, repairs; never what your own farm or businesses sell it) comes back at the close by **1%** (1 star) to **3%** (5 stars). His **style** (spec 028 §3.2) sets price, quality and stock each morning where the kind has them; no mis-set days | `holding.discount` |
| Span | The saving is **100%, 90%, 80%, 70%** for the first, second, third and fourth business, in the order they joined; nothing for one alone; a fifth can't join | 2 to 4 |
| Pay | A base of **24,000** a season (at skill 50, following his skill and prices) upfront plus **3%** of the group's positive profit at the close, **from your own cash**; the base rises with his skill at renewal; you can't pay it and he leaves | |
| Report | One **holding report** at each close: a line for each business with what it bought and got back, and its profit or sales against the target; his share; a *Why?* on each | |
| Passive | The group counts as passive income as a hired or managed business does; you can drop a business from the holding or dismiss him at any time (severance as for workers); a business you run yourself cannot join | |
| Expected | A holding pays when the group buys enough that the saving exceeds his pay; below that it costs you | measured on 200 seeds |

### 3.7 Scholarships and locally trained professionals (G7, US-322)

As amended by ADR 0296 (the plan check).

| Rule | Behaviour | Default |
| --- | --- | --- |
| Offer | From the Town, at each close, up to **2** of the town's secondary graduates aged **18** are offered on a card, the highest marks (crafting skill) first: **every family in the town**, builders' too; not the old village (no individual people) and not your own family. Nobody who already works for you. An unanswered card lapses at the next close | 0 to 2 a close |
| Subjects | **Teacher** 3 seasons; **nurse** 3; **engineer** 4; **doctor** 6. Teacher, engineer and doctor only while you own the business they work in, one student or bonded professional for each at a time; a nurse needs the public clinic | |
| Cost | **12,000 a season** (indexed) while the student studies, paid by you (Gifts to the village, outside farm profit), upfront at each close; stop paying (or be unable to) and the student comes home with nothing finished | 12,000 |
| Study | The student is away (not a resident; the household's income falls and there is one mouth fewer), then returns **bonded for 8 seasons**, with a crafting skill of at least 50 | |
| Teacher | Your **tuition centre's tutor**, at a hired tutor's wage, and the district tops the family up to **30,000** a season (ADR 0298); each child gains **2** points of farming and crafting a season instead of 1 (the cap of 10 seasons of tuition stands) | |
| Nurse | Adds capacity for **100 people** to the public clinic; the district pays 30,000 a season into the family (ADR 0298) | |
| Engineer | Your **construction firm's foreman** (not the food plant: it is almost never full), at **40%** more wage; the firm has **10%** more mason-days from the next season | |
| Doctor | Your **private clinic's doctor**, at a hired doctor's wage; **10 points** more of the town's visits come to you (5 in 10 to 6 in 10 at the usual fee) | |
| Back | A card: **Give the job** (the holder, worker or manager, is let go; or you stop running it) or **Not now** (they wait on the hiring board) | |
| The bond | For 8 seasons the professional works only in that post; without it (or unpaid) for **2 closes** they leave and nothing is returned. After the bond they are an ordinary citizen who keeps the trade | 8 seasons, 2 closes |
| Shown | The scholarship card (the family and marks), a *Your students* section in the secondary school's sheet (who studies what, seasons left, what it costs, the bond), a Codex card; a *Why?* on each figure | |

### 3.8 The tailor and the carpenter (G8, US-329)

Two small shops from the Village, built like the sweet shop (spec 017): a rented square pitch (3,000 a season) or your own commercial acre, one hired shopkeeper, price presets, stars, customer choice against a rival that never closes ("the village tailor", "the village carpenter", as the grocer and tea stall).

| Rule | Tailor | Carpenter |
| --- | --- | --- |
| Buys | **Cloth** (a new good the trader sells, about **70** a metre, 3 m a shirt) | **Timber** (the building material's price, about 1,200 for 0.1 m³) |
| Makes | Garments stitched to order: **the customer pays cloth plus stitching**, about **390** a shirt (a stitching fee of about 180) | One thing, **a piece of furniture**: about **1,900**, of which 1,200 is timber (a cot, a table, a mend on average) |
| Demand | The households' **clothing share** (`clothingShare` 8% of income, spec 014), spent in town when a tailor stands (the stitched part of it is balancing data) | A new **household goods** share, **3%** of a household's income, for repairs through the years; and **a new family orders once**, about four seasons' worth, at the first season close where its savings cover it (a family arrives with none) |
| Staff | One shopkeeper, 12,000 a season | One shopkeeper, 15,000 a season |
| Presets | Three price levels around the reference | Three price levels around the reference |
| Target | Hired, at the usual price: 4,000 to 12,000 a season | Same |
| Cut first | Both are Could stories: first in line to go if 4A runs over (ADR 0226) | |

### 3.9 Tractor hire and a cold store of your own (G9, US-333)

Two separate businesses, each with its own books; either can be cut alone.

| Rule | Tractor hire | Cold store |
| --- | --- | --- |
| Kind | `tractor_hire`, on an **agricultural** or industrial yard of yours, from the Town | `cold_store`, in the **mandi town** (off the map, like the godown, spec 013 §3.4), from the Town |
| Size | **One** tractor (6,00,000, bought by the business, 60-season life, spec 013 §3.2's price and wear): the valley's neighbour work keeps one busy and no more (G13) | **10, 20 or 40 tonnes** (6,00,000 for 20 t) |
| Staff | A hired **driver** (the crew rule): 24,000 a season | **None**: the store is run by its power and a part-time attendant (in the running cost) |
| Running cost | Diesel (about 60 an acre-pass) and repairs as spec 013 §3.2 | Power and the attendant **8,000** a season for 20 t (4,000 and 16,000 for 10 t and 40 t) |
| Work, price | A rate you set by three presets around **900** an acre-pass (a real custom-hire rate; ADR 0137's 80% of a day's hire is the rule for your own spare-time tractor, not for this business); it does as many passes as the neighbours need in a season, at most **8 acres a real day (about 720 acre-passes a season, one game day standing for 22 days)**, so the work, not the machine, is the limit | Your farm stores at **cost** (no rent: it saves the 1.00 a kg you would pay); spare space is let to townspeople and traders at **1.00 a kg a season**, the town's own cold-store rate (ADR 0134), with a tenant chance like the godown's |
| Demand | The neighbours' **farm acres** (the not-for-sale fields and farmsteads, counted at the Town as they are) × **2 passes** a season (about 120 passes in the first valley), shared with your own tractor's hiring out (ADR 0137): the business has **first claim**; the passes fall as builders buy neighbours' fields | Tenants as the godown's (chance 0.8 of a full letting) |
| Keeps | | As ADR 0134: potato a tenth of its spoilage, fruit a quarter |
| Target | Hired, profit about **55,000** a season (about 1 lakh of fees against the driver 24,000, wear 19,000, diesel about 7,000), payback **8 to 14 seasons**; measured on 200 seeds | Payback **15 to 25 seasons**; saves your rent (20 t at 1.00 a kg = 20,000 a season) and earns about 19,000 from letting, against 8,000 running cost |
| Cut first | Both are Could stories | |

### 3.10 Sharecropping and breed improvement (G10, US-334)

| Rule | Sharecropping | Breed improvement |
| --- | --- | --- |
| What | You give a **field** of yours (a farm acre that is not the yard, the cattle acre or a hand's own field) to a **townsperson**: an adult of a household with no town job (the ones who raise the "no work" petition, spec 026) | **Artificial insemination** for your own herd's cows (spec 012) |
| Terms | The tenant sows what pays best in season (a hand's own pick, spec 006 §3.8 and ADRs 0048, 0050) and pays for seed and fertiliser at market; at harvest **40%** of the crop goes into your store and **60%** is theirs, and a failed crop pays you nothing | **600** a cow with a vet's visit; a cow due to calve takes with a **55%** chance (a miss costs the 600) |
| Result | The tenant's household earns farm income (their budget, spec 014); **you need no hand** on that field; the crop's storage and sales are yours as ever | A heifer calf you keep (spec 025 §3.8's switch) inherits her mother's **breed step plus one**, up to **5**; each step adds **8%** to her milk (+40% at five steps); the step shows on the animal's card |
| Ending | You take the field back at a close, never mid-crop; the tenant leaves if the crop failed twice in a row | none |
| Differs from a lease | A flat lease (spec 024 §3.6) pays a steady 2.5% of land value; the share moves with the crop: it pays more in a good year and nothing in a bad one | |
| Cut first | Both are Could stories; either can be cut alone | |

### 3.11 Pensions, a provident fund and town-wide strikes (G11, US-335)

| Rule | Provident fund | Town-wide strike |
| --- | --- | --- |
| What | The **fifth benefit** (spec 028 §3.8), per employer, switched on its Settings tab or in People for your hands | A strike across **all your places** |
| Cost | **6% of each worker's wage** a season, paid into the worker's fund at each close upfront with the wage; the fund grows **1.5%** a season | no wages for the strike days |
| Effect | Motivation **+0.05**; the poaching and leaving-unhappy chances × **0.8** (the loyalty factor); employer reputation +1 once kept through a close. At retirement (an elder leaving work) the household receives the fund as a **pension over 10 seasons** | town happiness **−3** that season |
| Trigger | | At a close **two or more of your places** have a refused or ignored association demand (spec 028 §3.9) |
| Strike | | Every hired worker at every one of your places, and your hands, stops for **2 days** |
| Your answers | | **Settle:** all wages **+8%**, none for 4 closes, the strike ends. **Wait it out:** 2 days, then motivation **−0.10** everywhere |
| Mercy | | Never while you are away; never in the 2 seasons after a settlement; one strike a year at most |
| Honest value | A "Does it pay?" line with your own numbers (it pays in keeping a skilled worker, not in output) | The card says what the strike will cost in lost output and what Settle costs in wages |
| Cut first | A Could story | |

## 4. Data

| Definition | Field | Notes |
| --- | --- | --- |
| `town.json` | `police`, `fire`, `crimeSize` (ADR 0270) | §3.1 |
| `town.json` | `embankment` (a work and a plot, the town's share); the flood plain's reach is in `events.json` | §3.3 |
| `treasury.json` | the police and fire lines (upkeep only) and the embankment's upkeep; works for the three; the seventh policy (`tourism`) | §3.1, §3.3, §3.4 |
| `businesses.json` | `private_clinic`, `hotel`, `dairy_farm`, `tailor`, `carpenter`, `tractor_hire`, `cold_store` (era, use, needs, sizes, wages, rates, targets) | §3.2, §3.4, §3.5, §3.8, §3.9 |
| `goods.json` | `cloth`; furniture as a shop product | §3.8 |
| `events.json` | `flood` (a disaster, Monsoon weights), `recession` (a major, 2 seasons) with their effects | §3.3 |
| `managers.json` | `holding` (span 4, minimum 2, the effect steps 1, 0.9, 0.8, 0.7, base 24,000, share 0.03, discount 0.01 to 0.03 by stars) | §3.6 |
| `scholarships.json` (new) | subjects, seasons, the cost 12,000, the bond 8 seasons, the nurse's and engineer's gains | §3.7 |
| `benefits.json` | `provident` (share 0.06, growth 0.015, motivation 0.05, loyalty 0.8, pension seasons 10) | §3.11 |
| `workplace.json` | `strike` (places 2, days 2, settle 0.08, happiness −3, quiet seasons 2) | §3.11 |
| `livestock.json` | `breed` (cost 600, chance 0.55, step 0.08, steps 5); `dairyFarm` (shed size, milk, feed) | §3.5, §3.10 |
| strings | every screen, previewed first | |

**State** (the schemas current in Sprints 46 to 50; each hashed once used):

| Entity | Field |
| --- | --- |
| `TownshipState` | the flood's and recession's running state in `EventsState`; the embankment, police and fire built bits |
| `Business` | a hotel's rooms and nights, a dairy farm's herd count, a tractor's passes this season, a cold store's let tonnes, a holding's members |
| `CitizensState` | scholarship students (subject, seasons left, bond), a sharecropper's field, workers' provident funds |
| `LivestockState` | an animal's breed step |
| `PolicyState` | count 7 |

## 5. Commands and events

| Command | Parameters | Rejections | Effect |
| --- | --- | --- | --- |
| `CommissionWorks` | `police_station`, `fire_station`, `embankment` | the existing (the watchman's post may stand or not: the station replaces it) | the work |
| `FoundBusiness`, `EnlargeBusiness` | the new kinds | the use or the Town; one a kind where the spec says | the business |
| `SetFeePreset` (the hotel's rate, the clinic's fee), `SetShopPrice` | business, preset | not that kind | a preset (a clinic's from tomorrow) |
| `HireGeneralManager`, `DismissGeneralManager`, `JoinHolding`, `LeaveHolding`, `SetHoldingTarget` | applicant, business, target | span; a business you run; one with its own manager | the holding |
| `SponsorStudent` | citizen, subject | no secondary; not 18; cost; the doctor needs a clinic | a scholarship |
| `GiveShare` / `TakeBackField` | field, tenant | not a farm acre; no jobless adult | sharecropping |
| `Inseminate` | animal | not a cow due; cost | the 55% chance |
| `SetProvidentFund` | employer, on | none | the fifth benefit |
| `AnswerStrike` | settle or wait | no strike | the strike's end |
| `EnactPolicy`, `AnswerEvent` | `Tourism`; `flood`, `recession` | the existing | |

| Event | Payload | Emitted when | Consumers |
| --- | --- | --- | --- |
| `DisasterWarned`, `FloodStruck`, `EventRaised` (recession), `RecessionEnded` | the plain, the losses | the engine's roll and clock | cards, the away card |
| `StudentGraduated`, `BondBroken` | citizen, subject | the study ends; a post unpaid 2 closes | the card, the Chronicle |
| `StrikeCalled`, `StrikeEnded` | places, how | a close | the card |
| `HoldingReport` | the group's books | each close | the hub |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects on other systems | Reversibility |
| --- | --- | --- | --- | --- |
| Police and fire | the town's shares (1,60,000 and 1,20,000) and 11,000 a season | crime and fire losses fall | the budget | none |
| The private clinic | 3,00,000 and a doctor | capacity and a fee income | the public clinic's queue | close it |
| The embankment | the town's 2,00,000 share and 3,000 a season | floods cost a quarter | none | none |
| Prepare for a flood | 1,500 | half the loss | | per flood |
| Hotel, tourism | the building, 8,000 a season | guests, spending | crowding, happiness −2 | repeal after a season's wait |
| Dairy farm | sheds and animals | milk sales | feed at market | sell the business |
| A holding | 24,000 + 3% of profit | the managed uplift on up to four businesses | the span's dilution | dismiss any time |
| A scholarship | 12,000 a season | a bonded professional for 8 seasons | the household's income falls while studying | stop paying |
| The tailor, the carpenter, tractor hire, a cold store | their costs | their incomes | shared demand | close or sell |
| A share of a field | no hand needed | 40% of the crop | the tenant's household | take it back at a close |
| Artificial insemination | 600 a cow | breed steps over generations | | none |
| Provident fund | 6% of wages | loyalty, a pension | | switch off |
| Settle or wait out a strike | +8% wages or lost days | | motivation | per strike |

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code: **Preview 42** police and fire (the sheets, the placing, the overlay reach); **Preview 21** the private clinic and the hotel with the tourism policy; **Preview 22** the flood card, the embankment and the recession card; **Preview 23** the dairy farm, the holding and its report; **Preview 24** the scholarship card, *Your students* and the scholarship's graduates; **Preview 25** the Could stories (the tailor and carpenter, tractor hire and the cold store, sharecropping, breed, provident fund and the strike). Every number has a *Why?* in words.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The police station sends the watchmen home (no wage), its gain is 0.8 and it reaches homes near their posts too (ADR 0380); from the Town crime gets +1 per 10 residents above 350, at most +30 | `PoliceTests.Replaces`, `Gain`, `CrimeBySize`, `WatchPostTests.Outposts` |
| AC-2 | A fire on a building within the fire station's reach does 15% (the tower's halving on top); outside it, 35% | `FireStationTests.Reach`, `Damage` |
| AC-3 | The private clinic adds capacity and households choose by fee, stars, distance and wait | `PrivateClinicTests.Capacity_OverflowComes_AndThePublicQueueShortens`, `Choice_HalfAtTheUsualFee` |
| AC-4 | A flood is rolled only in the Monsoon, warned 48 hours ahead, never while away; its losses and Prepare and the embankment's cut are as §3.3 | `FloodTests.OnlyInTheMonsoon`, `NeverWhileAway`, `GroundFloorFamilies`, `BusinessesShutAndLoseStock`, `SownFields`, `Embankment`, `PlantsStop` |
| AC-5 | A recession lasts 2 seasons, prices and shop spending fall 8%, and the mercy rules hold | `RecessionTests.Effect`, `YourBusinessesBuyAtTheUsualPrices`, `NeverTwoAtOnce_AndItComesNowAndThen`, `FloodTests.MercyRules` |
| AC-6 | The hotel's guests, rates, stars and nights sold follow §3.4; the dharamshala is the rival | `HotelTests.Travellers_ComeByThePavedRoad`, `Rooms_FillByRateAndStars`, `ADaysNightsArePaid_AndCounted` |
| AC-7 | Tourism promotion costs 8,000, brings 60% more travellers, crowds the centre by 2 happiness points and works with no hotel | `TourismTests.Policy_BringsTravellersAndCrowdsTheCentre`, `Policy_PaidThenRepealed` |
| AC-8 | The dairy farm's herd, milk, feed, staff and sales follow §3.5 | `DairyFarmTests.ArrivesFull_AndEnlargesByKind`, `MilkIsASteadyAverage`, `AMorning`, `CloseSellsTheAnimals` |
| AC-9 | A holding's span, effect steps, pay and report follow §3.6 | `HoldingTests.Span`, `Pay`, `Report` |
| AC-10 | A scholarship's offer, study, return, post and bond follow §3.7; a broken bond is not refunded | `ScholarshipTests.Offer`, `Study`, `Bond` |
| AC-11 | The tailor and carpenter buy cloth and timber and take the clothing and household goods shares | `BazaarTests.Tailor`, `Carpenter` |
| AC-12 | Tractor hire and the cold store follow §3.9 and the business has first claim on the neighbours' acres | `TractorHireTests.Work`, `ColdStoreTests.Owned` |
| AC-13 | A share of a field gives 40% of the crop, nothing on a failed one, and ends only at a close | `ShareTests.Crop`, `Ends` |
| AC-14 | Insemination takes with a 55% chance and a kept heifer's breed step rises to 5, +8% milk a step | `BreedTests.Chance`, `Steps` |
| AC-15 | The provident fund and the town-wide strike follow §3.11, under the mercy rules | `ProvidentTests.Fund`, `StrikeTests.Trigger`, `Answers` |
| AC-16 | An older save loads with none of these | `MigrationTests.Schema37_Town`, `OlderSave_TakesTheMapsGround` (Sprint 46; later stories add theirs) |
| AC-17 | On 200 seeds: each business's targets; no money loop (a holding joined and left, scholarships, shares, insemination, a strike settled); the pace targets of every era hold | `GateTests.Hardware`, `Clinic`, `Flood`, `DairyFarm`, `Hotel` (Sprint 47; later stories add theirs) |
| AC-18 | Every sheet at 80, 100 and 125% text, every number with a *Why?* | `SheetLayoutCheck`, `WhyTests.EveryNumberHasWhy` |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| Private clinic, hired doctor | 8,000–25,000 a season | levers: fees, capacity |
| Hotel, 8 rooms, hired head | 20,000–60,000 a season | levers: the travellers, the rates |
| Dairy farm, one shed of 8 cows, hired herdsman | 30,000–55,000; payback 12–20 seasons (ADR 0280) | levers: feed, milk price |
| The same shed with 8 buffaloes | more a season than the cows and a longer payback, at every size (ADR 0318) | levers: the buffalo's milk |
| Tailor, carpenter | 4,000–12,000 a season | levers: fees, shares |
| Tractor hire, cold store | payback 12–20 and 15–25 seasons | |
| A holding | pays above a group profit set by the pass | levers: pay, the span's steps |
| Scholarships | a graduate's pay above day work returns the cost within 10 seasons for the household (measured: teacher and nurse 5.8, engineer 1.8, doctor 3.0; ADR 0298) | |
| Police and fire | a town left alone pays both upkeeps (11,000 a season) without going below zero; the size term keeps happiness and approval in their bands | levers: upkeep, shares, the size term |
| Flood, recession | a town with no preparation loses about a season's profit of one place; with the embankment a quarter | levers: odds, shares |

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Police and the fire station (2026-12-13) | A: a police station replacing the watchman's post (reach 1,500 m, 800 people, crime gain 0.8, four constables) and a fire station (reach 1,000 m, three firefighters, a fire does 15% instead of 35%); built and staffed by the treasury; the watchman counts again when the station is not working |
| G1 amended (2026-12-22, ADR 0270) | the district posts and pays the staff, the town pays 40% and the upkeep; crime grows with the town (+1 per 10 residents above 350, at most +30); the watchman stands down |
| G1 amended again (2026-12-22, ADR 0271) | the fire station reaches 1,500 m and stands east of the village |
| G2 The private clinic (2026-12-13) | A: a commercial business with a hired doctor (48,000), capacity for 250 people and 1,500 m reach on top of the public clinic, about half the visits go private at the usual fee plus the public clinic's overflow (ADR 0282), three fee presets (200, 300, 450), the same health effect; target 8,000–25,000 a season |
| G3 Floods, the embankment and recession (2026-12-13) | A: both events in the closed list; a Monsoon flood (about 3% a morning, warned 48 hours, never while away) hits ground-floor families (10% of savings), shops and businesses on the plain (stock, 2 days shut) and sown fields (20%), halved by Prepare, cut to 25% by a treasury-built embankment (5,00,000); a recession about every 3 years for 2 seasons (prices and shop spending −8%) |
| G4 The hotel and tourism (2026-12-13) | A: a hotel (8, 16, 24 rooms, three nightly rates) fed by about 40 highway travellers a day against the dharamshala, plus the seventh policy, tourism promotion (8,000 a season, travellers +60%, 2 happiness points of crowding at the centre), which works even with no hotel |
| G5 The dairy farm (2026-12-13) | A: a separate business with its own aggregate herd of up to three sheds (24 animals, ADR 0280), a herdsman and milkers, feed bought at market, milk where your herd's goes; your own two-shed herd is untouched |
| G6 The holding (2026-12-13) | A: a general manager who supervises up to four businesses that keep their own workers, applying a manager's style and target at 100%, 90%, 80%, 70%; paid 24,000 and 3% of the group's profit; one holding report |
| G7 Scholarships (2026-12-13) | A: you sponsor up to 2 secondary graduates a close at 12,000 a season for 3 to 6 seasons (teacher, nurse, engineer, doctor); they study away and return bonded for 8 seasons, filling a teacher's post, a clinic's nurse capacity (100 people), a skilled engineer's job or the private clinic's doctor; a bond broken by an unpaid post is not refunded |
| G8 The tailor and the carpenter (2026-12-13) | A: two sweet-shop-style shops with real inputs: the tailor buys cloth (a new good, 70 a metre) and takes the clothing share, the carpenter buys timber and takes a new 3% household goods share; hired shopkeepers, price presets, village rivals that never close; Could stories |
| G9 Tractor hire and a cold store (2026-12-13) | A: two separate businesses with own books: tractor hire (1–3 tractors of 6,00,000, a driver each, a rate around 550 an acre, first claim on neighbours' acres) and a cold store in the mandi town (10, 20, 40 t, stored at cost for you, the spare let at 1.20 a kg a season); either can be cut |
| G10 Sharecropping and breed improvement (2026-12-13) | A: both, small: a field given to a jobless townsperson on a 40% share (they pay inputs, a failed crop pays you nothing) and artificial insemination at 600 a cow with a 55% chance, a kept heifer inheriting her mother's breed step plus one up to five, +8% milk a step |
| G11 Pensions and strikes (2026-12-13) | A: the provident fund as the fifth benefit (6% of the wage into a fund growing 1.5% a season, motivation +0.05, loyalty ×0.8, a pension over 10 seasons at retirement) and a town-wide strike when two or more of your places have a refused association demand (2 days, Settle at +8% or Wait it out), under the mercy rules |
| G12 Time scale of the hotel and the dairy farm (2026-12-13, from the sprint review, ADR 0239) | A: one game day stands for about 22 nights of stays (a room sells up to 90 nights a season at real rates, travellers 40 a night); a buffalo gives 194 litres a game day (ADR 0060, ADR 0318); the farm's milk goes to your tea stall, your dairy, your food plant, then the co-op (the trader buys none; ADR 0280) |
| G13 Tractor hire and the cold store, targets (2026-12-13, from the sprint review, ADR 0239) | A: one tractor at 900 an acre-pass over the neighbours' farm acres × 2 passes (profit about 55,000, payback 8–14); the cold store with no keeper, 8,000 running cost and spare space let at the town's 1.00 (payback 15–25) |
| G14 Who can get a scholarship (superseded by ADR 0296: every family in the town) (2026-12-13, from the sprint review, ADR 0239) | A: your own households' 18-year-old secondary graduates only (0 to 2 a close, rare early); builders' homes and the old village's cohort have no individual people; posts stay open to migrants |

| G15 to G19 The flood's reach, the plants, the recession's prices, the embankment's payer and the flood's frequency (2026-12-22, US-318 plan check, ADR 0278) | A each: low ground within 3 acres; the plants stop 2 days; only selling prices fall; district-built, town 40%; 10% a Monsoon morning |

**Open:** none. Approved by the owner (2026-12-13).

## 11. Cut first

1. US-335 (pensions and the strike), US-334 (sharecropping, breed), US-333 (tractor hire, the cold store), US-329 (the tailor and carpenter): the Coulds, each alone.
2. Then, in ADR 0226's order: US-322 (scholarships), US-319 (the hotel and tourism), US-317 (the private clinic), US-320 (the dairy farm), US-321 (the holding).

Cut last: police and the fire station (US-314), floods and the embankment (US-318) (Should in the plan, but a Town with fire and flood and no answer to either is unfinished).

## 12. Art budget (ADR 0226 §8, ADR 0230)

| Picture | States |
| --- | --- |
| Police station, fire station, the embankment | open and going up (6) |
| The private clinic, the hotel (three sizes), the dairy farm (three sizes) | open and going up (16) |
| The tailor, the carpenter, the tractor-hire yard | open and going up (6); the cold store is a sheet picture only (off the map) |
| A flooded acre | water frames over an acre (2) |
| Goods icons | cloth, furniture |

About 32 pictures. **Budget: 30 MB computed** of 4A's 120 MB.
