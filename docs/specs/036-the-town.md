# 036. The Town: the gate, the secondary school, the Town ring, land uses and the industrial estate

- Status: Approved (owner, 2026-12-09; G1–G7 closed one per message; ADR 0226; previewed as artifacts that look exactly like the game before any UI code); amended 2026-12-24 by ADR 0310 (the betterment charge, owner)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Player journey and eras (the Town), City building (zoning, land uses, building), Community and civic services (education), Governance and public finance (the treasury's fees), Roadmap (Phase 4A)
- Related ADRs: 0226 (the Phase 4 plan: §3 density and the boundary, §5 *Jobs in town*, §6 the rest of the gate, §10 land uses and the estate, §11 the first election), 0227 (elections can be lost), 0052 and 0125 (the map grows by era; the first ring), 0064 (map layouts previewed first), 0107 and 0116 (the Township gate and the clinic's pattern), 0119 to 0123 (land value, zoning, builders, leasing), 0129 (the kiln's smoke), 0130 (utilities' reach)
- Depends on specs: 023 (the Township gate, the cohort, reach and capacity), 024 (land value, zoning, builders), 025 (utilities' reach, the first ring), 021 (the treasury, `CommissionWorks`, the budget guard), 018 (the primary school, literacy), 014 (households, the employment rate, needs), 035 (the family, *Our fields*, *At home*)
- Amends: spec 014 §3.6 (the employment rate becomes *Jobs in town*), spec 024 §3.3 (zoning gains Industrial and Commercial uses, the town plan and the change-of-land-use fee; builders only inside the plan), spec 016 (a business stands on land of its use), spec 023 §3.6 (the secondary school's reach row)
- Amended: ADR 0232 (Sprint 41 plan check: the plan by whole parcels, the `town` era from US-302, the estate's pictures); ADR 0234 (the fee 4%)
- Stories: US-301 (the Town ring, 5, S40), US-302 (land uses, the boundary, the fee, the estate, the buffer, 10, S41), US-313 (the secondary school, 5, S46), US-104 (the Town unlock, 8, S46)

## 1. Goal

The player's township earns the Town: a secondary school stands, most people who want work find it in the town, the council's books close in surplus with every service paid, and 350 people live there. On the way the town gets a plan: fields stay fields, homes go where the council has drawn them, and industry sits apart, downstream and downwind, on plots that have a road, power and water. Then the map grows, the industrial estate opens and the town's first council election is called.

**Lesson:** a town is planned, not just built; turning a field into houses has a price and a public record; industry belongs where its smoke and effluent harm least; education past primary school and jobs at home are what make a township a town.

## 2. Scope

**In:**
- The Town ring: the map from 24 × 18 to 32 × 24, locked until the Town (§3.1).
- Land uses: agricultural, residential, commercial and industrial; the use table; buildings from before the town plan (§3.2).
- The town plan (the boundary), widening it, and the change-of-land-use fee (§3.3).
- The buffer rule and ready plots (§3.4).
- The industrial estate and its plots (§3.5).
- The secondary school (§3.6).
- *Jobs in town* (§3.7).
- The Town gate, its progress sheet, the unlock, the first election's date, the Mayor's title (§3.8, §3.9).
- Bots, pace and exploit checks (§9).

**Out** (and where it goes instead):
- Floors on pucca houses, builders' floors, shop-houses, farmland that pays, the bungalow: spec 037.
- The rice and oil mill, the construction firm, the hardware store: spec 038 (they use §3.2's table and §3.4's plots).
- Roads between areas, the bus stand and truck stop's use, trucks, buses: spec 039 (§3.1 only places the stand and stop on the map).
- The election itself, approval's formula, losing, the rival chair: spec 041 (§3.9 only sets the first election's date).
- The food plant, pollution and noise: spec 042.
- Police, the fire station, scholarships: spec 043.
- The City's rings, apartments, outgrowth villages, the college: 4B.
- A bridge to the far bank: not in 4A.

## 3. Rules and formulas

Money is `long` in 1/100 coin, indexed by `MarketRules.Indexed` unless marked fixed. Rates and factors are `Fixed`; every division rounds down. Every number is content (`content/town.json` unless named), a starting value the bots measure.

### 3.1 The Town ring (G1, US-301)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Size | The map grows from 24 × 18 to **32 × 24** (768 acres): **4 acres east and west, 3 north and south**, as the first ring did | |
| Tile ids | **Unchanged.** Tiles 0–431 keep their ids; the new ring's 336 tiles are appended (432–767) in row order with their coordinates (`ringTwoFromId` 432). Every coordinate in content is re-expressed in the 32 × 24 frame (old (x, y) is new (x + 4, y + 3); the 16 × 12 map stands at (8, 6)); saves hold ids, not coordinates, so no save renumbers | |
| Locked until the Town | Present in every game from save schema 29, drawn, not buyable, not simulated: its 62 parcels `opens: "town"`, closed by `LandRules.Locked` until the Town era (`TownshipRules.TownReached`, the era `town`, Sprint 46); the camera stays inside the 24 × 18 edge until then. An older save's land is padded from content, locked | |
| North | **The river** runs unbroken along the whole north edge, 3 acres across (rows 0–2, x 0–31), on past both ends of the map (the valley's edge carries it); it is the same river as the old map's pool, which it joins. The **far bank** beyond row 0 is the valley's edge scenery (forest and fields, never bought; no bridge in 4A) | 102 river acres in the ring |
| East, the river's lower reach | The pool the old map shows **tapers off** below the channel: 3, 2, 1 and 0 acres at columns 28 to 31; a bank and meadow below it (14 acres of scrub, never for sale) | |
| East, **the industrial estate** (§3.5) | **x 29–31, y 8–12: 15 acres** inside a wall, downstream and downwind (the valley's wind is north-westerly most of the year): a street down column 30 and **six plots** (west column: rows 8–9, 10, 11–12; east column likewise), one gate on the south side; plots and street are not for sale until US-302 gives them their use | 15 acres, 6 plots |
| East, the tree belt and the spur | A **tree belt** one acre wide at x 28, y 8–16 (9 acres) between the old village's east houses and the wall: homes and industry never touch. A **spur road** at x 30, y 13–19 from the gate over the district road to the highway | |
| West | **Hills** (x 0–3, y 3–8: 24 acres, drawn and locked, not for sale (the Township ring's hills are; these are scenery)) and farmland (x 0–3, y 9–16, 18–19, 21–23: 52 acres) | |
| South | The **highway** runs through the map along row 20 (the old map's last row, now across the whole width, 4 acres longer each end) and the district road along row 17 likewise; beyond the highway, fields and scrub (rows 21–23). On the highway's south verge: a **bus stand** at (16, 21) by the village's road and a **truck stop** at (29, 21) by the spur (idle until spec 039 gives them their use) | |
| For sale | **148 acres** of farmland at land value in 47 parcels of 1–4 acres (west 52, south 82, east 14); the estate's plots are sold separately (US-302). The rest is river, hills, roads, the estate's wall, scenery. The ring's land for sale is drawn as meadow with its for-sale sign, as the Township ring's is | 148 |
| Camera and frame cost | The furthest zoom-out stays capped at today's window (spec 025 §3.4); cost follows the window, not the map. The Editor's render statistics at the most crowded view grow by at most 10% (US-101): measured +0.6% (1,145 against 1,138 draw calls) | |
| Layout | **Approved by the owner as Preview 1** (2026-12-09), with one change at the owner's word: the river. Preview 1 drew the far bank inside the ring and left the valley's edge river north of it (two rivers) with a stub at the east; the river now runs once, across the north, and the far bank is the edge scenery. Built as `content/map.json` (`TownRingTests.Layout`, `RiverRunsAcrossTheNorth`, `EstateBeltAndSpur`) | |

### 3.2 Land uses and the use table (G2, US-302)

From the Township, every parcel has one **use**:

| Use | Where | What may stand on it |
| --- | --- | --- |
| **Agricultural** (the default) | every field, in or out of the town plan | crops, orchards, sheds, stores, hands' huts, the dairy farm (spec 043), the flour mill (a village chakki) |
| **Residential** | inside the town plan (§3.3) | homes; shops only through shop-houses (spec 037) |
| **Commercial** | inside the town plan | shops (the vegetable stall, tea stall, sweet shop, kirana), the bakery, the dairy, the restaurant, tuition, the hotel, the private clinic, the hardware store, the bus company's office |
| **Industrial** | **before the Town** your own parcel that passes the buffer rule (§3.4); **from the Town an estate plot (§3.5) only** (ADR 0379): no other land can then be changed to industry, and what stands elsewhere stays and can be made larger there | the rice and oil mill, the construction yard, the truck depot, the food plant, a new brick kiln |

- A **new** business is founded only on a parcel of its kind's use (`businesses.json` gains `use` per kind). The founding sheet lists only parcels it may use, and a refused parcel says why ("This field is agricultural: change its use to commercial for 12,400").
- **Built before the town plan:** every building and business standing when the Township's plan is first drawn (or, for a town already past the Township when save schema 30 loads, at the load) is marked `BeforePlan`. It keeps working, is sold with its acre, and is never asked to move. It can't be expanded or rebuilt in a different kind there; a second of its kind (a branch) follows today's rules on land of the right use. Its sheet says "Built before the town plan".
- **Pitches** in the village square (spec 017) are not parcels and take no use: a shop on a pitch is founded and run as today.
- **The inherited acres never change use** (spec 024 §3.3, kept: ADR 0232 §7).
- **Changing a use with something built:** allowed when whatever stands on the parcel belongs to the new use (a home on a parcel made residential); otherwise `Built`. A parcel of another use with nothing built can still be farmed (ADR 0232).
- **Spec 024's zones carry over:** a parcel zoned Residential stays residential; Agricultural stays agricultural. Commercial, cut in US-142, returns as a use.

### 3.3 The town plan and the change-of-land-use fee (G3, US-302)

| Rule | Behaviour | Default |
| --- | --- | --- |
| The plan at the Township | The council's plan (the boundary) is drawn around the built-up area: every **parcel** with any acre holding a home or a business, the village centre or the old village's houses, or **touching** one (side or corner), and every parcel already zoned residential. **A parcel is in the plan as a whole** (ADR 0232). Roads and the river are neither in nor out | |
| An older town | A save past the Township when schema 30 loads gets its plan drawn at the load by the same rule | |
| Widening | As chair, **Widen the town plan** on any parcel touching the plan (yours or not): a card shows the parcel, its land value, and **your share of the gain** if it is yours (spec 041's conflict score counts it). On your own parcel you pay the treasury a **betterment charge** equal to that gain (added to what the land cost you), and the command is refused without the cash (ADR 0310). It costs the treasury nothing and takes effect at once. Taking your own parcel out again is free, asks first, and refunds nothing | |
| In the plan | Each acre of a parcel in the plan gains a land value part `landUse.inPlanValue` (spec 024 §3.2's parts; its own *Why?* row: "In the town plan: it can be built on"). **Your share** on the widen card is that part on your parcel's land value | +0.10 |
| Never shrinks | over a built parcel. A parcel with nothing built may be taken out by the chair | |
| In opposition | The rival chair never widens the plan (spec 041 §3.5) | |
| Inside the plan | A builder buys a for-sale parcel there and pays the fee itself (into the treasury), and ADR 0122's 2% permit fee on the land's price, once a parcel, as today: both apply; your own parcel is built on only once you change its use | |
| Outside the plan | Fields stay fields: builders never buy there; you may still farm, plant, build sheds | |
| The fee | **4%** (was 10%: ADR 0234) of the parcel's land value at the change (`landUse.feeRate`, 0–25%), to the treasury as **Land-use fees** (an income account). Agricultural → anything costs it; anything → agricultural is free (and only with nothing built of the other use) | 10% |
| On your parcel | The fee is a tap card (cash before and after, what the use allows); it **adds to the parcel's book value** (part of what the land cost to develop), not an expense | |
| A town left alone | Builders fill the plan, then add floors (spec 037). The plan widens only by a chair's choice (ADR 0226 §3.3) | |

**Your own fee and charge (ADR 0313).** What you pay to change your own land's use, or to take it into the plan, is filed with your gifts: it is never the town's regular income, so it buys no surplus. Fees from builders are income.

### 3.4 The buffer rule and ready plots (G4, US-302)

- **The buffer:** no tile of an industrial parcel may **touch** (side or corner) a tile with a home (yours, a hand's hut, a builder's home, the old village's houses) or the school, secondary school or clinic. A road, lane, tree belt, field, scrub or river tile between is enough. **It works both ways:** you can't make a parcel residential beside an industrial one, and builders never build or add a floor there. Buildings from before the plan are left as they are (the kiln by the houses stays). The rule reads the **built** tile, not the whole parcel: an empty residential parcel may lie beside an industrial one, but no home is ever built on a tile touching it (ADR 0226 §10.3's "never touches a residential acre" read this way, so a zoned but empty acre never blocks the estate). A refused card names the tile that blocks it ("Kamla's house touches this acre: leave a field or a road between").
- **A ready plot:** each industrial kind's needs come from content; a business is **founded only on a ready plot**. The plot card shows the checklist, each missing item with its next step ("No power: the grid's reach ends 300 m away. Extend it from Utilities").

| Kind | Road | Power | Water |
| --- | --- | --- | --- |
| Rice and oil mill | ✓ | ✓ | ✓ |
| Food plant | ✓ | ✓ | ✓ |
| Construction yard | ✓ | — | ✓ |
| Truck depot | ✓ | — | — |
| New brick kiln | ✓ | — | ✓ |

- **Road:** the parcel touches a road, lane or highway tile (gravel counts; trucks pay more on gravel, spec 039). **Power:** within the grid's or the generator's reach (spec 025 §3.1). **Water:** within the water tower's reach or a well on the parcel (spec 025, spec 024 G11).

### 3.5 The industrial estate (G1, G2, US-302)

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | Opened by the district at the Town unlock with the ring (§3.9); before it, industrial land is your own parcels (§3.2). The `town` era itself is added by US-302 and reached only by the developer panel until US-104 builds the gate (ADR 0232) | |
| Where | The ring's east (§3.1), walled, a gate on its spur road | 12–16 acres |
| Plots | Parcels of 1–2 acres, already industrial, with the spur road at each; **power and water reach the estate** (the district brings them) so every plot is ready for every kind | 6–8 plots |
| Buy | At land value, from the district (the money leaves the town) | |
| Lease | At **2.5%** of land value a season, upfront at the close (the rate of leasing land out, ADR 0123), ended at a close; the plot is the district's | 2.5% |
| Buffer | The estate's tree belt keeps it clear of the old village's houses; the buffer rule holds for every plot | |
| Shown | The estate's sheet (tap anywhere in it; your business's acre opens the business): one row a plot with its own buttons, none at the bottom: free (*Lease*, *Buy*), leased (*End lease*, greyed while a business stands), yours (*See*, or *Sell* when empty). A plot sign stands on free plots only (Preview 3) | |
| Your farm | An owned plot is not part of the farm's holding: it is never counted as stranded land when you sell a field, and it makes no field beside it buyable | |
| A lease given up | No business may be founded on a plot whose lease is ending | |

### 3.6 The secondary school (G5, US-313)

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | From the Township; one of the Town's goals | |
| Where | The map's `spare_plot` at (24, 11), tile 308 (G11, ADR 0262) | |
| Build | The district builds it for **2,40,000**; the council's share is **40%: 96,000**, by `CommissionWorks` from the treasury with spec 023 §3.7's budget guard, **or** your gift in its place (Gifts to the village, outside farm profit) | 96 h |
| Teachers | The district's, paid by the district: one per 30 pupils, **at least 2** | |
| Upkeep | Education department | 4,000 a season |
| Reach, capacity | One rule with spec 023 §3.6 | 3,000 m, 120 pupils |
| Pupils | Teenagers aged **14–17** of your households, builders' households and the family who finished primary school, and the cohort's (as a count); free; nearest first, then by id, when over capacity | |
| Finishing | After **4 life-years** (4 seasons) at school a pupil holds **secondary** education (a citizen's education level, spec 014's profile) | |
| What it gives | Outside pay **+20%** over literate (`secondary.outsideBoost`); eligibility for scholarships (spec 043) and later skilled posts; the household's *Education* need met for its teenagers; land value **+0.06** within reach (spec 024 §3.1's services row) | |
| Without staff or funding | No teacher, no school (spec 023 §3.6); the Education condition scales it (spec 021) | |
| Shown | The school's sheet: pupils, finishing this season, places left, its teachers; each with a *Why?*. A Codex card *Secondary school* | |

### 3.7 Jobs in town (G6, US-104; built in Sprint 44 with US-164, spec 041 G13)

Spec 014's employment rate becomes **Jobs in town**. The Town gate asks for a number of town jobs (35, ADR 0267); the share below is what the Town sheet and the election report card show:

`Jobs in town = town jobs ÷ the labour force` (rounded down to a whole per cent for display).

- **Counted:** every citizen household (your tenants, hands, the doctor's, builders' tenants) and the founder's family. **The old village is not counted** (an aggregate with no job records; it farms its own fields); the *Why?* says so on its own line.
- **The labour force:** adults 18–59, less family members set to *At home* (spec 035) and pupils.
- **A town job:** a hand; a worker or manager at any business in the town, yours or a newcomer's; the family on your fields (*Our fields*); a council post held by a citizen; a district post in the town (the doctor, the teachers).
- **Not a town job:** outside work and day labour.
- **As built in Sprint 44 (ADR 0250):** the function is `JobsInTownRules.Count`. Council and district posts (other than the doctor, when a citizen) are held by the old village's people, an aggregate, so they are shown and **not counted**. Builders' tenants are counted. While nobody is of working age there is no figure (the report card gives no points).
- **Shown:** the Town sheet's row and *Becoming a Town*'s row; its *Why?* lists jobs by kind, the people still looking, and what would add jobs with the town's numbers ("A rice and oil mill would employ 6 to 20").

### 3.8 The Town gate (G6, US-104)

| Goal | Gate |
| --- | --- |
| Population | **350** residents (ADR 0266): every citizen (your people, the family, builders' tenants) and the old village's cohort |
| The secondary school | Built and open, at least one teacher |
| Jobs in town | **35** town jobs (§3.7), counted only once the population goal is met (ADR 0265, ADR 0267) |
| A budget surplus | The treasury closed **2 seasons in a row with a surplus** and **every department paid in full** (no unpaid line, spec 021 §3.5), counted after debt payments once bonds exist (spec 040) |

- **Checked** at each close and when a goal changes (the school opening, a household forming or leaving, a job filled or lost). **Unlocks once:** `EraUnlocked(town)`; goals never un-meet after the unlock.
- **Progress:** *Becoming a Town* (Menu → Letter), the *Becoming a Township* sheet made general: a row each, "n of target", with a *Why?* naming the next step; a last line names the quickest order (the school and jobs first, homes upward alongside).
- **Target (ADR 0269):** the competent bot and the saver at a median of about **day 260** (measured 265 and 262); every order of the goals reachable, never stuck (§9). A miss comes to the owner with its numbers.

### 3.9 The Town unlock (G7, US-104)

At `EraUnlocked(town)`, in order:

1. **The Town ring opens** (§3.1): its acres buyable and simulated; the camera may pan to them.
2. **The district opens the industrial estate** (§3.5).
3. **The first election is announced** for **the close one full season after the unlock** (4–8 days), with a countdown on the Town sheet; never held or applied while you're away (ADR 0227). Spec 041 runs it; until spec 041 is built, the date is stored and nothing happens on it.
4. **Your title becomes Mayor** while you hold the chair (the Town sheet's heading, the Founder sheet's subtitle and the council hall's *The chair* row; as built a Council button in the bottom row stands where the HUD pill's line was planned, ADR 0268; it is called Treasury and stands from the Township since ADR 0339); in opposition it reads Founder (spec 041).
5. **The `town` letter chapter** in Dadi's voice (its text previewed first) and the celebration listing what opens, read from content (`unlockEra: "town"`).
6. **A Codex card** *A town council* and a Chronicle entry.

Nothing is torn down or moved; no tax, rent or grant changes at the unlock (spec 040 decides any Town grant).

### 3.10 Processing order

`Civic` (spec 023 §3.10) at each close: the secondary school's pupils and finishers. **The Town gate check runs at the end of the treasury's close** (spec 021 §3.10, after payment), so the surplus goal reads the season just closed; the Township's gate check stays where it is. Hourly: the school's build timer. The plan, uses, buffer and readiness are checked when a command asks; nothing about them runs on a clock.

## 4. Data

**New or changed definitions** (`content/town.json`, new; `map.json`, `businesses.json`, `eras.json`):

| Definition | Field | Type | Default | Bounds | Notes |
| --- | --- | --- | --- | --- | --- |
| `map.json` | `width`, `height` | int | 32, 24 | | the new tiles appended with `x`, `y`; every coordinate in the 32 × 24 frame; `ringTwoFromId` 432; terrains `forest` (the tree belt) and `estate` added; parcels `opens: "town"`; places `bus_stand`, `truck_stop` (built, US-301) |
| `map.json` | the estate's parcels | parcel | 6–8 | | `use: industrial`, `estate: true`, `ready: true` |
| `town.json` | `landUse.feeRate` | Fixed | 0.04 | 0–0.25 | §3.3, ADR 0234 |
| `town.json` | `landUse.inPlanValue` | Fixed | 0.10 | 0–0.30 | §3.3, a land value part |
| `town.json` | `estate.leaseYield` | Fixed | 0.025 | 0.01–0.05 | §3.5 |
| `town.json` | `secondary.cost`, `share`, `buildHours`, `upkeep` | long, Fixed, int, long | 2,40,000; 0.40; 96; 4,000 | | §3.6 |
| `town.json` | `secondary.reach`, `capacity`, `pupilsPerTeacher`, `minTeachers`, `years`, `ageMin`, `ageMax` | | 3,000 m; 120; 30; 2; 4; 14; 17 | | §3.6 |
| `town.json` | `secondary.outsideBoost`, `landValue` | Fixed | 0.20; 0.06 | | §3.6 |
| `town.json` | `gate.population`, `gate.jobs`, `gate.surplusCloses` | int, int, int | 350; 35; 2 | | §3.8 |
| `town.json` | `election.firstAfterSeasons` | int | 1 | 1–2 | §3.9 |
| `businesses.json` | `use`, `needs` per kind | string, [string] | per §3.2, §3.4 | | |
| `eras.json` | `town` | era | `{ "townGate": true }` | | |
| strings | the land uses, the plan, the fee, the buffer, readiness, the estate, the school, *Jobs in town*, the gate, the letter | | | | previewed first |

**New or changed state** (save schema **29** in Sprint 40 for US-301: the ring's tiles and their locks, a migration and a fixture `schema29-town`; US-302's fields join schema **30** in Sprint 41 with spec 037's flats (fixture `schema30-flats`); US-313's and US-104's fields join the schema current in Sprint 46, each hashed once used; every older schema loads):

| Entity | Field | Type | Notes |
| --- | --- | --- | --- |
| `Parcel` | `Zone` | int | gains Commercial (2) and Industrial (3) |
| `Parcel` | `EstateLease` (none, active, ending); an estate plot is content (`Estate`) | int | §3.5 |
| `Parcel` | `InPlan` | bool | §3.3 |
| `TownState` (new) | `SecondarySchool` (state, ready at, teachers), the gate's met goals, `SurplusRun`, `FirstElectionClose`, `Unlocked` | | hashed once used |
| `Citizen` | `Education` | gains Secondary; years at the secondary school | |
| Treasury | account **Land-use fees** (income) | | spec 021's chart |

## 5. Commands and events

**Commands:**

| Command | Parameters | Validation and rejection reasons | Effect |
| --- | --- | --- | --- |
| `ZoneParcel` (changed) | parcel, use | not yours; before the Township; `NotInPlan` (residential, commercial); `BufferTouches` (names the tile); `Built` (an other-use building stands); cash short for the fee | the use set, the fee paid to Land-use fees and added to the parcel's book value |
| `UnzoneParcel` | parcel | something of the use stands on it | back to agricultural, free |
| `WidenTownPlan` | parcel | not the chair (from US-310); not touching the plan; road or river only; on your own parcel, too little cash | the parcel in the plan; on your own, the charge paid to the treasury; the conflict score fed (spec 041) |
| `NarrowTownPlan` | parcel | not the chair (from US-310); something built on it | the parcel out of the plan |
| `BuyEstatePlot`, `LeaseEstatePlot`, `EndEstateLease` | plot | before the Town; taken; cash short; a business on it (end) | bought at land value, or leased at 2.5% a season upfront at the close |
| `CommissionWorks` (kind `secondarySchool`) | | before the Township; already built; treasury short (the budget guard informs) | the share paid, the district builds it in 96 h |
| `GiftSecondarySchool` | | before the Township; already built; cash short | the share paid as your gift |
| `FoundBusiness` (changed) | as spec 016, parcel | `WrongUse`; `PlotNotReady` (names what is missing) | as spec 016 |

**Domain events:** `ParcelUseChanged` (parcel, use, fee), `TownPlanWidened`/`Narrowed` (parcel, your share), `EstatePlotTaken` (plot, bought or leased), `SecondarySchoolOpened`, `PupilFinishedSecondary` (citizen), `TownGoalMet` (goal), `EraUnlocked(town)`, `ElectionAnnounced` (close). Consumers: the treasury (fees), the Chronicle, the Codex, notifications, spec 041 (the conflict score, the election).

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Change a field's use | 4% of its land value | builders may buy it; a business may stand on it | it can still be farmed until something is built; builders may buy it; its value rises | back to agricultural free, while nothing else stands |
| Widen the town plan | nothing | builders can build there | your own field's value rises (shown; the conflict score) | narrowed while empty |
| Zone your own parcel industrial | the fee | a mill or yard may stand there | neighbours can't build homes touching it | back to agricultural when empty |
| Buy or lease an estate plot | land value, or 2.5% a season | a factory with power and water on day one | leasing keeps cash, costs every season | sell, or end the lease at a close |
| Pay the school's share (treasury or gift) | 96,000 | teenagers finish in 4 seasons; a Town goal | Education's upkeep from the treasury | none (a gift) |

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code (the owner's rule): **Preview 1** the Town ring's layout (before US-301); **Preview 2** the *Land use* overlay, the parcel's use card, *Widen the town plan*, the buffer refusal and the ready-plot checklist (before US-302's UI); **Preview 3** the estate's sheet; **Preview 4** the secondary school's sheet, *Becoming a Town* and the Town sheet's *Jobs in town* row (before US-313's and US-104's UI); the letter's text.

```
+-- North field · 2 acres ------------------------------+
| Use: Agricultural            In the town plan: yes     |
| Land value 1,24,000 (?)                                |
| Change use to:  [Residential]  [Commercial]  [Industrial] |
|   Industrial: Kamla's house touches this acre (?)      |
|   Fee 4,960 (4% of land value), added to its book value  |
+--------------------------------------------------------+
+-- Becoming a Town -------------------------------------+
| Population          287 of 350   (?)  homes upward, builders |
| Secondary school    being built, ready Thu 14:00  (?)  |
| Jobs in town        22 of 35 jobs (?)  a rice mill: 6-20 jobs   |
| Budget surplus      1 of 2 closes, all paid  (?)       |
| Quickest: the school and jobs first, homes alongside   |
+--------------------------------------------------------+
```

*Why?* added: a parcel's use and fee; the plan's edge ("why can't builders build here?"); the buffer's blocking tile; each readiness item; an estate plot's price and rent; the school's pupils, finishers and places; *Jobs in town* (jobs by kind, people looking, the old village's line); each gate row; the Mayor's title (what the chair can do).

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Given a save of schema 28, when it loads, then the map is 32 × 24, tiles 0–431 keep their ids and land, the new 336 tiles are locked, and every older schema still loads | `TownRingTests.Migration`, `MigrationTests.Schema29_Town` |
| AC-2 | Given the Township, when a command tries to buy, sow or build on a ring-two tile, then it is refused `LandClosed` (as the first ring's tiles were); after `EraUnlocked(town)` it is accepted | `TownRingTests.LockedUntilTown` |
| AC-3 | Given the Township's first close on schema 30, then the town plan holds, as whole parcels, every parcel with a built acre or one touching a built acre, and every parcel already residential, and no other | `TownPlanTests.DrawnAtTownship` |
| AC-4 | Given a field inside the plan, when you change its use to residential, then 4% of its land value moves to Land-use fees and the parcel's book value rises by the same; outside the plan it is refused `NotInPlan` | `LandUseTests.FeeAndBookValue`, `LandUseTests.OutsidePlan` |
| AC-5 | Given a for-sale field outside the plan, when families are turned away, then builders never buy it; inside the plan they buy it and pay the fee | `TownPlanTests.BuildersOnlyInside` |
| AC-6 | Given an industrial parcel, when any of its tiles touches a home or school tile (side or corner), then zoning it industrial is refused `BufferTouches` naming the tile, and the reverse (residential beside industrial) too; a field between allows it | `BufferTests.TouchRule`, `BufferTests.BothWays` |
| AC-7 | Given a building from before the plan touching homes, then it keeps working and is marked `BeforePlan`; a new business of an industrial kind there is refused | `LandUseTests.BeforePlan` |
| AC-8 | Given an industrial parcel without power, when you found a rice and oil mill, then it is refused `PlotNotReady` naming power; with road, power and water it is accepted; a truck depot needs only a road (US-302 tests the needs table and founds the brick kiln; the mill's part closes with US-304, the depot's with US-161, ADR 0232) | `ReadyPlotTests.Needs` |
| AC-9 | Given a business kind, when you found it on a parcel of another use, then it is refused `WrongUse` | `LandUseTests.WrongUse` |
| AC-10 | Given the Town, when you lease an estate plot, then 2.5% of its land value is paid at each close upfront, it ends at a close, and every estate plot is ready for every industrial kind | `EstateTests.Lease`, `EstateTests.Ready` |
| AC-10b | From the Town, new industry is founded on the estate only and no land is changed to industry; before it, on your own industrial land; what stands there stays and grows (ADR 0379) | `EstateTests.Only_The_Estate_From_The_Town`, `BusinessWhereTests` |
| AC-11 | Given the chair, when you widen the plan with your own field, then the field's land value gains the in-plan part (+0.10), the card's share equals that gain and the event carries it, you pay it to the treasury, it joins the land's cost, and it is refused without the cash (ADR 0310); not the chair, it is refused (that half with US-310, ADR 0232) | `TownPlanTests.WidenShare` |
| AC-12 | Given the secondary school's share paid, when 96 h pass, then it opens with at least 2 district teachers; pupils aged 14–17 who finished primary enrol up to 120 by distance then id; after 4 seasons each holds Secondary | `SecondarySchoolTests.Build`, `SecondarySchoolTests.Pupils`, `SecondarySchoolTests.Finish` |
| AC-13 | Given a citizen with Secondary, then outside pay is 20% over a literate citizen's and land value within 3,000 m gains 0.06 | `SecondarySchoolTests.Effects` |
| AC-14 | Given households of yours, builders' tenants, the family with a member *At home*, and the cohort, then *Jobs in town* counts town jobs over adults 18–59 less *At home* and pupils, leaves the cohort out, and outside work isn't a job | `JobsInTownTests.Counts` |
| AC-15 | Given every goal met, when the close runs, then `EraUnlocked(town)` fires once, the ring opens, the estate opens, the first election is set one season later, the title reads Mayor, the letter and celebration list what opens from content; nothing moves or changes price | `TownGateTests.Unlock` |
| AC-16 | Given a surplus at one close and an unpaid department at the next, then the surplus goal is not met; two closes in surplus with all paid meet it | `TownGateTests.Surplus` |
| AC-17 | Given `TownBot` and its saver on 200 seeds, then the Town at a median of day 230–290 for each, every order of the goals reachable, never stuck | `GateTests.TownGate` (category Balance) |
| AC-18 | Given every sheet and card of this spec at 80, 100 and 125% text, then none clips, and every number has a *Why?* | `SheetLayoutCheck`, `WhyTests.EveryNumberHasWhy` |
| AC-19 | Given the most crowded view after the Town ring opens, then the render statistics grow by at most 10% against the last reading | `RenderStats` (US-101), recorded |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| The Town's pace (competent, with credit) | median about day 260 (230–290) | a miss to the owner with numbers |
| The saver | the same | as above |
| Town jobs at the gate | 35, reachable with the construction firm, the rice mill and a few shops (ADR 0267) | every bot run reaches it |
| Population at the gate's other goals | 350 reached by builders and floors (spec 037), not only your households (ADR 0266) | |
| Land-use fees | a visible but minor treasury income (about 5–10%); measured at 4%: 8–11%, median 10% (12 seeds, 16 closes, ADR 0234) | never a money loop (US-331: no route back to your wallet) |
| The secondary school's share | affordable by a default treasury within 2 seasons of saving, or a gift | |
| A town left alone | still grows (inside the plan, then floors); still solvent | spec 024 AC-7 |
| Frame time | render statistics +10% at most; phone p95s within ADR 0094 | |

## 10. Gaps closed (owner, 2026-12-09, one per message)

| Gap | Decision |
| --- | --- |
| G1 The ring's size and places | A: 32 × 24, +4 east and west, +3 north and south; the estate east (downstream, downwind), farmland and hills west, the far bank north as scenery, the highway through the south with a bus stand and truck stop; layout previewed before code |
| G2 Industrial land before the estate; buildings already built | A: your own industrial parcels from the Township (fee, buffer), the estate from the Town; the use table (§3.2); everything already built stays, "Built before the town plan" |
| G3 The boundary and the fee | A: the council's plan around the built-up area and what touches it, widened tile by tile by the chair (your share shown), builders only inside, 10% of land value to the treasury, added to your parcel's book value (the rate 4% since ADR 0234) |
| G4 The buffer and readiness | A: no industrial tile touches a home or school/clinic tile, side or corner, both ways; founded only on a ready plot by the needs table, with a checklist |
| G5 The secondary school | A: built like the clinic, 2,40,000 with a 40% council share (or your gift), 96 h, district teachers (at least 2), 4,000 upkeep, 3,000 m, 120 pupils aged 14–17, secondary after 4 seasons: +20% outside pay, scholarships, land value +0.06 |
| G6 Who counts in *Jobs in town* | A: citizens and the family, not the cohort; the labour force less *At home* and pupils; town jobs as §3.7 |
| G7 The unlock | A: the ring, the estate, the first election at the close one season later, the Mayor's title in the chair, the letter, celebration, Codex and Chronicle; nothing torn down, no price change |

**US-313 plan check (owner, 2026-12-21, ADR 0262, one per message, A each):**

| Gap | Decision |
| --- | --- |
| G8 Secondary pay | A: +20% on top of the literate pay (4,500 → 4,950 → 5,940) |
| G9 Pupils too old to finish | A: as primary: they attend free, the sheet says "too old to finish", only those who can finish 4 seasons before 18 get *Secondary* |
| G10 Who finished primary | A: anyone who can read (`Literate`), so an adult-class graduate aged 14–17 enrols |
| G11 The plot | A: the map's `spare_plot` (24, 11), tile 308; no map or save change; the Editor checks the generator's smoke on it |
| G12 The Education need | A: unchanged (already met by the primary school for any household with someone under 18); §3.6's "Education need met for its teenagers" gets no code |
| G13 The old village's teenagers | A: `cohort.teenShare` 0.05 (7 of 150) take places and count for teachers, no certificate |

**US-104 plan check (owner, 2026-12-21, ADR 0264, one per message):**

| Gap | Decision |
| --- | --- |
| G14 The budget surplus | A: the credit rating's test: regular income (never gifts, the start-up grant or borrowed money) above what the departments needed plus debt payments, nothing unpaid; works don't count against it; two closes in a row (`SurplusRun`) |
| G15 Do goals latch | A: yes, as the Township's do; the Town unlocks when the last is met |
| G16 Where the Mayor title shows | A + B: on the Town sheet's heading, the Founder sheet's subtitle, the council hall's sheet **and** the HUD pill's third line (as built a Council button, ADR 0268; called Treasury and shown from the Township since ADR 0339); "Founder" in opposition; a *Why?* on it |

**Sprint 41 plan check (owner, 2026-12-11, ADR 0232):** the `town` era from US-302 (developer panel only); the plan by whole parcels; the estate's wall, gate and plot signs drawn by US-302, the bus stand and truck stop by spec 039.

**Open (set when building):** ~~the layout (Preview 1)~~ (approved 2026-12-09, §3.1); ~~the estate's plot count within 6–8~~ (six);  the secondary school's plot; ~~the art budget~~ (ADR 0230, §12).

## 11. Cut first

1. `NarrowTownPlan` (the plan only widens).
2. Leasing estate plots (buy only).
3. The Mayor/Founder title switch (Founder always).
4. The Codex card and Chronicle entry (the celebration stays).

Never cut: the ring, the uses and the fee, the plan, the buffer and readiness, the estate, the secondary school, *Jobs in town*, the gate and the unlock.

## 12. Art budget (ADR 0226 §8)

Rendered in the realistic style (ADR 0180), previewed first, sizes checked against the budget (ADR 0230) before rendering:

| Picture | Facings | States | Notes |
| --- | --- | --- | --- |
| The far bank's forest and fields | none | | the valley's edge scenery already draws it past row 0 (spec 010 §3.6); no new picture |
| The estate's wall, gate and plot sign | the wall both ways, 1 gate, 1 sign | | 1.55 MB computed (US-302); the plots' ground is the existing earth |
| The tree belt | tiles | | |
| The bus stand and truck stop (drawn, idle until spec 039) | 1 each | | |
| The secondary school | 1 | being built, open | on its fixed plot |
| The *Land use* overlay | drawn as one mesh like the others (ADR 0133) | | no new sprite |

About 10–14 new pictures. **Budget: 10 MB computed** of 4A's 120 MB (ADR 0230).
