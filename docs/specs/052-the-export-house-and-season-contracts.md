# 052. The export house and season contracts

- Status: Approved (the owner, 2026-12-28)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: the City's businesses, Trade (contracts), Era progression (City)
- Related ADRs: 0367 (the house as built), 0368 (the contracts as built), 0370 (the review; prices allow for the usual rise), 0341 (§7 the four City businesses, §9 season contracts), 0236 and 0258 (the mill's and the plant's selling), 0279 (recessions), 0323 (a business's first page)
- Depends on specs: 016 (a business and its books), 027 (the trader's forward contracts), 028 (managers), 036 (commercial land), 038 (the rice and oil mill), 042 (the food plant), 049 (the `city` era), 050 (the textile mill)
- Stories: US-356 (the export house, 5, S57), US-168 (season contracts, 5, S57)

## 1. Goal

What your mills make reaches three other cities, on promises you choose to make.

**Lesson:** a promise at a fixed price is worth more than a sale, because the buyer can count on it; it costs you when you promise more than you can make, or when prices rise after you sign. Trust is earned slowly by keeping it.

## 2. Scope

**In:** the export house, its costs and people; three cities, what each wants and its trust; offers, contracts, daily delivery, shortfalls, ending one early.

**Out:** buying from other mills to fill a contract (G1); crops straight from the field, milk, atta and sweets; a second export house; ships, customs and foreign money; a contract longer than a year; the City's yearly title, which reads this trade (spec 053).

## 3. Rules and formulas

Every number is content and a first figure at first-year prices; the 200-seed run sets them. Money is indexed by the price index; every division rounds down.

### 3.1 The export house (G6, US-356)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Opens | From the City, on the town's own two acres by the highway, west of the solar park (tiles 390 and 391, ADR 0367); one house, one size | era `city` |
| Its plot | Rented from the town for the hours it is open, into the treasury; closing the house gives it back | 6,000 a season |
| Price | | 8,00,000; 72 hours |
| Run by | You (your one business), a hired head, or a manager | head 36,000 a season |
| Packing and freight | A share of what it ships, at the contract's price, paid the same evening | 3% |
| Hours | 8:00 to 18:00: no evening light. It needs no power and pays no repairs. No strike, breakdown or inspection falls on it | |
| Its head | The contracts set the work, so skill changes nothing; the page says so | |
| With nobody to run it | Nothing leaves, and the contracts fall behind. The bell says so at once | |
| Nothing to export | Before you build it, its plan names each good a city wants, what your businesses made of it last season, and what a first contract would earn. With none it says: *You make nothing these cities buy. Build a textile mill, a rice and oil mill or a food plant first.* You may still build it | |

What it earns a season, with a hired head and one city's goods, from a mill or plant running full, before the plot's rent, wear and tax:

| You own | First contracts | With full trust | Your mill or plant gains besides |
| --- | --- | --- | --- |
| A small textile mill | about 1,000 | about 1,00,000 | 39,000, then 78,000 |
| A large textile mill | about 57,000 | about 3,00,000 | 98,000, then 1,96,000 |
| A large rice and oil mill | about 73,000 | about 3,60,000 | 89,000, then 1,78,000 |
| A large food plant | a loss of about 7,000 | about 69,000 | 30,000, then 61,000 |

The gain is the wholesaler's cut your mill no longer pays (5%, and 3.9% at the rice and oil mill). The mill pays the haulage to the export house, as it does to the wholesaler. A house with only a small food plant loses money at first unless you run it yourself, and the plan says so.

### 3.2 Three cities (G5, US-168)

| City | What it is | Wants |
| --- | --- | --- |
| **Sagarbandar** | a port | cloth |
| **Meghgiri** | a hill city that grows little grain | rice, mustard oil |
| **Suryanagar** | a big factory city | chips, cornflakes, fruit pulp |

- A city's page always says what it wants, its trust in you and what you have delivered, also before you make any of it.
- At most one contract runs for each good, so you never promise more than half of what you make.

### 3.3 Offers (G2, US-168)

```
made    = what all your businesses made of the good in the season just closed
trust   = the city's trust in you, 0 to 100
amount  = made × (0.25 + 0.25 × trust ÷ 100), rounded down to 100
price   = the good's usual price in each season of the year to come, × (1 + 0.08 + 0.04 × trust ÷ 100)
to come = today's usual price × 1.01 for each season until then (the usual 4% a year ÷ 4, ADR 0370)
```

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | At the season's close, once the export house is open: for a wanted good with no contract, or whose contract has just begun its last season (so the next year follows on without a gap) | |
| How many | At most 2 a close: first those that follow a contract, then the largest in coins; the others come at the next close | 2 |
| Too small | No offer under a floor of coins a season | 10,000 |
| Waiting | An offer stands until the next close. Letting it go, or refusing it, costs nothing | |
| Signing | It begins at the next close and runs four seasons. Amount and prices are fixed that day | 4 |
| Prices by season | Four prices, all agreed at signing, because a good's usual price differs by season (chips sell 15% below the year's average in Spring and 15% above it in the Monsoon). Cloth has one price all year | |

### 3.4 Delivering (G1, G7, US-168)

```
today   = what the contract still needs this season ÷ the days left in it, rounded up
```

| Rule | Behaviour |
| --- | --- |
| Every evening | When the mill or the plant settles its day, today's part goes to the export house first; then your own shops, the village and the wholesaler, as today |
| Behind | What is missing one day is spread over the days that are left. So a stop can be made up within the season |
| Money | The export house pays your business the day's market price in cash, and the city pays the export house the contract's price the same evening. It needs no money of its own for goods |
| Only your own | Nothing is bought from other mills (G1) |
| A farm's forward contract | keeps its own crop, as today (spec 050 §3.5) |
| Away | It all runs on while the app is closed. No contract is signed, ended or refused for you |

Your profit on a contract is its price less the day's market price less 3%. The contract's price stays; the market's moves. A price boom thins it, a recession (spec 043's 8%) fattens it.

