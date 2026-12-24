# 042. Industry and pollution: the food plant, power, smoke and noise, pollution limits, treatment and sewage plants, recycling

- Status: Approved (owner, 2026-12-13; G1 to G6 closed one per message)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Businesses, City building, Governance and public finance, Roadmap (Phase 4A)
- Related ADRs: 0226 (§9 the food plant, §10 land uses and the buffer, §13), 0230 (the art budget), 0236
- Depends on specs: 025 (utilities, smoke), 036 (the estate, ready plots, the buffer), 038 (the crew, the mill), 039 (roads, haulage), 021/022 (the treasury, policies)
- Stories: US-162 (the food processing plant and power need, 8, S45), US-312 (pollution and noise, limits, the overlay, 5, S45), US-315 (the treatment and sewage plants, 5, S46), US-330 (recycling, 3, S49)

## 1. Goal

The town gets its first factory: the farm's potatoes, maize, fruit and milk leave as packed goods and give the town jobs, and the factory's smoke and noise cost the people who live near it.

**Lesson:** processing adds value and jobs; every factory has neighbours who pay for its smoke and noise; the town can make industry pay its way (limits, cleaner utilities) or accept the cost.

## 2. Scope

**In:** the food plant (§3.1); power (§3.2); smoke and noise (§3.3); the pollution limits policy (§3.4); the water, sanitation and waste ladders' next steps (§3.5); the river downstream (§3.6).

**Out:** the textile mill and furniture factory (4B); traffic noise and the traffic overlay (4B, ADR 0231); power from waste, solar and wind (4B).

## 3. Rules and formulas

*Drafted gap by gap with the owner; a section is filled when its gap is closed (§10).*

### 3.1 The food plant (G1, US-162)

