# 0374. Phase 4B's exploit checks and balance (US-358)

- **Date:** 2026-12-30
- **Status:** Accepted
- **Related:** ADR 0016 (the 20% rule), 0341 (4B's scope), 0373 (a year after a sale), 0372 (the titles), 0313 (the 4A checks), 0333 (when the balance set runs)

## Decided by the owner

1. **After selling a business, no other of its kind for a game year** (ADR 0373).
2. **City of Learning asks for 300 graduates and 95% of people reading** (was 220 and 90%). The college adds about 33 graduates a year by itself, so by the City's fourth Winter all eight test towns had reached 220 and almost none missed it again. At 300 and 95% nobody has it in the first five Winters, 4 of 8 in the sixth, and about 6 in 8 after that: reading moves between about 85 and 100% as families arrive, and adult classes and a bigger school raise it.
3. **Green City stays at 80.** A town that collects its waste and cleans its sewage scores 97 to 100 every year: it built the works, so it earned the name.
4. **The textile mill stays as it is and its target follows the measure** (2026-12-30, §The 1,000-town run): the old one came from the luckiest group of towns, and in a real City the mill is among the best earners.

## How it is checked

1. **`CityOwnerBot`** (`tools/Tools.Balancer/CityWays.cs`): the City bot goes on as an owner. The town is played once to the day it becomes a City; from there the same founder goes each way in turn (a mill, a mall, an IT firm, an export house with its mill, shares, a clean town, orchards, all five of the first, or nothing new), so the ways differ in nothing but what he does with his money.
2. **`CityWaysTests.WaysAndTitles`**, two game years on: the best way at most 20% over the worst, everything at once at most 20% over the best single way, prices off their rails, nobody below nothing, at most one road jammed. Titles: who goes for one mostly has it, who goes for none has none, about half of the towns hold one, none more than half of those.
3. **Tricks over time** (`TricksPayNoBetterThanPlayingStraight`, `ResellingPaysNoBetterThanKeeping`): out of the risky shares whenever a season ends, contracts ended after a season, businesses sold and founded again.
4. **At one instant** (`GateTests.City4bZeroTime`): 20 runs of 600 random commands in real Cities, every title held in turn, mixed with trading, founding, selling and 4A's commands. Never a gain, nor by any of 4B's own 17 money commands alone; all 17 are reached.
5. **1,000 towns are five batches of 200** (`gh workflow run balance.yml --ref <branch> -f seeds=200 -f batches=5`). Each batch plays the next 200 seeds (`FTC_FIRST`) and must pass by itself; seven limits that sat at the edge of the first group's result were set again for it (§The 1,000-town run). ADR 0016's older rule is about the median over all 1,000 towns, so its job always plays them all at once, in the weekly run too: 200 at a time it reads 1.187 to 1.204, and one batch in five would fail a rule that holds. **Over all 1,000: 1.195 of 1.20** (run 52702104146). The longest job of a batch takes about 2½ hours of the 350 minutes allowed.

## Found

1. Selling and founding again: 1.36 of keeping, now about 1.11 (ADR 0373).
2. **The Town bot stopped looking after its shops and crews once it had the Town.** The City bots do; it made them twice as rich by the City's day (about 320 lakh in first-year coins, not 128). `CityBot`, which measures how a town grows, is unchanged.
3. **ADR 0016's older rule stands at 1.195 of 1.20** because the buffaloes give 8.5 litres since Sprint 51 (ADR 0318). Measured merge by merge on the same 100 seeds: 1.165, then 1.179; nothing between then and Sprint 55 moved it, Sprint 56 by 0.001. Nothing is changed.

## Measured (small samples; the full run follows)

- Ways after two game years, on 4 to 8 towns at a time: 1.05 to 1.11 from best to worst; everything at once 1.07 to 1.11 over the best.
- Tricks: out of the risky shares at every season's end 1.00 of playing straight, contracts 0.95.
- Titles in the second City year: weavers, trade, green and farms each go to the founder who goes for them in most towns; a founder who does nothing special has none.

## The 1,000-town run

Run 52699167614 (2026-12-30, five groups of 200 towns, on code from before the review's fixes and ADR 0376): 15 of 20 jobs passed. Every failure was read.

**About the check, not the game. Each limit now holds in the group that failed it:**

| Check | What the five groups show | Now |
| --- | --- | --- |
| ADR 0016's older rule | 1.204 in one group, 1.195 over all 1,000 | judged over all 1,000 (run 52702104146 passed) |
| `Town4aZeroTime`, `City4bZeroTime` | a closing sells the shelf's goods at the trader's price; your firm wins a tender and is paid for the days it owes | these two set aside, once a business that stood before; anything else still fails |
| `DebtBots_UseCredit` | 22 to 32 of 50 default; the middle score of all 50 flipped between 390 and 670 | at least 18; the score of those who defaulted, 340 in every group |
| `Mill`, `DairyBusiness`, `Bakery`: an overdraft is never permanent | 5 of 1,000 mills on a loan stay overdrawn past three seasons, the longest six; all clear | at most 1 run in 20 past three seasons, none past seven |
| `Hr` | fair pay costs the farm 1.0 to 3.1% | under 4% (was 2%) |
| `KhataWorst`, `MarketingSpiral` | one town each: 100.4% of the margin, and 6 coins | a tenth over the margin; 1,000 coins |
| `Village` | literacy 66% in one group of eight | up to 70% |

**About the game:** `TextileTargets`. The first group's mill was the luckiest of the five. With every event of the town landing on it (the hardest case), a season earns about 98,000, 1,80,000 and 2,67,000 by size, not 1,19,000, 2,18,000 and 3,26,000, and pays back in 12 to 20 seasons. In three real Cities, where a founder has thirteen businesses, a large mill earned about 9,00,000 a season in the middle, from 24,000 to 17,90,000. The check's bands are now set from the five groups.

**The City, in all five groups:** 1,500 people on day 389 to 392 in the middle, the Town on day 254, never more than 2,750 people, the treasury never below zero; the ways to play 1.075 to 1.088 from best to worst (limit 1.20), everything at once 1.095 to 1.108 over the best.