### 3.5 A season short (G3, US-168)

```
missing = the season's amount − what was delivered
cost    = missing × max(0, 1.20 × the closing day's market price − the contract's price)
```

- The city buys what is missing elsewhere in a hurry, at 20% over the market, and you pay the difference. The contract goes on.
- It is paid at the close from the export house's cash, then its overdraft. What it can't pay is owed and paid first at the next close, as the trader's contracts are (spec 027 §3.7). Its overdraft limit is every business's, half a season's costs with the goods it passes on counted (ADR 0370).
- Two days before a close, a contract that can't be filled at the pace of the last days rings the bell once, with what it would cost. One evening with nothing (a festival, a day without power) is no pace: the makers catch up, up to what they make in a day. A second one is told that evening.

Example: 28,000 m of cloth promised at 75.60, 18,000 delivered. The market is 70, so the city pays 84. You pay 8.40 for each of 10,000 m: 84,000. On the rest the house had earned about 60,000 after freight, so that season it loses about 24,000, and the mill has still been paid the market price for what it made.

### 3.6 Trust (G4, US-168)

| At each close, for a city with a contract | Trust |
| --- | --- |
| Everything it was promised that season was delivered (99% counts) | + 6 |
| Something was short | − 20 × the missing share of its worst contract, at least 1 |

- One step a season for a city, whether it has one contract or three.
- It moves the next offers only. It stays while there is no contract, and never falls for a refusal.
- About 17 full seasons, 68 real days, from nothing to full.

### 3.7 Ending it

| What | Costs |
| --- | --- |
| End a contract early (hold to confirm) | what is still undelivered this season, at §3.5's cost, and 20 trust |
| Close the export house | the same for every contract |
| Sell the export house | not while a contract runs: the page says when the last one ends |
| Close or sell the mill that makes the good | the contract stays, and falls short. The card before you do it says so |

