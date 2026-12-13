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

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Police and the fire station (2026-12-13) | A: a police station replacing the watchman's post (reach 1,500 m, 800 people, crime gain 0.8, four constables) and a fire station (reach 1,000 m, three firefighters, a fire does 15% instead of 35%); built and staffed by the treasury; the watchman counts again when the station is not working |
| G2 The private clinic (2026-12-13) | A: a commercial business with a hired doctor (48,000), capacity for 250 people and 1,500 m reach on top of the public clinic, households choose by fee, stars, distance and wait, three fee presets (100, 150, 250), the same health effect; target 8,000–25,000 a season |

**Open:** G3 floods, the embankment and recession (US-318); G4 the hotel and tourism (US-319); G5 the dairy farm (US-320); G6 the holding (US-321); G7 scholarships (US-322); G8 the tailor and carpenter (US-329); G9 tractor hire and a cold store (US-333); G10 sharecropping and breed improvement (US-334); G11 pensions and strikes (US-335).
