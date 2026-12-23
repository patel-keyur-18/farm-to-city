# 038. The Township's employers: the rice and oil mill, the construction firm, the hardware store

- Status: Approved (owner, 2026-12-10; G1 to G13 closed one per message)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Businesses, City building, Player journey and eras (the Township and the Town), Roadmap (Phase 4A)
- Related ADRs: 0226 (the Phase 4 plan: §5 *Jobs in town*, §9 the businesses 4A builds, §13 tenders), 0068 and 0069 (a business's books and hiring), 0129 (materials and the day's limit), 0163 (one hire and one wage for a crew), 0230 (4A's art budget)
- Depends on specs: 016 (businesses), 015 (hiring), 017 (customer choice), 024 (builders, waiting families), 025 (construction, materials), 036 (land uses, ready plots, *Jobs in town*), 037 (flats, pucca new)
- Amends: spec 025 §3.2 (steel; the firm as masons), spec 014 §3.5 (the food basket eats Rice), spec 017 (Rice on shop shelves), spec 016 §3.5c (neither mill takes grain a forward contract still needs), spec 028 (the restaurant and kirana use Rice)
- Stories: US-304 (the rice and oil mill, 11, S42), US-305 (the construction firm, 8, S42), US-316 (the hardware store, 4, S47)

## 1. Goal

Your town gets employers: a mill that turns the valley's paddy and mustard into rice and oil, a construction firm that builds for you and the district, and later a hardware store, each giving townspeople named jobs.

**Lesson:** processing adds value on a thin margin that needs volume; a crew is paid whether or not there is work; a house built to sell is money you cannot use until someone buys it.

## 2. Scope

**In:** the crew (§3.1); Paddy and Rice (§3.2); the rice and oil mill (§3.3); the construction firm (§3.4); Build to sell (§3.5); steel and the hardware store (§3.6).

**Out** (and where it goes instead):
- Council work for your firm: by tender only, spec 041 (US-167, Sprint 45; ADR 0226 §13). Until then the council hires masons as today.
- Trucks hauling the mill's grain: spec 039.
- Smoke and effluent from the mill: spec 042.
- Local cement and timber, apartment blocks, selling a flat, cotton ginning: 4B.
- A second mill or firm (a branch): not in 4A; you enlarge instead.

## 3. Rules and formulas

Money is `long` in 1/100 coin, indexed by `MarketRules.Indexed`; quantities are `long` in grams (steel in grams, timber in 0.1 m³ as today); rates are `Fixed`; every division rounds down. Every number is content and a starting value the bots measure.

### 3.1 The crew (G1, US-304 and US-305)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Posts | The business's **size** sets its posts, the head included: small **6**, medium **12**, large **20** (the firm uses the mill's three sizes) | 6 / 12 / 20 |
| The head | One **head miller** or **foreman**, hired from the hiring board with the interview (spec 015), or you (the one business you run, ADR 0172), or a manager (ADR 0157). The head's output factor (skill × motivation × (1 − fatigue)) scales the whole business's capacity | |
| Filling | Each day at 6:00 (and when the business opens) empty posts go to townspeople of your town aged **18–59** with no town job: not a hand, a worker, a manager, a council or district post, a pupil, an elder or your family. Nearest home first, then by id | |
| The rest | A post the town can't fill goes to a worker from a neighbouring village (not a citizen), so **the business always runs full**. A townsperson who later wants work takes that post at the next 6:00 | |
| Pay | Paid upfront each close like any wage (spec 016 §3.6): one line **Crew**, posts × wage; a townsperson's household receives it | head 36,000; mill post 27,000; firm post 30,000 |
| Leaving | A crew member leaves when they die, retire, move away or you hire them elsewhere; unpaid wages close the business as today | |
| Jobs in town | Each post held by a townsperson is a town job (spec 036 §3.7); a neighbour's is not | |
| Shown | "6 of 6 working · 4 from your town", each townsperson's card "Works at your rice mill"; *Why?* on the number and the wage line | |

### 3.2 Paddy and Rice (G4, G8, US-304)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Paddy | Today's harvest good (id `rice`, unchanged) is renamed **Paddy**, its seed **Paddy seed**; stores, orders, contracts, insurance and the crop calendar carry on | 22 a kg |
| Rice | A new good `rice_milled`, shown as **Rice** | **40** a kg |
| Season prices | Rice follows **paddy's** seasonal factor, mustard oil follows **mustard's** (G11); bran and oil cake stay flat | paddy 1.05, 1.05, 0.95, 0.95; mustard 0.95, 1.05, 1.05, 0.95 |
| Who eats it | The food basket (spec 014), the founder's food plans, the grocer, the kirana and the restaurant use Rice | |
| Your kitchen | Eats Rice from your store; with none, it **husks your paddy by itself** (0.67 kg of rice a kg); with neither, buys Rice. No tap, from the first day of the game | 0.67 |
| Orders | Supermarket orders ask for Paddy as a crop as today, never for Rice (G12) | |
| The rebalance | A family's food bill rises about 23%. The balance pass keeps: families can afford their plan, town happiness within its earlier band, every era's pace target. Levers, in order: the basket's rice weight, family incomes | |

### 3.3 The rice and oil mill (G2, G3, US-304)

From the Township, on an **industrial** parcel that is **ready** (road, power, water; spec 036 §3.4). One mill. Hours 8–18.

| Size | Posts | Takes in a day (paddy or mustard) | Building (80 seasons) + machines (40) | Hired target a season at base prices |
| --- | --- | --- | --- | --- |
| Small | 6 | 20,000 kg | 2,40,000 + 3,60,000 | 40,000–80,000 |
| Medium | 12 | 42,000 kg | 4,40,000 + 6,60,000 | 1,30,000–1,90,000 |
| Large | 20 | 70,000 kg | 7,20,000 + 10,80,000 | 2,50,000–3,20,000 |

- **Enlarge:** pay the difference in building and machines; ready after the build hours (48 h); the mill keeps running at its old size meanwhile.
- **Funding:** your cash and the business loan (spec 016 §3.8, 0.6 over 12 seasons). No stock to fund: see *Settlement*.
- **Today's split:** the share of the day on paddy or mustard, set like the bakery's mix (0, 25, 50, 75, 100%). Default: 75% paddy.
- **Yields:** 1 kg of paddy gives 0.67 kg of rice and 0.08 kg of bran (the husk is burnt); 1 kg of mustard gives 0.36 kg of mustard oil and 0.62 kg of oil cake. New goods `mustard_oil` (**140** a kg) and `oil_cake` (**24**).
- **Costs:** power 0.7 a kg of paddy, 1.0 a kg of mustard (measured on 200 seeds, Sprint 42: at 0.8 and 1.2 a small mill's median season was 49,000 and its payback 12.1 seasons, over the 12); repairs 2% of building and machines a season.

**Capacity each day, in this order (G2):**
1. **Villagers' milling.** The area (375 people plus your town) brings 0.3 kg of paddy and 0.05 kg of mustard a person a day to be milled, takes everything home and pays the fee: **2 a kg** for paddy, **4** for mustard. You set the fee (the four presets); above the next village's mill they go there (spec 016 §3.5b's rule). A small, steady extra, about 3,000 a season.
2. **Your paddy and mustard** from your store, up to **Your paddy a day** and **Your mustard a day** (none, 500 kg, 2 t or all; default 500 kg), paid at today's trader's price as the flour mill pays for wheat. The mill never takes grain a running forward contract still needs (G13); the flour mill neither, for wheat.
3. **The valley's grain** through the mandi at market price plus its commission (3%), up to what is left. These purchases do not move the local price.

**Selling:** your kirana and restaurant first (at market price), then the village (a thin local market, as the atta, spec 016 §3.5), then the **wholesaler** takes all the rest at **0.95** of the market price (spec 039 §3.4 raises it to 0.963 when haulage arrives in Sprint 43): the sale is booked at 18:00 and the lorry fetches the sacks next morning.

**No head:** with no head miller (and neither you nor a manager) the mill does not run, as any business with no worker (spec 016); the crew is still paid. The firm the same.

**Settlement:** bought grain is on the commission agent's credit until **18:00**, when the day's sales pay it (as Indian mills buy through an arhtiya). The mill's cash moves by the day's margin.

**Buy only while it pays** (on by default): if today's prices make a kg of a bought grain lose money, the mill buys none of it and says "Buying paddy would lose 0.40 a kg today". The crew is still paid.

At base prices a bought kg of paddy leaves about **3.2** before wages (0.67 × 40 × 0.95 + 0.08 × 15 × 0.95 − 22 × 1.03 − 0.7), and a kg of mustard about the same.

### 3.4 The construction firm (G5, US-305)

From the Township, a yard on an **industrial** parcel that is ready (road, water). One firm.

| Size | Posts | Mason-days a season | Yard (80 seasons) + equipment (40) |
| --- | --- | --- | --- |
| Small | 6 | 240 | 1,20,000 + 1,80,000 |
| Medium | 12 | 480 | 2,20,000 + 3,30,000 |
| Large | 20 | 800 | 3,60,000 + 5,40,000 |

A post gives **40 mason-days** a season. The pool refills at each close. The firm sells **labour only**; materials are bought as today.

| Work, in the order the pool is used | What a mason-day earns the firm | |
| --- | --- | --- |
| Your own builds | **800**, about its cost (a hired mason is 1,000, the district's gang 1,500): you save a fifth | automatic |
| The town's builders (spec 024, 037) | **1,250** | automatic |
| The council | by tender only (spec 041) | from Sprint 45 |
| **Outside contracts** in nearby villages, with whatever is left at the close | **850**, paid at the close | automatic |

- A build the firm takes goes at **3 masons' speed** (its hours ÷ 3). With the pool empty, builds use townspeople masons or the gang as today.
- At base prices a small firm kept busy by the town earns about 1,00,000 a season (all 240 mason-days at the builders' rate; a more usual season, a two-acre parcel and one upgrade, 135 mason-days, about 66,000); on outside work alone about 10,000. **A growing town is what makes it pay.**

### 3.5 Build to sell (G6, G9, US-305)

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | Your firm is open; a **residential** acre of yours with room for a house (two an acre); never inherited land, which can never be sold (ADR 0009, 0030) | |
| What | A kutcha family house, or a pucca house for one family (where spec 037 allows pucca: land value 1.15 and water) | |
| Cost | Materials at today's price + its mason-days at the firm's own rate (800) | |
| The card | Shows the families waiting for a home now (spec 024 G2), the cost, the price it would fetch and the land you give up | |
| Price | (materials + mason-days × 1,000 + half the acre's land price) × (1 + `saleMargin`), as read at the sale | 0.10 |
| Sale | At each close, before builders buy, each finished house for sale goes to one waiting family (oldest house first); the money is yours; the half acre's book value leaves your land and the difference is the gain or loss on the sale | |
| After | The house and its half acre are the family's: not your tenants (residents like builders' families), never farmed, sold, built on or seized by you; the rest of the parcel stays yours | |
| Your parcel later | You may still sell or lease it, and the bank may still seize it: each acts on **the rest only**, priced and booked without the sold half acre. The family keeps their house | |
| Unsold | It waits, your money tied in it; **Let it instead** makes it your rental | |
| Taxes | The house tax is the owner's (none for you once sold) | |

### 3.6 Steel and the hardware store (G7, US-316)

**Steel** (`steel`, **60** a kg, indexed; the trader brings 600 kg a day) joins the pucca builds from US-316. **Each build's total stays within 2% of today's:**

| Build | Steel | Cement (bags) | Timber (0.1 m³) |
| --- | --- | --- | --- |
| Pucca upgrade (and pucca new) | 200 kg | 80 to 74 | 24 to 16 |
| The haveli | 400 kg | 160 to 148 | 48 to 32 |
| The water tower | 150 kg | 60 to 52 | 30 to 25 |
| The bungalow (spec 037) | carved the same way: steel's cost out of timber and cement | | |

**The hardware store:** from the Town, a shop on a **commercial** parcel, one shopkeeper hired as other shops are.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Costs | Building and fittings; one wage (G20) | 80,000 + 40,000, 36 h; 12,000 |
| Stock | Bricks, cement, timber, steel from the district at 0.87 of the market price, on credit until 18:00: it pays only for what sold (G17). Your kiln's leftover bricks (unsold that morning) at the same 0.87 (G21) | |
| Supply | What it holds is **added** to the trader's daily limit, so fewer builds wait. Your build takes what it has left today at its cost, at the start, after your kiln's yard (G18) | up to 4,000 bricks, 40 bags, 40 timber, 800 kg steel a day |
| Customers | You (at cost), the town's builders (they take the store's share of each draw), your firm's jobs with them; never the council (ADR 0226 §13). Store or trader by price and stars: spec 017's rule with the price weight four times as big; levels 0.95, 1.00, 1.05, 1.10 of market; the trader a 3-star rival at market price (G19). The villages around buy too | the villages: 40,000 coins a game day at market price and 2.5 stars, moved by your share |
| Target | Hired, at the usual price | 15,000–35,000 a season |

## 4. Data

| Definition | Field | Default | Notes |
| --- | --- | --- | --- |
| `businesses.json` | `rice_oil_mill` (`sizes` posts, capacity, building, equipment; `use`, `needs`, hours, yields, power, fees, `wholesaleShare` 0.95, `areaKgPerPersonPerDay`) | §3.3 | new kind `mill_trade` |
| `businesses.json` | `construction_firm` (`sizes` posts, yard, equipment; `masonDaysPerPost` 40; `rates` own, builders, outside) | §3.4 | new kind `firm` |
| `businesses.json` | `hardware_store` (`costShare` 0.87, `daily` per good, `villageDaily`, `presets`, `priceWeight` 6, `traderStars` 3) | §3.6 | a shop |
| `businesses.json` | `crew` (`headWage`, `postWage` per kind) | §3.1 | |
| `goods.json` | `rice` renamed; `rice_milled`, `mustard_oil`, `oil_cake`, `steel` | §3.2, §3.3, §3.6 | |
| `population.json` | basket `rice_milled`; `foodBasketPerPerson` 4,500 to 5,500 | §3.2 | |
| `goods.json` | paddy's `husksTo`, `huskYield` 0.67 | §3.2 | |
| `township.json` | the old village's household `income` 36,000 to 46,000, so it stays fed | §3.2 | the balance pass checks the rest |
| `township.json` | `construction` steel in `kinds`, `price`, `daily`; `saleMargin` 0.10 | §3.5, §3.6 | |
| strings | the goods, sizes, the crew, the mill, the firm, Build to sell, the store | | previewed first |

**State** (the schema current in Sprint 42, expected 31, with a migration and a fixture; the store's in Sprint 47; each field hashed once used; every older schema loads, its new goods at zero):

| Entity | Field | Notes |
| --- | --- | --- |
| `Business` | `Size`, `Crew` (citizen ids), `MillShare`, `BuyOnlyIfPays`, `MasonDaysLeft`, a second own-grain amount (mustard) | |
| `Citizen` | `Job` Business with `BusinessId` (as today) | crew members |
| `Building` | `Owner` gains 2, sold to its family; `ForSale` | §3.5 |

**Processing order:** 6:00 crew posts filled, then the mill's day set; each open hour milling in §3.3's order; 18:00 the mill's settlement; at the close wages, the firm's outside work, **home sales before builders buy**, then the households' close as today.

## 5. Commands and events

| Command | Parameters | Rejections | Effect |
| --- | --- | --- | --- |
| `FoundBusiness` (changed) | kind, tile, size, … | before the era; `WrongUse`; `PlotNotReady`; `AlreadyHaveOne`; cash | founds it at that size |
| `EnlargeBusiness` | business, size | not larger; building; cash | the build, then the new posts |
| `SetMillShare` | business, share | not the mill; not a preset | tomorrow's split |
| `SetBuyOnlyIfPays` | business, on | not the mill | the switch |
| `BuildToSell` | tile, kind | no firm; not yours; `Protected` (inherited land); `WrongUse`; two houses; `NotOffered`; cash | the build, marked for sale |
| `LetInstead` | house | not for sale | your rental |

Events: `CrewChanged`, `MillSettled` (bought, sold, margin), `FirmSeasonClosed` (mason-days by work), `HouseForSale`, `HouseSold` (house, price, gain). Consumers: the books, notifications, the Chronicle ("The first rice from your mill", "The first house sold"), the Codex (*Why rice costs more than paddy*, *Money tied up in stock*).

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Found the mill, which size | 6 to 18 lakh | a thin margin on volume | jobs in town; a ready industrial plot used | sell the business (ADR 0158) |
| Paddy or mustard today | none | the day's margin | your crop of the other waits | any morning |
| The villagers' fee | none | more fee or more customers | | any day |
| Found the firm | 3 to 9 lakh | profit follows the town's building | your builds cheaper and always at 3 masons' speed | sell |
| Build to sell | one house's cost | a gain when a family buys | the half acre leaves you; one waiting family less for builders | let it instead, before it sells |
| The hardware store | 1,20,000 | a steady shop margin | builds wait less | sell |

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code: **Preview 9** the mill's founding card and sheet; **Preview 10** the mill's pictures and goods icons (US-304.T5); **Preview 11** the firm's sheet; **Preview 12** the Build to sell card; **Preview 14** the hardware store (13 is the roads').

```
+-- Rice and oil mill · medium --------------------------+
| 12 of 12 working · 9 from your town              (?)   |
| Today: paddy 75% · mustard 25%            [Change]     |
| Villagers' milling   310 kg    610 coins         (?)   |
| Your paddy           900 kg                      (?)   |
| Bought              40,790 kg                    (?)   |
| Margin before wages +1,30,900                    (?)   |
| [x] Buy only while it pays                             |
+--------------------------------------------------------+
+-- Build to sell · Lane acre 214 -----------------------+
| Kutcha family house                                    |
| Cost 56,000     Would fetch about 1,32,000       (?)   |
| Families waiting for a home: 3                   (?)   |
| You give up half an acre of land (book 60,000)         |
|                                   [Build to sell]      |
+--------------------------------------------------------+
```

*Why?* on every number: posts and where they come from, the crew's wage line, each mill row and the margin, the fee, the firm's pool and each kind of work, the sale price and families waiting, the store's stock and supply.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | A small mill with 4 jobless adults in town has 6 posts: 4 townspeople by distance then id, the head and 1 neighbour; *Jobs in town* counts the townspeople only | `CrewTests.Fill`, `CrewTests.JobsInTown` |
| AC-2 | A crew member hired elsewhere leaves; the post is refilled at 6:00; wages are one line of posts × wage | `CrewTests.Leaving`, `CrewTests.Wage` |
| AC-3 | An older save's `rice` shows as Paddy with the same quantity; the kitchen with 10 kg of paddy and no rice eats it at 0.67; with neither nothing is eaten from the store (the living cost buys the food, as before) | `MigrationTests.Schema31_Mill`, `PaddyTests.KitchenHusks`, `PaddyTests.RiceBeforePaddy`, `PaddyTests.NeitherEatsNothing` |
| AC-4 | A small mill takes at most 20,000 kg a day: villagers' grain first, then yours, then the valley's; yields and fees as §3.3 | `MillTests.Order`, `MillTests.Yields`, `MillTests.Fee` |
| AC-5 | Bought grain is paid at 18:00 from the day's sales; the mill needs no cash for stock | `MillTests.Settlement` |
| AC-6 | With a losing price and the switch on, nothing is bought and the sheet says the loss a kg | `MillTests.BuyOnlyWhilePays` |
| AC-7 | A fee above the next village's sends villagers there | `MillTests.FeeChoice` |
| AC-8 | Enlarging charges the difference and adds the posts when ready | `MillTests.Enlarge` |
| AC-9 | The firm's pool serves your builds at 800, builders at 1,250, then outside at 850 at the close; a firm build takes a third of the hours; with the pool empty, masons as today | `FirmTests.Rates`, `FirmTests.OwnBuildPaysTheFirm`, `FirmTests.ShortPoolFallsBack`, `FirmTests.BuildersAtTheClose` |
| AC-10 | The council's works never pay your firm before tenders | `FirmTests.NoCouncilWork` |
| AC-11 | A house built to sell goes to a waiting family at the close before builders act; you receive the price, the half acre leaves your books, the family is a resident and not your tenant; with nobody waiting it stays; *Let it instead* makes a rental; refused on inherited land | `BuildToSellTests.Sells`, `BuildToSellTests.Books`, `BuildToSellTests.Protected`, `BuildToSellTests.Unsold` |
| AC-12 | Each pucca build with steel costs within 2% of its cost without it at base prices | `SteelTests.SameTotal` |
| AC-13 | The store adds its stock to the day's supply; builders choose it or the trader by price and stars | `HardwareTests.TheStoreAddsToTheDay`, `Share`, `BuildersTakeTheStoresShare` |
| AC-14 | The mill's, firm's and store's targets on 200 seeds at base prices; no money loop (buying and selling with your own businesses, build to sell, zero-time pairs); the pace targets of every era hold with Rice at 40 | `GateTests.Employers` (Balance) |
| AC-15 | Every sheet and card at 80, 100 and 125% text without clipping, every number with a *Why?* | `SheetLayoutCheck`, `WhyTests.EveryNumberHasWhy` |
| AC-16 | A parcel with a sold house is sold, leased or seized for the rest only, at a price without the half acre; the family's house and home are unchanged | `BuildToSellTests.RestOfParcel` |
| AC-17 | The mill takes your paddy and mustard only up to each day's setting, never grain a running forward contract still needs; the flour mill the same for wheat | `MillTests.Order`, `MillTests.ContractGrain` |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| Mill profit a season, hired | §3.3's table | the bots' median inside the band; payback 5–12 seasons |
| Firm profit | about 1,00,000 (town busy), about 10,000 (outside only), small | |
| *Jobs in town* with a mill and a firm | the Town's 35 jobs reachable (ADR 0267) | with spec 036 AC-17 |
| Food bill, happiness, pace | +23% on food; happiness and pace in their earlier bands | a miss comes to the owner |

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Who works in a business of 5 to 20 (2026-12-10) | A: you hire one head (head miller, foreman) from the hiring board with the interview, as today; the business's size sets its posts; your jobless townspeople take them by themselves and their cards say where they work; a post the town can't fill goes to a worker from a neighbouring village, so the business always runs full, and that post doesn't count toward *Jobs in town*; the crew is one wage line in the books with a *Why?* |
| G2 Where the mill's grain comes from and who buys (2026-12-10) | A, **with grinding for villagers added** (the owner): the mill buys your paddy and mustard first at the market price, tops up from the valley through the mandi up to its daily capacity, and a wholesaler's lorry collects rice, oil, bran and oil cake each morning; the village buys small amounts at a better price. **It also mills for villagers for a fee** (they bring paddy or mustard and take everything home), at a fee you set, against the next village's mill as the flour mill does (spec 016 §3.7). Capacity goes to villagers first, then your crops, then bought grain |
| G3 The mill's sizes (2026-12-10) | A: three sizes, each doing both rice and oil: small 6 posts, medium 12, large 20; start at any size you can pay for and enlarge later by paying the difference; each morning's split between rice and oil is yours, as the bakery's mix (spec 016 §3.9c). The bots set each size's price and capacity |
| G4 Paddy and rice (2026-12-10) | A: two goods. The harvest is **Paddy** (the same good renamed, so stores carry over); **Rice** is new, made by milling, and is what families, the kirana, the grocer and the restaurant use; your kitchen husks your own paddy by itself (about 65 kg of rice from 100 kg); rice is priced above paddy, about 1.5 times, and the town's food costs are rebalanced. Adds about 3 points to US-304 (estimate) |
| G5 Where the construction firm's work comes from (2026-12-10) | A: town work first, outside contracts fill the gaps. Your own builds at cost (cheaper than hiring masons); the town's builders and the council hire the firm and pay a margin; an idle crew takes contracts in nearby villages by itself at a thin margin, nothing to tap; the firm's sheet shows how busy it is and where each coin came from |
| G6 What the firm "develops" (2026-12-10) | A: **Build to sell.** On a home plot you own you pick the house and the firm builds it; a family waiting for a home buys it (cost back plus a margin that follows the land's value); unsold, your money stays tied in it and you may let it instead; the card shows how many families wait before you spend; a home sold goes with its land |
| G7 Steel (2026-12-10) | A: **add steel** to pucca builds. Pucca houses, flats and the other pucca builds need steel; each build's total cost stays what it is today, part of the money going to steel; it is bought by itself with the other materials; the trader and the hardware store sell it |
| G8 The rice price (2026-12-10) | A: rice at **40** a kg against paddy's 22 (at 1.5 times, 33, a mill loses about 1.3 on every kg of paddy: 100 kg gives about 67 kg of rice); a family's food bill rises about 23%, and the town is rebalanced so families can still afford it and happiness holds (supersedes G4's "about 1.5 times") |
| G9 How much is sold at a time (2026-12-10) | A: one house at a time. A waiting family buys the house with its half acre; the rest of the parcel stays yours; the sold half acre is no longer yours to farm, sell or build on |
| G10 A parcel with a sold house (2026-12-11, found by Sprint 40's independent review) | A: you can still sell or lease it and the bank can still seize it; each acts on the rest only, priced without the sold half acre, and the family keeps their house (a parcel that couldn't be seized would let one cheap house shield it from the bank) |
| G11 How Rice and oil prices move (2026-12-11, Sprint 42 plan check) | A: Rice follows paddy's seasonal factor and mustard oil follows mustard's. With flat output prices a small mill at 75% paddy loses about 69,000 in Summer and "Buy only while it pays" does not stop it (each kg still pays before wages); following the crop it earns about 74,000, 55,000, 38,000 and 57,000 over Spring to Winter at base prices |
| G12 Supermarket orders for Rice (2026-12-11, Sprint 42 plan check) | A: none. An order is filled from your store with that day's stock and sized from a crop's sowing; the mill sells its Rice itself, so such an order could never be filled. The wholesaler already takes all the mill's Rice |
| G13 How much of your grain the mill takes (2026-12-11, Sprint 42 plan check) | A: the flour mill's setting, one for paddy and one for mustard (none, 500 kg, 2 t, all; default 500 kg), and neither mill ever takes grain a running forward contract still needs (the flour mill could today). Without a limit a small mill (20 t a day) empties your store on its first morning |
| G14 Whole or part of a build from the firm's pool (2026-12-12, US-305 plan check) | A: a build takes **all** its mason-days from the pool or none; if the pool is short the build uses townspeople masons or the gang as today. One speed and one price a build; the card says how many mason-days the firm has left this season |
| G15 A cancelled build the firm took (2026-12-12, US-305 plan check) | A: the firm keeps what it was paid and the pool days stay spent; it reserved the crew when the work started. No refund path, no postings pulled back from a business's books |
| G16 What the build card says about the firm (2026-12-12, US-305 plan check) | A: one line above the usual rows: "Your construction firm builds this: 800 a mason-day, a third of the hours, 120 mason-days left", or why it cannot ("no foreman", "closed", "30 of 55 mason-days left, so townspeople masons build it"); a *Why?* on the numbers, the buttons unchanged |
| G17 Paying for the store's stock (2026-12-22, US-316 plan check, ADR 0276) | A: district credit until 18:00, for what sold |
| G18 When your build takes from the store (2026-12-22) | A: at the start, at cost, like the kiln's bricks |
| G19 Choosing the store or the trader (2026-12-22) | A: spec 017's rule with price counting four times as much; 0.95, 1.00, 1.05, 1.10 |
| G20 The wage and the target (2026-12-22) | A: the shopkeeper 12,000; buying stays at 0.87 |
| G21 Your kiln's bricks (2026-12-22) | A: only the leftovers, at 0.87 |

**Settled by an earlier decision (not a gap):** the council gives your construction firm work **only by tender** (ADR 0226 §13: council contracts to your businesses only through a tender, disclosed; the treasury never buys from you outside one). Tenders are spec 041 (US-167, Sprint 45); until then council works use masons or the district's gang as today. G5's "the council hires the firm and pays a margin" is read this way.

**Open (set when building):** the previews; the content figures where the bots miss a target.

## 11. Cut first

1. Build to sell for pucca houses (kutcha only).
2. Enlarging (found at the size you want).
3. The villagers' fee presets (the usual fee only).
4. Steel (the store sells bricks, cement and timber).

Never cut: the crew, Paddy and Rice, the mill's buying and selling, villagers' milling, the firm's work order.

## 12. Art budget (ADR 0226 §8, ADR 0230)

| Picture | Facings | States |
| --- | --- | --- |
| The rice and oil mill, three sizes | 2 each | being built, open (smoke while working) |
| The construction yard, three sizes | 2 each | being built, open |
| The hardware store | 2 | being built, open |
| A house for sale | a sign on the house | |
| Sacks, an oil drum, a lorry (reuses the truck) | few | |

About 30 new pictures. **Budget: 25 MB computed** of 4A's 120 MB; the crew reuses the people's pictures.