## 4. Data

| Definition | Field | Default | Bounds |
| --- | --- | --- | --- |
| `businesses.json` `export_house` | era, use, `plot` (`export_plot`) and `export.plotRent` 6,000, building 5,00,000 and equipment 3,00,000, hours, head's wage | §3.1 | the loader's business bounds |
| `trade.json` (new) | `freightShare` 0.03; `share` [0.25, 0.50]; `premium` [0.08, 0.12]; `hurry` 0.20; `trustUp` 6; `trustDown` 20; `endTrust` 20; `offers` 2; `minWorth` 10,000; `seasons` 4; `warnDays` 2 | §3 | shares 0 to 1, high ≥ low; trust 0 to 100 |
| `trade.json` `cities` | `id`, `nameKey`, `goods` | §3.2 | a good in one city only; a known processed good |

**State** (save schema 46 with spec 051's IT firm, Sprint 57, hashed once used): each city's trust; contracts (good, amount, four prices, first season, delivered this season, owed); offers (good, amount, four prices); what each good's makers made this season and last; for each city the last 8 seasons (promised, delivered, paid).

**Processing order:** in the evening, a business's settlement serves the contract before any other buyer. At the close: shortfalls, trust, contracts that end, then the business's own close (wages, tax, books), then what was made is read and the offers are written.

## 5. Commands and events

| Command | Rejected when | Effect |
| --- | --- | --- |
| `FoundBusiness` with `export_house` | before the City; no ready plot; one already; short of cash | built in 72 hours |
| `SignContract(good)` | no offer for it; the house is closed | runs from the next close |
| `RefuseOffer(good)` | no offer | the offer goes |
| `EndContract(good)` | none running | §3.7 |

| Event | Consumers |
| --- | --- |
| `ContractsOffered` | the bell, a phone note, the away card |
| `ContractSeason` (kept or short, the cost, the trust) | the away card, the season report; a message when short |
| `ContractBehind` | the bell, a phone note |
| `ContractEnded` | the bell, the away card |
| The first contract signed; a city's full trust | the Chronicle |

A Codex card at the first contract: *A price agreed today* (what you win and lose by fixing a price).

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Build the export house | 8,00,000 | small profits first, large with trust | your mills lose the wholesaler's cut | close it; sell it with no contract running |
| Sign | none | 8 to 12% over the usual price for a year | a quarter to a half of that good is promised; your own shops come second on a bad day | end it early for what is missing and 20 trust |
| Refuse | none | none | | the next offer comes at the next close |
| Enlarge a mill | its price | larger offers from the next close | | none |

## 7. UI

Previewed before any UI code, as artifacts drawn in the game: the house on the map; its plan before you build; its page; an offer and its card; a city's page; the shortfall in the season report. One line of buttons a page. Every number has a *Why?*.

```
The export house
  Earned this season 41,200 · Pay 36,000 · Profit so far 5,200
  Cloth to Sagarbandar    7,000 of 28,000 m · on time · 3 seasons left      [ See ]
  Rice to Meghgiri        4,100 of 35,100 kg · behind: 1,600 kg more a day  [ See ]
  An offer: mustard oil   6,300 kg a season to Meghgiri · about 42,000      [ See ]

An offer from Sagarbandar
  Cloth                   28,000 m a season for a year
  You made last season    1,12,000 m · 84,000 would be left
  They pay                75.60 a metre · the market 70.00
  You would earn          about 93,000 a season, after freight
  If you miss a tenth     about 23,500
  [ Refuse ]  [ Sign ]
```

City names are made up. Built as Preview 89 (`docs/art/s57-168-preview89-season-contracts.html`): *Refuse* in place of *Not now*, because closing the page already leaves the offer waiting. Pictures: the export house, at most 6 computed MB (about 5 as built). Its plan and page are drawn as Preview 88 (`docs/art/s57-356-preview88-export-house.html`).

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The house is refused before the City and a second time, and stands on the town's plot; its plan names what you make, and says when it is nothing | `ExportHouseTests.Ready`, `MadeAndPlan`, `ExportViewTests.BeforeYouSpend`, `NothingToSend` |
| AC-2 | A sale costs 3%; with no contract a season costs its head, the plot and wear only; with nobody running it nothing leaves | `ExportHouseTests.Costs`, `SeasonContractTests.NobodyRunsIt` |
| AC-3 | Offers follow §3.3: a quarter to a half of last season's output, 8 to 12%, four season prices, at most 2, one contract a good, a follow-on without a gap | `SeasonContractTests.Offers`, `OffersAllowForRisingPrices`, `NoHouseNoOffers` |
| AC-4 | Each evening the contract is served first and catches up over the days left; the mill gets the market price, the house the contract's, to the coin | `SeasonContractTests.Delivers`, `CatchesUp` |
| AC-5 | A short season costs §3.5's sum, carried if it can't be paid; the worked example to the coin | `SeasonContractTests.Short`, `OneEveningMissed` |
| AC-6 | Trust moves by §3.6, once a season for a city, and changes no signed contract | `SeasonContractTests.Trust` |
| AC-7 | Ending early, closing the house, closing the mill, selling the house as §3.7 | `SeasonContractTests.Ending` |
| AC-8 | 72 hours away gives the same books as staying; nothing is signed | `SeasonContractTests.Away` |
| AC-9 | Save, load and clone; older saves load without it | `MigrationTests.City46Trade`, `SeasonContractTests.SaveAndGoOn` |
| AC-10 | Every page at 80, 100 and 125%, every number with a *Why?*; the books add up | `ExportViewTests`, `BooksAddUpTests`, `SheetLayoutCheck` |
| AC-11 | On 200 seeds: §9's bands; no money loop (sign and end, a boom season before an offer; a mill can't be made smaller); the 20% rule | `GateTests.ExportTargets`, `SeasonContractTests.NoMoneyLoop` |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| The house a season, hired, one large mill, the first year | 40,000 to 90,000 | |
| The same with full trust | 2,50,000 to 3,80,000 | |
| Payback, with what the mill gains | 4 to 8 seasons with a large mill, up to 12 with a small one, about 16 with only a large food plant (its plan says so) | |
| Contract seasons delivered in full, a player who only runs his mills | 85 to 95% | under 80% the share falls |
| Full trust with one city | 17 to 22 seasons | |

