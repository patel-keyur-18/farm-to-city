# 0318. Buffaloes worth choosing

- Date: 2026-12-25
- Status: Accepted (owner)
- Related: ADR 0056, ADR 0060 (the animals), ADR 0280 (the dairy farm), spec 012 §3.2 and spec 043 §3.5 (amended)

## Context

On a dairy farm a buffalo cost more than a cow (1,00,000 against 75,000) and left less a season (about 10,300 against 11,300), at every size. It was never the right choice (Sprint 51, finding E1).

## Options

- **A. A buffalo gives 8.5 litres a real day instead of 8** (recommended).
- B. Keep the numbers and say on the screen that cows earn more.

## Decision

1. Option A: `milkPerDay` 8.5. It holds for the player's own shed too, about 6% more milk from each buffalo.
2. The dairy farm's plan and the profit on its buying screen are an **average season of the year**, not the season it happens to be. A cow gives 15% less in Summer: read in one season, a shed of 8 cows showed about 48,500 for three seasons and 11,400 in the fourth, and hid that buffaloes earn more over a year. The *Why?* says so.

## Consequences

At starting prices, hired herdsman, an average season:

| | Cost | Profit a season | Pays back in |
| --- | --- | --- | --- |
| 8 cows | 7,00,000 | about 39,000 | 18 seasons |
| 8 buffaloes | 9,00,000 | about 46,000 | 20 seasons |
| 24 cows | 21,00,000 | about 1,78,000 | 12 seasons |
| 24 buffaloes | 27,00,000 | about 1,98,000 | 14 seasons |

- Held by `DairyFarmTests.CowsOrBuffaloesIsAChoice`, in every season and at every size.
- The balance set is run at 200 seeds on GitHub (ADR 0307) before this is called done.
