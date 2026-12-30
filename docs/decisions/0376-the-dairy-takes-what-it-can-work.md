# 0376. The dairy takes no more milk than it can work that day

- **Date:** 2026-12-30
- **Status:** Accepted (the owner, 2026-12-30: the rule, then Preview 94)
- **Related:** spec 016 §3.9b, §3.9c, AC-13 (amended); ADR 0080 (the dairy), 0160 (the night shift), 0365 (no milk on a day it won't work); US-359

## Context

The towns made for the phase's builds showed it. A dairy starts with the milk its mix needs, and the mix is what the village shops buy, which grows with the people. Its worker does about 190 L an hour, 1,900 L a day. From about 1,000 to 1,300 people the mix asks for more than that. The rest was bought every morning and went sour, and no page said so.

In a town of about 2,400 people the dairy bought 3,593 L a day, could work 2,364 L and lost about 7.7 lakh a season. A new dairy's plan there showed a loss of 11.35 lakh and never paid back.

## Options

- **A. The dairy takes at most what it can work that day.** The page says so.
- **B. Keep the rule and warn.** The player lowers the milk; the choices are all, half and a quarter, and none fits.

## Decision

**A.**

1. At 6:00 the dairy takes the milk you set, up to a day's work: its worker's rate over its hours, and the night shift's over its eight. A better worker, longer hours or a night shift take more by themselves. What you set is kept, so nothing needs setting again.
2. Your herd's milk past that goes to the co-op, as before.
3. The plan counts a usual worker's day (1,900 L) and says so when the shops would buy more.
4. The *Milk a day* row, the product that falls short and the *Why?* say what is left out and what would make more: only the ways open at that moment.
5. A manager's mis-set day is not foreseen: that day's milk past what he works goes sour, the cost of the mistake (spec 028 §3.2). *Amended by ADR 0378 §6: it takes half the milk that day.*
6. The tea stall is unchanged: its milk is its cups'.

## Consequences

- The 2,400-person town's dairy earns about 2.2 to 2.8 lakh a season, and the one of about 1,360 people 0.6 to 1.1 lakh, with no milk gone sour in 8 days. Smaller towns are unchanged.
- No save change.
- The town's bot now looks after its businesses in the saved towns (`CityOwnerBot`), which is how this came to light.