Levers: the premium, the freight share, the amount's share, the hurry, trust's steps.

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Where the goods come from (2026-12-28) | A: only from your own businesses, at the market price; nothing from other mills |
| G2 How much a city asks for (2026-12-28) | A: a share of what you made last season, a quarter at first and half with full trust; 8% over the market, then 12% |
| G3 What a shortfall costs (2026-12-28) | A: the city buys the missing goods at 20% over that day's market, and you pay the difference |
| G4 How trust moves (2026-12-28) | A: every season; 6 more when full, up to 20 less by the missing share |
| G5 What each city wants (2026-12-28) | A: its own goods; one contract a good |
| G6 The house's size and costs (2026-12-28) | A: one size, 8,00,000, one head, 3% of what it ships |
| G8 Where it stands (Preview 88, 2026-12-29) | The town's own two acres by the highway, west of the solar park, at 6,000 a season (ADR 0367) |
| G7 When a city pays (2026-12-28) | A: every evening, for what left that day |

Settled while writing, approved with the spec: the contract comes before your own shops (§3.4); offers wait until the next close and a refusal costs nothing (§3.3); a price for each season, fixed for the year (§3.3); the end of a contract early (§3.7); nothing signed for you while you are away (§3.4).

**Open:** none.

## 11. Cut first

1. The warning two days before a close.
2. The Codex card.
3. Suryanagar's fruit pulp and cornflakes (chips only).
