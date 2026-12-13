# 043. Town services and growth: police and fire, the private clinic, floods and recession, the hotel, the dairy farm, the holding, scholarships, and the Could stories

- Status: Draft (gaps being closed one per message with the owner, from 2026-12-13)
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

Two civic buildings from the Town, commissioned by the treasury on the usual card (materials and masons, spec 025 §3.2, the budget guard), staffed like the watchman's post (townspeople take the posts; a post unpaid for `leaveCloses` closes falls vacant).

| Rule | Police station | Fire station |
| --- | --- | --- |
| Place | a public plot in the Town's centre, placed in Preview 20 | a public plot, placed in Preview 20 |
| Replaces | **the watchman's post** (the next rung of the safety ladder); the watchman counts again whenever the station is not working | new, replaces nothing |
| Cost, upkeep | 4,00,000; 6,000 a season | 3,00,000; 5,000 a season |
| Staff | **4** constables at 27,000 a season | **3** firefighters at 18,000 a season |
| Reach, capacity | 1,500 m, 800 people | 1,000 m (a building's own reach, not people) |
| Effect | crime gain **0.8** (the watchman's 0.5) on the Safety part and `crimeAt` (spec 026 §3.5) | a fire on a building within reach does **15%** of its book value (35% now); the water tower's halving still applies on top (spec 027); a business building shut for 2 days stays shut 2 days |
| Without staff or funding | no effect; the Safety part falls back | no effect |
| Shown | both on the coverage overlay, each with its sheet (staff, reach, what it does, *Why?*); a Codex card | |

### 3.2 The private clinic (G2, US-317)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Kind | A business of the Town on a **commercial** parcel (spec 036 §3.2), its own books (spec 016), one doctor hired from the hiring board (a migrant now, a scholarship graduate once spec 043 §3.7 exists) (you cannot run it yourself) | building 1,80,000, equipment 1,20,000, 48 hours to build |
| Doctor | A worker of kind *doctor*, skill by the board's rules (spec 015) | wage 48,000 a season |
| Capacity, reach | It adds capacity for **250 people** and reaches **1,500 m**; the sickness cut and the health-care need are the public clinic's (spec 023 §3.2), whichever clinic a family uses | 250, 1,500 m |
| Customer choice | Households choose between the public clinic (free, capacity 400, a wait when full) and the private one by spec 017's rule: fee, stars, distance, the wait | |
| Fees | Three presets a visit: 100, 150, 250 coins; a visit happens when a person is sick (the sickness chance, spec 023); the fee comes out of the household's health-care budget (the chemist's share first) | 150 |
| Stars | Spec 017's stars (0–5, a tenth a day) by the fee against the reference, the wait and the doctor's skill | |
| Target | Hired doctor, at the usual fee: 8,000 to 25,000 a season; a poor town's clinic may lose money, which the plan shows | measured on 200 seeds |
| Shown | The clinic's sheet (visits, fees, stars, doctor, its books); the founding card names the public clinic's queue and the town's income | |

### 3.3 Floods, the embankment and recession (G3, US-318)

Two events in spec 027's closed list, under its engine: one roll at 6:00, at most two cards waiting, the four mercy rules, a disaster warned `warningHours` (48) ahead and slid to your next live moment while you are away. Never applied while away.

| Rule | Flood | Recession |
| --- | --- | --- |
| When | Only in the **Monsoon**; about a **3%** chance on a Monsoon morning (the engine's weights), a disaster, warned 48 hours ahead | about once in **3 game years** (a major, rolled in any season but not the Monsoon's first week), lasting **2 seasons** |
| What it hits | The **flood plain**: acres within one acre of a river tile. **Ground-floor families** there lose **10% of their savings** (goods spoilt; first-floor families, and every household in a pucca house's upper floor, lose nothing); **shops and businesses** there lose their stock and shut 2 days; **sown fields** there lose **20%** of the standing crop (crop insurance pays, as it does for luck, spec 027 §3.6) | The trader's prices fall **8%** for every good; shops' customers spend **8% less**; your businesses' sales feel it; no job is lost by the event itself |
| Your answers | Warned: **Prepare** (1,500 flat) halves each loss. Unanswered, the loss is taken in full | Warned a season ahead? No: it is announced when it starts; the card offers **Hold cash** (nothing to buy) and says how long it lasts and what to keep in reserve |
| The embankment | A **treasury work** along the Town's bank: **5,00,000**, upkeep **3,000** a season, built with materials and masons (spec 025 §3.2) on a public plot; with it a flood's losses are **25%** of the above (12% with Prepare); it needs its upkeep line paid or it does not count | |
| Shown | The event card (amber for the flood, its countdown), the embankment's sheet, the flood plain on the coverage overlay, a Codex card *Water comes back*; each figure has a *Why?* | | (owner, one per message)

### 3.4 The hotel and the tourism promotion policy (G4, US-319)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Hotel | A business of the Town on a **commercial** parcel, its own books, three sizes by enlarging: **8, 16, 24 rooms** with **4, 8, 12** posts (the crew rule, spec 038 §3.1) and a head (manager, or you) | building and equipment set by the economy model; the smallest about 3,60,000 together |
| Guests | **Highway travellers who stop**: about **40 a day** while the main road is paved (× the road's condition factor, spec 039 §3.3), chosen by price, stars and the wait against the town's **dharamshala** (a fixed rival: 250 a night, no stars). A guest needs a room for a night | 40 a day |
| Rates | Three presets a night: **400, 600, 900** | 600 |
| Stars | Spec 017's stars by the rate against the reference, the wait and the head's skill | |
| Spending | Each guest eats a meal at your restaurant if you have one (spec 028 §3.7) and spends a little in the shops | |
| Tourism promotion | The **seventh policy**, a line in the Policies department: **8,000** a season; travellers **+60%**; while it runs, the acres within the centre's reach lose **2 happiness points** (crowding); it never pays your own businesses; works with no hotel too (the shops and the restaurant take the travellers) | lag 1 season, repeal wait as the others |
| Target | Hired head, at the usual rate: 20,000 to 60,000 a season for 8 rooms | measured on 200 seeds |
| Shown | The hotel's sheet (rooms, nights sold, rate, stars, guests, books); the policy's sheet with what it brings (travellers, spending) against what it costs (the line, the crowding) | |

### 3.5 The dairy farm (G5, US-320)

A new business, separate from your own two-shed herd (ADR 0136 §3: that herd's two-shed limit stays); its herd is counted in aggregate, not as individual animals.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Kind | `dairy_farm`, on an **agricultural** field of yours (spec 036 §3.2), own books (spec 016), from the Town | |
| Sheds | Sizes by enlarging: **1, 2 or 3 sheds** of 4 animals each (up to **12**), each shed built with materials and masons like any building | a shed set by the economy model, about 1,50,000 with its animals |
| Animals | Buffaloes or cows, as spec 012: bought at the fair at the animal's price; milk a day by spec 012's average per lactation (a buffalo about 8 litres) | |
| Staff | A **herdsman** as the head (hired from the board, or you) and **2, 3 or 4 milkers** (the crew rule, spec 038 §3.1) by size | head 30,000, post 18,000 |
| Feed | Bought each day at market price (green fodder, straw, feed); no fields of the farm are tied to it | |
| Sales | Milk to the **co-op by fat**, to **your own dairy** at the co-op price + 2, or to the trader, whichever pays most that day (as spec 016's dairy chooses its milk) | |
| Targets | A hired herdsman, at the usual prices: 25,000 to 70,000 a season for four animals; payback 8 to 14 seasons | measured on 200 seeds |
| Not here | Breed improvement is §3.10; your own herd keeps its two sheds | |

### 3.6 The holding (G6, US-321)

| Rule | Behaviour | Default |
| --- | --- | --- |
| What it is | A **general manager** over **2 to 4** of your businesses. Each keeps its own hired worker or crew (ADR 0164's "a manager is the business's one worker" holds for an ordinary manager; a holding's businesses are not managed in that way) | |
| What he does | Applies a manager's **style** and **target** (spec 028 §3.2) to each business in the holding and cuts its mis-set days by his skill (1 to 5 stars, the same table) | |
| Span | His effect on each business is **100%, 90%, 80%, 70%** for the first, second, third and fourth he covers; a fifth needs a second holding | 4 at most |
| Pay | A base of **24,000** a season plus **3%** of the group's positive profit (nothing on a loss); he asks for a raise as skill grows, like any worker (spec 015) | |
| Report | One **holding report** at each close: the group's books with a line for each business, his style, target met or missed, what he changed and why; a *Why?* on each | |
| Passive | The group counts as passive income as a hired or managed business does; you can drop a business from the holding or dismiss him at any time (severance as for workers); a business you run yourself cannot join | |
| Expected | A holding pays when the businesses are big enough that the managed uplift (8 to 13% of profit, ADR 0164) exceeds his pay; below that it costs you | measured on 200 seeds |

### 3.7 Scholarships and locally trained professionals (G7, US-322)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Offer | At each close up to **2** secondary graduates aged **18** of households in your town (yours, builders', the old village's) are offered on a card: the family, the marks (the school's skill draw), the subjects open to them | 2 a close |
| Subjects | **Teacher** 3 seasons; **nurse** 3; **engineer** 4; **doctor** 6 (only while you own a private clinic, §3.2). You choose; the card says what each becomes | |
| Cost | **12,000 a season** while the student studies (fees and living away), paid by you (Gifts to the village, outside farm profit), upfront at each close; stop paying and the student comes home with nothing finished | 12,000 |
| Study | The student leaves the town for the study (not a resident; the household's income falls by what the student brought), then returns **bonded for 8 seasons** as that professional | |
| Professionals | A **teacher** fills a district teacher's post (district-paid, spec 036 §3.6); a **nurse** adds capacity for **100 people** to the public clinic; an **engineer** is a skilled hand your construction firm or food plant can hire (wage +40%, output +10%); a **doctor** takes the private clinic's post (§3.2). Wages are the employer's | |
| The bond | For 8 seasons the professional works only in town in that post; if the post goes unpaid for 2 closes or is not filled, the professional leaves and the money is not refunded. After the bond, the professional is an ordinary citizen of that trade | 8 seasons, 2 closes |
| Shown | The scholarship card (the family and marks), a *Your students* section in the secondary school's sheet (who studies what, seasons left, what it costs, the bond), a Codex card; a *Why?* on each figure | |

### 3.8 The tailor and the carpenter (G8, US-329)

Two small shops from the Village, built like the sweet shop (spec 017): a rented square pitch (3,000 a season) or your own commercial acre, one hired shopkeeper, price presets, stars, customer choice against a rival that never closes ("the village tailor", "the village carpenter", as the grocer and tea stall).

| Rule | Tailor | Carpenter |
| --- | --- | --- |
| Buys | **Cloth** (a new good the trader sells, about **70** a metre, 3 m a shirt) | **Timber** (the existing good, from the trader) |
| Makes | Garments stitched to order, a fee of about **180** a piece | Furniture and repairs: a cot, a table, a mend |
| Demand | The households' **clothing share** (`clothingShare` 8% of income, spec 014), spent in town when a tailor stands | A new **household goods** share, **3%** of a household's income: furniture when a family moves in, then repairs through the years |
| Staff | One shopkeeper, 12,000 a season | One shopkeeper, 15,000 a season |
| Presets | Three price levels around the reference | Three price levels around the reference |
| Target | Hired, at the usual price: 4,000 to 12,000 a season | Same |
| Cut first | Both are Could stories: first in line to go if 4A runs over (ADR 0226) | |

### 3.9 Tractor hire and a cold store of your own (G9, US-333)

Two separate businesses, each with its own books; either can be cut alone.

| Rule | Tractor hire | Cold store |
| --- | --- | --- |
| Kind | `tractor_hire`, on an **agricultural** or industrial yard of yours, from the Town | `cold_store`, in the **mandi town** (off the map, like the godown, spec 013 §3.4), from the Town |
| Size | **1, 2 or 3** tractors by enlarging (6,00,000 each, bought by the business, 60-season life, spec 013 §3.5's price and wear) | **10, 20 or 40 tonnes** (6,00,000 for 20 t) |
| Staff | A hired **driver** a tractor (the crew rule): 24,000 a season | One **keeper**: 24,000 a season |
| Running cost | Diesel and repairs as spec 013 §3.5 (a tractor's day) | Power **4,000** a season |
| Work, price | **8 acres a day** a tractor for neighbours; a rate you set by three presets around **550** an acre (80% of the day's hire is your own tractor's rule, ADR 0137) | Your farm stores at **cost** (no rent); spare space is let to townspeople and traders at **1.20 a kg a season** with a tenant chance like the godown's |
| Demand | The neighbours' acres to plough or sow each season, shared with your own tractor's hiring out (ADR 0137): the business has **first claim** | Tenants as the godown's (chance 0.8 of a full letting) |
| Keeps | | As ADR 0134: potato a tenth of its spoilage, fruit a quarter |
| Target | Payback **12 to 20 seasons** hired; a fleet kept busy is what pays, a single tractor never does (ADR 0137) | Payback **15 to 25 seasons**; saves your rent (20 t at 1.00 a kg = 20,000 a season) and earns letting |
| Cut first | Both are Could stories | |

### 3.10 Sharecropping and breed improvement (G10, US-334)

| Rule | Sharecropping | Breed improvement |
| --- | --- | --- |
| What | You give a **field** of yours (a farm acre that is not the yard, the cattle acre or a hand's own field) to a **townsperson**: an adult of a household with no town job (the ones who raise the "no work" petition, spec 026) | **Artificial insemination** for your own herd's cows (spec 012) |
| Terms | The tenant sows what pays best in season (a hand's own pick, spec 012's rule) and pays for seed and fertiliser at market; at harvest **40%** of the crop goes into your store and **60%** is theirs, and a failed crop pays you nothing | **600** a cow with a vet's visit; a cow due to calve takes with a **55%** chance (a miss costs the 600) |
| Result | The tenant's household earns farm income (their budget, spec 014); **you need no hand** on that field; the crop's storage and sales are yours as ever | A heifer calf you keep (spec 025 §3.8's switch) inherits her mother's **breed step plus one**, up to **5**; each step adds **8%** to her milk (+40% at five steps); the step shows on the animal's card |
| Ending | You take the field back at a close, never mid-crop; the tenant leaves if the crop failed twice in a row | none |
| Differs from a lease | A flat lease (spec 023 §3.9) pays a steady 2.5% of land value; the share moves with the crop: it pays more in a good year and nothing in a bad one | |
| Cut first | Both are Could stories; either can be cut alone | |

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Police and the fire station (2026-12-13) | A: a police station replacing the watchman's post (reach 1,500 m, 800 people, crime gain 0.8, four constables) and a fire station (reach 1,000 m, three firefighters, a fire does 15% instead of 35%); built and staffed by the treasury; the watchman counts again when the station is not working |
| G2 The private clinic (2026-12-13) | A: a commercial business with a hired doctor (48,000), capacity for 250 people and 1,500 m reach on top of the public clinic, households choose by fee, stars, distance and wait, three fee presets (100, 150, 250), the same health effect; target 8,000–25,000 a season |
| G3 Floods, the embankment and recession (2026-12-13) | A: both events in the closed list; a Monsoon flood (about 3% a morning, warned 48 hours, never while away) hits ground-floor families (10% of savings), shops and businesses on the plain (stock, 2 days shut) and sown fields (20%), halved by Prepare, cut to 25% by a treasury-built embankment (5,00,000); a recession about every 3 years for 2 seasons (prices and shop spending −8%) |
| G4 The hotel and tourism (2026-12-13) | A: a hotel (8, 16, 24 rooms, three nightly rates) fed by about 40 highway travellers a day against the dharamshala, plus the seventh policy, tourism promotion (8,000 a season, travellers +60%, 2 happiness points of crowding at the centre), which works even with no hotel |
| G5 The dairy farm (2026-12-13) | A: a separate business with its own aggregate herd of up to three sheds (12 animals), a herdsman and milkers, feed bought at market, milk to the co-op, your dairy or the trader; your own two-shed herd is untouched |
| G6 The holding (2026-12-13) | A: a general manager who supervises up to four businesses that keep their own workers, applying a manager's style and target at 100%, 90%, 80%, 70%; paid 24,000 and 3% of the group's profit; one holding report |
| G7 Scholarships (2026-12-13) | A: you sponsor up to 2 secondary graduates a close at 12,000 a season for 3 to 6 seasons (teacher, nurse, engineer, doctor); they study away and return bonded for 8 seasons, filling a teacher's post, a clinic's nurse capacity (100 people), a skilled engineer's job or the private clinic's doctor; a bond broken by an unpaid post is not refunded |
| G8 The tailor and the carpenter (2026-12-13) | A: two sweet-shop-style shops with real inputs: the tailor buys cloth (a new good, 70 a metre) and takes the clothing share, the carpenter buys timber and takes a new 3% household goods share; hired shopkeepers, price presets, village rivals that never close; Could stories |
| G9 Tractor hire and a cold store (2026-12-13) | A: two separate businesses with own books: tractor hire (1–3 tractors of 6,00,000, a driver each, a rate around 550 an acre, first claim on neighbours' acres) and a cold store in the mandi town (10, 20, 40 t, stored at cost for you, the spare let at 1.20 a kg a season); either can be cut |
| G10 Sharecropping and breed improvement (2026-12-13) | A: both, small: a field given to a jobless townsperson on a 40% share (they pay inputs, a failed crop pays you nothing) and artificial insemination at 600 a cow with a 55% chance, a kept heifer inheriting her mother's breed step plus one up to five, +8% milk a step |

**Open:** G11 pensions and strikes (US-335).
