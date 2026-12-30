# 0378. A manager sets the whole day, in every business, by your goal

- **Date:** 2026-12-30
- **Status:** Accepted (the owner, 2026-12-30: the goal steers the choices; Preview 95 with its rules)
- **Related:** spec 028 §3.2, §4, AC-6, AC-7 (amended); spec 043 §3.6 (the general manager); ADR 0157 and 0164 (managers), 0329, 0376 §5 (amended); US-363

## Context

A manager set a shop's price, quality and stock, and the flour mill's fee. A bakery's or dairy's mix, its hours and its milk stayed as the player last left them, and most larger businesses got nothing at all. In a town of about 2,400 people a bakery still making what it made for 500 left 1,71,518 coins a season, and 5,38,004 with its mix set for the town as it was.

The goal you gave, *Profit* or *Growth*, only judged the manager at the season's end.

Measuring it also showed that a growth-chaser put out two days of every vegetable, and what doesn't keep went to waste: at the usual price, a stall in a town of about 1,250 people went from 79,118 a season to a loss of 60,965.

## Options

- **A. The goal steers what the manager does.** Profit picks what leaves the most money, Growth what sells the most without a loss.
- **B. The goal only judges.** Every manager aims at profit.

## Decision

**A**, the same way in every business that can have a manager.

1. **When.** At 6:00 each morning, before the milk comes in, the stalls fill and the makers start. A new goal counts from the next morning.
2. **What.** Every daily choice the business has:

| Business | What is set |
| --- | --- |
| Shops | The hours customers come (8:00 to 20:00), the price, the quality by style, what is put out, the tea stall's milk, the sweet shop's batches, a restaurant's dishes, buying what your own farm and businesses don't bring |
| Bakery, dairy | The amounts, the hours, the milk |
| Flour mill | The fee, the hours, buying wheat |
| Brick kiln | The hours |
| Rice and oil mill | The split, the fee, buying only while it pays |
| Food plant, textile mill | Which lines run |
| Hotel, tuition centre, hardware store | The rate, the fee, the price level |
| IT firm | The desks on projects |
| Construction firm, dairy farm, export house | Nothing: their work comes by itself |

3. **How much.** What the town buys that day, as far as one person's work goes, the best first for the goal. The business stays open to 20:00 when there is more to do and the evening pays for its overtime and light. Goods that keep (they lose at most 10% a day) are put out for two days, the rest for one.
4. **Profit** takes the choice that leaves the most money. **Growth** takes the larger sales, but gives up no more profit for them than they add. Neither makes or sells a thing that would lose money.
5. **Style limits the price:** within 5% of where the style starts. A cost-cutter 0.95 to 1.05 of the usual price at standard quality, a growth-chaser 0.90 to 1.00, quality-first 1.00 to 1.10 at good quality. Where a price comes in fixed steps, a growth-chaser takes none above the usual, quality-first none below, and a cost-cutter any.
6. **Skill** is as before: a day set wrong makes or sells half. On such a day a dairy takes half the milk too (ADR 0376 §5 let it go sour).
7. **What stays yours:** money in and out, how much of your own harvest a business may use, size, contracts, selling, hiring. A mill keeps part of its day for your own grain and for a city's contract.
8. **The general manager** sets the days of the group's businesses the same way, by the goal you gave.
9. **On screen.** The rows a manager sets stand together under *The day*, lose their buttons and say who sets them and why. The goal says what it makes the manager do. The season's report compares the season's end with its start and gives a reason for each.

## Consequences

- Measured in the test City of about 2,400 people (the first full season, against the same business with a hired worker and its settings as they were): bakery 5,99,800 against 5,38,004; dairy 3,05,127 against 2,75,047, a day set wrong included; flour mill 1,80,892 against 1,03,844; kirana 7,71,867 on *Profit* and 6,09,952 on *Growth*, with sales of 58,18,235 and 61,37,854.
- For the makers and the mills, the two goals often choose the same. The goal shows most in a shop's price.
- A manager costs more than a hired worker where nothing is left to improve: a well-set textile mill left 29,66,489 hired and 27,18,341 managed, because of the tenth of the profit. That is ADR 0164's pay, unchanged.
- `GateTests.Managed` (12 seeds, 60 seasons, every manager on *Profit*): managed towns end at 1.156 to 1.173 times the net worth of hired ones, inside ADR 0164's band (1.00 to 1.25).
- Days of inputs bought ahead are gone: a maker buys what the day needs, at the same price.
- Save schema 48: what the day was at the season's start and end, for the report. An older town's managers set the whole day from the next morning, and such a town becomes its own replay base.
- The game's rules for each choice are in `ManagerChoices`; `managers.json` gains `priceSpan`, `keepDays` and `keepsBelow`, and a style loses `stockDays`.
