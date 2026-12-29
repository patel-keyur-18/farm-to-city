# 0365. A small town's treasury: honest advice; no milk to a dairy on a day of rest

- **Date:** 2026-12-29
- **Status:** Accepted (the owner asked for both fixes)
- **Related:** ADR 0320 (the treasury's first page), 0147 (a festival's day of rest), 0080 (the dairy), 0128 and 0334 (one building for the whole town); specs 016, 021 and 026

The owner sent his town (Township, day 254, 193 residents, from the Release build of 2026-12-27) and asked why its treasury loses money. The file loads and every ledger balances.

## Why the treasury loses

It takes in 1,17,263 a season and owes 1,73,537. The watchman (46,277) and the hall's caretaker (28,923) alone are more than the gap of 56,274. The buildings are priced for a town of several hundred people, and the grants come by the head (about 304 a resident a season). This is the game as designed: services slip gently and nobody leaves.

**What was wrong is the town planner's advice:** "Raise a tax, or give one a smaller budget." The highest taxes bring 21,590 more, and a smaller budget saves nothing while there is cash, since the second pass pays the rest. Now, when the highest taxes and every policy repealed would not close the gap, the planner says so and names what does: more people (with what each brings), a gift until then, and the worker whose wage can be saved (the caretaker first, else the watchman, with crime named). When taxes can close it, the planner says by how much.

## Why his dairy lost 79,499

Nobody works on a festival's day, but the dairy took the morning's milk all the same, and all of it spoiled overnight: 80,022 on day 251 and 72,243 on day 254, two festivals in four days. **Now a dairy (or a food plant) that won't work today takes no milk: the co-op buys it at the same price.** The same holds while a strike or a fire keeps it shut past its hours. A night shift still works, so it still takes milk. A poll morning is unchanged: work starts at 13:00.

On his town, played ahead with the fix, a season without a festival leaves the dairy 92,643 and a season with one 58,905 (the day's work is still lost).

## Why his vegetable stall lost 41,566

No fault. A newcomer's vegetable cart opened on day 248 and took a quarter of the customers, while the stall went on buying for the old number: 54,000 of goods spoiled against about 16,000 a season before. The manager hired on day 251 has cut the buying since. The stall had only just covered its costs for three seasons, because nothing it sells is grown by the farm.
