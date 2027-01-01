# 037. Houses upward: flats in the pucca house, floor rents, builders' floors, shop-houses, farmland that pays and the bungalow

- Status: Approved (owner, 2026-12-09; G1–G6 and G5b closed one per message; ADR 0226; previewed as artifacts that look exactly like the game before any UI code)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: City building (building upgrades, rent, builders), Economy (local demand, supermarket orders, the vegetable stall), Livestock (the milk round), The founder (the home ladder), Roadmap (Phase 4A)
- Related ADRs: 0226 (the Phase 4 plan: §3 density before sprawl, the first-floor premium, shop-houses, farmland that pays, the bungalow), 0131 (pucca upgrades as built), 0110 (rent as built: leases, the cap, the burden), 0122 (builders as built), 0067 (two houses an acre), 0013 (market clearing), 0055 and 0084 (supermarket orders), 0091, 0093 and 0176 (the vegetable stall's stock, the market buy, the preorder), 0207 and 0210 (the founder's home ladder)
- Depends on specs: 036 (the town plan, land uses, commercial use), 024 (land value, zoning, builders, the pucca upgrade), 014 (households, rent and leases, needs), 017 and 030 (shops, the stall's goods, supply caps, the preorder), 012 (the herd, the co-op), 034 (the founder's home), 043 (floods, which hurt the ground floor)
- Amends: spec 024 §3.7 (the pucca house holds flats; builders go up before out; pucca new from the Township), spec 014 §3.14 (a lease is a flat's), spec 017 §3.2 (the stall's evening round), spec 011/ADR 0055 (orders grow with the town), spec 014 §3.7 (the vegetable basket), spec 012 (the milk round), spec 034 §3.4 (the bungalow step), spec 022 §3.1 (the house tax assessed per flat)
- Amended: ADR 0232 (Sprint 41 plan check: the move-out penalty, the shop-house with US-324, the let shop 8,250); ADR 0235 (the pucca house taxed as one building; a divided house's family pays its flat's rent)
- Stories: US-303 (the pucca house as flats, floor rents, builders' floors, 13, S41), US-323 (the bungalow, 3, S48), US-324 (shop-houses, 5, S48), US-325 (farmland that pays, 8, S48)

## 1. Goal

The town grows upward before it eats its fields: a pucca house becomes a building of four flats on two floors with a shared terrace, builders raise floors before they buy farmland, shops open under homes on the road, and the fields that stay earn more as the town that eats from them grows. The founder's own home rises to a bungalow.

**Lesson:** density is how a town keeps its farmland; a home is let by the floor and the first floor is worth a little more; a shop on the road brings jobs as well as rent; a growing town is a growing market for the farmer next door; and a bungalow is a home, not an investment.

## 2. Scope

**In:**
- The pucca building's three layouts (four flats, one family, a shop-house), each flat's lease and rent, the first-floor premium, the shared terrace (§3.1, §3.2).
- Dividing and joining, the move out during works (§3.3).
- Builders' floors before acres; building pucca new on your own acre (§3.4).
- Shop-houses: your own shop or a let shop below, flats above (§3.5).
- Farmland that pays: the vegetable basket, supermarket orders that grow, the stall's evening round, the milk round, a field's crop income in its land value *Why?* (§3.6).
- The bungalow (§3.7).
- Bots, pace and exploit checks (§9).

**Out** (and where it goes instead):
- Apartment blocks of 3–4 storeys, malls, the villa: 4B.
- River floods and the embankment: spec 043 (§3.2 only says what a flood does to a ground floor).
- New crops: not in 4A.
- Rents set freely by the owner, a rent demand curve: not planned (the renewal card is the control).
- The founder moving to a town house (the yard stays home): not planned.

## 3. Rules and formulas

Money is `long` in 1/100 coin, indexed by `MarketRules.Indexed` unless marked fixed. Rates and factors are `Fixed`; every division rounds down. Every number is content (`content/town.json` → `homes` unless named), a starting value the bots measure.

### 3.1 The pucca building and its layouts (G1, US-303)

| Rule | Behaviour | Default |
| --- | --- | --- |
| The building | A pucca house is a **two-storey building**: a ground floor, a first floor and a shared terrace. Its build is ADR 0131's (the upgrade from kutcha 1,80,000, 48 h; new, §3.4) | |
| Layouts | Chosen when it is built or upgraded: **Four flats** (the default; 2 a floor), **One family** (the whole house, as today), **Shop-house** (§3.5: a shop below, 2 flats above; offered from US-324, ADR 0232) | `layouts` |
| A flat | Each flat holds one household (up to 6 people, as a family house) with **its own lease**, rent, renewal card and *Why?* (spec 014 §3.14 unchanged, applied per flat). Flats are numbered ground 1, ground 2, first 1, first 2. Nobody new moves into a home under works | |
| Flat rent | `flatBaseRent` × the place (land value's place, ADR 0121) × prices; the first floor × 1.08 (`floorRent` since spec 047 §3.3, ADR 0350) | 2,750; 1.08 |
| One family | The whole house at `puccaRent` × place × prices (ADR 0131); its household has 1 point more happiness | 7,000 |
| The terrace | Shared by the building's households (washing, summer nights, festival evenings): each gains `terraceBelonging` on its needs (spec 014 §3.4) and it is drawn | +0.05 |
| Counting | Each flat's household is one of your households for the gates (spec 018, 023), a home for population (spec 036 §3.8) and *Jobs in town*'s labour force (spec 036 §3.7); the owner pays the house tax (spec 022: tenants pay none). A pucca house is assessed on **2,40,000** whatever its layout (ADR 0235): four flats are four bills of 60,000 × land value, one family one bill on 2,40,000 × land value, each within the 15% cap of its own rent | |
| A hand's family | May live in a flat as part of his pay (spec 014), as in a family house | |
| The rent's *Why?* | base × place × prices, the floor's row ("First floor +8%: lighter, drier, above the flood line"), the lease, the cap | |
| Yield | Four flats bring about 11,440 a season on 2,40,000 (about 4.8%; kutcha 4.2%); one family 7,000 (2.9%); the build card shows both and says one family gives one steady tenant and a happier family (Livability +1 for that household) | |
| Existing pucca houses | Stay **One family** at the migration: the family and its lease unchanged. The owner may divide them (§3.3) | |

### 3.2 Who takes which floor (G2, US-303)

| Rule | Behaviour |
| --- | --- |
| Preference | A household with an elder (60+) or a baby under 2 takes a free **ground** flat first; others take any free flat, ground first by number. No family is turned away over a floor |
| Moving inside the building | Never by itself; a family stays in its flat for its lease and renewals |
| Floods (spec 043) | A flood damages the ground floor only (a repair, the tenant's goods, a let shop's stock): the reason the first floor pays more, said in the *Why?* |

### 3.3 Dividing, joining and the move out during works (G1, G2, US-303)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Divide into 4 flats | On a One family pucca house you own: a small build (partitions, kitchens, a stair door) | 30,000; 24 h; `construction.kinds` `divide` |
| Join into one house | On a Four flats house with at most one household: the same build | 30,000; 24 h |
| To or from a shop-house | The same build, the road-front rule of §3.5 | 30,000; 24 h |
| Who stays | A conversion is offered only when at most one household lives there; that household keeps its lease and takes ground 1 (Four flats or Shop-house's first-floor flat 1) or the whole house (One family). After a divide its rent **drops to its flat's market rent** if it was higher; a conversion never raises a rent (ADR 0235) | |
| The move out | From when the work really starts (its materials are in) on a home with a household (a kutcha → pucca upgrade, a divide, a join): the household moves to **an empty home of yours** (house or flat) if one stands, paying the lower of the two rents; else it **stays with relatives in the old village**, paying no rent | |
| Rent | In an empty home of yours the household pays the lower of the two rents, so little or nothing is lost. **Only with relatives** is the rent lost, pro rata to the hours away in the season (an upgrade of 48 h in a 96 h season: half, about 1,250 of a kutcha house's 2,500). The card says which ("They move to your empty house on acre 209 and pay its rent" or "They stay with relatives: you lose about 1,250 rent") | |
| Belonging | The household's Belonging (0–1) −`moveOutBelonging` for that season, about 2 happiness points | 0.10 |
| Back | When the works finish it moves back to its flat on the same lease | |
| Builders | Their own upgrades follow the same rules with their tenants and their empty homes | |
| Founder's home | Unchanged: the family stays home during its works (spec 034) | |

### 3.4 Builders' floors and building new (G3, US-303)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Builders, at each close, in order | (1) **Upgrade first:** up to `zoning.worksPerClose` (2, times the growth factor from the Town: spec 047 §3.1) of their kutcha homes become pucca **Four flats** (+3 homes each), as many as the turned-away families need (one upgrade per 3 families, rounded up), in building order, only where offered (land value ≥ `puccaMinLandValue`, clean water near, ADR 0131; the income check of your own upgrade tests the rent the staying family would pay, ADR 0232); bricks after yours and the treasury's. (2) **Then buy:** a new acre inside the town plan (spec 036 §3.3) only if families are still turned away | 2 |
| Turned away | Counted after (1): the homes the upgrades will add count as homes | |
| Builders' layout | Always Four flats | |
| Your new building | On a Residential (or, for a shop-house, Commercial) acre you own, **two buildings an acre** (ADR 0067): a **kutcha family house** (60,000, 48 h, from the Hamlet, as today) or a **pucca building** built new (2,40,000: the kutcha build plus the upgrade's materials and masons, 72 h) **from the Township**, where the acre's land value ≥ `puccaMinLandValue` and clean water is near; any layout | |
| An acre's homes | Kutcha 2; pucca Four flats 8 | |

### 3.5 Shop-houses (G4, US-324)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Where | A pucca building with the **Shop-house** layout on a Residential or Commercial acre that **fronts a road** (one of its four sides a district road, a laid lane, the highway or the village centre, ADR 0289); the build sheet says "needs a road in front" | |
| Floors | The shop on the ground floor; **2 flats** on the first floor (first-floor rent, §3.1) | |
| The shop: yours | A vegetable stall, tea stall, sweet shop or kirana of yours moves in or is founded there (spec 017, 028): **no pitch rent** (your premises), its distance term is spec 017 §3.3's as for any shop, and the road front adds `roadFrontScore` to its additive score (a passing trade, the same for every road-front shop-house) | |
| The shop: let | Let to a shopkeeper at `shopRent` × place × prices a season, in a 4-season lease with the cap and renewal card of a home. The tenant's trade is a seeded roll of kinds you don't run (tailor, mobile repair, cloth, footwear; never the kinds in `businesses.json`), so it never competes with your shops | 8,250 |
| Road front | `roadFrontScore` added to a road-front shop's customer score (spec 017 §3.3's 1 + price + quality + stars − distance − wait) | +0.10 |
| Jobs | A let shop gives `shopJobs` town jobs (spec 036 §3.7) | 2 |
| Empty | A shop not yet let rolls each close for a tenant (`shopTenantChance`) | 0.6 |
| Floods | Hit the shop: your stock, or the tenant's repair taken off the next rent | |
| Moving your shop | The same business moves to a shop-house (or back to a pitch; or to an acre of yours, ADR 0387): stars, books, stock, worker and record kept; the old building sold at the closing share; a third of the own-acre building for the fit-out (`shopFitOutShare`, also for founding there); shut for its build hours (ADR 0289) | 0.33 |
| House tax | Three thirds of 2,40,000: two flats and the shop, the shop's bill paid by you (ADR 0289) | |

### 3.6 Farmland that pays (G5, G5b, US-325)

| Rule | Behaviour | Default |
| --- | --- | --- |
| The vegetable basket | The town's vegetable buying (spec 014 §3.7, today radish 0.075 and spinach 0.075 kg a real day an adult) keeps its **total** (`basket.vegetablesKgPerRealDay` 0.15) but is split across **every vegetable in season** by its `vegShares` (shops.json); each gets demand at the market and a local price that rises with the town (ADR 0013) The vegetables are the green ones (`basket.vegetables`: radish, spinach, coriander, methi, amaranth, okra, green peas); in season means its field crop can be sown this season, garden greens all year; potato keeps its own row (ADR 0287) | 0.15 |
| Supermarket orders | Regular orders a day = `orders.perDay` + residents ÷ `orders.perResidents`, at most `orders.maxPerDay`; greens = `greensPerDay` + residents ÷ `greensPerResidents`, at most `greensMax` (residents: spec 036's population); premium and lots unchanged (ADR 0055); once every crop in season has an order, a second round starts (ADR 0287) | 4 + 1/100 ≤ 8; 1 + 1/250 ≤ 2 |
| The evening round | At `eveningRoundHour` a vegetable stall open past it tops up each good that will run out before closing (sold since it opened ÷ hours open so far × hours left > stock): **from your store first** (the day's harvest, an internal sale at the market price), **then the market at the price of that hour** (the hourly clearing has already raised it when the town bought more than came in; no premium on top). It buys only for the hours left; Manual caps (US-268) count both rounds; the preorder (ADR 0176) is met by either round It never fills past what you put out; a Manual cap limits what comes from you (ADR 0287) | 16:00 |
| The evening's *Why?* | "Okra 46 a kg at 16:00 (38 at 6:00): the town wanted more than came in" | |
| The milk round | A switch on the shed sheet (off by default): a hand (or you, if no hand is free) sells loose milk door to door from your herd's milk, after your tea stall and dairy take theirs and before the co-op, up to the town's milk (spec 014's basket: 0.25 L an adult equivalent a **real** day × 22.8 a game day, of the fed households, today bought from the co-op), at `milkRound.priceFactor` × the co-op's price; one hour of work a game day for each `milkRound.householdsPerHour` households served (rounded up); the rest goes to the co-op as today. Farm income (milk sales). The *Why?*: the litres, the price beside the co-op's, the hours. Households served are those the milk reaches; the hours come from the same daily work as the animals' (ADR 0287) | 1.30; 30 |
| A field's land value *Why?* | Shows the field's crop income last season beside what the acre would be worth as a building plot (spec 024's value with the use change fee), so keeping a field is a visible choice. Crop income: the harvest at the trader's price on the day it is cut, less seed, fertiliser and spray, in the season it is cut; wages not taken off (ADR 0287) | |

### 3.7 The bungalow (G6, US-323)

| Rule | Behaviour | Default |
| --- | --- | --- |
| The step | After the haveli, from the **Town**: a modern RCC two-storey house (a kothi) with a car porch, a lawn and a boundary wall, on the yard (spec 034's home ladder) | `founderHome.bungalow` |
| A project | Like the haveli (ADR 0210): 14,000 bricks (1,12,000), 600 bags of cement (2,40,000), timber 2 m³ (24,000), 2,000 kg of steel (1,20,000), 150 mason-days (1,50,000), at `construction.price` today, and **fittings** 2,55,000 (marble floors, sanitary and electrical; `fittings`, cheaper by your open hardware store's margin); about **9,00,000** in all with your own masons, about 9,76,000 with the district's gang. **120 h** for one mason (40 h with three, 180 h with a gang). The materials come **direct from the district** when you pay (`direct`): the town trader's day is untouched (ADR 0291) | |
| What it gives | Store 5,000 kg, rest 1.00, two garden beds (ADR 0292), family room 16, Livability +8, useful life 200 seasons; book value the haveli's plus the project | |
| Rules kept | Taxed by its step, can burn and be insured, the books on the remainder, the family at home during the works (spec 034); bots build it with 10,00,000 spare | |
| Home, not investment | The card and its *Why?*: "It earns nothing. 9,00,000 in pucca buildings of flats would let for about 43,000 a season." (9,00,000 ÷ 2,40,000 × 11,440) | |

### 3.8 Processing order

At each close: the builders (upgrades, then buying) run where they run today, in the households' close (`HouseholdRules`, ADR 0122), before the treasury; the let shops' tenants with them. Hourly: the works' timers, the move out and back. At 6:00 and `eveningRoundHour`: the stall's rounds (`Shops`). Daily at 6:00: the milk round before the co-op collects (`Livestock`), the supermarket orders (`Market`). Golden replays are re-recorded only where their town reaches the Township (builders' upgrades change from there).

## 4. Data

**New or changed definitions:**

| Definition | Field | Type | Default | Bounds | Notes |
| --- | --- | --- | --- | --- | --- |
| `town.json` `homes` | `flatBaseRent` | long | 2,750 | 2,000–4,000 | §3.1 |
| | `floorRent` | 4 rates | 1.00, 1.08, 1.00, 0.95 | 0.5–1.5 | §3.1; in place of `firstFloorPremium` since spec 047 (ADR 0350) |
| | `terraceBelonging` | Fixed | 0.05 | 0–0.10 | §3.1 |
| | `moveOutBelonging` | Fixed | 0.10 | 0–0.25 | §3.3 |
| | `puccaNew` (hours) | int | 72 | | §3.4; materials = kutcha + upgrade |
| | `shopRent`, `shopJobs`, `shopTenantChance`, `shopTrades` | long, int, Fixed, [string] | 8,250; 2; 0.6; tailor, mobile repair, cloth, footwear | | §3.5 |
| | `roadFrontScore` | Fixed | 0.10 | 0–0.20 | §3.5 |
| `population.json` | `basket.vegetablesKgPerRealDay` | Fixed | 0.15 | | §3.6; replaces radish and spinach rows |
| `market.json` `orders` | `perResidents`, `maxPerDay`, `greensPerResidents`, `greensMax` | int | 100; 8; 250; 2 | | §3.6 |
| `town.json` `homes` | `shopFitOutShare` (a third of the own-acre building to fit a shop-house) | Fixed | 1/3 | | §3.5 |
| `shops.json` | `eveningRoundHour` | int | 16 | 14–18 | §3.6 |
| `livestock.json` | `milkRound` (`priceFactor`, `householdsPerHour`) | Fixed, int | 1.30; 30 | 1.1–1.5; 20–60 | §3.6; the litres are spec 014's basket |
| `buildings.json` | `founderHome` `bungalow` | step | §3.7 | | era town, project `founder_bungalow` |
| `township.json` `construction.kinds` | `founder_bungalow` (with `fittings` 2,55,000 and `direct`: materials straight from the district, ADR 0291), `pucca_new`, `divide` (30,000 of materials and masons, 24 h) | | §3.3, §3.4, §3.7 | | |
| strings | layouts, flats, floors, the terrace, the move out, shop-houses, the evening round, the milk round, the bungalow | | | | previewed first |

**New or changed state** (save schema **30** in Sprint 41 for US-303, with spec 036's US-302 fields, a migration and a fixture `schema30-flats`; US-323 to US-325's fields join the schema current in Sprint 48, each hashed once used; every older schema loads):

| Entity | Field | Type | Notes |
| --- | --- | --- | --- |
| `Building` | `Layout` | int | OneFamily (0, every existing pucca house), Flats (1), ShopHouse (2) |
| `Household` | `Flat` | int | 0 the whole house; 1–4 a flat |
| `Household` | `AwayHomeId`, `AwayFlat`, `AwaySince`, `MovedSeason`, `RentCut` | long | the move out (§3.3); `AwayHomeId` −1 at home, 0 with relatives |
| `Building` | `ShopTenant` (trade, lease start, rent), or the business id of your shop | | §3.5 |
| `LivestockState` | `MilkRound` | bool | §3.6 |
| `ShopsState` | the evening round's buys today | per good | for caps and the *Why?* (derived from `BoughtOver` where it can be) |
| `FounderState` | `HomeStep` | int | gains Bungalow (spec 034's enum) |

## 5. Commands and events

**Commands:**

| Command | Parameters | Validation and rejection reasons | Effect |
| --- | --- | --- | --- |
| `UpgradeHouse` (changed) | house, layout | as ADR 0131; `NotRoadFront` (shop-house) | the build, the household moved out (§3.3), the layout set |
| `BuildFamilyHouse` (changed) | parcel, kind (kutcha, pucca), layout | not yours; `WrongUse`; two already; pucca before the Township; `NotOffered` (land value, water, names it); `NotRoadFront`; cash short | the build |
| `SetHouseLayout` | house, layout | not yours; not pucca; `HouseOccupied` (more than one household); `NotRoadFront` | the conversion build, the household moved out |
| `LetShop`, `EndShopLease` | house | no shop-house; your shop there; already let | the shop offered for a tenant at the close; the lease ends at its close |
| `MoveShop` | business, house or pitch | not a shop kind; the place taken | the same business moves: books, stars, stock and worker kept; the old building sold at the closing share (ADR 0289) |
| `SetMilkRound` | on/off | no shed | the switch |
| `UpgradeHome` (changed) | step `bungalow` | before the Town; not haveli; cash short | spec 034's project |

**Domain events:** `HouseLayoutSet` (house, layout), `HouseholdMovedOut` / `MovedBack` (household, where), `BuildersRaisedFloor` (house), `ShopLet` / `ShopLeaseEnded` (house, trade, rent), `StallEveningBuy` (business, good, kg, from store, from market), `MilkRoundSold` (litres, amount), `HomeUpgraded(bungalow)`. Consumers: the treasury (tax), the Chronicle ("The first flats are let"), the Codex ("Building up"), notifications, the books.

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Four flats or one family | the same build | flats about 11,440 a season, one family 7,000 | four households (gates, population, tax) or one happier family | divide or join, 30,000 |
| Upgrade an occupied kutcha house | 1,80,000 | 4 homes in place of 1 | the family moves out for 48 h (to an empty home of yours at its rent, or to relatives with about 1,250 rent lost), Belonging −0.10 | none |
| Build pucca new on your acre | 2,40,000, 72 h | 4 homes, no farmland lost | the acre's use must be residential | none |
| Your shop or a let shop below | none, or no rent paid | road-front custom, or 8,250 a season and 2 jobs | a let shop never competes | let or move your shop |
| The milk round | a hand's hour a day for every 30 households your milk reaches | about 30% more for the milk the town drinks | milk sold in town is milk your dairy or tea stall doesn't get from you | off any time |
| The bungalow | about 9,00,000, 120 h for one mason | rest 1.00, room 16, Livability +8 | tax by its step; nothing earned | none |

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code (the owner's rule): **Preview 5** the pucca build card with its three layouts, the house sheet with four flats (each family, floor, rent, lease), *Divide* / *Join*, the move-out line (before US-303's UI); **Preview 6** a shop-house sheet (your shop or *Let the shop*), the build sheet's road-front line (before US-324's UI); **Preview 7** the stall's evening round on its sheet and *Why?*, the shed's milk round switch, a field's land value *Why?* (before US-325's UI); **Preview 8** the bungalow card (before US-323's UI).

```
+-- Pucca house · Lane acre 214 ------------------------+
| Layout: Four flats            [Join into one house]    |
| Ground 1  Kamla's family    2,750  lease 2 of 4  (?)   |
| Ground 2  Ravi's family     2,750  lease 1 of 4  (?)   |
| First 1   Sunita's family   2,970  lease 3 of 4  (?)   |
| First 2   empty — a family may come at the close       |
| Terrace: shared, Belonging +0.05 (?)                   |
+--------------------------------------------------------+
+-- Upgrade Kamla's house to pucca ---------------------+
| 1,80,000 · 48 h · bricks 8,000 (your kiln first)       |
| ( ) One family   7,000 a season                        |
| (•) Four flats   about 11,440 a season                  |
| ( ) Shop-house   needs a road in front                 |
| Kamla's family moves to your empty house on acre 209   |
| while the work is done and pays its rent.  (?)         |
+--------------------------------------------------------+
```

*Why?* added: a flat's rent (base, place, floor, prices, lease, cap); the terrace; a layout's yield; the move out and rent lost; builders' floors and acres this close; a let shop's rent and jobs; the stall's evening buy and its price; the milk round's litres and price; a field's crop income against its plot value; the bungalow's "home, not investment".

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Given a save of schema 29 with pucca houses, when it loads, then each is One family with its household and lease unchanged, and every older schema still loads | `FlatsTests.Migration`, `MigrationTests.Schema30_Flats` |
| AC-2 | Given a Four flats house at place 1.00 and prices 1.00, then ground flats rent 2,750 and first flats 2,970, each on its own lease, cap and renewal | `FlatsTests.FloorRents` |
| AC-3 | Given four households arriving, one with an elder, when they take flats, then the elder's household is on the ground floor and none is turned away while a flat is free | `FlatsTests.GroundFirst` |
| AC-4 | Given a Four flats house, then it counts four of your households, four homes, four house-tax bills each within the 15% cap, and each household's Belonging carries the terrace | `FlatsTests.Counts` |
| AC-5 | Given an occupied kutcha house upgraded and an empty house of yours, then the household moves there for 48 h at the lower rent, Belonging −0.10, comes back to ground 1 on the same lease; with no empty house it lodges in the old village and the season's rent falls pro rata | `MoveOutTests.EmptyHome`, `MoveOutTests.Relatives` |
| AC-6 | Given a One family house with one household, when divided, then after 24 h it is Four flats with that household in ground 1; with two households `SetLayout` is refused `Occupied` | `FlatsTests.DivideAndJoin` |
| AC-7 | Given builders with two offered kutcha homes and 5 families turned away, when the close runs, then two homes become Four flats and no acre is bought; with one offered home and 3 more turned away than a parcel in the plan needs (2 an acre), one is upgraded and that parcel is bought | `BuildersTests.UpFirst` |
| AC-8 | Given the Township and a Residential acre of yours at land value 1.15 with water, then you may build pucca new in any layout; before the Township or below 1.15 it is refused, naming the reason | `BuildTests.PuccaNew` |
| AC-9 | Given a shop-house on an acre not beside a road, then it is refused `NotRoadFront`; beside one, your vegetable stall there pays no pitch rent and its customer score carries +0.10 for the road front | `ShopHouseTests.RoadFront`, `ShopHouseTests.YourShop` |
| AC-10 | Given a let shop, then it pays 8,250 × place × prices a season on a lease, adds 2 town jobs, and its trade is never a kind in `businesses.json` | `ShopHouseTests.Let` |
| AC-11 | Given 300 residents, then 7 regular orders and 2 greens a day; given 900, 8 and 2 | `OrdersTests.GrowWithTown` |
| AC-12 | Given okra, peas and methi in season, then the town's vegetable demand is split across them with the same total as before | `BasketTests.InSeasonVegetables` |
| AC-13 | Given a stall that will run out of okra by 18:00 and a harvest of okra in your store at noon, when 16:00 comes, then it takes from your store first, then the market at the 16:00 price, only for the hours left, within its Manual cap | `StallEveningTests.StoreFirst`, `StallEveningTests.LivePriceAndCap` |
| AC-14 | Given the milk round on, 60 fed households of 100 adult equivalents and a herd giving 728 L a game day, then up to 570 L a game day (0.25 × 22.8 × 100) sells at 1.30 × the co-op's price after the tea stall's and dairy's milk, 2 h of a hand's time are spent (60 ÷ 30), and the rest goes to the co-op | `MilkRoundTests.Sells` |
| AC-15 | Given a field, then its land value *Why?* shows last season's crop income and its value as a building plot | `LandValueWhyTests.CropIncome` (View) |
| AC-16 | Given the Town and the haveli, when the bungalow is built, then after 120 h the home has store 5,000, rest 1.00, room 16, Livability +8, is taxed by its step and insurable; before the Town it is refused | `HomeTests.Bungalow` |
| AC-17 | Given 200 seeds, then flats and the milk round open no money loop (no route that turns a build or the round into more than it costs without the town's demand) | `GateTests.FlatsExploits` (category Balance) |
| AC-18 | Given every sheet and card of this spec at 80, 100 and 125% text, then none clips, and every number has a *Why?* | `SheetLayoutCheck`, `WhyTests.EveryNumberHasWhy` |
| AC-19 | Given the most crowded view with flats, shop-houses and the bungalow, then the render statistics grow by at most 10% | `RenderStats` (US-101), recorded |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| Population toward the Town gate | about half of 350 from floors (yours and builders') | spec 036's pace held (about day 260) |
| Builders' acres a game year | fewer than before flats (half or less) | a left-alone town still grows |
| Four flats payback (upgrade) | about 20 seasons | 15–25 |
| A let shop's rent | 1.5× the two ground flats it replaces (8,250 against 5,500): a shop-house lets for 14,190 against 11,440, and adds 2 town jobs | |
| Supermarket orders' share of sales | rises with the town, under 25% of a competent farm's sales | |
| The milk round | +15–30% on milk sold in town, a hand's hours spent | in a small town the hand's hours cost about what the round earns; it pays as the town grows |
| The evening round | fewer stock-outs, the stall's stars up; market buys at a higher price only when short | |
| Archetypes (ADR 0016) | within 20% | |

## 10. Gaps closed (owner, 2026-12-09, one per message)

| Gap | Decision |
| --- | --- |
| G1 The pucca house as flats | A with the owner's control: Four flats (2,750 a flat, a shared terrace) or One family (7,000) chosen at the build, Divide or Join later; existing pucca houses stay One family; builders always flats |
| G2 The first-floor premium | A: +8% on the first floor, a household with an elder or a baby takes the ground floor first; the owner added the move out during works (an empty home of yours, else relatives), rent lost pro rata |
| G3 Builders' floors, your new buildings | A: builders upgrade up to 2 homes a close before they buy an acre in the plan; you build kutcha or pucca new (from the Township) on your residential acre |
| G4 Shop-houses | A: a third layout on a road-front residential or commercial acre; your shop (no pitch rent) or let at 5,500 with 2 town jobs, never a rival |
| G5 Farmland that pays | A: the vegetable basket over every vegetable in season; orders up to 8 and greens up to 2 (the owner); an opt-in milk round at 1.3× the co-op's price; a field's crop income in its land value *Why?* |
| G5b A second round | A (the owner's idea): an evening top-up at 16:00 (the owner left the hour to me; before the 17:00–20:00 rush), your store first, then the market at the live price; US-325 to 8 points |
| G6 The bungalow | A: after the haveli from the Town, about 9,00,000 over 120 h, room 16, Livability +8, and "a home, not an investment" |
| G7 The tax on one family's pucca house (2026-12-11, ADR 0235) | A: assessed on 2,40,000 like four flats |
| G8 The sitting family's rent after a divide (2026-12-11, ADR 0235) | A: it drops to its flat's rent; lease dates stay |

**Re-pointed:** US-303 from 8 to 13 (layouts, conversions, the move out and pucca new are more than ADR 0226 sized); US-325 from 3 to 8 (the milk round and the evening round). Sprint 41 is 21 points, Sprint 48 26.

**Flagged to the owner by the independent review (2026-12-09):** at 5,500 a let shop earns what the two ground-floor flats it replaces would (11,440 either way); road-front shops in Indian towns let for 1.5–2.5× a home's rent on the same floor area, which would be about 8,250–13,750. **Decided (owner, 2026-12-11, ADR 0232): 8,250.**

**Open (set when building):** the previews; the art within its budget (ADR 0230, §12).

## 11. Cut first

1. The milk round (the evening round and orders stay).
2. Moving a shop of yours into a shop-house (found new there only).
3. Join into one house (divide only).
4. The bungalow (US-323 is a Should; spec 034's haveli stays the top until 4B).
5. The let shop (shop-houses for your own shops only).

Never cut: flats and their leases, the first-floor premium, the move out, builders up before out, pucca new (US-303, a Must). The basket, the orders that grow and the evening round go only when US-325 is cut whole (ADR 0226's cut order).

## 12. Art budget (ADR 0226 §8)

Rendered in the realistic style (ADR 0180), previewed first, sizes checked against the budget (ADR 0230) before rendering:

| Picture | Facings | States | Notes |
| --- | --- | --- | --- |
| The pucca house with four flats | 1 (the realistic art draws one facing) | being built (shared) | `pucca_flats_s`: today's pucca house with a second door upstairs, an outside stair and washing on the terrace; 0.39 MB |
| The shop-house | 4 | shutter open, shut; being built | a shutter shop below, a balcony above |
| The bungalow | 1 (the realistic art draws one facing) | being built | a car porch, a lawn, a boundary wall |
| The milk round | 1 walk set | | a hand with a can on a bicycle, reusing the people's rig |

About 14–18 new pictures. **Budget: 20 MB computed** of 4A's 120 MB (ADR 0230).
