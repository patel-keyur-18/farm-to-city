# 0371. US-357 shares as built

- **Date:** 2026-12-30
- **Status:** Accepted; the owner approved Preview 91 with the names, and the build (2026-12-30)
- **Related:** ADR 0341 (§8), 0331 (what a lender takes, and in what order), 0101 (the savings deposit), 0364 (what waits for you happens when you next open the game), 0340 (pictures); spec 053 §3.1 to §3.3

## Decided by the owner on Preview 91

1. **The pages:** a Shares button on *Your wealth* (four buttons, two by two), the six companies in three kinds, a company's page, buying and selling by set amounts, a company in trouble.
2. **The names.** Checked online before the code. *Chakra Lorries* became **Chalta Pahiya Lorries**: real transport firms trade as Chakra. The spare names are **Thos Buniyad Cement** and **Ankganit Computers**.

## As built

1. **Growth is tuned a company at a time** so that spec §3.1's table holds with the town's own floods and recessions: lorries 2.9% a season (was 1.6%), cement 5.2% and computers 4.3% (were 3.9%). They live with more bad news than the first figures allowed for. The table itself did not change, and each company's page says its row.
2. **A price in trouble stands still** until the company fails or recovers. If it went on moving, buying it on a low day or selling on a high one would beat the odds; now selling, holding and buying all come to the same on average.
3. **News comes after the day's own step,** in the step it is told, and one message names every company of yours that it moved. *Why?* splits a day into the news and ordinary buying and selling.
4. **What you paid includes the fee,** and counts against a company's limit (5,00,000 at first-year prices, in whole thousands). Selling a part takes its part of what you paid.
5. **A lender sells shares** after your cash and savings, company after company, only as many as cover what is overdue.
6. **Trouble and its end never come while you are away,** so no phone note can tell of them as they happen. The note comes at the season's end instead, for a company you hold: *it fails or recovers when you next open the game*.
7. **The bell** has a company in trouble that you hold until it ends, a failure until another company takes its place, a recovery and a new company for a day. (For a day at the least: it lands at a season's end, at midnight, and stays past the next 6:00.)
10. **Seldom heard news** (Sprint 58's review): a drought and a heatwave need crops of *yours* standing in dry fields, so a City founder who waters or plants orchards hardly ever meets them. In 480 days of the test towns, and six years each of two played Cities, Foods had no drought and Power one heatwave. Their year on the page holds all the same, as it comes from the ordinary days and the dividend.
11. **A flood moves the lorries at its warning,** two days before the water, so the words say *a flood is feared*.
8. **In the books:** shares held (account 1040) at what you paid, dividends (4420) as other income and passive income; net worth counts them at the day's price. Two Codex cards, the 45th and 46th.
9. **Save schema 47,** `schema47-city.ftc`. An older City opens the market within the hour, every company at 100 coins.

## Measured (`GateTests.ShareTargets`, 900 game years in running towns, prices held still)

| 1,00,000 coins for a year | Usually | One year of ten | Another one of ten |
| --- | --- | --- | --- |
| Safe (two) | 1,08,400 | 97,800 | 1,20,600 |
| Middle (two) | 1,09,400 | 89,000 | 1,35,300 |
| Risky (two) | 1,11,600 | 71,800 | 1,64,900 |
| All six | 1,11,100 | 98,800 | 1,25,600 |

- **No trick beats holding.** A year of all six gives 11.7% on average. Buying after each fall and selling at the close gives 0.1%; stepping out of the lorries for each Monsoon gives 7.8%, keeping them 11.1%.
- ADR 0016's 20% rule with a town that holds all six is US-358's (the City's bots).
- Pictures: nine icons, 0.8 computed MB; **Phase 4B has used about 92 of its 240 MB**.
- Rendering: nothing is drawn on the map. The readings flag 20 to 35% more triangles than US-328's because these were taken at 11:00, with everyone out, and those in the evening.
