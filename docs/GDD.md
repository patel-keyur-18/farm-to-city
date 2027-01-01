# Farm to City — Game Design Spec

Master spec · v1.2 · 17 Oct 2026 · Owner: Keyur Patel

> This is the master game design document (GDD). Feature specs in `docs/specs/` expand individual sections of it. When a feature spec and this doc disagree, update this doc in the same commit.

## Vision and pillars

Farm to City is an offline life-and-business simulation in Unity C# for iOS and Android. The player starts with one small plot of land and grows it into a city. Every building is a decision with real costs, and the town grows only as well as the player runs it.

**Design pillars**

1. **Real cause and effect.** Timers measure time; they never decide outcomes. Outcomes come from simulated supply, demand, skills, money and time.
2. **Learn by running it.** Lessons about business, assets and workforce sit inside the gameplay and are never delivered as lectures.
3. **Your town, your story.** There is no fixed path. A town that builds its school first should turn out different from one that builds a factory first.
4. **Calm, fair, offline.** No energy bars and no pay-to-win. The game plays fully offline from the first launch.

**Setting.** A fictional, Indian-inspired river valley: village and small-town life, monsoon seasons, local foods and festivals. Place names are invented, and the game avoids real geography, politics, religious figures and brands. Festivals and places of worship are generic and inclusive. See ADR 0001.

**Target player:** age 16 and up. Fans of Township, SimCity BuildIt, Stardew Valley and Banished, plus people who want to understand how money and businesses work. Sessions run 5–20 minutes on a phone and up to an hour on a tablet, several times a day. The town keeps running between sessions (see Time and world simulation).

**What "real life experience" means here:** real concepts with readable numbers. The game uses profit and loss, depreciation, interest, wages, productivity and price elasticity, at a simplified scale. One rule holds everywhere: every number shown can be explained in one tap with a *Why?* breakdown.

**Non-goals:** multiplayer, combat, real-money trading and photoreal 3D.

## Player journey and eras

The town moves through six eras, and each one changes the player's role, not just the size of the map. Eras unlock by what the town *is*, not by a counter: a town cannot become a Township without schooling and a clinic.

