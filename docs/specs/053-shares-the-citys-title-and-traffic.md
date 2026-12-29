# 053. Shares, the City's title and traffic

- Status: Draft (the gaps of §10 are being closed with the owner, one per message)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Wealth (investments), Town identity, Roads and transport, Era progression (City)
- Related ADRs: 0341 (§8 shares, §10 the title, §11 traffic), 0231 (traffic moved to 4B), 0342 (about 2,500 people), 0238 (the six roads), 0241 (the bus company), 0101 (the savings deposit), 0279 (recessions and floods)
- Depends on specs: 019 (the savings deposit, the hub), 026 (reputation), 039 (roads, trucks, buses), 040 (bonds), 043 (recession, flood), 049 (the `city` era), 052 (contracts and trust)
- Stories: US-328 (traffic, 5, S57, Should), US-357 (shares, 5, S58, Should), US-165 (the City's title, 3, S58, Should)

## 1. Goal

Your spare money can work outside the valley, your City gets a name for what it really does, and its roads show how full it has become.

**Lessons:** a share can fall as well as rise, so nobody puts everything in one; a place becomes known for what it does well; a road is used by everybody and slowed by everybody.

## 2. Scope

**In:** six made-up companies, one price a day, dividends; one title a year with one small bonus; the six named roads clear, busy or jammed, more buses and avenues.

**Out:** real companies; shares in your own businesses on the market; borrowing to buy shares; selling what you don't own; districts; traffic lights, one-way roads, parking; traffic on lanes without a name.

## 3. Rules and formulas

### 3.1 What the plan already fixed (ADR 0341)

| Shares | The title | Traffic |
| --- | --- | --- |
| About six made-up regional companies; a price once a day; a dividend each season from some | Read at the end of each year from what the town really did | Each of the six named roads is clear, busy or jammed by the people and businesses along it |
| Prices follow the game's own events, each with a *Why?* | One title under the town's name; it can change | A jam costs trucks more and slows buses |
| Never bought with borrowed money | One small bonus | More buses, or widening the road to an avenue, clears it |
| On average a little better than the savings deposit (1.5% a season), and no money loop | A *Why?* says what earned it and how near the next is | One word and one reason on the road's sheet; never a sudden change, never while you're away |

### 3.2 Measured before the questions (2026-12-29)

People whose nearest named road is this one, in two test towns, for each acre of the road:

| Road | Acres | 1,100 people | 2,350 people |
| --- | --- | --- | --- |
| Main road | 34 | 13 | 44 |
| Village lane | 8 | 58 | 41 |
| Farm road | 3 | 31 | 44 |
| West road | 8 | 0 | 28 |
| East road | 6 | 16 | 11 |
| Estate road | 6 | 0 | 12 |

*The rest of §3 to §9 is written as the gaps close.*

## 10. Gaps

| Gap | Decision |
| --- | --- |
| G1 Can a company fail? (2026-12-29) | A: yes, rarely. A season before, the game says it is in trouble and its price falls by about half; if it still fails, about a tenth of what was put in comes back. Never while you are away |
| G2 Are the companies alike? (2026-12-29) | A: two safe (salt and soap, electricity; a dividend every season), two in the middle (food, lorries), two risky (cement, computers; no dividend, and only these can fail). Each lives from something different; its price moves the day the news comes |
| G3 Buying while you owe money (2026-12-29) | A: only with the cash you have beyond what you owe on your own loans (a business's loan doesn't count), said in one line on the buying page. A new loan later leaves the shares you hold; you buy no more until cash is above what you owe. A loan past its last notice may take the shares' value as it takes the savings deposit (ADR 0331) |
| G3b How much you may hold (2026-12-29) | B: up to 5,00,000 in each company by what you paid, 30,00,000 in all, at first-year prices (about 80,000 a season on average with all six full; 2,00,000 each was recommended, so that shares stay below a full mall). What you hold may grow past it. Buying and selling each cost 0.5%. The balance run checks ADR 0016's 20% rule with a town that holds all six |
| G4 The titles (2026-12-29) | A: only when earned. Five, each with a goal for the year: City of Weavers (cloth made), City of Farms (what your fields harvested), City of Learning (graduates in the town, and people who can read), Green City (clean air and river, the solar park), City of Trade (what the contracts with the three cities brought in). The town gets the one it passed by the most; with none reached it has no title, and the page shows how near each is |
| G5 What a title gives (2026-12-29) | A: each helps with what earned it, for the year. Weavers: your cloth sells for 0.5% more. Farms: the trader pays 3% more for your crops. Learning: every family 2 points happier, and more want to move in. Green: people fall ill a little less often, and the hotel gets a tenth more guests. Trade: new contracts pay 0.5% more. First guesses; the balance run sets them |
| G6 What makes a road busy or jammed (2026-12-29) | A: the people whose nearest named road it is, plus 10 for each lorry load a day, for each acre of its length. Busy from 40, a warning only; jammed from 60: lorries cost a quarter more on it and buses make a quarter fewer trips |
| G7 An avenue: price, who pays, how long | |