From the Town, on an industrial parcel that is ready (road, power, water; spec 036 §3.4). One plant, crewed like the mill (spec 038 §3.1), enlarged by size.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Machine (G8) | A new `PlantRules` and `PlantState` beside the mill's, reusing the crew and wage code, the power bill, haulage and the settlement pattern; the mill's own code and saves are untouched. Per line: an on/off switch and its own daily setting | |
| Lines | **Four**, each a recipe you switch on or off: potato → **chips** (4 kg a kg), maize → **cornflakes** (2 kg a kg), fruit → **fruit pulp** in cartons (1.5 kg a kg), milk → **packed milk** pouches (a litre a litre). **Fruit** is one line that takes all four fruits (banana, papaya, guava, mango): your own first by the setting, cheapest first, then the valley's cheapest first (G9); each fruit only while it pays and, for the valley's, only in its own season (owner, 2026-12-20: mango in summer, guava in the monsoon and winter, banana and papaya all year). **Milk** is bought from the neighbours like the dairy does, at the co-op's price that morning + 2, after your stall and dairy have had theirs, only while it pays (G10) | numbers set by the economy model |
| Goods | Four new goods, priced at 2.2 times (chips), 2.1 (cornflakes), 1.7 (fruit pulp) and 1.4 (packed milk) what their inputs cost, which covers packing, power and wages (G7, 2026-12-13: it was 2.2 to 3.5, which paid a small plant 5–8 lakh a season against a target of 50,000–1,50,000; G20, 2026-12-20: with the valley limit by size, tuned on 200 seeds) | |
| Buying | **Your own crop:** potato, maize and fruit only up to a **daily setting** (none, 500 kg, 2 t, all; default 500 kg), never what a running forward contract still needs (the rule of the rice and flour mills, ADR 0236), at the market price; then the valley's, at the regional price + 3% commission, **up to the valley's daily trade volume for that good** (`traderBuyPerDay`: potato 3 t, maize 2 t, the four fruits 0.8 t together; milk 500 L, G14; **once for a small plant, twice for a medium, three times for a large**: a wider catchment, owner 2026-12-20, G20), which your own crop is not counted against. **Your own milk** goes first to your tea stall (ADR 0091), then your own dairy (spec 016); the plant takes it only by its own daily setting (default none), the rest goes to the co-op as today. A line runs only while it pays ("Buying potato would lose 0.40 a kg today") | |
| Selling | Your kirana first at market price (it stocks chips, cornflakes and packed milk, not pulp; the restaurant has no use for packets), then the village (a thin local market: chips 40 kg, cornflakes 20 kg, fruit pulp 10 kg, packed milk 30 L a day, placeholders tuned in T4), then the wholesaler at 0.95 of market (0.963 once haulage arrives, spec 039) (G11) | |
| Crew | Small 10, medium 20, large 30 posts, a head (foreman) hired or you; enlarging as the mill | head 36,000, post 30,000 a season |
| Size | Small 10 posts, 15 t of inputs a day; medium 20, 32 t; large 30, 50 t. Hours 7–19 | |
| Building and machines | Small 3,60,000 + 5,40,000; medium 6,60,000 + 9,90,000; large 10,80,000 + 16,20,000 (80 and 40 seasons), 72 hours to build | |
| Prices of the new goods | Chips **70** a kg, cornflakes **83**, fruit pulp **125**, packed milk **82** a litre (G20; were 64, 76, 114 and 75; 4 kg of potato at 8, 2 kg of maize at 20, 1.5 kg of fruit at about 50, a litre of buffalo milk at 57.5); a hired plant lands at 88,800 (small), 1,95,500 (medium) and 2,90,400 (large) a season, paybacks 10.1, 8.4 and 9.3, measured on 200 seeds; each follows its raw good's season factor like the mill's rice (spec 038 G11) | indexed |
| Jobs in town | Each post held by a townsperson is a town job (spec 036 §3.7) | |
| Targets | Hired, at base prices, a season: small 50,000–1,50,000, medium 1,20,000–3,00,000, large 2,00,000–4,50,000; payback 6–12 seasons; run by you more (spec 038 §3.3's rule) | measured on 200 seeds |

### 3.2 Power (G2, US-162)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Which power | The food plant needs **the grid** (spec 025's grid connection, 2,40,000): the generator can light homes and run a mill, but a factory's load is too big for it. The plot checklist says "Power: the grid" for the plant; the mill keeps "the grid or the generator". **On any plot, the estate's included** (G12): a new plot need, *the grid*, beside road, power and water, satisfied when the grid work is built and not switched off; the founding card refuses with its reason and the way to build it | |
| Each hour | While the grid works the plant runs its hours. If the grid stops (its upkeep went unpaid, so spec 025's utility is not working), the plant is **idle that hour**: the crew is still paid (spec 038 §3.1), the sheet says "No power: the plant is idle" and an alert is raised once | |
| Cost | Electricity a kg of input, like the mill's (spec 038 §3.3), as a line in the plant's books | set by the economy model |
| Why | The grid gets a reason beyond homes: without it the Town's first factory cannot open | |

### 3.3 Smoke and noise: one rule for every source (G3, US-312)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Sources | Each source has a **reach** and two effects: **smoke** (lowers the land value of acres in reach and the health of homes there) and **noise** (lowers land value and a little happiness, never health). Kiln, generator and food plant: smoke and noise; rice and oil mill, truck depot: noise and some smoke; construction yard: noise only | numbers set by the economy model; the kiln's and generator's smoke keep spec 025's values |
| Bands | An effect is full within **a third** of the reach, **60%** to two thirds, **30%** to the edge, so a plot farther from the homes costs less | 1, 0.6, 0.3 |
| Caps | An acre never loses more than spec 025's cap in smoke (land value 0.10, health 0.08) and its own cap in noise (land value 0.05, happiness 3 points) | |
| Overlay | One **Pollution** layer shows the worse of smoke and noise for each acre in five steps (one hue); a tap on an acre lists every source reaching it, which effect it has there and by how much; the buffer rule's refusal ("No: this acre touches homes") names the source | |
| Starting values | Reach, smoke (land value, health), noise (land value, happiness points): kiln 150 m (0.04, 0.03; 0.02, 1); generator 250 m (0.06, 0.05; 0.03, 1); food plant 300 m (0.06, 0.04; 0.04, 1); rice and oil mill 150 m (0.01, 0.01; 0.03, 1); truck depot 200 m (0.01, 0.01; 0.03, 1); construction yard 120 m (0; 0.03, 1) | economy model tunes |
| Where counted | Every acre in reach, yours or not; the homes counted are houses standing (yours, builders', the old village's, hands' huts) | |
| While open (G15) | A source pollutes while it stands **open**: a kiln or plant that is closed or still being built, or a generator the grid has replaced, takes nothing from its acres (a kiln open in the Monsoon still counts: it is read from what stands, not from its work that day) | |
| The old sources (G19) | The bands apply to every source, the kiln's and generator's too; spec 025's values are their **centre** values (an acre far from the kiln loses less than today's flat figure, about half over the whole footprint); the caps stay; the old tests take new numbers and the balance pass re-checks the kiln | |
| Overlay layer (G17) | **Pollution** is a layer of its own in the chooser; the smoke hatch inside Coverage is removed, so Coverage is about services only; the layer is locked until the first source stands; a tap card lists each source reaching the acre with its smoke and noise there and whether the limits halve it | |
| Why | Each figure has a *Why?* in words: the sources, the band, the cap | |

### 3.4 The pollution limits policy (G4, US-312)

The sixth policy, after spec 022's five (meals, subsidy, grant, minimum wage, rent control); the same machinery: a line in a department, paid in full or paused, a lag of one season, a wait of a season after repeal, three policies at most.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Effect | Every source's smoke and noise (§3.3) are cut to **50%** | 0.5 |
| Cost to the town | An **inspector**, a line in the Policies department | 2,000 a season |
| Cost to industry | Each of **your** polluting businesses (kiln, food plant, rice and oil mill, truck depot, construction yard) pays a **compliance cost** of **5%** of its season's sales (filters, a monitor), taken at each close from its own cash (overdraft allowed, a firm never closed by it) as the new expense line **Compliance** in its own books (G16; a new account, save schema 36); none when it sold nothing | 5% |
| Firms leaving | None in Phase 4A: the only industrial firms are yours, and a policy never closes them. The policy's sheet says so ("no outside factory has opened yet"); outside factories bring it with the City | |
| Shown | The policy's sheet: what it saves (the land value kept on the acres you own near a source, and the homes spared a health loss, in words and coins) against what it costs (the inspector, and your compliance listed by business); a *Why?* on each; worked out live from today's sources; with no source standing it says "No factory has opened yet. Nothing to limit." and warns that adopting it would only cost money (G18) | |

### 3.5 The next steps of the three ladders (G5, US-315, US-330)

Each next step **replaces** the one before it, as the grid replaces the generator (spec 025 §3.1): it is a utility commissioned by the treasury on a card, built with materials and masons (spec 025 §3.2), its upkeep and operator lines in the budget.

| Step | Replaces | Cost, upkeep, staff | Reach, capacity | Gives, beyond ending the penalty |
| --- | --- | --- | --- | --- |
| **Water treatment plant** | the water tower | 3,00,000; 5,000 a season; the district's operators (ADR 0273) | the whole town, 1,500 people; needs the grid | health +0.02, land value +0.03 in the town |
| **Sewage plant** | the drains | 2,40,000; 4,000 a season; the district's operators (ADR 0273) | the whole town, 1,500 people | land value +0.03; it keeps the river clean (§3.6) |
| **Recycling** | nothing: added to waste collection, which it needs (ADR 0304) | 1,20,000; 4,000 a season | the whole town, 1,000 people, the post's reach raised to the same | Belonging +0.03; sorted waste earns the treasury 1,500 a season |

- **Recycling is an exception** (ADR 0304): the collection post and its collector stay, and it works only while they do. It stands on the post's acre.
- **The plants need no old step** (ADR 0273): they can be built directly. **An old step that stands stays** and counts again whenever the new one is not working (its upkeep or the grid unpaid), so a service never falls below what the town had; while the new one works the old one counts for nothing and its upkeep stops.
- **Short of money** (ADR 0275): a plant works while the Utilities department's condition is at least 75%, so it stops before the old step, which keeps working down to 50%. Below 50% neither works.
- Capacity counts people as the tower's does: past it, new homes stop (water) or the penalty returns (spec 025).
- Numbers are starting values; the economy model tunes them.

### 3.6 The river downstream (G6, US-315)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Quality | A number **0 to 100**, read at each close, 100 at the Town's start. It moves **10 points a close** toward `100 − load` | |
| Load | **Sewage:** 60 × the share of residents (every resident, spec 036) not served by a working **sewage plant**; the drains alone count as half served (they carry it to the river). **Effluent:** the food plant 10, 20 or 30 by size and the rice and oil mill 5, 10 or 15 by size, each halved under the pollution limits (§3.4); an idle plant adds none | |
| States | **Clean** 70 or more, **murky** 40 to 69, **foul** under 40 | |
| Effects | The **environment reputation** (spec 026) takes a river part: 0 clean, −8 murky, −15 foul. **Bank acres** (touching a river tile) lose land value: 0.02 murky, 0.04 foul. **Canal-irrigated fields lose 5% yield when foul** (polluted water; spec 013's canal) | |
| Shown | The Town sheet's *River* row: its state, the load's parts, what it costs; a *Why?* in words; a Codex card *A river is downstream of everyone* | |

## 4. Data

| Definition | Field | Notes |
| --- | --- | --- |
| `businesses.json` | `food_plant`: era `town`, use `industrial`, `needs` road, **grid**, water; `crew` sizes (posts, tonnes a day, building, equipment), `plant` lines (input, output, ratio, power a kg, fee), wholesale share | §3.1 |
| `goods.json` | `chips`, `cornflakes`, `fruit_pulp`, `packed_milk` (base price, season factors, spoilage) | the economy model sets the numbers |
| `township.json` | `smoke.sources` become `emissions.sources` (reach, smoke, noise per source; bands, caps); `utilities`: `treatment`, `sewage`, `recycling` (place, work, upkeep line, reach, capacity, what they give; no operator line for the plants, the district pays them, ADR 0273) | §3.3, §3.5 |
| `township.json` | `river` (the load's weights, 10 points a close, the states, the effects) | §3.6 |
| `treasury.json` | the lines of the three plants and the inspector; `policies.pollutionLimits` (cut 0.5, compliance 0.05, inspector 2,000, lag 1) and its line; works `water_treatment`, `sewage_plant`, `recycling_centre` | §3.4, §3.5 |
| strings | the plant, the lines, the overlay, the policy, the river, the Codex card | previewed first |

**State** (the schema current in Sprint 45; each hashed once used):

| Entity | Field |
| --- | --- |
| `Business` | the food plant's lines on or off, today's grams by line, the books' compliance line |
| `TownshipState` | `UtilitiesBuilt` gains three bits; the river's quality and its last load; the sixth policy's state in `PolicyState` (count 6) |

**Processing order:** at the close, the treasury pays and the policies move; then the river is read from the plants working and the people served, and the overlay and the land values are read; the plant runs its hours and checks the grid each hour.

## 5. Commands and events

| Command | Parameters | Rejections | Effect |
| --- | --- | --- | --- |
| `FoundBusiness`, `EnlargeBusiness` | the existing commands with `food_plant` | not the Town; not a ready plot (no grid); one already | the plant |
| `SetPlantLine` | business, line, on or off | none; not a plant | switches a line |
| `EnactPolicy`, `RepealPolicy` | `PollutionLimits` | the existing rejections | the sixth policy |
| `CommissionWorks` | `water_treatment`, `sewage_plant`, `recycling_centre` | the existing rejections; the grid missing (water) | the next step |

| Event | Payload | Emitted when | Consumers |
| --- | --- | --- | --- |
| `PlantIdle` | business, why (no grid) | the first idle hour after a working one | alerts, the sheet |
| `RiverChanged` | quality, state | a close that moves the state | the Town sheet, the Chronicle, the Codex |
| `UtilityStepBuilt` | step | the plant opens | the Chronicle, the away card |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects on other systems | Reversibility |
| --- | --- | --- | --- | --- |
| Found the food plant | 9,00,000 and the crew's wages, the grid first | jobs and packed-goods sales, 6–12 seasons' payback | smoke and noise on homes near it; the river's load | close it (the books sell off) |
| Pick the plot | the buffer rule's reach | farther from homes, less pollution | a plot far from the road costs the trucks (spec 039) | lease or sell |
| Switch a line off | the margin of that line | none | that crop goes to the trader | any day |
| Pollution limits | 2,000 and 5% of your plants' sales | half the smoke and noise | the Policies slot | repeal; a season's wait |
| Build the treatment and sewage plants | 3,00,000 and 2,40,000, upkeep | growth past 400 people, a clean river | the grid and the budget | none |
| Recycling | 1,20,000 | Belonging, 1,500 a season back | the budget | none |

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code: **Preview 37** the plant (research and plan, the founding card, its sheet with the four lines, the idle state); **Preview 38** the pollution overlay, a tap on an acre, the buffer refusal, the policy's sheet; **Preview 43** (planned as 19) the Town sheet's *River* row and the ladders' new steps. Every number has a *Why?* in words.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The plant is founded only in the Town on a ready industrial plot with the grid; a plot with only the generator is refused with its reason | `PlantTests.Ready` |
| AC-2 | Four lines run on their recipes and ratios, each only while it pays, and the packed goods are priced as §3.1 | `PlantTests.Lines`, `PlantTests.Prices` |
| AC-3 | With the grid stopped the plant is idle, the crew paid, an alert raised once | `PlantTests.NoPower` |
| AC-4 | Sales go to your shops, then the village, then the wholesaler at 0.95 | `PlantTests.Selling` |
| AC-5 | An acre's smoke and noise fall in three bands, are capped, and the pollution limits halve them | `EmissionTests.Bands`, `Caps`, `LimitsHalveEverySource` |
| AC-6 | The overlay shows the worse of the two in five steps; a tap lists the sources; the buffer's refusal names one | `EmissionViewTests.Overlay`, `Tap`, `BufferReason` |
| AC-7 | The sixth policy costs the inspector and 5% of your plants' sales and never closes a firm; a firm gone is not modelled | `PolicyTests.PollutionLimits` |
| AC-8 | Each next step replaces the old one, the old one counts again when the new is not working, capacity lifts the growth cap | `LadderTests.Replace`, `Fallback`, `PlantKeepsWaterAndFire`, `Capacity` |
| AC-9 | The treatment plant needs the grid; recycling gives Belonging and 1,500 a season (with US-330) | `LadderTests.Gates`; `LadderTests.Recycling` (US-330) |
| AC-10 | The river moves 10 points a close toward its load; its states, the environment part, the bank acres' land value and the canal fields' yield are as §3.6 | `RiverTests.Load`, `States`, `Effects` |
| AC-11 | An older save loads with the river clean and no plant | `MigrationTests.Schema36_Industry` |
| AC-12 | On 200 seeds: the plant's targets; no money loop (the policy flipped each season, a line switched, a plant closed and refounded); the pace targets of every era hold; the river never goes foul in a town that built the sewage plant | `GateTests.PlantTargets`, `PlantAndPolicyLoops`, `PlantFoundAndClose`, `Services` (Balance) |
| AC-13 | Every sheet at 80, 100 and 125% text, every number with a *Why?* | `SheetLayoutCheck`, `WhyTests.EveryNumberHasWhy` |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| Food plant, hired, a season | §3.1's bands; payback 6–12 seasons | levers: the goods' prices, the fees, power a kg |
| The grid's worth | a town that wants the plant builds it | |
| Limits | cost to a plant 5% of sales, saving visible in land value | |
| River | foul needs untreated sewage and factory effluent together, at any town size; drains or the sewage plant are the fix (ADR 0274) | levers: the load weights |

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 What the plant makes (2026-12-13) | A: four lines (chips, cornflakes, fruit pulp, packed milk), each a recipe you switch on or off; the plant runs the lines that pay; sold like the mill's output; three sizes (10, 20, 30 posts) |
| G2 Power (2026-12-13) | A: the plant needs the grid itself (the generator is too small for a factory); with no grid working it is idle that hour, the crew still paid; electricity a kg is a running cost |
| G3 Smoke and noise (2026-12-13) | A: one rule, two effects per source (smoke: health and land value; noise: land value and a little happiness), three distance bands (1, 0.6, 0.3), caps kept and noise capped on its own, one Pollution overlay showing the worse of the two in five steps, a tap lists each source |
| G4 Pollution limits (2026-12-13) | A: every source's smoke and noise cut to 50%; the town pays an inspector (2,000 a season); each of your polluting businesses pays 5% of its sales; no firm leaves in 4A (only yours exist) and the sheet says so |
| G5 The ladders' next steps (2026-12-13) | A: each next step replaces the one before it (a treatment plant for the tower, a sewage plant for the drains, recycling for collection), whole-town reach, about 1,500 people, a small bonus beyond ending the penalty; the old step stays and counts again when the new one is not working |
| G5 amended (2026-12-22, ADR 0273) | the district runs the treatment and sewage plants and pays their operators; the plants are built directly, the tower and drains a backup if built |
| G6 The river downstream (2026-12-13) | A: a river quality number 0 to 100 moving 10 points a close toward 100 minus the load (unserved sewage, the plants' effluent, halved under limits); clean, murky and foul; it takes a part of the environment reputation, land value on bank acres and 5% of yield on canal-irrigated fields when foul |
| G7 The food plant's prices and buying (2026-12-13, from the sprint review, ADR 0239) | A: prices about 2 times the inputs (chips 64, cornflakes 76, fruit pulp 114, packed milk 75); your own crop only up to a daily setting and never contract-held; your milk to your tea stall, your dairy, then the plant by a setting, the rest to the co-op |

| G8 The plant's machine (Sprint 45 plan check, 2026-12-20, ADR 0257) | A: a new `PlantRules`/`PlantState` reusing the mill's pieces; the mill is untouched |
| G9 Which fruit | A: one fruit line taking all four fruits, own first then cheapest first, each only while it pays |
| G10 Where the milk comes from | A: the neighbours' milk at co-op + 2 like the dairy, after your stall and dairy, only while it pays |
| G11 Who buys the packed goods | A: your kirana (chips, cornflakes, packed milk), then the village's small demand (40, 20, 10 kg, 30 L), then the wholesaler at 0.95; numbers tuned in T4 |
| G12 The grid on an estate plot | A: the plant needs the town's grid on any plot, the estate's included; a new plot need |
| G13 The pictures | A: a new Blender model in `real_business.py`; the medium plant shown to the owner before the other five and the four icons |
| G14 How much it can buy and make | A: bought input a day limited per line to the region's daily trade volume (potato 3 t, maize 2 t, fruit 0.8 t, milk 500 L); your own crop is not limited by it; T4 tunes the prices so a small hired plant lands in its band |
| G15 Sprint 45 plan check, US-312 (2026-12-20, ADR 0259) When a source pollutes | A: while it stands open (a kiln open in the Monsoon still counts), not by the day's output |
| G16 Compliance cost | A: 5% of each polluting business's season sales, at the close from its own cash, a new expense account *Compliance*, overdraft allowed, never closes a firm |
| G17 The map | A: a Pollution layer of its own (worse of smoke and noise, five steps, one hue), the hatch removed from Coverage, a tap card per source, locked until the first source |
| G18 The policy's sheet | A: the saving (land value kept, homes spared) and the cost (inspector, compliance by business) as two lines each with a *Why?*, live; a warning when no source stands |
| G19 Bands for the old sources | A: the bands apply to every source; the kiln's and generator's values become centre values; their tests and the balance re-checked |

| G20 The valley by size (Sprint 45 balance, 2026-12-20) | A: the valley's daily limit grows with size (×1, ×2, ×3) and the four goods' prices rise about 9%; a hired plant lands inside the §3.1 bands on 200 seeds (88,817, 1,95,504, 2,90,373 a season) |

**Open:** none. Approved by the owner (2026-12-13); G8 to G20 added at Sprint 45's plan checks (2026-12-20).

## 11. Cut first

1. Recycling (US-330, a Could).
2. The canal yield effect and the noise's happiness point.
3. The cornflakes and fruit pulp lines (potato and milk only).
4. The Codex card.

Cut last: the plant, the grid need, smoke and noise with the overlay, the sewage and treatment plants, the limits policy.

## 12. Art budget (ADR 0226 §8, ADR 0230)

| Picture | States |
| --- | --- |
| The food plant | three sizes, open and going up (6) |
| The treatment plant, the sewage plant, the recycling centre | open and going up (6) |
| Four goods icons | chips, cornflakes, fruit pulp, packed milk |
| The pollution overlay | drawn from the overlay mesh (no pictures) |

About 16 pictures. **Budget: 9 MB computed** of 4A's 120 MB.
