# 0374. Phase 4B's exploit checks and balance (US-358)

- **Date:** 2026-12-30
- **Status:** Accepted for the rules and goals the owner decided; the 1,000-town run is being read (§Measured)
- **Related:** ADR 0016 (the 20% rule), 0341 (4B's scope), 0373 (a year after a sale), 0372 (the titles), 0313 (the 4A checks), 0333 (when the balance set runs)

## Decided by the owner

1. **After selling a business, no other of its kind for a game year** (ADR 0373).
2. **City of Learning asks for 300 graduates and 95% of people reading** (was 220 and 90%). The college adds about 33 graduates a year by itself, so by the City's fourth Winter all eight test towns had reached 220 and almost none missed it again. At 300 and 95% nobody has it in the first five Winters, 4 of 8 in the sixth, and about 6 in 8 after that: reading moves between about 85 and 100% as families arrive, and adult classes and a bigger school raise it.
3. **Green City stays at 80.** A town that collects its waste and cleans its sewage scores 97 to 100 every year: it built the works, so it earned the name.

## How it is checked

1. **`CityOwnerBot`** (`tools/Tools.Balancer/CityWays.cs`): the City bot goes on as an owner. The town is played once to the day it becomes a City; from there the same founder goes each way in turn (a mill, a mall, an IT firm, an export house with its mill, shares, a clean town, orchards, all five of the first, or nothing new), so the ways differ in nothing but what he does with his money.
2. **`CityWaysTests.WaysAndTitles`**, two game years on: the best way at most 20% over the worst, everything at once at most 20% over the best single way, prices off their rails, nobody below nothing, at most one road jammed. Titles: who goes for one mostly has it, who goes for none has none, about half of the towns hold one, none more than half of those.
3. **Tricks over time** (`TricksPayNoBetterThanPlayingStraight`, `ResellingPaysNoBetterThanKeeping`): out of the risky shares whenever a season ends, contracts ended after a season, businesses sold and founded again.
4. **At one instant** (`GateTests.City4bZeroTime`): 20 runs of 600 random commands in real Cities, every title held in turn, mixed with trading, founding, selling and 4A's commands. Never a gain, nor by any of 4B's own 17 money commands alone; all 17 are reached.
5. **1,000 towns are five batches of 200** (`gh workflow run balance.yml --ref <branch> -f seeds=200 -f batches=5`). Each batch plays the next 200 seeds (`FTC_FIRST`) and must pass by itself, so no test had to change. ADR 0016's older rule is about the median over all 1,000 towns, so its job always plays them all at once, in the weekly run too: 200 at a time it reads 1.187 to 1.204, and one batch in five would fail a rule that holds. **Over all 1,000: 1.195 of 1.20** (run 52702104146). The longest job of a batch takes about 2½ hours of the 350 minutes allowed.

## Found

1. Selling and founding again: 1.36 of keeping, now about 1.11 (ADR 0373).
2. **The Town bot stopped looking after its shops and crews once it had the Town.** The City bots do; it made them twice as rich by the City's day (about 320 lakh in first-year coins, not 128). `CityBot`, which measures how a town grows, is unchanged.
3. **ADR 0016's older rule stands at 1.195 of 1.20** because the buffaloes give 8.5 litres since Sprint 51 (ADR 0318). Measured merge by merge on the same 100 seeds: 1.165, then 1.179; nothing between then and Sprint 55 moved it, Sprint 56 by 0.001. Nothing is changed.

## Measured (small samples; the full run follows)

- Ways after two game years, on 4 to 8 towns at a time: 1.05 to 1.11 from best to worst; everything at once 1.07 to 1.11 over the best.
- Tricks: out of the risky shares at every season's end 1.00 of playing straight, contracts 0.95.
- Titles in the second City year: weavers, trade, green and farms each go to the founder who goes for them in most towns; a founder who does nothing special has none.
