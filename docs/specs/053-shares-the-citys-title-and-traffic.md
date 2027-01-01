# 053. Shares, the City's title and traffic

- Status: Approved (the owner, 2026-12-29)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Wealth (investments), Town identity, Roads and transport, Era progression (City)
- Related ADRs: 0369 (traffic as built), 0381 (traffic police), 0382 (moving traffic), 0371 (shares as built), 0341 (§8 shares, §10 the title, §11 traffic), 0231 (traffic moved to 4B), 0342 (about 2,500 people), 0238 (the six roads), 0241 (the bus company), 0101 (the savings deposit), 0279 (recessions and floods)
- Depends on specs: 019 (the savings deposit, the hub), 026 (reputation), 039 (roads, trucks, buses), 040 (bonds), 043 (recession, flood), 049 (the `city` era), 052 (contracts and trust)
- Stories: US-328 (traffic, 5, S57, Should), US-366 (traffic police, 3, ad hoc after S58, Should), US-367 (moving traffic, 8, ad hoc after S58, Should), US-357 (shares, 5, S58, Should), US-165 (the City's title, 3, S58, Should)

## 1. Goal

Your spare money can work outside the valley, your City gets a name for what it really does, and its roads show how full it has become.

**Lessons:** a share can fall as well as rise, so nobody puts everything in one; a place becomes known for what it does well; a road is used by everybody and slowed by everybody.

## 2. Scope

**In:** six made-up companies, one price a day, dividends; one title a year with one small bonus; the six named roads clear, busy or jammed, more buses and avenues.

**Out:** real companies; shares in your own businesses on the market; borrowing to buy shares; selling what you don't own; districts; traffic lights, one-way roads, parking; traffic on lanes without a name.

## 3. Rules and formulas

Every number is content and a first figure at first-year prices; the 200-seed run sets them. Money is indexed by the price index; every division rounds down.

### 3.1 Six companies (G1, G2, US-357)

All opens with the City. Names are made up and were checked against real companies (2026-12-30, ADR 0371).

| Company | Lives from | Risk | A season: growth, dividend | The most a day moves it | News that moves it at once |
| --- | --- | --- | --- | --- | --- |
| **Meethapani Salt and Soap** | things everybody buys | safe | 0.7%, 1.5% | 5% | none: that is why it is safe |
| **Bijli Valley Power** | electricity | safe | 0.7%, 1.5% | 5% | a heatwave + 2% |
| **Thalibhar Foods** | crops it buys from the valley | middle | 1.6%, 1.0% | 10% | a drought − 8% |
| **Chalta Pahiya Lorries** | carrying goods | middle | 2.9%, 1.0% | 10% | a flood − 8%; a recession − 6% |
| **Pakki Neev Cement**, then *Thos Buniyad Cement* | building | risky | 5.2%, none | 18% | a recession − 15% |
| **Ganak Computers**, then *Ankganit Computers* | offices and schools | risky | 4.3%, none | 18% | a recession − 10% |

```
each day at 6:00:  price = price × (1 + growth ÷ 4 + most × (r1 + r2 − 1))      r1, r2: two seeded rolls from 0 to 1
on news:           price = price × (1 + the news's change), in the same step in which you are first told
at the close:      dividend = the shares you have held since the last close × price × the dividend, into your wallet
```

- Every company starts at 100 coins a share. A day's price is a pure roll of the company and the day, so waiting or reloading never changes it.
- The price moves in the same step as the news, never after it, and nothing is announced about how it will come back. So knowing the news earns nothing.
- `growth` is set so that the averages below hold with the news and the failures counted.
- Shares bought since the last close get no dividend at this one, so buying on a season's last evening and selling before 6:00 earns nothing (G8). The buying page says when the first one comes: "First dividend in 6 days". Selling takes the newest shares first.
- *Drought*, *heatwave*, *flood* and *recession* are the town's events (spec 027), never the weather of the 3-day forecast, which a player could buy ahead of.
- The *Why?* of a price names the last news with its change, and says that the rest is ordinary buying and selling.

What one game year (four seasons) does to 1,00,000 coins, dividends counted (the savings deposit: about 1,06,000):

| | Usually | A bad year (one in ten) | A very good year (one in ten) |
| --- | --- | --- | --- |
| A safe one | 1,09,000 | 98,000 | 1,20,000 |
| A middle one | 1,10,000 | 89,000 | 1,34,000 |
| A risky one | 1,11,000 | 73,000 | 1,62,000 |
| All six, equal parts | 1,11,000 | 1,00,000 | 1,23,000 |

### 3.2 A company in trouble (G1, US-357)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Which | Only the two risky ones | |
| The warning | At a close, by one seeded roll a season: *Pakki Neev Cement is in trouble*. Its price halves in that step and stands still until the end. The bell and the company's row say so, and a phone note when the season ends | 0.01 a season |
| A season later | At the next close it fails or recovers | 0.50 |
| It recovers | Its price goes to 90% of what it was before the warning | 0.90 |
| It fails | You get a tenth of what your shares were worth before the warning, and they are gone. Another made-up company of the same kind takes its place at the next close, at 100 coins | 0.10 |
| Away | Neither falls while you are away: the close's roll waits, and lands when you next open the game (G9) | |

Over 100 seasons (400 real days) one risky company fails with a chance of about 4 in 10. Selling at the warning and holding on earn the same on average.

### 3.3 Buying and selling (G3, G3b, US-357)

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | Any time you are there, at the day's price, in whole shares | |
| Fee | On what you buy and on what you sell | 0.5% |
| Room | The less of: your wallet less all you owe on your own loans; and the company's limit less what you paid, with the fee, for the shares you hold | 5,00,000 a company |
| Your own loans | The bank's, the moneylender's, a home, land, machine or animal loan. Not a business's | |
| Growing past the limit | You keep it all, and buy no more | |
| Orders for later | None: no "buy when it falls" | |
| A loan past its last notice | After the savings deposit and before your businesses' cash, the lender sells shares at the day's price, only what is overdue (ADR 0331) | |
| Net worth | At today's price. Dividends count as passive income; a price that rises does not until you sell | |

### 3.4 The City's title (G4, G5, US-165)

At the close of Winter, once the City has stood a whole game year, each title's points are what the year gave over its goal. Every title at 100% or more is reached. With one reached, the town gets it; with several, you choose on one card, each with what it gives (G10); with none, it has no title.

| Title | Read over the year | Goal | What it gives for the next year |
| --- | --- | --- | --- |
| **City of Weavers** | metres of cloth your mill made | 3,00,000 | the wholesaler pays 0.5% more for your cloth |
| **City of Farms** | what your crops and fruit sold for, at first-year prices (G11) | 8,00,000 coins | the trader pays 3% more for your crops |
| **City of Learning** | the lower of two: graduates living in the town, and people of 7 and over who can read | 300; 95% | every family 2 points happier; the town's pull + 5% |
| **Green City** | the environment score (spec 026), averaged over the four closes | 80 | people fall ill 10% less often; the hotel gets a tenth more guests |
| **City of Trade** | what the three cities paid on your contracts (spec 052), at first-year prices | 1,00,00,000 coins | contracts signed that year pay 0.5% more |

- The card waits for you, and until the next close. Unanswered, the town keeps the title it holds if that is reached again, else it takes the one with the most points, then the table's order.
- So a mill that makes twice its goal of cloth does not decide it for you: Learning can never pass 105% (nobody reads more than 100%) and Green City 125%.
- It stands first on the Town page (not on the weather page, the owner at Preview 92), in the Chronicle and the Almanac. Its page shows all five with how near each is, all year.
- While a rival chair runs the town, titles are read just the same.
- The goals were set after measuring the City bots (Preview 92, ADR 0372): about half the towns should hold a title in their second City year.

### 3.5 Traffic (G6, US-328)

From the City, at each close, for each of the six named roads (spec 039 §3.1):

```
load = (people whose nearest named road it is + 10 × lorry loads a day in the season just closed) ÷ the road's acres
```

| Rule | Behaviour | Default |
| --- | --- | --- |
| Clear, busy, jammed | Busy from 40, jammed from 60 | 40, 60 |
| People on a bus | On a road your buses serve, its people count half | 0.50 |
| Lorry loads | Every load of your businesses that used the road, by your truck or a hired lorry; 4,000 kg a load | |
| Busy | A warning in words. It costs nothing | |
| Jammed | Haulage over that road and a truck's running cost there: a quarter more. Bus trips on it: a quarter fewer. Both on top of the road's condition (spec 039 §3.3) | 0.25 |
| Never sudden | One step a season at most. A road that jams was busy for at least one season first. An avenue that opens clears at once what it has room for (ADR 0369) | |
| Away | A step to busy or jammed waits, and lands when you next open the game (G9). A step back to clear does not wait | |
| Shown | The road's page: the word, how full it is out of 60, and who fills it (people, lorries). The bell when a road jams. A **Traffic** layer in the overlays: the six roads in three colours | |
| On the map (ADR 0382, 0386) | Vehicles drive on the roads, as many and as fast as the road's word says, fewer in heavy rain, none from 20:00 to 6:00 (a festival's evening more, by the town's people, and none from 22:00); visitors drive in and out of the mall, the IT firm and the export house while they are open. From the Village a few, all of it from the City. A picture only: no number follows from it | |
| Traffic police (ADR 0381) | Once the police station is open, two constables on a laid road that is busy or jammed, on two roads at most: it takes a quarter more people (busy from 50, jammed from 75; an avenue 100 and 150). From 6:00 the next morning, and a jam they make enough room for ends then. Not where it would still jam. The town pays from Safety at the close for the days they worked; a close that can't pay them in full sends them back. Stopped at once; the road's word is read again at the close | 0.25; 2 roads; 6,000 a season a road |

Today, by people alone: the village lane is busy in the town of 1,100 (58 an acre), and the main road, the farm road and the village lane are busy in the town of 2,350 (44, 44 and 41).

### 3.6 An avenue (G7, US-328)

| Rule | Behaviour | Default |
| --- | --- | --- |
| What it does | Takes twice as much: busy from 80, jammed from 120 | × 2 |
| Needs | A paved road in good condition, not being worked on | |
| Price | At first-year prices | 15,000 an acre |
| Who pays | As paving (spec 039 §3.1): the town 30% and the district the rest, 4 days for the district to say yes; from the treasury or your gift. Or the town pays it in full and starts at once | 0.30 |
| Time | acres × 6 hours, at least 24, as paving. The road stays open | |
| Upkeep and renewal | Twice the paved road's | × 2 |
| Wear | As any road. A worn avenue still takes twice as much | |
| Looks | Two lanes with a planted strip and lamps between them | |

| Road | Acres | An avenue | The town's 30% |
| --- | --- | --- | --- |
| Farm road | 3 | 45,000 | 13,500 |
| East road, estate road | 6 | 90,000 | 27,000 |
| Village lane, west road | 8 | 1,20,000 | 36,000 |
| Main road | 34 | 5,10,000 | 1,53,000 |

## 4. Data

| Definition | Field | Bounds |
| --- | --- | --- |
| `shares.json` (new) | each company: `id`, `names` (its own and those that may take its place), `risk`, `growth`, `dividend`, `most`, `year` (what its page says of a year), `news` (event, change), `canFail`; `start`, `fee`, `limit`, `steps`, `history`; `trouble` (`chance`, `halves`, `fails`, `recovers`, `pays`) | shares of 1 between 0 and 1; `most` under 0.5; at least one name to spare for each that can fail |
| `titles.json` (new) | each title: `id`, `read`, `goal`, what it gives | goals above 0; a known reading |
| `roads.json` | `traffic` (`busy`, `jammed`, `loadPeople`, `loadKg`, `busShare`, `jamHaulage`, `jamBus`; `police`: `room`, `roads`, `hour`); `avenue` (`pricePerAcre`, `times`, `upkeepTimes`, `hoursPerAcre`, `minHours`) | busy < jammed; shares 0 to 1 |

**State.** Save schema 46 (Sprint 57): each road's traffic step, held step, loads this season and last, whether it is an avenue. Save schema 47 (Sprint 58): each company's price, its last prices (16 days), last news, trouble, which name it bears; the shares you hold, those held since the last close and what you paid; what a close left waiting while you were away; the title, the titles waiting for your choice, the year's readings so far. Each hashed once used. Save schema 48: on each road, from when traffic police stand there, the days they worked and when they were last sent back unpaid (ADR 0381).

**Processing order.** The day's prices at 6:00 after the day's events. At the close: dividends, trouble and its end, then the wallet's other business; traffic after haulage is counted; the title last, at Winter's close. Back from an away advance: trouble and its end, then a road's held step, before the away report is made.

## 5. Commands and events

| Command | Rejected when | Effect |
| --- | --- | --- |
| `BuyShares(company, count)` | before the City; no room by debts, by the limit or by cash (each with its own reason) | bought at the day's price and the fee |
| `SellShares(company, count)` | more than you hold | sold at the day's price less the fee |
| `ChooseTitle(title)` | no choice waiting; a title not reached | the town's title until next Winter |
| `WidenRoad(road, inFull, gift)` | before the City; not paved, or worn; work under way; an avenue already; short of cash | sanctioned in 4 days, or begun |
| `PostTrafficPolice(road)` | before the City; no police station; the road clear, not laid, or too full for them to be enough; on two roads already | they start at 6:00 the next morning |
| `StopTrafficPolice(road)` | none posted there | back to the station at once; the days they worked are paid at the close |

| Event | Consumers |
| --- | --- |
| `SharePriceNews(company, news, change)` | the company's row, the away card |
| `CompanyInTrouble`, `CompanyFailed`, `CompanyRecovered`, `CompanyCame` | the bell, the away card |
| `SharesTraded` | the Codex |
| `DividendPaid(amount)` | the season report |
| `TitleGiven(title)`, `TitleLost`, `TitleToChoose` | a banner, the Chronicle, the away card; the bell and the title's page to choose |
| `TrafficChanged(road, step)`, `AvenueOpened(road)` | the bell, the road's page, the away card |
| `TrafficPoliceChanged(road, how)` | a message when they start, the bell and the away card when they go back unpaid |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Put 1,00,000 in one risky company | 1,00,500 | usually about 11,000 more in a year | may lose a quarter in a bad year, or nearly all if it fails | sell any day |
| Spread it over all six | 1,00,500 | the same on average | a bad year loses almost nothing | sell any day |
| Sell at the warning | half of it is gone | nothing more to lose | you miss a recovery | buy again |
| Choose the title, when several are reached | none | that one's bonus for a year | the others give nothing this year | next Winter |
| Aim for a title | the mill, the school, the fields it needs | one small bonus a year | none for missing it | every year |
| Widen the village lane | 36,000 from the town | twice the room | 400 more upkeep a season | none |
| More buses instead | 1,50,000 a bus | its people count half | fares, and homes brought nearer | sell the company |

## 7. UI

Previewed before any UI code, as artifacts drawn in the game. One line of buttons a page. Every number has a *Why?*. Every page at 80, 100 and 125% text.

```
Shares                                        Money and loans → Shares
  You hold         4,20,000 coins · up 12,400 since you bought
  Room to buy      2,00,000 · your cash less what you owe
  Meethapani Salt and Soap   safe     104.20   +0.4 today    [ See ]
  Pakki Neev Cement          risky     61.10   in trouble    [ See ]

Your City's title                             Town → its title
  City of Learning · until Winter, year 18
  Learning 110% · Weavers 90% · Farms 64% · Green 81% · Trade 40%

Village lane                                  the road's page
  Traffic          Busy · 58 of 60 before it jams
  Who fills it     465 people · no lorries
  [ Make it an avenue ]
```

- A company's page has a line chart of its last 16 days, what you hold, and *Buy* and *Sell*, each by set amounts and *All*.
- The first time you buy, a card says in one sentence that a share can fall and that spreading helps. The Codex gains *Don't put everything in one place* and *A share is a piece of a company*.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Prices follow §3.1: the same seed and day give the same price; no day moves a company more than its most and its news | `ShareTests.Prices` |
| AC-2 | News moves the companies it names in the step it is told, and a player who acts on it earns no more on average than one who doesn't | `ShareTests.News` |
| AC-3 | Dividends at the close, of the price that day, on shares held since the last close and no others; none from the risky ones | `ShareTests.Dividends`, `BoughtLastEvening` |
| AC-4 | Trouble halves, then fails or recovers a season later; a failure pays a tenth and a new name comes; neither while away, and both land on return, also for a player who sleeps through every close | `ShareTests.Trouble`, `Away` |
| AC-5 | Buying stops at the room of §3.3: debts, the limit, cash; the fee both ways | `ShareTests.Room` |
| AC-6 | A loan past its last notice takes shares after the deposit, only what is overdue | `ShareTests.Lender` |
| AC-7 | One title reached is given, several are yours to choose, none gives none; unanswered as §3.4; the bonus lasts a year | `TitleTests.Given`, `Choose`, `None`, `Bonus` |
| AC-8 | Loads as §3.5; one step a season; a worse step waits while you are away and lands on return; buses halve a road's people | `TrafficTests.Load`, `Lorries`, `Steps`, `Buses` |
| AC-9 | A jam costs haulage a quarter more and buses a quarter of their trips, and nothing else | `TrafficTests.Jammed` |
| AC-10 | An avenue: price, both ways to pay, time, twice the room and the upkeep | `TrafficTests.Avenue`, `WhyNoAvenue` |
| AC-11 | Save, load and clone; older saves load without them | `MigrationTests.City46`, `City46Roads`, `City47` |
| AC-12 | Every page at the three text sizes, every number with a *Why?* | `ShareViewTests`, `TitleViewTests`, `TrafficViewTests`, `SheetLayoutCheck` |
| AC-14 | Traffic police (ADR 0381): when and where they can be posted, the room they make, the start at 6:00, the pay by the day, back to the station when unpaid, save and load, on every page | `TrafficPoliceTests`, `TrafficPoliceViewTests`, `MigrationTests.Police48` |
| AC-15 | Moving traffic (ADR 0382): it follows the road's word, the hour, the weather and the town's size; nobody is stuck or driven through; visitors come, park and leave; none at a closed business; still with reduced motion | `TrafficModelTests`; the Editor by scripted touch |
| AC-13 | On 200 seeds: §9's figures; no money loop (buying and selling around the news, the close, the warning); the 20% rule with a bot that holds all six | `GateTests.ShareTargets`, `CityWaysTests.WaysAndTitles`; the roads: `CityGateTests.CityGrowth` |

## 9. Balancing hooks

| Metric | Expected | Lever |
| --- | --- | --- |
| All six full (30,00,000), a season on average | about 80,000; the deposit gives 45,000 | growth |
| A year of all six that loses money | about one in ten | the most a day |
| Net worth at the City's day, all six held against businesses only | within ADR 0016's 20% | the limit |
| Bot towns with a title in their second City year | about half, and no title in more than half of those | the goals |
| Jammed roads in a town of 2,500 | none or one with a player who answers *busy* | 40 and 60 |

**Pictures:** avenue tiles in the two directions and a crossing, clean, worn and potholed (ADR 0341's 10 computed MB); six company signs and five title crests as icons.

**Cut first if 4B runs over** (ADR 0341): shares, then traffic, then the title.

## 10. Gaps

| Gap | Decision |
| --- | --- |
| G1 Can a company fail? (2026-12-29) | A: yes, rarely. A season before, the game says it is in trouble and its price falls by about half; if it still fails, about a tenth of what was put in comes back. Never while you are away |
| G2 Are the companies alike? (2026-12-29) | A: two safe (salt and soap, electricity; a dividend every season), two in the middle (food, lorries), two risky (cement, computers; no dividend, and only these can fail). Each lives from something different; its price moves the day the news comes |
| G3 Buying while you owe money (2026-12-29) | A: only with the cash you have beyond what you owe on your own loans (a business's loan doesn't count), said in one line on the buying page. A new loan later leaves the shares you hold; you buy no more until cash is above what you owe. A loan past its last notice may take the shares' value as it takes the savings deposit (ADR 0331) |
| G3b How much you may hold (2026-12-29) | B: up to 5,00,000 in each company by what you paid, 30,00,000 in all, at first-year prices (about 80,000 a season on average with all six full; 2,00,000 each was recommended, so that shares stay below a full mall). What you hold may grow past it. Buying and selling each cost 0.5%. The balance run checks ADR 0016's 20% rule with a town that holds all six |
| G4 The titles (2026-12-29) | A: only when earned. Five, each with a goal for the year: City of Weavers (cloth made), City of Farms (what your fields harvested), City of Learning (graduates in the town, and people who can read), Green City (clean air and river, the solar park), City of Trade (what the contracts with the three cities brought in). With none reached it has no title, and the page shows how near each is. (The one passed by the most won until G10) |
| G5 What a title gives (2026-12-29) | A: each helps with what earned it, for the year. Weavers: your cloth sells for 0.5% more. Farms: the trader pays 3% more for your crops. Learning: every family 2 points happier, and more want to move in. Green: people fall ill a little less often, and the hotel gets a tenth more guests. Trade: new contracts pay 0.5% more. First guesses; the balance run sets them |
| G6 What makes a road busy or jammed (2026-12-29) | A: the people whose nearest named road it is, plus 10 for each lorry load a day, for each acre of its length. Busy from 40, a warning only; jammed from 60: lorries cost a quarter more on it and buses make a quarter fewer trips |
| G7 Who pays for an avenue (2026-12-29) | A: as paving today: the town 30% and the district the rest, or the town in full at once. 15,000 an acre, twice the room, twice the upkeep |
| G8 Who gets a dividend (2026-12-29, Sprint 56's review) | A: only shares held since the last season's end. Before it, 10,00,000 bought on a season's last evening and sold before 6:00 earned about 5,000 for nothing |
| G9 A season that ends while you sleep (2026-12-29, Sprint 56's review) | A: what waits for you happens when you next open the game: a company's trouble and its end, a road's jam, as the mall's leases (spec 051 G9). Waiting for "a close you are there for" would have waited for ever for a player who sleeps at midnight |
| G10 Which title, when several are reached (2026-12-29, Sprint 56's review) | A: you choose, on one card a game year. By the most points a medium mill (209% of its goal) was City of Weavers every year |

| G11 How the farms' year is measured (2026-12-30) | A: by what your crops and fruit sold for, not by weight: an acre of potatoes weighs six times an acre of wheat, so 60,000 kg was a potato title |

**Open:** none.