| Era | Player role | Unlock condition (what the player has built) | Population | New systems |
| --- | --- | --- | --- | --- |
| 1. Homestead | Farmer | Start: an inherited, protected 6-acre farm with a hut and a well, 20,000 coins, and a store of seed potato, grain and garden seed (ADR 0030) | 0–3 (the founder isn't counted) | Crops, livestock (built in Phase 2), selling to a travelling trader, cash ledger, small loans (moneylender, cooperative bank farm loans), day labour, hiring day labourers and the first resident hand (ADR 0022) |
| 2. Hamlet | Landowner | 6 different acres harvested in one season with average Care of at least 0.9 (more than the founder can tend alone), a house for a hired hand, one season with a farm profit (ADR 0030, 0032) | 4–15 | More roles, storage, cattle (buffalo and cows, ADR 0060), first processing (flour mill) |
| 3. Village | Village head | 5 households, a business with 2 profitable seasons, the primary school built and open (funded by the founder from the Hamlet; ADR 0011, 0077) | 15–80 | The bakery and the dairy, shops on the pitches, drip, the borewell and the tractor, larger cooperative-bank loans (ADR 0077) |
| 4. Township | Council chair | 15 of your own households, the clinic open with its migrant doctor, the paved link road to the highway, 3 businesses each with a profitable season, literacy at 60% or more; at about 18 weeks (day 125) using credit, about 19 weeks (day 135) saving (ADR 0120). At the unlock the old village joins the town and the map grows a ring | 80–350 | The treasury, zoning, taxes, water and power, land value, rentals by land value, the pucca house, cold storage |
| 5. Town | Mayor | Population 350 (ADR 0266; every resident: your people, the old village, builders' households), the secondary school (built by the district for a council share), 35 jobs in town held by your people, counted once the town has its 350 (ADR 0265, ADR 0267), a budget surplus (2 closes in a row, every department paid in full); at about day 260, using credit or saving (ADR 0269). At the unlock the map grows a ring with an industrial estate, and the first council election follows about a season later | 350–3,000 | Public services, transport (trucks, buses, roads you petition for and maintain), industry and pollution, bonds, investments, elections you can lose (ADR 0227) |
| 6. City | Mayor and tycoon | Population 1,500, a college, a hospital, a power plant (a solar park), each built by the district for a share from the town; at about day 400 (ADR 0341) | 1,500 to about 2,500, every one a real person (ADR 0342) | The textile mill (with cotton), the mall, the IT firm and the export house; season contracts with three other cities; a small share market; a yearly title; traffic |

**The founder.** The player is the town's founder: a named household that owns the personal wallet. The player names the founder (a man) and the town on one card when the town starts, and his family name if he likes (or later, free); his names together and the town's can each be changed once more, for coins, and are then set for good (specs 034 and 048, ADR 0207). The founder does not age and is not part of the citizen simulation, but the household has personal living costs every season. Citizens around the founder are born, age and retire. See ADR 0003. **His family (spec 035, ADR 0213):** from the Hamlet, Dadi arranges a match (a wedding of 30,000, held only when the player taps; *Not yet* brings it back a game year later). His wife is ageless like him and works 4 hours a day on his fields or keeps to the home, as the player picks. Their children (at most 3, by a *We'd like a child* switch, within the home's family room) are real citizens: named by the player, they age, go to the village school, then work on the fields or outside and marry (a son's bride moves in, a daughter marries away). Living costs grow on the OECD-modified scale (the founder 1, each other adult 0.5, each child 0.3). The family counts in the population and literacy, never in the era gates' households. The wife can read or not, drawn as a bride's schooling is; when the fields already have all the hands they need, a member's card says their hours there add little (ADR 0220).

**The founder's routine (ADR 0010).** The founder is the farm's first worker.

- Their labour tends the founder's own fields in the background, and the player taps to sow and harvest.
- The household runs on a plan the player sets once and pays upfront each season: a diet plan, working hours, and spending on clothing, health and other needs.
- Labour delivered each day = Hours × Nutrition × (1 − Fatigue) × Health.
  - Better food raises nutrition.
  - Long days build fatigue, and rest days and better housing clear it.
  - Poor food, overwork, unsafe water or too little warm clothing in Winter lower health and risk sick days. In Phase 1, a household on subsistence has no warm clothing in Winter, and the founder can buy medicine from the village chemist to recover faster; unsafe water arrives with the town's water network (ADR 0031).
- This is never an energy bar. It changes background output only, never blocks a tap, and can't be bought.
- The founder splits labour between their own fields and day labour for neighbours. The base capacity tends about 2–3 acres, so growing beyond that is the reason to hire.

**Two wallets.** The player's *personal wallet* holds their own farms, businesses and assets. From the Township era there is also a *town treasury*, funded by taxes and spent on public services (ADR 0077). Keeping the two apart teaches the difference between personal and public finance. Using public money to favour your own businesses is possible from the Town, but only narrowly and in the open: a council work that benefits you shows your share of it, the council buys from your businesses only through a disclosed tender at the lowest bid, and it never pays you cash or subsidies; a conflict score can bring a scandal (ADR 0226 §13).

**Town identity.** Once a City, the town may earn one title at the end of each year from what it really did (cloth, farming, learning, a clean river and air, trade), each with a goal (you choose when it reached several), shown first on the Town page with one small bonus that helps with what earned it, and a *Why?* (spec 053). It can change from year to year, so two playthroughs end in different cities. There are no districts (ADR 0341).

**Span of play.** The game runs on real time. One game year is 16 real days, and the Town takes about 9 months of real time (the Township near day 125, the Town near day 260; ADR 0309, 0269). The City is aimed at about day 400 (ADR 0341). Citizens age on a faster life clock (1 life-year per season), so they are born, grow up, work and retire within one playthrough. See ADR 0002.

## Time and world simulation

The world runs on real time, like Hay Day or Township. Work you start keeps going while the app is closed, and you get a notification when it is done. Each season closes like a business quarter, with reports. See ADR 0002 for the full model.

**Three clocks**

1. **Task clock (real time).** Every job has a real-world duration from data:

   | Job | Duration |
   | --- | --- |
   | Kitchen-garden greens | minutes |
   | Quick field greens (methi, amaranth) | about an hour |
   | Radish in the field | about 2 hours |
   | Vegetables (okra, green peas) | about 4 hours |
   | Wheat, maize, lentils, mustard; later onion | 6–8 hours |
   | Rice, potato | about a day |
   | Cotton (from the Village) | 2 days |
   | Sugarcane (later) | 2–3 days |
   | Orchard, first fruit | 1–3 weeks (banana and papaya 7 days, guava 14, mango 24) |
   | Production batch (for example bread) | minutes |
   | Construction | hours |

   Jobs run whether the app is open or closed.
2. **Calendar.** 1 season = 4 real days, and 1 game year = 4 seasons = 16 real days.
3. **Life clock.** Citizens age 1 life-year per season. Childhood lasts about 72 real days, and a school pays off in about 40–60 real days.

**Clock rules**

- There are no speed controls and no pause in the live game, because no decision has to be made within seconds. Scenarios run in their own saves on an accelerated clock.
- A new game starts at the device's local time of day, so the sim's time of day (which drives day/night lighting and work hours) matches the player's real day. Away caps drop whole days only, so the two stay aligned (spec 001). Citizens follow daily schedules in the sim: dawn (5–7), work (8–17), evening (17–21) and night. The map draws its own rhythm (spec 034 §3.4): families out by their doors in the morning (7–10) and evening (16–19) and about one hour in three by day, everyone in from 19:00 to 7:00 (an open shop and a festival keep theirs out), families in during light rain, and everyone in during heavy rain, a storm, the heatwave's midday and a frost morning, with labourers from outside sheltering by your home, and the animals go into their shed (spec 034 §3.4).
- Settlement cadence:

  | Cadence | What settles |
  | --- | --- |
  | Every real hour | Production, movement, sales, and market prices clearing |
  | Every real day | Wage and rent costs are expensed in the P&L (no cash moves) and needs update |
  | Every season (4 days) | Accounts close; then, in priority order, loan payments and other arrears are settled and the next season's living costs, wages and rent are paid upfront; anything unaffordable is reported, never turned into debt (spec 005) |
  | Every game year (16 days) | The year-end review and the Town Almanac |

**Seasons**

Sowing windows follow India's cropping seasons, so every season has something to plant (ADR 0021):

| Season | Cropping season | Crops sowable (Phase 1 crops first) | Economy |
| --- | --- | --- | --- |
| Spring | Late rabi and early zaid | Methi, radish, okra, maize, potato | Seed and labour prices rise |
| Summer | Zaid | Amaranth, radish, okra, lentils (moong-type pulses), early rice | Heat lowers outdoor productivity; water demand peaks; mangoes fruit |
| Monsoon | Kharif | Amaranth, radish, okra, maize, rice, cotton (from the Village); later sugarcane | Abundant rain; harvest gluts push crop prices down |
| Winter | Rabi | Methi, radish, green peas, wheat, lentils, mustard, potato; later onion | Stored goods sell at a premium |

Every season has a crop for about 1, 2, 4, 6–8 and 15 hours, so the player can sow for when they'll be back (ADR 0084). Radish can be sown all year. A sowing window only limits *sowing*: a crop keeps growing into the next season. Outside its window, a crop can't be sown, and the *Why?* breakdown explains which season it belongs to.

**Weather.** Weather is drawn hour by hour from the season's climate table: sun, cloudy, rain, heavy rain, heatwave, frost or storm. Calm weather lasts and severe weather passes, with each season's overall mix unchanged (ADR 0042): sun runs about 30–37 hours outside the Monsoon and comes in breaks of about 6 hours in it, Monsoon rain runs about 18 hours, dry-season rain 4–6 hours, a heatwave 6–8 hours, frost 3–4 hours, heavy rain and storms 1.5–2 hours (ADR 0043; 1 game hour is about 1 world day). Weather changes crop yield (never crop duration), soil moisture, shop foot traffic, construction output and energy demand. A 3-day forecast, shown as runs ("Sun until 14:00, then heavy rain about 1 hour"), lets the player prepare. Day 1 is certain, day 2 is right about 80% of the time and day 3 about 65%, rolled once per run so a forecast never flickers hour by hour (spec 001, ADR 0043). Big events like droughts are signalled days ahead.

**Determinism.** Each save has a random seed. Sim time is a 64-bit count of seconds, kept separate from wall-clock time, and every command carries the sim time it applies at. The simulation is deterministic for a given seed and timestamped command history. That makes offline catch-up reproducible, makes bugs replayable, and allows automated balancing runs on a fake clock.

## Land, farming and livestock

Farming is the first business the player runs, so it introduces every core idea: input costs, yield risk, storage, and the trade-off between short-term profit and long-term asset value.

**Land.** Land comes in 1-acre tiles grouped into fields. Each tile has four properties:

- fertility (0–100)
- moisture
- soil type (loam, clay, sandy)
- drainage

The founder inherits 6 farm acres, a 2-acre yard (the house, the well, the kitchen garden; the mud hut is upgraded era by era to a khaprail house in the Hamlet, a pucca house in the Village, a haveli in the Township and a bungalow in the Town, each for money and building time, with more store and rest (two garden beds at every step, ADR 0292); spec 034), the labour quarters for hands' huts and a barren cattle acre for the animals from the Hamlet (ADR 0064), protected forever (ADR 0030, ADR 0040). The map grows by era (ADR 0052): Homestead to Village play on 16 × 12 acres, with the original 8 × 6 farm unchanged inside it, and Township, Town and City each add a ring; the Township's, at its unlock, makes the map about 24 × 18 acres, with land for zoning, the highway link and hill parcels (ADR 0107); the Town's makes it 32 × 24, with the industrial estate downstream, farmland, the highway through the map and a bus stand and truck stop (spec 036 §3.1, ADR 0229). Natural terrain frames the map (hills, the river, scrub), and the camera stops at its edge. The player grows the farm by buying adjacent parcels; price depends on soil and location.

- **The village around the farm (ADR 0053).** North is the river side. The village centre (houses, grocery, tea stall, chemist, temple, council hall, the banyan and threshing floor, the pond and an empty school plot) lies east of the farm, and the grazing commons on the river bank in the north-west. The district road runs along the south edge, with the village lane and the farm lane leading off it. A street runs through the middle of the centre, its buildings drawn from every side and facing their street, in clusters with courtyards, an open square round the banyan and the temple on the pond's bank; the village dairy co-op collects the milk there (ADR 0061). The village is the player's town: its places serve the player's citizens, while the families already living there stay neighbours and aren't counted in the population. An acre a road passes through is a road acre (road and verges on half of it), never for sale. Land the player doesn't own is neighbours' farms: some are for sale (about 77 acres in Phase 2) and some are **not for sale yet**. The centre, the commons and the river bank are never for sale.

- **Moisture** changes every hour with the weather, the soil type (sandy dries fast, clay holds water) and the drainage (poor drainage waterlogs in the Monsoon). The well waters two of the inherited acres (the well acres), so they never dry out completely; the other acres, inherited or bought, are rain-fed until irrigation (ADR 0032). Dry soil gives up its last water slowly: below moisture 50 it dries more slowly the drier it is, so a rain-fed field in a dry Spring or Summer stays low but rarely bone dry (ADR 0085). Seasons follow Indian reality: dry Summers, a wet Monsoon, and rabi crops in Winter growing on the moisture the monsoon left behind.
- **Fertility** recovers while an owned field lies fallow, up to a cap set by its soil, and crops and fertiliser change it with each cycle. Neighbours' land keeps its fertility.
- **The Soil factor** in the yield formula combines the soil type, fertility and the shade of mature field-edge trees.
- **Buying** is paid in full upfront, optionally with a land-purchase loan. A bought parcel can be **quick-sold** to a neighbour at once for 80% of its price. The inherited land can never be sold, seized or used as collateral.
- An acre costs about 8–15 seasons of the net farm income it earns when the household farms it itself, so land pays back in 2–4 game years; with hired labour it pays back far more slowly, as in reality (ADR 0028, 0033).
- Spec 002 has the formulas and values.

**Crops (launch set).** Radish (the quick onboarding crop), methi, amaranth, okra, green peas, wheat, rice, maize, mustard, potato, tomato, onion, lentils, sugarcane and cotton. Each crop defines:

- a sowing window (the seasons it can be sown in)
- a growth duration in real time
- water need
- base yield per acre
- labour hours per acre
- the soil nutrients it uses
- a base price

**Yield formula.** The yield breakdown is shown to the player on every harvest.

```
Yield = Base × Soil × Water × Care × Seed × Weather × Tools × Fertiliser × CropHealth
        capped at 1.6 × Base
```

- **Fertiliser:** none 1.00; compost 1.05 (+6 fertility per season of use, more than any crop takes out, and the soil dries 20% more slowly while the crop grows, ADR 0051); chemical 1.25 (−3 fertility per season of use). Both apply pro rata per crop cycle. The sow sheet shows the soil before and after each crop.
- **CropHealth** starts at 1.0. An outbreak sets it to 0.4–0.8, and a rare severe outbreak sets it to about 0.
- **The cap** is in data, and the *Why?* breakdown shows when it applied (ADR 0014).

**Kitchen garden (ADR 0031).** Two beds by the hut grow quick greens: radish, spinach and coriander, in 5–15 minutes. Each picking gives a realistic basket of a few kg until the bed's realistic season output is reached; then the bed rests until the next season. It feeds the household, can be sold, and is where the first session's first crop grows. Radish is also a field crop.

Care is the labour hours delivered divided by the hours needed, capped at 1.1. Labour comes from the founder (ADR 0010) and from hired workers. The Weather factor comes from the weather spells during growth.

**Fruit trees (ADR 0021).** A tree is the player's first long-term asset: pay now, wait, then harvest season after season.

| Tree | First fruit (indicative) | Fruits in | Lifespan |
| --- | --- | --- | --- |
| Banana | About 1 week | All seasons | Short, replanted after a set number of harvests |
| Papaya | About 1 week | All seasons | Short |
| Guava | About 2 weeks | Monsoon, Winter | Whole game |
| Mango | About 3–4 weeks | Summer | Whole game |
| Apple | 32 days (8 seasons) | Monsoon | Whole game; hill parcels only, which open with the Township (US-147, ADR 0152) |

- **Where trees go:**
  - yard slots around the house (about 4, with more for bigger houses)
  - field-edge slots (about 2 per acre), which don't take field area but slightly shade the next crop
  - whole-acre orchards come in Phase 2 with the Hamlet (spec 013, ADR 0075, ADR 0090): mango 40 trees an acre, guava 100, banana and papaya 400, with a short crop between young trees at half yield until they bear; a bearing orchard shades the fields beside it; a ripe batch is more than a day's store and truck, so you pick what can go today and the rest waits on the trees, or sell it on the trees to a fruit contractor at 70% of the trader's price
- **Fruit** waits ripe until harvested, is perishable, and can be sold, eaten by the household or stored.
- **Each tree counts towards net worth.** Its *Why?* breakdown shows the cost, the returns so far and the payback season.

**Ready to harvest.** A ripe crop (or a ripe fruit batch) waits without spoiling or losing quality for 72 hours, the away cap, so nothing is ever lost only by being away. After that it starts to spoil like produce in the store (ADR 0034). While it waits, the field cannot be resown, so waiting also costs a crop cycle.

**Standing orders.** From Homestead, hired resident hands follow standing orders (ADR 0022, spec 006), such as "keep wheat on the north field; sell above 20 coins, otherwise store". They work in the background, including while the app is closed, every order acting at once (ADR 0049); they never undo a crop the player sowed. When the order's crop is out of season, or the player leaves the choice to the hand, he sows the in-season crop that pays best on that field's soil and moisture, so an every-season order keeps its field producing all year (ADR 0048). Fields with no assigned worker wait in *ready to harvest*. From Phase 3 a hand or labourers take what fits the store each hour and the rest as room appears, under the same 72-hour grace, and an alert says what still stands (ADR 0107). A lapsed contract renewed within its grace pays the whole season, waiting days included (ADR 0039).

**Inputs and trade-offs**

- **Seeds.** Buy certified seed (higher yield, costs more) or save your own (free, slowly degrading quality: cereals and lentils lose about 2% a season of growth, potato tubers about 5%; radish seed can't be saved from the harvest).
- **Buying inputs.** Seed, fertiliser and spray come from the village dealer. They can be bought ahead into the store, and cost more in the sowing rush. Chemical fertiliser has a government-controlled price that ignores inflation (ADR 0031).
- **Fertiliser.** Chemical fertiliser gives +25% yield now but fertility falls 3 points a season. Compost from your own livestock is slower but builds soil. This teaches profit now versus land value later.
- **Crop rotation.** Repeating a crop drains its nutrient. Lentils restore soil, and leaving a field fallow for a season restores fertility.
- **Pests and disease.** Each crop cycle rolls a seeded risk. Risk rises with monoculture and wet weather, and falls with rotation and spraying, which costs money. Outbreaks are signalled during growth so the player can respond. Ignoring the risk can wipe out a field, but severe outbreaks never strike while the player is away.

**Irrigation ladder.** Rain-fed, then a well and buckets, then a pump on the well, a canal channel, then drip irrigation. Each step costs more up front and makes yields more stable. This is the first lesson in capital spending versus operating spending. In Phase 2 (spec 013, ADR 0075): the pump (Hamlet) ends bucket labour and waters 4 acres; a canal channel (Hamlet) waters an acre except in Summer, when the canal is shut, for a fee each season (a small, steady gain: outside Summer the rain mostly keeps a loam acre wet enough, so a canal acre earns about 3–8% more, ADR 0093) (the minor canal runs between the farm's rows 4 and 5, so the inherited acres can use it without buying land); drip (Village, half subsidised on 2 acres) holds each crop's ideal moisture on pumped water, with no power of its own and fertiliser given through it worth +15% (it pays back in about 3 years on field crops, ADR 0093); a borewell (Village, ADR 0086) on any acre you own waters 4 more acres you choose. Each acre has one pumped source. Running costs are paid at each season's end; unpaid, that source stops until the next. Channels, drip and a borewell are sold with their acre.

**Livestock (ADR 0056, ADR 0060, spec 012).** From the Hamlet, the player can build a 4-animal cattle shed on the cattle acre, a barren inherited acre beside the yard kept for the animals (ADR 0064), and buy Murrah buffalo (about 1,00,000 coins, about 8.5 L of high-fat milk a day) and crossbred cows (about 75,000, about 11 L, a lower price a litre and less milk in Summer) at the village cattle fair, with a bank dairy loan if needed. A second shed (ADR 0088) can be built on any field you own: it houses the bullocks and up to 2 more animals, and adds its feed room and straw stack to the farm's stores. One game day stands for 22.8 real days of an animal's life (a season is a real quarter), so a buffalo gives about 194 L a game day. The village dairy co-op collects at 6:00 and pays by fat; the household drinks some as home use. **The milk round (Phase 4, spec 037):** an opt-in switch sends a hand door to door with loose milk, after your tea stall and dairy take theirs, up to what the town drinks (spec 014's basket: 0.25 L an adult a real day, until now bought from the co-op) at about 1.3× the co-op's price, for about an hour a day for each 30 households served; the rest goes to the co-op. A switch on the shed sheet keeps heifer calves (ADR 0135): half the calves are heifers, each kept in a free place, grown 8 seasons (cow) or 10 (buffalo) on 40% of a grown ration and only on fed days, carried on the books at her worth for her age (herd growth, not cash) and a milking cow at her first calving; raising one costs about what buying one does. A silage pit (10,000) keeps the spare cut of your fodder fields at 85% and feeds before you buy, and a chaff cutter (30,000) saves a fifth of the green fodder and straw the herd needs (ADR 0136); two sheds is the most a yard keeps, and a bigger herd is the dairy farm business of the later phases.

- **Feed** is eaten automatically every morning at 6:00, also while away: green fodder (the grazing commons cover a share, most in the Monsoon; then berseem, sown in Winter and cut through Spring, or sorghum, sown in Summer and cut through the Monsoon; then bought from neighbours); straw, a by-product of wheat and rice, on a straw stack; and bought cattle feed in the shed's feed room. Green fodder is never stored; what the animals don't eat sells standing to neighbours cheaply.
- **A shortfall** cuts milk, and several hungry days lower health. No animal dies in Phase 2. A notification comes 2 days before straw or feed runs out; the hand's "animals" order keeps them stocked.
- **Dung becomes compost** in the yard's compost pit, about 3.5 t an animal a year. About 13 game days in milk and 3–5 dry, then a calf (sold at the fair for now). A vaccination each season, a seeded disease risk and the vet. 1.5 labour hours a day per animal from the Care pool.
- Goats and poultry come later; no pigs. Raising calves (a switch that keeps heifer calves, ADR 0135) and silage with a chaff cutter (ADR 0136) are built; a third shed became the dairy farm (spec 043 §3.5, ADR 0280): from the Town, a field with 8, 16 or 24 cows or buffaloes, fed from the market, its milk to your tea stall, dairy and food plant first and then the co-op, its dung sold.

**Equipment ladder.** Hand tools, then an ox plough, then a tractor, then a harvester. Each machine has:

- a purchase price
- maintenance and fuel costs
- depreciation
- a resale value

Players can buy, lease, or hire a machine for a day from a neighbour. In Phase 2 (spec 013, ADR 0075): an ox plough with a pair of bullocks in a second cattle shed (Hamlet, ADR 0088) and a tractor (Village) cover a number of acres, cut their labour and raise the Tools factor of a crop sown with them; the combine harvester waits for Phase 3 (ADR 0089). Skipped maintenance raises the chance of a breakdown (24 h out and a repair). On the map machines are seen at work on your fields by day; at night the bullocks rest in their shed and the tractor parks on the farm lane (ADR 0088). **Who works a machine (Phase 4A, spec 044, US-326):** the plough and the tractor each need one operator, a hired Ploughman or Driver (27,000 a season, no housing), one of your hands, or you; the machine takes 0.4 (plough) or 0.25 (tractor) hours an acre it works from his day, and with nobody it stands idle, parked on the map, with a bell note. Older towns get one season's grace. **Your tractor for neighbours (Phase 3, US-256, ADR 0137):** a switch on a bought tractor sends it, driven by its operator in the hours left after your fields (spec 044), to plough up to 8 acres a morning for neighbours at 80% of the day's hire; the diesel and wear are yours, the income is farm income, and it helps with running costs but never pays for the tractor. **Solar panels (Phase 3, US-257, ADR 0138):** a panel for the pump and one for the borewell, 60,000 each, takes 80% off that source's power; at these prices it pays back in about 75 seasons against a pump that lasts 40, and the field's *Why?* says so.

**Storage and selling**

- Produce spoils at a rate set per good. From the start, the hut has a small store with limited capacity (ADR 0024). A godown in the mandi town (Hamlet), and from the Township rented cold-store space there (ADR 0107: by the tonne a season, potato and seed potato at about a tenth of their spoilage, fruit about a quarter; milk never, the co-op chills it), adds capacity and slows spoilage: your own godown, bought for 45,000, holds 10,000 kg of grains, pulses, atta and seed (not seed potato, which needs cold storage) at a fifth of their spoilage; warehouse space can be rented by the tonne instead, and an empty godown can be let to a trader for a season as passive income (spec 013, ADR 0075, 0087). Rice and maize gain by waiting from the Monsoon harvest, mustard from Winter; wheat ripens in Winter, its dearest season, so it sells at harvest (ADR 0093).
- **Sell or store?** Selling at harvest means low prices. Storing until winter means higher prices, but you pay storage and risk spoilage.
- **Inputs in store** (seed, fertiliser, spray bought ahead) are an asset on the books until they are used (ADR 0034).
- **Where to sell (ADR 0031).** The village trader buys at the farm gate at the floor price, up to a daily limit per crop. **The trader's truck (ADR 0054)** of about 4 t arrives at 6:00 and leaves when full or at midnight; its price is set at 6:00 and held all day, and while it is away selling to the trader is refused. The player's stall pauses from midnight to 6:00. The small local market pays more but drops quickly when flooded; an offer can carry a minimum price. A **mandi trip** takes a hired tractor-trolley of up to 2,000 kg, any mix of your crops, to the town market (ADR 0037; from Phase 3 each crop's load is dragged or typed up to the room left, and *Fill with what pays best* loads the crops the mandi pays most over the trader first, ADR 0107) for the regional price less commission, at the cost of a cart's hire and a little of the founder's labour (a real working day, about half an hour of game labour, ADR 0034): worth it for full loads, and when the trader or the store is full.
- **Supermarket orders (ADR 0055).** At 6:00 a city supermarket posts 2 orders (a crop, an amount of half to one acre's harvest, a price at 15–30% over the regional price) and a small order for spinach or coriander, to be delivered by midnight, with no penalty when missed. Only produce harvested after 6:00 counts, so orders reward planning the day's sowing; rice and potato grow in 15 hours, so a crop sown by 9:00 can fill one. The hand fills an open order before selling to the trader. Deliveries are paid at 6:00 next morning; orders stay a bonus, about 15% of a good farmer's sales (ADR 0058). From Phase 4 (spec 037) they grow with the town: one more regular order a day for each 100 residents up to 8 (from ADR 0084's four a day), one more greens order for each 250 up to 2. **In a growing town (Sprint 48, spec 037 §3.6, ADR 0287):** orders rise by one for every 100 residents, up to 8 a day (a second round once every crop in season has one), and the small greens order rises to 2; the town's vegetables are split among all the green ones in season; a vegetable stall tops up at 16:00, from your store first, then the market at that hour's price; a switch on the cattle shed sells loose milk door to door at 1.3 times the co-op's price, for an hour's work per 30 households reached.
- **Contracts.** A trader can offer a forward contract: a fixed price for a quantity delivered next season. It protects you if prices fall and costs you if they rise. This introduces hedging. As specified (spec 027, ADR 0141): from the Township, at each close the trader offers a contract for each of your top 2 staple crops (40% of last season's harvest, 3% below the expected price, delivered by your normal selling); a shortfall is settled at the difference to the season's average price.
- **Season contracts with other cities (spec 052, ADR 0341).** From the City an export house ships what your own mills and plants make to three made-up cities: a port that wants cloth, a hill city that wants rice and mustard oil, a factory city that wants packed food. A city offers a quarter to a half of last season's output for a year, at 8 to 12% over the usual price of each season, all fixed when you sign. Goods leave and are paid for every evening. A season short costs what the city pays to buy the rest in a hurry, and some of its trust; kept seasons raise the trust, and with it the next offers.

## Economy

The economy is a local market that clears every real hour. Prices move with real supply and demand, and a regional trader sets a floor and a ceiling so prices never run away.

**Goods tiers**

| Tier | Examples | Made by |
| --- | --- | --- |
| Raw | Wheat, milk, cotton, timber, clay, stone, ore | Farms, forestry, quarries, mines |
| Processed | Flour, sugar, yarn, bricks, cement, dairy | Mills, kilns, plants |
| Finished | Bread, clothes, furniture, sweets, tools | Workshops, factories |
| Services | Meals, haircuts, tuition, healthcare, transport, lodging | Shops, clinics, schools, operators |

**Example production chains**

1. Wheat → flour mill → flour → bakery → bread
2. Cotton → gin → spinning mill → weaving → tailor → clothes
3. Clay → brick kiln → bricks → construction company → houses
4. Milk → dairy → paneer, curd, ghee → sweet shop
5. Sugarcane → jaggery or sugar mill → sweets, tea stall
6. Timber → sawmill → planks → carpenter → furniture

**Price model (ADR 0012).** Each good has a year-0 base price and an elasticity. The regional price follows inflation and the season, and the local price follows the ratio of demand to supply around it.

```
P_regional = P_base × PriceIndex × SeasonalFactor(good, season)
P_local    = P_regional × (Demand / Supply)^(1/e)
```

- **The working band comes from trade.**
  - Floor = `P_regional − TransportCost`. Below it, the regional trader buys.
  - Ceiling = `P_regional + TransportCost`. Above it, the trader imports.
- **Trader capacity.** The trader buys and sells only a limited quantity each day, so a large glut or shortage can briefly push the local price past the band until the next delivery.
- **Safety rail.** The local price is finally clamped to 0.5–2× `P_regional`. This only guards against bugs, and the balancer asserts that it almost never triggers.

- **Demand** comes from household consumption plus businesses buying inputs. It follows a demand curve, `D(P) = D_ref × (P / P_regional)^(−e)`, where `D_ref` is the demand at the regional price. The price formula is that curve solved for demand = supply (ADR 0013).
- **Supply** comes from local production plus the trader's import capacity at the ceiling, so it is never zero.
- **Prices drift, they don't jump.** Each hour the price moves 25% of the way toward its target (the rate is in data). The maths is fixed-point and needs no solver.
- **Shortages.** The quantity sold is `min(D, S)`. Buyers are served in a seeded, deterministic order, and unmet demand is recorded. It attracts competitors and feeds the shortage health check.
- **Scope.** This hourly market covers tradeable goods. Services are priced by the businesses that provide them, and customers choose between them (see Businesses, Customer choice).
- **Elasticity (e)** is the key lever. Necessities like flour have low elasticity: prices swing hard on shortages. Luxuries like sweets have high elasticity: overprice them and customers simply stop buying.

**Regional trader.** The trader buys from the town at the regional price minus transport, and sells to it at the regional price plus transport, up to a daily capacity. From Phase 2 it comes as a truck from 6:00 to midnight, with its buying price set each morning and a total load on top of the per-crop limits (ADR 0054). This creates import and export decisions. Transport cost depends on the road link, which explains why a town on a highway gets better prices than a remote one. A village starts on a track (1.50 a kg). From the Village with 10 households, the founder can petition the district for a paved link road for a community share; the road tier then becomes *road* (1.00 a kg), so the trader pays 0.50 a kg more and imports cost 0.50 less; the *highway* tier (0.50) comes with the highway junction, a bond-funded work from the Town (spec 040 §3.5, ADR 0246).

**Household spending.** Each household, the founder's included, splits its income across food, housing, clothing, education, health, leisure and savings, and, once the town has a carpenter, 3% on household goods (spec 043 §3.8). As income rises, the share spent on food falls and the share spent on education and leisure rises (Engel's law). The town's households buy their food at the local market, so a growing town buys more of the founder's produce (spec 014). A poor town needs grocers, and a rich town wants restaurants and tuition centres. That is market segmentation, learned by watching.

**Inflation.** There is mild inflation of 2–6% a year, driven by treasury spending and credit growth. Every coin amount (living costs, wages, land, buildings, services) is a year-0 price that follows the price index when charged; wages are fixed when a contract is signed or renewed, so they follow with a lag. Loans stay nominal, and price-controlled goods (chemical fertiliser) ignore it (ADR 0034). Cash under the mattress quietly loses value, which teaches why saving and investing differ.

**Credit and payment terms.** From the Township era, sales between businesses use invoices with payment terms of half a season or a full season. A business can be profitable on paper and still run out of cash. That is one of the most important lessons in the game.

## Businesses

Every business is a small company with its own books, staff and customers. The player founds it, runs it, delegates it, sells it, or watches it fail.

**Catalogue by era**

| Era | Businesses |
| --- | --- |
| Hamlet | Flour mill (atta chakki), farm stall; the cattle shed is part of the farm (spec 012) |
| Village | Bakery, dairy (paneer, curd, ghee), vegetable stall, tea stall, sweet shop (built in Phase 2; the grocer is the village's own, spec 017); the brick kiln (built in Phase 3, ADR 0143); tailor, carpenter (Phase 4A, a Could, US-329, ADR 0226) |
| Township | Phase 3 (ADR 0107): tuition centre, tempo transport, restaurant; builders are townspeople with a mason trade. Phase 4 (ADR 0226): the rice and oil mill (agro-processing) and the construction firm open at the Township, as does truck transport (and the Village's tailor and carpenter, Could). Spec 038: each employs a crew of 6, 12 or 20 that your jobless townspeople fill (neighbours take the rest); the harvest is Paddy and the mill makes Rice, which families eat; the firm can build a house to sell to a waiting family |
| Town | Food processing plant (the first factory, on the industrial estate), bus company, hotel (with tourism promotion), the dairy farm; the hardware store, which brings steel (spec 038), and the private clinic (ADR 0282). The textile mill (with cotton) comes with the City (ADR 0341) |
| City | Textile mill (with cotton, on two acres; ADR 0362), mall (on the town's plot by the highway; ADR 0363), IT firm (on the town's two acres between the college and the hospital, its desks for your graduates; ADR 0366), export house (on the town's two acres west of the solar park, it sends your mills' goods to three other cities on contracts for a year; ADR 0367, 0368). After launch: furniture factory, bank, hospital chain, logistics hub, franchises |

**The first businesses (spec 016, ADR 0068).**
- **Own books.** Each business has its own books: you put cash in as owner's capital and take it out as drawings. Your own wheat or milk goes to it at today's market price. Your net worth shows it at its equity.
- **The flour mill (Hamlet).** It grinds the area's grain for a fee (your town, the village and the hamlets around, about 375 people besides your town, ADR 0073, 0091) and mills your own wheat into atta and bran.
- **The bakery and the dairy (Village).** The bakery turns atta into pav and rusk; the dairy turns your milk, and the village's (bought at a little over the co-op's price), into paneer, curd and ghee; it never takes more milk than its worker can handle that day (ADR 0376). The village grocer and tea stall buy from both each morning, and the trader takes what keeps (rusk, paneer, ghee) to town (ADR 0079, 0080).
- **Placing and staffing.** A business stands on any acre you own, one an acre. It's worked by a hired townsperson, or by you at the cost of your farm hours.
- **Funding and trouble.** You fund it with your cash and a co-op bank business loan that you guarantee. A short business draws an overdraft. Closing sells everything, and leftover debt becomes your loan.
- **Later.** Investors and partner citizens come in Phase 3.

**Founding flow**

1. **Pick a type.** Only types the era supports and the workforce can staff are offered.
2. **Market research.** A screen shows local demand, existing competitors and their prices, expected foot traffic on a heat-map, and the average wage for the roles needed.
3. **Business plan.** The player estimates price, volume and costs, and the game projects profit per season and break-even. The plan is saved, and after a year the game compares forecast with actual results.
4. **Location.** Buy land or rent a unit. Each spot gets a location score from traffic, nearby customers, competitors and rent.
5. **Funding.** Choose among:
   - own cash
   - a bank loan (rate, term, collateral)
   - an investor who takes an equity share
   - a partner citizen who shares profits and decisions
6. **Hire staff.** See Citizens and workforce.
7. **Set operations.** Prices, product quality, opening hours, stock reorder levels, marketing budget, supplier.
8. **Open.**

**Operating levers:** price, quality, staffing, hours, stock policy, marketing, supplier choice, equipment upgrades, expansion and automation.

**Customer choice.** Each customer picks a shop by comparing price, quality, distance, reputation and waiting time. Reputation runs from 0 to 5 stars, built from service quality, stock-outs and value for money: each night a shop's (and the mill's) stars move a tenth of the way to the day's score, and a day shut is forgiven once (ADR 0092). Underpricing wins customers but kills margin. Overpricing invites a competitor. In Phase 2 (spec 017, ADR 0074) each customer group shares its demand by an additive score (1 + price + quality + stars − distance − wait, each part shown in the *Why?*). The first shops, from the Village, are a vegetable stall selling your own produce, a tea stall and a sweet shop (rasgulla and atta laddoo from your paneer, atta and ghee), on a rented pitch in the village square or on your own acre; the mill's area customers choose between it and the next village's chakki the same way. As built (ADR 0091): the tea stall takes your herd's milk first, then neighbours'; the vegetable stall also sells your pav, paneer and curd, sharing the village shops' buying with the grocer; the mill's distance runs from the middle of your houses, so every coin above the chakki's fee takes a smooth share away. Balanced (ADR 0093): the vegetable stall buys at the local market what your store lacks, at 15% above the market; chai 12 coins a cup; a shop on your own acre far from the square gets about 5–10% of the village, shown on the place sheet. **Two small shops fit on one acre of yours, a road before it brings a little more custom, and a shop can move there from the square; the restaurant and each small shop take up to 6 workers, and the page says what one more would leave (ADR 0387).** **From Phase 4 (spec 037)** the vegetable stall tops up at 16:00 what will run out before it closes, from your store first (the day's harvest) and then at the market's price of that hour, which has already risen if the town bought more than came in; the town's vegetable buying covers every vegetable in season.

**Books for every business**

- **Profit and loss:** revenue, cost of goods, gross margin, wages, rent, utilities, maintenance, interest, depreciation, tax, net profit.
- **Cash flow:** profit adjusted for stock bought, prepaid wages and rent, loan principal, equipment purchases, and money still owed by customers.
- **Balance sheet:** assets, liabilities, equity.

Each line has a *Why?* tap with a plain-language explanation and the numbers behind it.

**Competition.** Computer-run rivals open when demand goes unmet and margins look good. Leaving a gap in the market, or charging too much, attracts competitors, just as in real life. Rivals can also close, merge, or offer to buy you out. A newcomer's food cart cooks at most 30 meals an hour. In Phase 2 the village's grocer and tea stall compete on fixed terms and never close; a newcomer may open on a gap or when one of your shops prices above the village's (a 50% chance a season, one of each kind), on a free pitch or else as a cart on the lane by the square, and closes after two weak seasons; the grocer and tea stall cut their prices 5% a step when they lose a third of their customers (never under 85% of the usual price) and go back when they regain them; buy-outs come in Phase 3 (ADR 0074, 0095).

**Lifecycle and trouble.** New businesses usually lose money for their first 1–3 seasons. Trouble arrives as events: a supplier shortage, a key worker quitting, a health inspection, a price war, a road closure, a viral rush of customers.

**Failure is a lesson, not game over.** When cash falls below zero, the business uses an expensive overdraft. If that runs out, wages are missed, staff leave and suppliers stop delivering. The player can then:

- inject personal cash
- restructure the loan
- sell assets
- close the business

The player's credit score drops, and later loans cost more. This applies to a business's own books. Personal bankruptcy, where the founder's own debts default, is covered under Assets and wealth.

**Delegation.** The player can hire a manager to run a business, which is the only way to scale beyond a handful of businesses. Each manager has a skill level and a style: cost-cutter, growth-chaser, or quality-first. The player receives seasonal reports and sets targets. In Phase 3 (spec 028, ADR 0157, 0164) a manager works the business himself, so it has no other worker: he is paid about 60% of what a worker of the trade earns plus a tenth of the profit, sets the whole day each morning (hours, amounts, buying, price) by the goal you give, *Profit* or *Growth*, within his style's prices (ADR 0378), and a managed business earns more than a hired one and less than one you run yourself. **You run at most one business yourself** (spec 030, ADR 0172): your day has room for one; every other needs a hire or a manager. A Businesses button opens a hub with every business's profit this season, cash, stars and today's supply (from you or bought), with *Take out* on each; a business that takes your goods can be set to *Manual*, a daily amount from you for each good, and a hand can be told to grow for the vegetable stall. From the Town, a **general manager** can head two to four businesses that keep their own workers: he buys for all of them together, so what they buy from outside costs less, and is paid a wage and a share of the group's profit (spec 043 §3.6, ADR 0294).

**Exit and valuation.** A business can be sold at a valuation of about 3–6x its annual profit, adjusted for growth and risk. Net worth counts it at what it holds. For a game year after a sale the player opens no other business of that kind: the buyer asks it, and without it selling and rebuilding beat every other way to play (ADR 0373). Successful businesses can open branches or become franchises.

## Citizens and workforce

Every citizen is a person with skills, a family and ambitions. Managing them well, through fair pay, training, structure and respect, decides how far the town gets.

**Citizen profile**

| Field | Detail |
| --- | --- |
| Identity | Name, age, household, home, portrait |
| Life stage | Child (0–17), adult (18–59), elder (60+) |
| Education | None, primary, secondary, college, specialist |
| Skills (0–100) | Farming, crafting, sales, service, construction, management, teaching, medicine, engineering, finance |
| Traits (2–3) | Hardworking, lazy, ambitious, loyal, creative, careless, frugal, sociable, perfectionist |
| State | Health, happiness, fatigue, job satisfaction, savings, wage expectation |
| Story | Where they came from, life events, and their relationship with the player |

**Population flows**

- **Births** depend on households, housing space, happiness and healthcare.
- **Migration in** is pulled by open jobs, wages, housing, services and town reputation.
- **A Town grows by itself (spec 047, ADR 0344).** The bigger it is, the more often families come and the more bricks, cement, timber and steel the district sends a day: up to five times a small town's. From 2,000 people fewer come, at 2,500 none from outside, and nobody is sent away. The Town page's first line says what holds growth back now.
- **Public buildings grow with the town (spec 047 §3.5, ADR 0351).** The clinic, the community hall, the playground, the police station, the recycling yard, the secondary school and the two plants can each be made bigger where they stand, in one or two steps. A crowded building shares what it gives, so every family gets less. Enlarging costs 70% of the building's own price for as many places; it stays open meanwhile, and its upkeep and big repairs grow. The treasury's page says which are too small.
- **Names (spec 048, ADR 0345).** 600 first names and 150 family names; no two living people of a town share a full name. A child and a bride carry the husband's family name; a daughter who marries away takes hers there. A family name never touches work, money or a vote.
- **Migration out** is pushed by unemployment, unhappiness, and better wages in other towns.
- **Ageing and deaths** follow life expectancy, which healthcare, sanitation and nutrition raise.

**Phase 2: your people (spec 014, ADR 0063).** The town is the people living on the founder's land: hands in their huts and families in the family houses the founder builds from the Hamlet (60,000 each, 2 an acre sharing a wall; ADR 0067; from Phase 3 called kutcha houses, ADR 0107), with cash or a home loan from the bank (three quarters of the houses' value, ADR 0071). A family moves into an empty house every 18 hours or so, live or away; a hand living alone is offered a free house first, and his family's house is then part of his pay (6,000 less in cash from his next renewal). A tenant can be offered work as a hand from their own card; the house becomes part of his pay from his first renewal, counted once a house. Work in return for housing alone is never possible: that would be bonded labour (ADR 0083). Adults without a job in town find outside work at the founder's day-labour rate on about half the days, and the founder's day labourers come from the town first. Citizens age a year each season; couples have children; a son's bride moves in and a daughter marries into her husband's village (ADR 0070); only elders pass away, worded gently. Households that stay unhappy or two seasons behind on rent leave.

**Rent (ADR 0107).** Rent is the house's kind × its place × the price index: a kutcha house about 2,500 a season, a pucca house (from the Township, about 2,40,000 to build) about 7,000; by the district road ×1.20, on the village lane ×1.00, inner ×0.85, and from the Township by land value. A lease runs a year at a fixed rent; at renewal the rent moves toward the market's, the rise capped at 10% a year, and the founder may offer a smaller rise or none (a tenant's happiness and loyalty rise). A raise never exceeds what 30% of the family's income allows, so a raise never pushes a family out (ADR 0110); a family that has settled in the town is patient before it leaves unhappy. A lease signed before Phase 3 keeps its rent until its renewal. A citizen's card shows their close family, with links to relatives in other houses. **Flats (Phase 4, spec 037):** a pucca house (from the Township) is let by the flat: four flats of about 2,750 each (the first floor 8% more: lighter, drier, above the flood line), each family on its own lease, or the whole house to one family at 7,000, the owner's choice at the build and changeable later; families with an elder or a baby take the ground floor first. During works on an occupied home the family moves to an empty home of the owner's, or to relatives in the old village, and the rent for those hours is lost.

**Hiring starts in Homestead (ADR 0022)**

| | Day labourer | Resident farm hand |
| --- | --- | --- |
| Source | Neighbouring villages, commuting | A migrant who moves onto your land |
| Contract | Till the crops growing now are in: hired from People, they tend every field, bring in each unordered field as it ripens and go after the last; paid upfront (ADR 0049) | One season, paid upfront |
| Cost per day | Higher (about 25% premium) | Lower, and grows in skill |
| Housing | None | Needs a hand's hut in the labour quarters beside the yard (ADR 0040) |
| Availability | Limited daily pool, scarce at harvest | Applicants arrive over a few days |
| Standing orders | No | Yes |
| Population | Not counted | Counted: the town's first citizens |

Applicants walk in while a hand's hut stands empty, or come faster after the founder posts a job (at the market wage or above it, for better applicants; spec 006). A day labourer hired often (six full days' work in total, ADR 0039) becomes a *regular* and may ask to move to the village. They arrive as a resident-hand applicant with known skill and traits, and always accept (ADR 0041). Migrants settle, form households and grow family trees in the town.

**Hiring flow (full version, from Phase 2)**

1. **Post a job:** role, wage, hours, required skills, benefits.
2. **Receive applicants:** unemployed citizens, citizens already employed but looking, and migrants.
3. **Review candidates.** Skills are shown as ranges, and traits are partly hidden. An interview reveals one trait, and a reference check reveals another. This teaches hiring under uncertainty.
4. **Make an offer.** Candidates can accept, reject, or negotiate the wage.
5. **Probation:** one season, during which the employee can be let go without severance.

**Wages.** Workers are hired on season-long contracts at a fixed wage per season, paid upfront at the start of each season (ADR 0008). A contract renews at its current wage; a worker whose skill has grown asks for a raise, which the player may grant or refuse (ADR 0081). If the player can't afford a renewal, the contract lapses. A worker who leaves mid-season returns the unearned part, less any severance. Prepaid wages sit on the balance sheet and are expensed day by day, which is the game's main example of profit not being cash. Each skill level has a market wage, set by labour supply and demand and nudged by inflation. Paying above market raises loyalty and applicant quality. Paying below market raises quit rates and invites poaching. Later eras add minimum wage policy and worker associations.

**Productivity.** Output depends on five factors, and each is shown in the worker's panel.

```
Output = Skill × Motivation × Tools × RoleFit × (1 − Fatigue)
```

Motivation comes from wage fairness, manager quality, working conditions, recognition and growth.

**Hours and shifts.** Overtime raises output, but fatigue and accident risk climb with it. Night shifts need a premium. Rest days restore fatigue.

**Training.** Skills grow by on-the-job experience, by paid courses (cost plus time away from work), or by sponsoring a citizen's education in return for a work bond. A trained worker is worth more, and is worth more to competitors, too.

**Structure and span of control.** Roles run worker → senior → supervisor → manager. One supervisor looks after up to 15 people well, as in real industry (spec 028 §3.9, ADR 0383). Beyond that, productivity and quality decay, which teaches why organisations need structure.

**Benefits.** Meals, health cover, housing, bonuses and paid leave. Each has a cost and a morale effect.

**HR events.** A raise request, a resignation, a poaching offer, a conflict between two workers, sick leave, a family emergency, a workplace accident, a petition for better conditions. Each event offers choices with consequences.

**Phase 2 hiring (spec 015, ADR 0069).**
- **One board.** One hiring board covers every role: farm hand, miller, baker and dairyman. Your townspeople apply with their skill and traits known; migrants with a skill range and one trait.
- **Knowing a candidate.** A free interview reveals the second trait. A reference check (300 coins, 12 h) narrows the skill and says how they left their last job.
- **The offer.** You offer the asked wage, 10% less (often refused, and remembered) or 10% more.
- **Output.** Output = skill × motivation × (1 − fatigue), neutral for a fair hire in a content home. Long days pay 1.5× for the extra hours and tire people. Citizens have a farming and a crafting skill.
- **Training.** Courses add 10 skill for 6,000, a day away.
- **Traits and events.** The four new traits (creative, frugal, sociable, perfectionist) arrive. HR events in Phase 2: a raise request, an offer from elsewhere, sick leave, a family emergency and a bad batch. A contract renews at its current wage; a worker refused a raise and still underpaid leaves at the next close (ADR 0082). Sick leave and a course take a day.
- **Reputation.** Employer reputation moves with fair pay and treatment.
- **Later.** Supervisors, benefits, managers and night shifts come in Phase 3.

**Letting people go.** Firing costs severance and lowers the morale of colleagues. Fair treatment builds an **employer reputation** score, which decides the quality of future applicants.

**Children go to school, not to work.** The game never allows child labour. Children attend school if one exists, and that education turns into a better workforce 10–15 life-years later (about 40–60 real days).

## Community and civic services

Happiness comes from layered household needs, and civic buildings meet them only when they are staffed and within reach. A school with no teachers is just a building.

**Needs layers.** Happiness is a weighted score of how well each layer is met. A lower layer must be mostly met before the higher ones count fully.

1. **Survival:** food, water, shelter.
2. **Security:** a stable job, healthcare, safety.
3. **Belonging:** community hall, market square, festivals, places of worship and culture.
4. **Growth:** education, library, sports, leisure, culture.

In Phase 2 the weights are 40, 30, 20 and 10%, each layer counting fully only when the one below is at least 0.8 met; every row on the household card names what would raise it, or says what isn't possible yet (spec 014).

**Civic buildings**

| Service | Early form | Late form | Needs staff | Effect |
| --- | --- | --- | --- | --- |
| Water | Well | Water tower, treatment plant | Engineers | Health, growth limit |
| Education | Primary school | Secondary school, college, library | Teachers | Skills, literacy, era unlocks |
| Health | Clinic | Hospital | Doctors, nurses | Life expectancy, fewer sick days |
| Safety | Watchmen, up to 4 posts | Police station with its outposts, fire station | District staff (Township and Town) | Crime and fire risk |
| Community | Banyan-tree square | Community hall, stadium | Caretakers | Belonging, festivals |
| Leisure | Playground | Park, cinema, museum | Staff | Happiness, tourism |

**Coverage and capacity.** Each service has a radius and a capacity, such as seats or beds. Homes outside the radius get no benefit, and overcrowding lowers quality. Staff come from the workforce, so a clinic needs a doctor. Education, migration or a scholarship must produce one.

**Literacy versus skills (ADR 0011).** Education pays off at two speeds.

- **Literacy** (the share of residents aged 7+ who can read) comes quickly. A child becomes literate after 4 life-years of primary school, about 16 real days. Adult literacy classes at the school take about 1 season. Migrants also arrive with some education.
- **Skilled graduates** come slowly (below).

The first primary school is funded by the founder, from the personal wallet or a cooperative-bank loan, on the village's school plot from the Hamlet; the founder gives it to the district, which posts and pays the teacher, and pays its upkeep. The school is a gift: it is booked outside farm profit (Gifts to the village), so net worth falls by its cost while the town gains (ADR 0095). Adult literacy classes are the founder's choice (3,000 a class of up to 15, working-age adults first, literate 96 h after it starts, one at a time), and a literate adult earns 10% more outside (ADR 0077, 0095, spec 018). The first professionals, such as the Township clinic's doctor, are migrants attracted by housing and above-market pay. The clinic is built like the school (ADR 0107): the founder builds it and a doctor's house as a gift to the village; the district pays the doctor's salary, as it pays the teacher's; the founder pays a hard-area allowance of about 15% until the Township, and the treasury after. It cuts sick days and slows health loss with age. Locally educated professionals become possible from the Town era. **The secondary school (the Town, spec 036):** the district builds it for 2,40,000 with a 40% council share (96,000, from the treasury or as the founder's gift) in 96 hours, posts and pays at least 2 teachers, and the treasury pays 4,000 upkeep a season; it takes up to 120 pupils aged 14–17 within 3,000 m who finished primary school; after 4 seasons a pupil holds secondary education, which earns 20% more outside than a literate adult and lifts land value nearby by 0.06.

**The secondary school (spec 036 §3.6, ADR 0262, 0263).** From the Township the council pays 40% of the district's price for a secondary school on the spare public plot (the treasury's share, or your gift of it); the district builds it in 96 hours, posts at least two teachers and pays them; its upkeep is an Education line of the budget. Teenagers aged 14 to 17 who can read go free, nearest homes first, up to 120 places (the old village's teenagers take places as a count); after four whole seasons a pupil holds *Secondary*, which adds 20% on top of the literate pay for outside work and brings scholarships later. A school that opens part-way through a season does not count that season, so the first graduates are children who turn 14 after it opens. It is one of the Town's goals.

**Scholarships (spec 043 §3.7, ADR 0296).** From the Town you can sponsor a secondary graduate of any family in the town: 12,000 a season for 3 to 6 seasons of study away. They come back bonded for 8 seasons: a teacher to your tuition centre (children learn twice as fast; the district tops their family up to 30,000 a season), a nurse to the public clinic (100 more people, on 30,000 a season from the district), an engineer as your construction firm's foreman (10% more work, 40% more wage) or a doctor to your private clinic (the town prefers its own). Without their post for 2 seasons they leave. They end when the college opens.

**The college and the hospital (spec 049).** On the way to the City the district builds both for a 40% share from the town and pays their staff. The college takes 60 young people with secondary schooling, free, for four seasons: teachers, engineers and doctors who look for work like anyone and earn half as much again outside. The hospital adds 1,700 people to the clinic's places, cares better and shortens an epidemic. Your own children may study there for a fee and take a post in your business at the usual wage, which comes home to you.

**Education as a long-term investment.** A school's skilled payoff comes 10–15 life-years later (about 40–60 real days), as skilled adults who can staff clinics, engineering firms and banks. Literacy rate is a visible town statistic that gates later eras: the Township needs 60% of your people aged 7+ (ADR 0107; rural India is about 68–74%). Investing for the future is the hardest lesson, and the game makes it visible.

**Health.** Clean water, sanitation, nutrition and healthcare raise life expectancy and cut sick days, which feeds straight back into productivity.

**Safety and fairness.** Crime rises with unemployment and inequality. Police lower crime, but jobs and fair wages lower it more cheaply. From the Town, crime also grows with the town's size; the police station and fire station are built and staffed by the district, the town paying a share and the upkeep, and the police station sends the watchmen home (ADR 0270, 0272). A watchman's post watches 1,000 m: the player builds up to three more beside any road, and they serve as police outposts once the station opens (ADR 0380). An inequality indicator tracks the gap between the richest and poorest tenth of the town. High inequality causes unrest and out-migration.

**Festivals.** The player schedules festivals at a cost. They bring a happiness spike, visitors and trade, and they become memorable entries in the Chronicle.

**Town reputation** has five scores: livability, business climate, education, health and environment. They attract migrants, investors and regional grants.

**Citizen voice.** Citizens raise petitions such as "We need a school closer to the east side." Petitions show what the town needs and feed the approval rating. A petition ends the hour the work it asks for is done, and the game warns before a promise falls due (ADR 0336).

## City building

The player places their own farms, businesses and civic buildings directly. From the Township era they also zone land, and private builders fill the zones when demand exists. The player shapes the city, and the city then grows itself.

**Map.** An isometric tile grid set in a river valley. The terrain includes:

- fertile plain
- forest
- hills
- rocky land
- a river

The map holds deposits of clay, stone, timber and ore. Land outside the starting plot is bought parcel by parcel, and prices rise as the town develops.

**Zoning (from Township):** residential, commercial, industrial, agricultural and mixed use (Phase 3 built residential and agricultural only: commercial was cut in US-142, ADR 0122; Phase 4 brings commercial back and adds industrial as land uses inside the town plan, with shop-houses as the mixed use, spec 036 and 037). Each zone has a density level that rises with land value and with infrastructure.

**Land uses in the Town (ADR 0226).** Every field is the agricultural zone; homes go only on residential acres inside a town boundary; changing an acre's use costs a change-of-land-use fee to the treasury, so farmland stays between the homes. What you pay yourself counts like a gift, never as the town's regular income (ADR 0313). The chair can widen the boundary; taking your own land into it costs a betterment charge equal to the land's rise in value, so planning your own land makes no money (ADR 0310). Shop-houses (a shop below, a family above) line the bazaar road. The Town ring brings an **industrial estate** of about 12–16 acres, downstream and downwind, walled, opened by the district at the Town; you buy or lease a plot there, and from then on new industry goes nowhere else (ADR 0379). Before the Town you zone your own acre industrial if it passes the **buffer rule** (an industrial acre never touches a residential one: a road, trees or farmland lie between), and what stands there stays. A plot is ready when it has a road, power and water. The town grows **upward before outward**: builders add a floor before they take a new acre, and you can still build on a new acre of your own. **Shop-houses as built (Sprint 48, spec 037 §3.5, ADR 0289):** a pucca building on an acre whose side is a road, lane, highway or the village street holds a shop below and two flats above; the shop is yours (no pitch rent, a third of a shop building's cost to fit out, a little more custom for the road front; you may move an open shop in, keeping its stars and record) or let to a shopkeeper at about 8,250 a season, two town jobs; the house tax is three equal thirds.

**Construction is real work.** Every building needs:

- materials (bricks, timber, cement, steel)
- builders
- time

The player can buy materials, produce them, or own the construction company. A shortage of bricks really does slow the city.

**Roads.** Dirt path, then gravel, then paved road, then avenue. Each step raises capacity and speed. Congestion appears in the City era: each named road is clear, busy or jammed by the people and lorries along it; a jam costs lorries and slows buses, and more buses or an avenue (twice the room, twice the upkeep) clear it; traffic police from the police station are the quick help, a quarter more room from the next morning on up to two roads, for as long as the town pays them (ADR 0381); vehicles drive on the map as full and as fast as the road's word says, and in and out of the mall, the IT firm and the export house, as a picture only (ADR 0382); it worsens a step a season at most, never while you are away (spec 053, ADR 0369). **From the Township (ADR 0226, spec 039):** each of the six named roads (the main road, village lane, farm road, west, east and estate roads) is petitioned at the council hall: the district builds it for a council share, or the treasury pays it all and skips the wait. Each road has a small upkeep a season and a renewal every 2 game years, warned a season ahead; skipped, it wears a step a season (paved, worn, potholed, gravel), raising truck and bus costs, lowering land value along it, and bringing a "Fix the road" petition, never suddenly and never while you're away (a step missed then lands when you next open the game, one at most; spec 039).

**Utilities**

| Utility | Ladder | Without it |
| --- | --- | --- |
| Water | Well → tower → treatment plant (Phase 3: to the tower, ADR 0107) | Growth capped, disease |
| Power | None → diesel generator → grid connection → a solar park (the City's; 30% cheaper electricity for the mills, the food plant, the pumps, the homes and the City's businesses, the spare sold for the town: spec 049). A business open after 20:00 pays the town for its light by the hour (ADR 0347) | No factories, no night shifts |
| Sanitation | Pit → drains → sewage plant | Disease, lower land value |
| Waste | None → collection → recycling | Pollution, unhappiness |

In the Town the district runs the treatment and sewage plants (ADR 0273): either can be built directly, and a tower or drains already standing take over whenever the plant is not working. Untreated sewage and factory effluent dirty the river downstream; a foul river cuts canal-field yields and the value of land on the bank (spec 042 §3.6).

**Land value** rises with nearby services, parks, roads and jobs, and falls with pollution, noise and crime. It drives rents, property tax and what private builders choose to put up. An overlay shows it at any time.

**Pollution** comes from industry, traffic and diesel power. It lowers health and land value. Clean alternatives cost more up front, which makes them a real decision.

**Transport.** Citizens walk to places within a radius. A bus network extends that radius, and trucks move goods between businesses. Logistics cost shows up in every business's books.

**Building upgrades.** Hut → house → flats on two floors (4 families a house, 8 an acre) → one big building of four floors on the acre (16 families; ADR 0349). Upgrades depend on land value, household income and infrastructure. The skyline grows from what the town can actually support. The founder's own home has its own ladder: mud hut, khaprail, pucca, haveli (spec 034, ADR 0210): the khaprail and pucca are paid and ready in 24 h and 48 h, the haveli is a construction project of bricks, cement, timber and masons; the Town adds a concrete bungalow, about 9,00,000, whose materials and steel come direct from the district when you pay, and which earns nothing (spec 037 §3.7, ADR 0291); each step is taxed at its own value up to the house tax's cap of 15% of the base rent (ADR 0109), so the pucca and the haveli pay the capped tax (ADR 0212), and, like any building, it can burn and be insured. The Town and City steps come in Phase 4. **In the Town (ADR 0226, spec 037):** the pucca house is two storeys, 2 families a floor with a shared terrace (4 families a house), each flat at a realistic rent with an 8% first-floor premium, or one family's house, or a shop-house (a shop below on a road-front acre, your own stall or kirana with no pitch rent or let to a shopkeeper at about 8,250 a season with 2 town jobs, and 2 flats above); builders raise up to 2 of their homes to flats each season before they buy a new acre inside the town plan, and from the Township you may build pucca new on your own residential acre; the founder's bungalow (about 9,00,000 over 120 hours, family room 16, a home and not an investment).

## Governance and public finance

From the Township era the player also runs the town treasury (ADR 0077). Public money pays for public goods, and every tax and policy has winners, losers and a lag.

**The treasury's first day (ADR 0107).** Like real town councils, it lives on grants first: a district start-up grant at the unlock and a grant each season for every resident, with conditions (the clinic staffed). Its own money is the square's pitch rents, the taxes the player sets and, from the families who use them, water and electricity bills (spec 045, ADR 0337). Each building it keeps up needs a big repair every 5 game years, a tenth of its price: put off, it wears and gives less (spec 046, ADR 0338). It takes over the school's upkeep, the clinic's upkeep and the doctor's allowance, and the link road's upkeep from the founder. The founder may give to it; it never pays the founder in Phase 3. It never goes below zero before Phase 4's bonds: departments are paid in budget order at each close and what can't be paid goes unpaid, warned a day ahead. The old village's families join the town at the unlock as a group (about 30 households and 150 people), paying taxes and using services, without being individual citizens.

**Revenue**

- property tax, based on land value
- business tax on profit
- market fee on shop sales, as Indian market committees charge (Phase 4, spec 040; towns levy no sales tax since GST): 0 to 2%, daily staples free, the ceiling set by the council's mood
- fees for market stalls, licences and building permits
- regional grants, which come with conditions; from the Town the district holds them back while the treasury has more than a year's income
- municipal bonds and loans (Phase 4, spec 040: a development loan or a town bond for a capital work)

**Spending**

- staff wages for public services
- maintenance
- new construction
- subsidies
- interest on public debt

**Budget cycle.** At the start of each year the player sets an annual budget by department, and can revise it once at midyear. Each season the game reports actual spending against budget, with variances explained. Overspending a department drains the treasury, and underspending lets services decay.

**As built in Phase 3 (spec 021, ADR 0108).** The treasury keeps its own books and three statements, with a Fund balance instead of net worth. Its grants are 100 untied and 50 tied to the clinic being staffed, a resident a season, after a one-off start-up grant. Six departments (the council's office, Health, Education, Roads, Safety, Utilities) are paid in that order, wages before upkeep, in two passes: each department's budget first, then what its needs still lack while cash lasts, so a budget is also the priority list. The proposal is in force at once; the budget is set at the opening and each Spring close and revised once at the Monsoon close. What can't be paid goes unpaid, never as a debt, and each service's *condition* moves halfway toward its funding each close, with a named effect (the office's tax collection, the doctor staying, a school year counting, the road's gain). A gift to the treasury is one way; nothing ever leaves it to the founder or the founder's businesses, and it never buys from them. A work that would raise the value of the founder's own acre says so on its confirm card.

**Taxes as built in Phase 3 (spec 022, ADR 0109).** The owner of each house pays its house tax (1.6% a year of its assessed value, 0–2.4%; hands' huts exempt), and it never exceeds 15% of the house's rent, so a landlord always keeps a profit. **The builders pay the same tax on the houses they own, and the town pays 200 coins a home each season for its street's lights and cleaning; the lamps stand on the map and are lit as far as the town pays for them (ADR 0388).** Each business pays 10% (0–20%) of its season's profit, the village's own shops on a reference profit; unpaid tax is carried as owed. A rate applies from the next season. A town left alone stays solvent on the default rates with every service at full.

**Policies.** Each policy has a cost, an effect and a lag. Phase 3 builds free school meals, farm input subsidy, small business grant, minimum wage and rent control (a night market if time allows), at most 3 active, never paying your own farm or businesses; tourism promotion and pollution limits wait for Phase 4 (ADR 0107). The launch set:

| Policy | Helps | Costs |
| --- | --- | --- |
| Free school meals | Enrolment, child health | Treasury spend |
| Farm input subsidy | Farm incomes, food supply | Treasury; dependency risk |
| Small business grant | New businesses | Treasury; some grants wasted |
| Minimum wage | Worker income, fairness | Higher business costs, fewer jobs at the margin |
| Rent control | Affordability | Less new housing built |
| Pollution limits | Health, land value | Your polluting businesses pay 5% of their sales and the town an inspector; no firm leaves in Phase 4A (spec 042) |
| Tourism promotion | 60% more highway travellers, who each eat a meal and drink a tea in town and fill your hotel | 8,000 a season; homes near the square lose 2 happiness points (ADR 0284) |
| Night market | Retail, nightlife | Noise; police cost |

**Approval and elections.** Approval comes from happiness, jobs, tax levels and fulfilled petitions. From the Town era there is an election every 5 game years (80 real days). Low approval limits how much tax citizens accept and slows migration into the town. The first council election is held about a season after the Town forms, then every 5 game years; approval shows live as "If the election were today" (ADR 0226 §11). **The player can lose (ADR 0227, superseding ADR 0004):** under half the vote, a named rival chair (a tax-cutter, a builder or a populist) runs the treasury for the term by the same rules and a published council plan, so the City is never blocked; the founder keeps everything personal and plays on in opposition, and comes back at the next election or by a no-confidence motion after 2 game years. A win sets the **council mood** for the next term:

| Council mood | Effect for the term |
| --- | --- |
| Supportive (high approval) | Higher tax ceiling, more policy slots, eligible for regional grants |
| Neutral | Baseline ceilings and slots |
| Hostile (low approval) | Lower tax ceiling, fewer active policies, budget revisions need a council vote that can fail, unanswered petitions escalate into protests |

The thresholds live in data. The mood lasts until the next election, so recovering means governing well for a term.

**The vote (spec 041).** The share is approval plus a report card on the last year (jobs, taxes, services, scandals) and a swing of up to 5 points. The day before a poll runs under a code of conduct (no new works, policies, tax changes or town-paid festivals). Your weakest line picks the rival who beats you; out of office you win back at the next poll on the rival's record and your name as an employer. Council building work reaches your construction firm only by a sealed, disclosed tender.

**Public debt (spec 040).** Development loans and town bonds fund big works such as a power plant or the highway junction; each season's debt cost is at most 30% of the town's regular income and is paid before the departments. The player may buy up to a quarter of a bond, in lots of 10,000 during its first season, and sell them early at 95% of face plus the coupon earned; the coupon and principal on those lots are the one case where the treasury pays them (ADR 0248). The town has a credit rating that sets its interest rate. Too much debt crowds out services, which is a direct lesson in leverage at public scale.

**Conflicts of interest.** Treasury money can build a road to the player's own factory. Doing it repeatedly creates a scandal risk that hits approval and the election's report card. The game never preaches about this. It simply has consequences. As decided (ADR 0226 §13): the council may do works that also benefit you, each card showing your share; it buys from your businesses only by a disclosed tender at the lowest bid; it never pays you cash or subsidies. A conflict score builds and fades; a scandal (a story, an approval drop, at worst a grant held back a season) feeds the next election.

## Assets and wealth

The player's real score is **net worth**: everything they own minus everything they owe. Coins in hand are only part of it. The game teaches why some assets grow, some shrink, and some pay you while you sleep.

**Asset classes**

| Asset | Value over time | Income | Liquidity | Lesson |
| --- | --- | --- | --- | --- |
| Cash | Loses value to inflation | None | Instant | Keep an emergency fund, not a hoard |
| Savings deposit | Grows at bank interest (Phase 2: the co-op bank, 1.5% a season, never collateral; ADR 0078) | Interest | Any time | Compounding |
| Farmland | Appreciates as the town grows | Crop profit or lease rent | Slow sale at a discount | Land as a long-term store of value |
| Buildings | Depreciate; maintenance slows it | Rent or business use | Slow | Upkeep is a real cost |
| Equipment and vehicles | Depreciate fast | Through productivity | Medium | Buy or lease? |
| Livestock | Grows by breeding; risk of disease | Milk, eggs, wool | Medium | Living assets carry risk |
| Businesses | About 3–6x annual profit | Profit | Slow, needs a buyer | Building versus buying cash flow |
| Rental property | Tracks land value | Rent minus vacancy and upkeep | Slow | Passive income, yield |
| Town bonds | Stable | Fixed coupon | Medium | Low risk, low return |
| Shares (City era) | Volatile: six made-up companies, two safe, two middle, two risky; a risky one may fail, with a season's warning (spec 053) | Dividends from the four safer ones | Fast, at one price a day; up to 5,00,000 a company, never with money you owe | Diversification |

**Depreciation.** Every building and machine loses book value each season on a straight-line schedule. Skipping maintenance speeds wear, then causes breakdowns and accidents. Market value can differ from book value, and the game shows both.

**Leverage.** Loans let the player buy assets sooner. If the asset returns more than the interest, wealth grows faster. If it doesn't, debt grows faster. Defaulting on a secured loan means the bank takes the collateral.

**Credit (ADR 0009).** Borrowing is available from day one:

| Lender | Available from | Rate | Terms |
| --- | --- | --- | --- |
| Village moneylender | Homestead | High (6% a season, about 24% a year) | Small amounts, no collateral |
| Cooperative bank | Homestead for farm loans, larger loans from Village | Low (about 2–3% a season) | Needs collateral and a credit score |

Each lender has a credit limit set by collateral, credit score and recent income, and the player can't borrow past it. Missed payments add penalty interest and lower the credit score. A payment overdue past the grace period is a default.

- **The credit score** runs from 300 to 900, like India's CIBIL score, and starts at 650.
- **The moneylender** lends small amounts with interest each season and all the principal at the end. **The bank** lends against bought land and buildings (never the inherited land), with principal due every season. A bank loan can finance the land it buys.
- **Loan payments come first** at each season close, before living costs and wages.
- A loan in arrears can be cured by paying, selling land or restructuring once. Selling land that secures a bank loan repays the bank first.
- Spec 005 has the formulas and values.

**Personal bankruptcy is foreclosure, not game over.**

- When the notice runs out, what is overdue comes out of the founder's own money first: cash, then the savings deposit, then their shares, then the cash in their businesses (ADR 0330, 0331, 0371).
- If that isn't enough, the lenders seize the founder's collateral one piece at a time, only until the debt is covered: bought land with what stands on it, businesses, livestock, equipment, and then produce held in the store (ADR 0038).
- The inherited 6-acre farm and the hut are protected and can never be seized.
- Remaining debt is written off.
- The credit score drops sharply and recovers slowly.
- Every default brings a final notice and a day of play to put things right (repay, or sell land). Time away doesn't count, so foreclosure never happens while the player is away (ADR 0038).
- The town, its citizens, the treasury and the Chronicle carry on, and the founder starts again from Homestead level.

**Never stuck.** The founder can always work as a day labourer for neighbours, earning a small daily income at the unskilled market wage. When living costs can't be paid, the household drops to subsistence level instead of going into debt, and returns to its plan as soon as it can pay. Subsistence is never chosen; it is what poverty forces (ADR 0034).

**Liquidity.** Land and businesses take days to sell and sell at a discount if rushed. A player with all their wealth in land and no cash can still go bankrupt in a bad season.

**Diversification.** One crop, one business or one customer is fragile. Events hit specific sectors, and a spread of assets smooths the shocks.

**Your season** (Phase 2, ADR 0083). Money and loans opens on *Your season*: what you earned and spent line by line (each crop by name, each hand's wage by name), the profit, why your cash moved differently (paid ahead, loans repaid, things you bought and still own), and what's already due at the next close. Last season is one tap away; land and net worth are on the *Your wealth* tab.

**Personal finance screen** (Phase 2: the *Your wealth* tab of Money and loans, redesigned in the Store and People layout; spec 019, ADR 0078)

- net worth trend
- an asset allocation pie chart
- the passive income ratio: income that arrives without the player's labour, against spending per season
- the debt-to-asset ratio
- an emergency fund measured in seasons of costs covered

Its net worth trend is in today's coins, so rising prices don't look like growth (ADR 0101). The co-op bank's **savings deposit** pays 1.5% a season; when cash would run short at a season's close, the game warns a day ahead, and takes the shortfall from the deposit only with the player's consent (a yes, or a standing *Always*); it is never collateral (ADR 0101), and a lender takes it only for what is overdue when a loan's final notice runs out (ADR 0331).

**Wealth milestones** mark progress without telling players what to do: a toast and a list, never a reward (ADR 0078). At rupee scale (ADR 0008):

- first 1 lakh coins of savings (cash and deposit, less what you owe)
- net worth double the inherited estate, in today's coins
- first rental income
- debt-free (the last loan repaid, never by a foreclosure's write-off)
- passive income covering living costs

## Events, disasters and town history

Events test the player's preparation and always offer a choice. The Chronicle turns the town's history into a story the player feels attached to.

**Event families**

| Family | Examples | Preparation that softens it |
| --- | --- | --- |
| Weather | Drought, flood, heatwave, hailstorm | Irrigation, drainage, crop insurance, diversified crops |
| Economic | Regional price boom, recession, new highway, fuel spike | Cash reserve, contracts, diverse businesses |
| Business | Supplier strike, viral popularity, health inspection, equipment breakdown | Second supplier, quality standards, maintenance |
| Workforce | Mass resignation, skilled migrant arrives, poaching war | Fair wages, training, employer reputation |
| Social | Wedding, festival, new family, a dispute between neighbours | Community spaces, happiness |
| Opportunity | Investor offer, trade contract, regional grant, land auction | Good books, credit score, reputation |
| Disaster | Fire, epidemic, river flood | Fire station, hospital, embankment, insurance |

**Event rules**

- Every event offers 2–3 choices with visible short-term costs and hinted long-term effects.
- What the player prepared changes the impact. This shows the value of insurance and reserves.
- Floods and recessions (Phase 4, ADR 0278, 0279): a Monsoon flood, warned 48 hours ahead and never while you are away, takes savings, half of an open business's stock and part of a sown field on the low ground within 3 acres of the river; the district builds an embankment the town pays 40% of, which keeps three quarters of each loss away. A recession lowers only what you sell, 8% for 2 seasons.
- Phase 3 builds every family but river floods and recessions (Phase 4); a minor event while the player is away takes its named, safest default (ADR 0107). As specified (spec 027, ADR 0141): events start at the Township; one roll a day at 6:00 (a minor about 9 days in 10, a major about 1 in 16); at most 2 cards wait, each with a named free default taken after 24 hours (a minor) or 48 hours (a major); every event's effect comes from a closed list of kinds; four mercy rules (no repeat in a season, one major a season, no event on a petition's promise day, no major over 40% of your cash).
- Frequency: about one minor event a real day and one major event a game year (16 real days). Disasters are rare and signalled days ahead, and never fire while the player is away.
- Events are weighted by the town's state. A drought is more likely after a dry season, and a strike more likely after wage cuts.

**Insurance.** Crop, property and business-interruption insurance are available. The player pays a premium every season, and a payout follows when a covered event strikes. Players learn the trade-off between a certain small cost and an uncertain large one. As specified (spec 027, ADR 0141): *crop insurance* is a switch that covers the crops sown after it, pays `sum insured × (0.80 − I)` when the luck index `I = weather × crop health × event health` falls under 0.80, and costs the crop's pest risk and a flat event part times 1.30; *property insurance* (the buildings on your own books) and *business insurance* (a business's building and its lost profit) are season policies bought at the close at 0.2% of book value (plus 3% of a business's last profit), paying 90% of a fire's repair bill and 80% of lost days; a risk already signalled cannot be insured; a fire does 35% of a building's book value, halved by the water tower's reach, and an epidemic kills nobody.

**The Chronicle.** An automatic history of the town:

- the first settler's name
- the first child born in town
- the first adult reader
- record harvests
- disasters survived
- businesses founded and lost

Entries are written in a warm, slightly poetic voice, and they become the emotional heart of the game.

**Town Almanac.** At each year's end, a short illustrated summary: population, net worth, the year's best decision, its costliest mistake, and a citizen spotlight.

**Citizen stories.** Notable citizens get small arcs. A hired hand saves up and opens a tea stall. A scholarship child returns as the town's first doctor. Arcs arise from the simulation, not a script, and are surfaced as short vignettes.

## Learning layer

The game teaches in three steps: the player decides, sees the result, and only then gets the concept named. A lesson the player felt lands harder than one they read.

**Advisors.** Four characters comment on reports in plain language. They warn and explain, but never make the decision. Phase 2 has the first three, people of the village with portraits (an old farmer neighbour, the co-op bank's secretary, a retired headmaster): one line on the season report and on an alert whose cause they know, at most one a sheet and a topic a day; the town planner comes with the treasury (ADR 0077). As built, twelve notes with exact conditions, the season report's line picked at its close (ADR 0099).

- **Farm advisor:** soil, crops, weather risk.
- **Accountant:** margins, cash flow, loans, assets.
- **People lead:** hiring, morale, training, structure.
- **Town planner:** coverage, land value, budget, policies.

**Reports every player can read**

| Report | Cadence | Teaches |
| --- | --- | --- |
| Cash ledger | Daily | Where money goes |
| Profit and loss | Each season | Margins, fixed and variable costs |
| Cash flow statement | Each season | Profit is not cash |
| Balance sheet | Each season | Assets, liabilities, equity |
| Workforce report | Each season | Turnover, productivity, wage benchmarks |
| Town report | Each season | Services, happiness, budget against actual |
| Year-end review | Yearly | Best decision, costliest mistake, what to try next |

**Concept Codex.** About 40 concept cards unlock the first time the player meets each idea in play. Phase 2 has about 24, found after their result, announced by a toast and kept in Menu → Codex (ADR 0077, spec 018). Every card has a plain definition, the player's own numbers as the example, and a one-line real-world link. Launch set:

- **Business:** gross margin, break-even, fixed versus variable cost, unit economics, pricing power, competition and market entry, forecast versus actual.
- **Money:** cash flow versus profit, working capital, interest and compounding, inflation, credit score, leverage, liquidity, emergency fund.
- **Assets:** depreciation, appreciation, yield, valuation, diversification, insurance, hedging, opportunity cost.
- **People:** hiring under uncertainty, market wage, retention, training ROI, span of control, delegation, employer reputation.
- **Public:** public goods, taxes and services, externalities such as pollution, inequality, long-term investment.

**Business plan tool.** Before founding a business, the player fills in a simple plan. After a year the game puts the plan beside actual results. Seeing your own optimism measured is a real-world planning skill.

**Scenarios.** Short standalone challenges with a grade from A to F. Each runs in its own save on an accelerated clock, so a scenario year takes minutes, not 16 days:

- Save a failing bakery within one year.
- Get through a two-season drought without layoffs.
- Staff a clinic from scratch.
- Pay off a big loan before it falls due.
- Grow a town with no farmland.

**Difficulty modes**

- **Guided:** more advisor warnings, softer price swings, and big decisions always ask for confirmation.
- **Standard:** the default.
- **Realistic:** harsher markets, fewer hints, hidden traits stay hidden longer.

**Accuracy.** All models are simplified but point the right way. Before launch, friends and relatives with the expertise review the Codex and core formulas for finance accuracy, and the names, festivals, foods and art for cultural accuracy (ADR 0001, ADR 0007).

## Decisions and consequences

Every decision in the spec has four parts, and each feature spec must fill them in:

1. the immediate cost
2. the delayed effect
3. the side effects on other systems
4. how reversible it is

The town's future comes from the sum of these. A script never decides it.

**How a decision ripples: building a school**

1. The school costs coins and materials, and takes builders off other jobs.
2. It needs teachers. The player hires them, trains them, or offers housing to attract migrants.
3. Families with children rate the town higher, and migration rises.
4. After 10–15 life-years (about 40–60 real days), graduates enter the workforce with higher skills.
5. Skilled workers unlock clinics, engineering firms and banks, and wages rise.
6. Land value near the school rises, and so do property tax receipts.

**Trade-off examples**

| Decision | Short term | Long term | The lesson |
| --- | --- | --- | --- |
| Chemical fertiliser | +25% yield | Soil fertility falls 3 points a season | Profit now versus asset value later |
| Pay 15% above market wage | Higher costs | Lower turnover, better applicants | Margin versus stability |
| School before factory | No revenue for years | Skilled workforce | Patience compounds |
| Loan to expand | Interest cost | Faster growth; danger if sales dip | Leverage cuts both ways |
| Undercut a rival's price | Thin margins | Rival exits, or you run out of cash first | Price wars |
| Skip maintenance | Saves cash | Breakdowns, accidents | Operating cost versus reliability |
| Factory near homes | Jobs, taxes | Health and land value fall | Externalities |
| Promote from within | Training cost | Loyalty, knowledge kept | Investing in people |

**No single best strategy.** Balancing must keep at least three town archetypes viable, such as the agri-hub, the merchant town and the education town. The best archetype's median net worth and median happiness must be within 20% of the worst archetype's on the standard benchmarks (ADR 0016).

**Mistakes are recoverable.** Bankruptcy (foreclosure, ADR 0009), a failed harvest or a hostile council costs time and wealth, but never ends the save. A new game is always the player's choice. Real life rarely gives a game over, and the learning comes from recovering.

## UI/UX and screens

The map is the home screen, and any lever is at most three taps away. The UI keeps one look in every era: glossy cream and wood in deep, sun-baked colours that sit with the realistic map (spec 033, ADR 0194, ADR 0200). Era themes that age the UI with the town are in the backlog (F19.3).

**Screen list**

| Screen | Purpose | Key elements |
| --- | --- | --- |
| Map | Watch and place | Isometric map, pinch-zoom (2 to about 6 acres across; wider while you choose a place, ADR 0384), tap to select, ghost placement preview |
| HUD | Status at a glance | Date, season, weather, personal cash, treasury, population, happiness, ready-to-collect count, alerts |
| Build menu | Construct | Categories by era, cost and material check, coverage preview |
| Overlays | See the hidden | Fertility, land value, coverage, pollution, traffic, happiness, crime |
| Building panel | Inspect | Status, staff, inputs and outputs, upgrades, financials tab |
| Business dashboard | Run a company | KPIs, profit and loss, levers, manager, plan against actual |
| People | Workforce | Citizen list and profiles, family tree, hiring board, workforce report |
| Finance hub | Personal money | Ledger, statements, loans, assets, net worth |
| Town hall | Public money | Budget, taxes, policies, petitions, approval |
| Advisor inbox | Guidance | Warnings, tips, event choices |
| Codex | Learn | Concept cards, scenario list |
| Chronicle | Remember | Timeline, Almanacs, citizen stories |
| Settings and saves | Control | Save now, export and import town, new game, difficulty, accessibility, language |

**Onboarding (ADR 0015).** A short first session, then a guided first week. The letter from the founder's grandmother (Kamla, "your Dadi") guides each lesson, with a one-line nudge for the current step of the first session; never a pop-up wall (spec 009, ADR 0045).

- **First session (15–20 minutes):** inherit the neglected 6-acre farm, its store and the letter. Sow a quick crop in the kitchen garden, set the household plan, harvest and make the first sale to the travelling trader. Then sow a long crop, turn on notifications, and leave with a reason to come back.
- **Guided first week:** each "first" is guided once, when it naturally happens, by a new letter page:
  - the first return (*While you were away*, *ready to harvest*)
  - the first season close (P&L, prepaid costs)
  - the first loan offer, only when land or cash runs short, comparing moneylender and bank, never pushed
  - the first hire, once fields exceed the founder's labour (contracts, standing orders)
  - the Village's three goals (households, a business, the school), at the Hamlet unlock (the school is built from the Hamlet, ADR 0077, 0095)
- Letter chapters can be reopened at any time.

**Mobile ergonomics**

- The game is landscape only, on phones and tablets, in both landscape directions (ADR 0005). Menus work one-handed from bottom sheets, and the main actions (collect all, harvest, build) sit in thumb reach in the bottom corners.
- Layouts support phone aspect ratios from 16:9 to 21:9, 4:3 tablets, and notch and home-indicator safe areas.
- Touch targets are at least 44 pt. Every number has a *Why?* in plain words (causes and their effect, never raw factors): tap the **?** beside it (ADR 0043, ADR 0044). A sheet opened from another has a back button. Text size is 80%, 100% or 125%; sounds play only for what happens in the town, never for a tap.
- Notifications group by importance: urgent (cash, safety), decisions, then information.
- No decision is ever timed. Big decisions show their consequences before confirming (ADR 0101): everyday play is one tap, as in Hay Day; spending on something that lasts asks with a card of its numbers; selling, closing or destroying something asks with a card held for a second ("This can't be undone"). Your land, with selling it, is in the Menu, never on a field's sheet.

**Accessibility.** Colour-blind-safe overlay palettes, scalable text, reduced-motion mode, haptic feedback that can be switched off, and full play without audio.

**Localisation.** English only (the owner, 2026-12-02, ADR 0194). All text lives in string tables from day one, and numbers format by locale.

## Offline play and saves

The game needs no account and no server. All content ships in the build, and the network is used only for optional cloud backup and store purchases.

**Time while the app is closed.** The town keeps living in real time for up to **72 real hours** per absence (ADR 0002). Crops grow, and workers follow their standing orders. After 72 hours the world freezes, and it resumes from that point when the player returns. When the cap applies, whole days are dropped, so the town lives between 48 and 72 hours and its time of day stays in step with the device. A gap of up to 60 seconds counts as live play, and anything longer is an away advance (spec 001). A *While you were away* report shows harvests, sales, wages paid and events after an absence of 8 hours or more (ADR 0046); a shorter one shows nothing beyond the HUD, the alerts and the toasts. Pop-ups open one at a time, and never over a sheet the player is using (ADR 0315).

**Away rules**

- Disasters never fire while the player is away.
- Events that need a decision queue and wait for the player.
- Workers who are paid for the season keep working. Contracts that can't be renewed lapse. Nothing pushes the player into debt automatically while they are away (ADR 0008).

**Catch-up.** On resume, the game issues one `AdvanceTo(simTime)` command, computed from the wall clock. The scheduler then runs the same hourly, daily and seasonal passes as live play, so there is no separate coarse model. At most 72 hourly passes are needed.

**Clock safety.** The game stores the last-saved wall-clock time. A backward jump grants nothing. A forward jump is capped at 72 hours, as above. Changing the device clock cannot be fully prevented offline. With no paid speed-ups, a player who does it only cheats themselves.

**Save system**

- **Autosave** every real hour, after every command batch, and whenever the app goes to the background.
- **Two towns (ADR 0172, superseding ADR 0023's one town at a time; spec 031).** A phone keeps up to two towns, each with its own save, clock, play log and away card, switched from Settings → Your towns. Starting a new game replaces the open town after a confirmation, and the game offers to export it first. No save point is ever an undo.
- **Save points are a safety guard, never an undo.** The game keeps the latest save plus rotating backups (the last 3 hourly saves and one per day for the last 3 days). A *Save now* button saves immediately. After a crash or a corrupt save, the game automatically loads the newest valid save point and says which one. Players can never load an older save point to rewind.
- **Atomic writes:** write to a temporary file, verify its checksum, then rename. A crash can never corrupt the last good save.
- **Format:** a hand-written, versioned binary (no reflection, IL2CPP-safe), GZip-compressed, with a checksum. Content is referenced by id, so new builds load older saves. Every save carries a schema version, and migration functions upgrade older saves on load. The command log is kept with live syncs compacted, and checkpointed at a cap so a save can always be replayed for a bug report (spec 007).
- **Size target:** under 5 MB at City scale.
- **Backup:** manual export and import of a save file. iCloud on iOS and Google Play Games Saved Games on Android come later, only if the game is published to the stores (ADR 0007).
- **Distribution, for now:** personal builds only. iOS uses a free developer account, with the build re-signed every 7 days. The bundle ID and signing team stay fixed, so the save data survives reinstalls. Android uses sideloaded APKs signed with the owner's key. These builds contain no purchases: the full game is unlocked.

**Local notifications** work without a network, for example "Wheat in the north field is ready" or "Loan payment due tomorrow". They are scheduled from known finish times when the app goes to the background. They are planned by simulating the absence on a copy of the town, so they cover what hired hands do and what happens at a season close (ADR 0041). They are opt-in (asked in the first session, after the long crop is sown), ranked by importance, grouped (hands' routine work at most once every 4 hours), never sent between 22:00 and 07:00, and have no daily cap (spec 007). With two towns (ADR 0178, 0179; spec 031) the other town's reminders come too, merged with the open town's by importance, each title naming its town ("Town 2 · Your wheat is ready"), and a tap on one opens that town.

**Performance budget**

| Target | Value |
| --- | --- |
| Frame rate | 60 fps on iPhone 11 and on a 4 GB Android phone from 2021 (design minimum). Measured on the owner's iPhone 13, where the main thread (sim and scripts) must fit in half the frame budget, 8.3 ms (ADR 0026), and the GPU in two-thirds, 11 ms (ADR 0094) |
| Fully simulated citizens | All of them, up to about 2,500 (ADR 0342) |
| Total population | About 2,500 at the most, every one fully simulated, so that most fields stay (ADR 0342) |
| Cold start | Under 5 seconds to the map |
| Offline catch-up | Under 2 seconds for 72 hours away |
| Battery | Low-power mode when idle; capped frame rate in menus |

## Technical architecture (Unity C#)

The simulation is a pure C# library with no Unity dependency. Unity only draws the state and sends commands. This keeps the game logic testable, deterministic and fast enough to run 100 game years headless in a balancing test.

```mermaid
flowchart TB
    PRES["Presentation (Unity)<br/>Map renderer, UI screens, view models<br/><i>reads state, never writes it</i>"]
    PLAT["Platform services<br/>Cloud backup, purchases, notifications, haptics"]
    CMD["Commands<br/>Build, Hire, SetPrice, Loan"]
    EVT["Domain events<br/>Harvest, WorkerQuit, LoanDue"]
    SIM["Simulation core (pure C#, deterministic)<br/>Time → Weather → Agriculture → Production → Market →<br/>Labour → Population → Finance → Civic → Treasury → Events"]
    CON["Content definitions<br/>Crops, goods, recipes, buildings, events, policies"]
    STATE["Game state<br/>Citizens, businesses, ledgers, land, treasury"]
    SAVE["Save service<br/>Versioned, atomic saves, 3 rotating autosaves"]

    PRES -->|player action| CMD
    CMD -->|validated, applied| SIM
    SIM -->|emits| EVT
    EVT -->|updates UI| PRES
    CON -->|loads| SIM
    SIM <-->|reads, writes| STATE
    STATE --> SAVE
    SAVE -->|backup| PLAT
    PRES --> PLAT
```

The UI sends commands down and listens for events coming up. Only the simulation changes game state.

**Layers**

1. **Content definitions.** Crops, goods, recipes, buildings, events, policies and Codex cards, authored as data rather than code.
2. **Command layer.** UI actions become commands such as `BuildCommand`, `HireCommand`, `SetPriceCommand` and `TakeLoanCommand`. The simulation validates each one and rejects it or applies it. This works like CQRS in a backend: one entry point for every state change, easy to log, replay and test.
3. **Simulation core.** A scheduler advances sim time. It processes every due job in timestamp order, plus the hourly, daily, seasonal and yearly settlement passes. Within a pass, systems run in a fixed order: Time → Weather → Agriculture → Production → Market → Labour → Population → Business finance → Civic → Treasury → Events. Ties are broken by system order, then by entity id. Each system reads and writes `GameState` only.
4. **Game state.** Plain serialisable C# objects and struct arrays. This is the single source of truth.
5. **Domain events.** Each settlement pass and each finished job emits events like `HarvestCompleted`, `WorkerQuit` and `LoanDefaulted`. The UI, the Chronicle, notifications and advisors all subscribe to them.
6. **Presentation.** Unity scenes, an isometric tilemap renderer, citizen sprites with pooled game objects, and view models that read state. The UI never writes state directly.
7. **Services.** Saving and loading, platform cloud backup, in-app purchases, local notifications, haptics, localisation.

**Technology choices**

| Concern | Choice | Why |
| --- | --- | --- |
| Engine | Unity 6.3 LTS (6000.3.26f1), pinned by ADR 0029; 2D URP | Stable, long support, good 2D lighting (ADR 0026, 0029) |
| Map | Unity Tilemap (isometric) + custom chunked renderer at City scale | Built in; chunking keeps draw calls low |
| UI | UI Toolkit for menus, uGUI for in-world labels | Data-binding for heavy report screens |
| Agents | Plain C# struct arrays first; Unity DOTS/Entities only if profiling demands it | Simpler to start, a clear upgrade path |
| Async jobs | None in the simulation. Unity Job System and Burst only in Presentation (for example rendering helpers). Any sim parallelism must be deterministic: fixed partitions merged in id order | Burst floats differ across platforms and would break purity (ADR 0018) |
| Content | JSON definitions in `content/`, loaded by `Sim.Content` with Newtonsoft.Json. No ScriptableObjects at runtime | Diffable, engine-free, testable with `dotnet test` (ADR 0018) |
| Assets | Addressables | Smaller install, era packs load on demand |
| Serialisation | MessagePack-CSharp with generated (not reflection-based) formatters; final choice in the saves spec | Fast, compact, versionable, IL2CPP-safe |
| Tests | NUnit via `dotnet test` for the simulation, content and balancer. Unity Test Framework only for Presentation smoke tests | Runs from the terminal and in free CI, with no Unity licence (ADR 0018) |
| Source control | Git + Git LFS | Large art files |
| CI | GitHub Actions running `dotnet build` and `dotnet test` on every push. GameCI Unity compile checks are optional (ADR 0017) | Free, no Unity licence needed |
| Pathfinding | Flow fields per destination type, with A* for vehicles | Cheap for many walkers |

**Project structure**

```
FarmToCity.sln, Directory.Build.props   C# 9.0, netstandard2.1 for the sim, output to /artifacts
sim/                                    a Unity package (UPM) that is also a set of dotnet projects
  Sim.Core/                             the pure C# simulation (.csproj + .asmdef, noEngineReferences)
  Sim.Content/                          JSON loader and validation; definition classes live in Sim.Core (ADR 0020)
tests/Sim.Core.Tests/                   NUnit 4 tests (net10.0), run with `dotnet test`
tools/Tools.Balancer/                   headless balancer on a fake clock
content/                                JSON definitions
unity/FarmToCity/                       the Unity project; references sim/ as a local package
  Game.Presentation                     Unity rendering and UI (asmdef)
  Game.Services                         saves, platform services, entitlement port (asmdef)
```

Each sim `.cs` file compiles twice: with `dotnet` (through the `.csproj`) for tests and tools, and inside Unity (through the `.asmdef` with `noEngineReferences: true`) for the game (ADR 0018). Assembly definitions enforce the dependency direction: Presentation depends on Sim, and never the other way round.

**Determinism rules for the sim (ADR 0018)**

- No floats in sim state or rules. Money and quantities are `long`. Rates and factors use the `Fixed` 64-bit fixed-point type.
- The sim uses its own seeded RNG, never `System.Random`.
- No order comes from iterating a `Dictionary` or `HashSet`. Entities are processed in id order.
- Code must be IL2CPP-safe: no `dynamic`, no `Reflection.Emit`, no reflection-based serialisation.

**Implementation model (ADR 0017)**

- The simulation is large and fully tested from the terminal. The Unity layer is thin.
- Unity is built code-first: one bootstrap scene, with everything else created by C# at runtime. UI uses UI Toolkit text files (UXML and USS).
- Development builds include a time-travel panel (+1 hour, +1 day, +1 season, jump to the away cap, snapshot and restore, the golden-replay check). It is compiled out of release builds.
- Every build handed to the owner comes with a test checklist in `docs/test-checklists/`.

## Data model and content configuration

The data falls into two groups. Definitions are static content shipped with the game. Instances are the live state stored in saves. Every balancing number lives in definitions, so tuning never needs code changes.

**Definitions (static content)**

| Definition | Key fields |
| --- | --- |
| `GoodDef` | id, tier, basePrice, elasticity, spoilagePerDay, unit, tradeable |
| `MarketDef` | adjustmentRate, safety rail bounds, unmet-demand window |
| `CropDef` | id, sowSeasons, growthMinutes, waterNeed, baseYieldPerAcre, laborHoursPerAcre, nutrientUse, outputGood |
| `AnimalDef` | id, feedPerDay, outputs, breedingMinutes, diseaseRisk, price |
| `RecipeDef` | inputs[], outputs[], durationMinutes, requiredSkill, minSkill, equipment |
| `BuildingDef` | id, category, era, footprint, coinCost, materials[], buildMinutes, staffSlots[], upkeepPerSeason, coverageRadius, capacity, pollution |
| `BusinessDef` | type, buildingRef, recipes[], serviceType, customerSegments[], demandDrivers |
| `RoleDef` | id, skills weighting, baseWage, supervisorOf |
| `EventDef` | id, family, triggerConditions, weight, cooldown, choices[] with effects[] |
| `FounderDef` | baseLabourHours, fatigue gain and recovery per hours option, health parameters |
| `DietPlanDef` | id, costPerSeason, nutrition |
| `LenderDef` | id, baseRate, rate slope by score, penaltyRate, schedule (bullet or equal principal), term bounds, secured, baseLimit, collateralLtv, incomeMultiple, minScore, graceCloses, restructureExtraSeasons, eraCaps |
| `LandDef` | moisture change by weather, the moisture below which drying slows, fertility factor curve, fallow recovery, acre base price, fertility price factors, quick-sale factor, field-edge slots per acre, shade per mature tree |
| `SoilDef` / `DrainageDef` | yield, moisture gain and loss, price factor, fallow cap / drain threshold, drain rate, price factor |
| `MapDef` / `ParcelDef` | grid size and starting tiles / tiles, location factor |
| `CreditScoreDef` | range, start score, gains and penalties, foreclosure score |
| `PolicyDef` | id, era, costPerSeason, effects[], lagDays |
| `CodexCardDef` | id, title, body, triggerEvent |
| `RegionDef` | seasonal price factors, trader daily capacity per good, transport cost by road tier |
| `EraDef` | id, unlock conditions, new systems, UI theme |
| `StartDef` | startingCash, inheritedParcels, buildings and their tiles, the inherited store |
| `ClockDef` | daysPerSeason, weatherSpellHours, lifeYearsPerSeason, awayCapHours, awayThresholdSeconds, forecastDays, forecastAccuracy (spec 001) |
| `WeatherTypeDef` / `ClimateDef` | id, nameKey, isSevere / season, weights, persistence (spec 001) |

**Instances (live game state)**

| Entity | Key fields |
| --- | --- |
| `Citizen` | id, name, birthTime, householdId, homeId, jobId, education, skills, traits, health, happiness, fatigue, savings, wageExpectation, storyFlags |
| `Household` | members, income, budget shares, needs met, home |
| `Founder` | householdId, dietPlan, workHours, labourSplit (own fields or day labour), nutrition, fatigue, health, creditScore |
| `Tile` / `Parcel` | terrain, soil, drainage, fertility, moisture, vacantSince, per-season fertility changes / owned, protected, costBasis (zone and landValue from Phase 3) |
| `Building` | defId, position, level, condition, owner, constructionProgress |
| `Business` | owner (player, rival or citizen), buildingId, staff, prices, quality, inventory, reputation, manager, plan |
| `JournalEntry` | simTime, period, descriptionKey, reference, postings (account, amount) summing to zero |
| `Prepayment` / `Obligation` | expense account, total, start, end, expensed / kind, owner, amount, period |
| `Job` | id, type, targetId, startTime, dueTime, state (running, ready, done) |
| `StandingOrder` | id, workerId, targetId, action, conditions |
| `Contract` | id, workerId, employerId, wagePerSeason, startTime, endTime, prepaidRemaining |
| `Loan` | lender, original and outstanding principal, rate, penaltyRate, schedule, term, arrears, arrearsCloses, restructured, state |
| `Asset` | type, purchasePrice, bookValue, marketValue, depreciationRule |
| `Treasury` | balance, budget by department, policies, bonds, creditRating |
| `ChronicleEntry` | simTime, type, text template, involved ids |

**Content pipeline**

1. Content is authored as JSON in `content/`, one file per definition type. Spreadsheet export is optional for bulk tuning. The files are version-controlled and diffable in code review.
2. `Sim.Content` loads and validates the definitions (references and ranges) in both `dotnet` and Unity.
3. A content linter runs as a `dotnet test` suite in CI and catches broken recipe chains, unreachable buildings, orphaned goods and tradeable goods with no trader capacity.

**Money units.** Use 64-bit integers in the smallest coin unit, never floats, so that ledgers always reconcile exactly. Rates and percentages use fixed-point decimals.

**Coin scale (ADR 0008).**

- The currency is "coins", with a coin icon and no ₹ symbol. Prices roughly match real rupee magnitudes: wheat is about 25 a kg, and a farm hand is about 30,000 a season (ADR 0039).
- The smallest unit is 1/100 coin.
- One season equals one real-world quarter for every money flow (wages, rent, interest, upkeep, yield per acre). A crop cycle shorter than a season yields its share of the season's realistic output.
- Number formatting follows the locale: Indian grouping and L/Cr short forms for en-IN and hi-IN, Western grouping and K/M elsewhere.
- Costs are paid upfront: purchases, materials, construction, and wages, rent and living costs per season. Utilities, taxes and loan payments are paid in arrears at season close.

## Art, audio and feel

The look is a realistic valley drawn as 2D isometric sprites: physically lit Blender renders with no outline and no cast shadows on the ground (ADR 0183), readable at phone size and producible at zero budget (ADR 0007). The owner picked it from three samples on 2026-11-27 (spec 032, ADR 0180; the map is redrawn in Sprints 30 to 33, the UI after it in spec 033: today's glossy look recoloured to match, a madder ribbon on each sheet's title, icons as objects and medallions; ADR 0200). Until a category is redrawn it keeps the stylised look below. CC0 base packs give the base style: Kenney's flat, low-poly *Isometric Landscape* set (ADR 0036). Setting-specific assets are modelled low-poly in Blender and rendered to isometric sprites with a fixed camera and light rig, so they match the base packs. By the end of Sprint 6 every map sprite (crops, trees, the garden, buildings, props and the ground), every icon and the people's walk cycles are Blender renders on that rig (ADR 0041).

- **Lighting and seasons.** A day-night cycle with 2D lights, and seasonal palette shifts: spring greens, golden harvest, monsoon greys, winter haze.
- **Weather on the map** (ADR 0083). The valley shows the current weather: warm light in sun, drifting cloud shadows, falling rain with darker ground, a dark storm with gusting trees and a soft lightning glow (never a flash), heat shimmer, frost rime. Reduced motion keeps it still. People work the fields from 7:00 to 19:00 and go home at night.
- **Characters.** Small sprites with 4-direction walks, mirrored to 8, plus work animations per job: hoeing, kneading, hammering, teaching. Seeing your hire actually working builds attachment.
- **Buildings.** Every building shows its level and condition. Poor maintenance is visible as cracked walls and faded paint.
- **One UI look for every era (ADR 0194).** Glossy cream and wood, recoloured to sit with the realistic map (ADR 0200). Era themes (wood and chalk in the Homestead, brass in the Village, glass in the City) are in the backlog (F19.3).
- **Motion and feedback (Hay Day-like).** Every action answers with motion: a tapped field or building bounces (squash and stretch), harvested items and coins fly along a curve to the store or the wallet, numbers count up instead of jumping, and panels slide and scale in with easing, never snapping. All of it is driven by code (tweens on transforms and UI Toolkit elements, ADR 0017), not hand-made animation clips, and it reads only from domain events and state, so the simulation never waits on an animation. Spec 008 (HUD) defines the motion catalogue (which event triggers which motion, durations, easing curves), and the art style check (F00.6) includes a short motion sample alongside the still screenshot.
- **Audio.** The soundscape grows with the town: birds and cart wheels, then market chatter, then traffic and construction. Adaptive music changes by season and era. Satisfying feedback sounds for a harvest, a sale or a coin count. Rain on the roofs and distant thunder follow the weather (ADR 0083); taps and sheets stay silent (ADR 0044).
- **Moments that matter.** The first settler arrives, the first child is born, the first child learns to read at the school, the year-end Almanac. Each gets a short animated vignette and music.
- **Sourcing.** Zero budget (ADR 0007). Allowed licences are CC0, CC-BY (with a credits screen) and the Unity Asset Store licence, plus SIL OFL for fonts only (Baloo 2 for headings and buttons, Noto Sans for body text; ADR 0036, 0038). CC-BY-SA, non-commercial and personal-use-only assets are never used. Every third-party asset is logged in `ASSETS_LICENSES.md`. AI-generated images are for concepts only. Audio comes from CC0 sources.

**Monetisation**

Model: **free to download, with a one-time unlock** (ADR 0006). The Homestead and Hamlet eras are free, which is about one week of real play, and a single non-consumable purchase unlocks the full game. The unlock offer appears when the player meets the Village conditions. It is a soft gate: if the player doesn't buy, the town keeps running as a Hamlet indefinitely, and the save never stalls or locks. The price is set near launch. Ruled out:

- ads
- energy timers
- paid speed-ups

These would undermine the honesty of the economic lessons. Optional extras that never touch the core economy:

- cosmetic packs (decorations, building skins)
- new map biomes
- scenario packs

Purchases are not built yet. The simulation reads the unlock state through an `IEntitlementService` port, and personal builds use an always-unlocked implementation (ADR 0007). If the game is published, StoreKit 2 (iOS) and Google Play Billing (Android) implementations are added behind the same port. Entitlements are cached locally, so the game stays fully playable offline after one successful purchase.

A later option is a school or classroom edition, with teacher-set scenarios and a progress export.

## Balancing and testing

The balance is proven by machines before people play it. A headless balancer runs thousands of seeded games with bot strategies, and the results gate every milestone.

**Bot strategies**

| Bot | Role |
| --- | --- |
| farm-only | Archetype: agri-hub |
| business-heavy | Archetype: merchant town |
| education-first | Archetype: education town |
| debt-fuelled expansion | Stress bot |
| cautious saver | Stress bot |
| random | Stress bot |

Each runs 1,000 seeds over about 26 game years (past the City at about day 400, ADR 0341) on a fake clock; the 200-seed run to year 12 gates the Town.

**Targets (Standard difficulty, a competent player doing several short sessions a day)**

| Milestone | Target real time since start |
| --- | --- |
| Hamlet | End of the first week (about 2 seasons) |
| Village | 4–6 weeks using credit, about 10 saving (ADR 0097; both slower after the lower rents, ADR 0110) |
| Township | About 18 weeks (day 125) using credit, about 19 saving (ADR 0309) |
| Town | About day 260, using credit or saving (ADR 0269) |
| City | About day 400 (ADR 0341) |

The Village target was measured (ADR 0097): homes, a business and the school cost about 5,50,000, which a Hamlet farm earns and borrows over 7–8 seasons. Any order of the three gets there, homes first quickest. The Township target is provisional, and the reachable-eras check confirms it (ADR 0028).

**Health checks run on every build**

- **No money loops.** Buying and reselling the same good can never make a profit, and no recipe yields more value than its inputs plus fair labour.
- **Bounded prices.** The 0.5–2× safety rail triggers in under 0.1% of good-hours, and no market sits in permanent shortage.
- **Stable population.** Population stays stable when the player does nothing, and recovers after a disaster.
- **Recoverable bankruptcy.** A bankrupt bot reaches the Village era again within 3 game years (48 real days).
- **Never stuck.** A bot with no cash and no credit, holding only the inherited farm, reaches a profitable season of farming within a set number of seasons, using day labour.
- **Balanced strategies (ADR 0016).**
  - At 12 game years, the best archetype bot's median net worth and median happiness are at most 20% above the worst archetype bot's.
  - No stress bot beats the best archetype by more than 20%.
  - Random finishes below every archetype.
- **Reachable eras.** Every era gate is reachable within the calendar targets for each town archetype (ADR 0011).
- **Exact ledgers.** The ledger reconciles to the coin after every season.

**Phase 1 health checks (ADR 0045).** With only the Homestead and the Hamlet, the checks above take a Phase 1 form: the stress bots are debt-fuelled expansion, cautious saver and random; *never stuck* refuses all credit and asks for a profitable farm season within a set number of seasons; *recoverable bankruptcy* asks a foreclosed bot for a profitable season again and the Hamlet's conditions within 3 game years; bounded prices and exact ledgers as above. Each threshold is measured on the real simulation and set at what competent play reaches, with a margin.

**Tests**

- Unit tests cover every formula: yield, price, productivity, depreciation, loan schedules.
- Property-based tests cover market clearing and the save round-trip, which must be byte-identical.
- Golden-file replays check determinism: same seed and commands, same result.
- Performance tests run on two reference devices at each era.

**Playtests.** Begin with friends and colleagues at the Homestead slice, and run a structured test each milestone. To check the learning outcome, give players a 10-question quiz on margins, cash flow, depreciation and hiring before and after 5 hours of play.

**Telemetry.** There is no server, so the game keeps an opt-in local log of session start and end times, milestones and decisions. A tester can export it as a file and share it. It ships in Phase 1, where it measures the exit gate (ADR 0024): local days, notification returns and the first session's steps (ADR 0047).

## Spec-driven workflow

This document is the master spec. No code is written for a feature until its feature spec, which expands one section of this doc, is written and reviewed.

**Feature spec template**

1. **Goal:** the player experience in one sentence, and the lesson it teaches.
2. **Scope:** what is in, and explicitly what is out.
3. **Rules and formulas:** every number, with its units and its bounds.
4. **Data:** the new or changed definitions and state fields.
5. **Commands and events:** what the player can do, and what the system announces.
6. **Decision card:** immediate cost, delayed effect, side effects, reversibility.
7. **UI:** the screens touched, with a low-fidelity mock-up.
8. **Acceptance criteria:** testable statements, for example "Given fertility 40 and full care, a wheat acre yields 1.6–1.9 t."
9. **Balancing hooks:** which balancer metrics should move, and by how much.
10. **Open questions.**
11. **Cut first:** what to drop if the spec runs over (ADR 0017).

**Sprints (ADR 0025).** Work is planned as epics, features, user stories and tasks in `docs/planning/`, delivered in 1-week sprints. Each sprint ends with an Editor check, an independent review and one pull request that the owner merges; the phone is tested once, at the end of a phase (ADR 0353).

**Per-feature loop:** spec → review → data definitions → simulation code with unit tests that meet the acceptance criteria → UI → playtest → tune numbers in data → update the spec to match reality.

**Rolling-wave specs (ADR 0019).** All Phase 1 specs are written and approved in Sprint 0, before Phase 1 coding. Each later phase's specs were written in that phase's first sprint until Phase 4; from Phase 4, at most 2 specs a sprint, each approved a sprint before its code (ADR 0226 §2). Phase 2's ten specs are written and reviewed two per sprint instead, each approved a sprint before its code, with the owner's enhancements (map and village, the truck and orders, cattle) first (ADR 0057). Epics and features for every phase are planned in `docs/planning/`.

**Spec writing order (ADR 0027).** Specs are written in the order code needs them: 002 and 005 in Sprint 0, 003 and 004 in Sprint 1, 006 and 007 in Sprint 2, 008 and 009 in Sprint 3. Specs fix formulas, bounds and placeholder values. The economy model tunes the values afterwards, and only formula changes need re-approval.

**Spec order for the vertical slice:**

1. time and weather
2. land and soil
3. crops and yield (including founder labour)
4. goods and the local market
5. the ledger
6. people: hiring and contracts
7. saves
8. the Homestead HUD
9. onboarding

## Roadmap and milestones

The build runs in six phases. A phase starts only when the previous gate passes, and each era ships as a playable slice before the next one begins. Claude writes the code and docs, and the owner reviews specs and tests builds on devices (ADR 0017). Phases are gated by exit criteria and device testing, not by calendar estimates.

```mermaid
flowchart TB
    P0["Phase 0 · Pre-production<br/>Master spec, slice specs, economy model, performance spike"]
    P1["Phase 1 · Vertical slice: Homestead to Hamlet unlock<br/>Time, weather, land, crops, founder, hiring, market, ledger, loans, saves, HUD, onboarding"]
    P2["Phase 2 · Hamlet and Village<br/>Citizens, needs, businesses, school, larger loans, Codex"]
    P3["Phase 3 · Township<br/>Zoning, utilities, treasury, taxes, land value, events, Chronicle"]
    P4["Phase 4 · Town and City<br/>4A Town: land uses, floors, roads, transport, industry, bonds, elections<br/>4B City: about 2,500 real people, the City gate, four large businesses, trade, shares (ADR 0341)"]
    P5["Phase 5 · Polish<br/>Localisation, accessibility, art pipeline; store release only if the owner decides"]

    P0 -->|"Gate: no money loops; 2,000 agents at 60 fps; replays match on iPhone"| P1
    P1 -->|"Gate: a reason to return each day, the Hamlet in about a week, nothing broke (ADR 0047)"| P2
    P2 -->|"Gate: the Village in 4–6 weeks; players can explain profit versus cash"| P3
    P3 -->|"Gate: 4 weeks of play from a town past the Village; the Township in about 18 weeks (ADR 0309); no exploits"| P4
    P4 -->|"Gate: the Town gate (4A) then 2,500 people at 60 fps on the reference phone and the owner's 4 weeks (4B)"| P5
```

| Phase | Scope | Exit gate |
| --- | --- | --- |
| 0 · Pre-production | Master spec, slice specs, economy model, Unity project and hello-iPhone build, performance spike, on-device determinism check, CC0 art style check | Economy model has no money loops; 2,000 agents at 60 fps (half frame budget on iPhone 13); golden replays match on the iPhone. **Passed 2026-10-18 (ADR 0035)** |
| 1 · Vertical slice: Homestead to Hamlet unlock | See the Phase 1 scope table below | Part A, on the owner's solo playtest week (ADR 0047): a reason to return on at least 4 of days 2–7, notification returns at sensible times, the Hamlet on day 5–9, no blocker, the release candidate and CI passing. Part B, before Launch at the latest: fresh players come back on day 2 and day 3 unprompted (2 of 3) |
| 2 · Hamlet and Village | The 16 × 12 village map, the trader's truck, supermarket orders, buffalo and cows (ADRs 0052–0056); citizens, needs, businesses, school, larger loans, Codex | Part A, on the owner's playtest from a town saved part-way through the Hamlet (ADR 0101): the bots reach the Village in 4–6 weeks using credit (about 10 saving since ADR 0110), any order of its three goals (ADR 0097); the owner reaches it within 3 weeks of the saved town; a reason to return each day; no blocker; the owner explains profit versus cash from the screens; build health. Part B, before Launch: fresh players explain profit versus cash unprompted | **Closed 2026-11-13 by the owner (ADR 0106): A1 and CI passed, the phone checks done; A2–A5 continue in parallel; the frame-time p95s and golden replays on the phone are deferred; part B open.**
| 3 · Township | Zoning, utilities, treasury, taxes, land value, events, Chronicle; the clinic, the link road, rents, the cold store, Township businesses (ADR 0107) | Part A, on the owner's 4 weeks from a town just past the Village (ADR 0107): the bots reach the Township in about 18 weeks (day 125) using credit (ADR 0309); the owner within 4 weeks; a reason to return each day; no blocker; public versus personal money explained from the screens; build health; no exploits (ADR 0016's rule and Phase 3's checks). Part B, before Launch: fresh players explain public versus personal money. **Closed 2026-11-24 (ADR 0171):** A1 and A7 passed; A2–A5 and the phone's frame-time numbers continue in parallel |
| 3.5 · Ad hoc | The owner's UX requests between Phase 3 and Phase 4 (ADR 0172): the Businesses hub and supply, two towns, a realistic graphics redesign and UI restyle, names, the loader, the founder's home and family | None. **Closed 2026-12-06 (ADR 0222)** |
| 4 · Town and City | In two halves (ADR 0226). **4A Town:** land uses and the industrial estate, houses upward, the Township's employers, roads you petition for and maintain, trucks and buses, bonds and the credit rating, elections you can lose, tenders and scandal, industry and pollution, the secondary school, police and fire, the Town unlock. **4B City (ADR 0341):** a town that grows by itself to about 2,500 real people with most fields kept (ADR 0342), names, big buildings of 16 flats, enlarged public buildings, the City gate (college, hospital, solar park), the textile mill, mall, IT firm and export house, season contracts, a small share market, a yearly title, traffic | **4A, the Town gate:** part A on the owner's 4 weeks from a town at about day 228: the bots reach the Town at about day 260 (ADR 0269); the owner reaches it and sees its first election; a reason to return each day; no blocker; approval, a bond's cost and pollution explained from the screens; build health with memory in budget; no exploits (ADR 0016's rule on 200 seeds to year 12 and 4A's checks). Part B, before Launch: fresh players explain an election's result and a bond's cost. **4B:** 2,500 people at 60 fps and 72 h away in under 2 s on the iPhone 13; the bots reach the City at about day 400; the 20% rule at the City's day and no exploits on 1,000 seeds; the owner's 4 weeks |
| 5 · Polish | Localisation, accessibility, Blender art pipeline; store release only if the owner decides | Owner's call |

**Phase 1 scope (ADR 0017):**

| System | In Phase 1 |
| --- | --- |
| Time | Scheduler, calendar, weather spells, away rules, local notifications, dev time-travel panel |
| Land | 6 inherited acres (ADR 0030) plus buying adjacent parcels, fertility, moisture, soil type |
| Crops | Radish, wheat, rice, potato, lentils with seasonal sowing windows; full yield formula; *ready to harvest*; fruit trees (banana, papaya, guava, mango) in yard and field-edge slots; the kitchen garden (ADR 0031) |
| Founder | Labour, diet plan, work hours, health (warm clothing, medicine), day labour |
| Inputs | Certified or saved seed, compost and chemical fertiliser, pest risk and spraying; buying ahead with seasonal input prices |
| People | Day labourers from neighbouring villages; a resident farm hand (simplified hiring, hand's hut, season contract with prepaid wages, standing orders); regulars who ask to move in |
| Market | Tradeable goods market with minimum-price offers, regional trader, the mandi trip |
| Money | Cash ledger, seasonal P&L, prepaid accounting, moneylender and bank loans, foreclosure |
| Saves | Atomic saves, autosave, export and import |
| Storage | Hut store with limited capacity; spoilage per good per day (ADR 0024) |
| UI | Homestead HUD with the Menu, alerts and the forecast as runs, *While you were away* report, field, founder, market, mandi and money-and-loans panels with *Why?* on every number; settings for number format, text size, reduced motion, sound and haptics (ADR 0043); string tables (English) and locale number formatting with Indian grouping; opt-in local play log with export (ADR 0024); (Could) basic feedback sounds (ADR 0027) |
| Onboarding | First session plus the letter chapters up to the Hamlet unlock |

**Not in Phase 1:**
- livestock
- irrigation beyond the well
- the equipment ladder
- forward contracts
- insurance
- businesses
- the Codex
- the Chronicle
- events beyond weather and pests
- the remaining crops
- whole-acre orchards and apple trees (apple needs hill parcels)

Phase 1 is the most important. If the first days on the Homestead don't make players come back, adding more systems won't fix it, so the slice gets tuned until they do.

## Open decisions and risks

These choices need the owner's call before their feature specs can be written. The proposed default is listed first in each row. Once a decision is made, its row links the ADR that records it.

| Decision | Options | Blocks | Status |
| --- | --- | --- | --- |
| Setting and culture | A fictional, culturally neutral river valley; or an Indian-inspired village and town | Art, names, crops, festivals | **Decided:** Indian-inspired, fictional valley ([ADR 0001](decisions/0001-setting-and-culture.md)) |
| Time when the app is closed | Keeps living for up to 8 hours; or always pauses | Offline catch-up spec | **Decided:** real-time clock; the world runs while closed, capped at 72 hours ([ADR 0002](decisions/0002-real-time-clock-model.md)) |
| Player lifetime | One lifetime with a retirement ending; or generational heirs who carry on | Citizen ageing, endgame | **Decided:** ageless founder; heirs considered after launch ([ADR 0003](decisions/0003-ageless-founder.md)); an ageless wife and children who are citizens, no succession ([ADR 0213](decisions/0213-spec-035-founders-family.md)) |
| Can the player lose an election? | Low approval limits powers only; or a full loss, with a rival term | Governance spec | **Decided:** never lose office ([ADR 0004](decisions/0004-elections-council-mood.md)); **superseded:** the player can lose, a rival chair runs the treasury for the term, everything personal is kept, a way back by the next election or no-confidence ([ADR 0227](decisions/0227-elections-can-be-lost.md)) |
| Orientation | Landscape only; or landscape map with portrait menus | UI layout | **Decided:** landscape only ([ADR 0005](decisions/0005-landscape-only.md)) |
| Business model | Free with a one-time unlock; or premium upfront | Store setup, onboarding length | **Decided:** free with a one-time unlock at the Village gate ([ADR 0006](decisions/0006-free-with-one-time-unlock.md)) |
| Art sourcing | Asset packs then a commissioned artist; or an artist from day one | Budget, slice timeline | **Decided:** zero budget: CC0 packs plus Blender-rendered sprites; personal builds only ([ADR 0007](decisions/0007-zero-budget-art-and-distribution.md)) |
| Coin scale | Abstract coins; or prices that roughly mirror real rupees | Codex examples, UI formatting | **Decided:** rupee-scale "coins", realism per season, costs upfront ([ADR 0008](decisions/0008-coin-scale-and-payment-timing.md)) |

**Risks**

- **Scope.** This is the biggest risk. Mitigate it with a strict vertical slice (the Phase 1 scope table), era-by-era releases, a "Cut first" list in every spec, and cutting features before cutting polish.
- **Unverifiable Unity work.** Claude can't run the Unity Editor. Mitigate it with a thin, code-first Unity layer, the time-travel panel, per-build test checklists, and optional GameCI compile checks (ADR 0017).
- **Realism versus fun.** A faithful model can be dull. Keep cause and effect visible through *Why?* breakdowns, cut any system the player cannot perceive, and playtest every era.
- **Performance at City scale.** Every one of about 2,500 people is simulated (ADR 0342), so the simulation's cost a person is measured and held from Phase 4B's first code sprint; chunked rendering was proven in Phase 0.
- **Accuracy of the lessons.** Get an expert review of the Codex and core formulas.
- **Owner bandwidth.** The owner reviews specs and tests on devices beside a full-time job. Keep specs focused and builds small, so each review and test round stays short.
