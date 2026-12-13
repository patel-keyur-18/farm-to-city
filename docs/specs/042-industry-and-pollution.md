# 042. Industry and pollution: the food plant, power, smoke and noise, pollution limits, treatment and sewage plants, recycling

- Status: Draft (gaps being closed one per message with the owner, from 2026-12-13)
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
| Lines | **Four**, each a recipe you switch on or off: potato → **chips** (4 kg a kg), maize → **cornflakes** (2 kg a kg), fruit → **fruit pulp** in cartons (1.5 kg a kg), milk → **packed milk** pouches (a litre a litre) | numbers set by the economy model |
| Goods | Four new goods, each priced 2.2 to 3.5 times its raw good, which covers packing, power and wages | |
| Buying | Your own crop and milk first at the market price, then the village's, then the trader's; a line runs only while it pays ("Buying potato would lose 0.40 a kg today") | |
| Selling | Your kirana, restaurant and shops first at market price, then the village (a thin local market), then the wholesaler at 0.95 of market (0.963 once haulage arrives, spec 039) | |
| Crew | Small 10, medium 20, large 30 posts, a head (foreman) hired or you; enlarging as the mill | |

### 3.2 Power (G2, US-162)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Which power | The food plant needs **the grid** (spec 025's grid connection, 2,40,000): the generator can light homes and run a mill, but a factory's load is too big for it. The plot checklist says "Power: the grid" for the plant; the mill keeps "the grid or the generator" | |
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
| Where counted | Every acre in reach, yours or not; the homes counted are houses standing (yours, builders', the old village's, hands' huts) | |
| Why | Each figure has a *Why?* in words: the sources, the band, the cap | |

### 3.4 The pollution limits policy (G4, US-312)

The sixth policy, after spec 022's five (meals, subsidy, grant, minimum wage, rent control); the same machinery: a line in a department, paid in full or paused, a lag of one season, a wait of a season after repeal, three policies at most.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Effect | Every source's smoke and noise (§3.3) are cut to **50%** | 0.5 |
| Cost to the town | An **inspector**, a line in the Policies department | 2,000 a season |
| Cost to industry | Each of **your** polluting businesses pays a **compliance cost** of **5%** of its season's sales (filters, a monitor), a line in its own books | 5% |
| Firms leaving | None in Phase 4A: the only industrial firms are yours, and a policy never closes them. The policy's sheet says so ("no outside factory has opened yet"); outside factories bring it with the City | |
| Shown | The policy's sheet: what it saves (the homes' health and the land value kept, in words and coins) against what it costs you (compliance, the inspector); a *Why?* on each | |

### 3.5 The next steps of the three ladders (G5, US-315, US-330)

Each next step **replaces** the one before it, as the grid replaces the generator (spec 025 §3.1): it is a utility commissioned by the treasury on a card, built with materials and masons (spec 025 §3.2), its upkeep and operator lines in the budget.

| Step | Replaces | Cost, upkeep, staff | Reach, capacity | Gives, beyond ending the penalty |
| --- | --- | --- | --- | --- |
| **Water treatment plant** | the water tower | 3,00,000; 5,000 a season; an operator 20,000 | the whole town, 1,500 people; needs the grid | health +0.02, land value +0.03 in the town |
| **Sewage plant** | the drains | 2,40,000; 4,000 a season; an operator 18,000 | the whole town, 1,500 people | land value +0.03; it keeps the river clean (§3.6) |
| **Recycling** | waste collection | 1,20,000; 4,000 a season | the whole town, 1,000 people | Belonging +0.03; sorted waste earns the treasury 1,500 a season |

- **The old step stays standing** and counts again whenever the new one is not working (its operator or the grid unpaid), so a service never falls below what the town had; while the new one works the old one counts for nothing and its upkeep stops.
- Capacity counts people as the tower's does: past it, new homes stop (water) or the penalty returns (spec 025).
- Numbers are starting values; the economy model tunes them.

## 4. Data

*Filled when the gaps are closed.*

## 5. Commands and events

*Filled when the gaps are closed.*

## 6. Decision card

*Filled when the gaps are closed.*

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code (ADR 0019, owner rule).

## 8. Acceptance criteria

*Filled when the gaps are closed.*

## 9. Balancing hooks

*Filled when the gaps are closed.*

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 What the plant makes (2026-12-13) | A: four lines (chips, cornflakes, fruit pulp, packed milk), each a recipe you switch on or off; the plant runs the lines that pay; sold like the mill's output; three sizes (10, 20, 30 posts) |
| G2 Power (2026-12-13) | A: the plant needs the grid itself (the generator is too small for a factory); with no grid working it is idle that hour, the crew still paid; electricity a kg is a running cost |
| G3 Smoke and noise (2026-12-13) | A: one rule, two effects per source (smoke: health and land value; noise: land value and a little happiness), three distance bands (1, 0.6, 0.3), caps kept and noise capped on its own, one Pollution overlay showing the worse of the two in five steps, a tap lists each source |
| G4 Pollution limits (2026-12-13) | A: every source's smoke and noise cut to 50%; the town pays an inspector (2,000 a season); each of your polluting businesses pays 5% of its sales; no firm leaves in 4A (only yours exist) and the sheet says so |
| G5 The ladders' next steps (2026-12-13) | A: each next step replaces the one before it (a treatment plant for the tower, a sewage plant for the drains, recycling for collection), whole-town reach, about 1,500 people, a small bonus beyond ending the penalty; the old step stays and counts again when the new one is not working |

**Open:** G6 the river downstream.
