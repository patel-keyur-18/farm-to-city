# 0228. Money never enters `Fixed`

- Status: Accepted (US-298, Sprint 40; ADR 0226 §7 and G7)
- Date: 2026-12-09
- Deciders: Claude, with the owner's plan approval (ADR 0226)
- Related: ADR 0226 §7 (the story), ADR 0132 (hot paths), ADR 0139 and 0140 (the first `Fixed` exceptions that skipped a pass)
- GDD sections: Roadmap (Phase 4A), the engineering rules in `CLAUDE.md` (money is `long`)

## Context

`Fixed` is Q31.32: it holds about ±2.147 × 10⁹. Money is a `long` in 1/100 coin, so a `Fixed` that carries a coin amount overflows at **21,474,836 coins (about 2 crore)**. Up to Phase 3 no town was that rich. A Town or City is: a net worth of 50 crore, a 20,000-person treasury and a crore bond are all in range of Phase 4. An `OverflowException` in one system's pass is caught by the app (ADR 0143) and that system **skips its pass for good** (ADR 0139's lesson), so a rich town would quietly stop working.

## The audit

All 535 places in `sim/` that build a `Fixed` from an integer (`FromInt`, `FromRatio`) or scale one by a ratio (`MulRatio`) were read, and every other way into `Fixed` (`FromRaw` is only the RNG's and the price index's; `FromDecimal` and `Parse` are the content loader's). Each one is one of five kinds:

| Kind | Sites | Verdict |
| --- | --- | --- |
| **A. A coin amount × a rate, the result a `Fixed`** | `Hub.Band` (twice: the risky and the comfortable line), `AdvisorViews.Holds` (the *debt* and *overdraft* notes), `KhataRules.ShopsAtClose` (`LastGain`), `TreasuryRules.MaxBudget` (a department's cap, `FromInt(needs)`) | **Fixed**: `Money.MulRate(amount, rate)`, a `long` all the way |
| **B. A coin amount in a `Fixed` that content bounds** | a diet plan's cost × the price index (`FounderRules.AllowanceRate`), a cold-store rent per kg, every price per kg or per litre (`Price[g]`, `MilkPrice`, `UnitCost`), `Fixed.FromInt(50)` skills | Left: the value is a content constant (hundreds of coins, not a total) and never grows with wealth |
| **C. A ratio of two coin amounts** | `TreasuryState.Funding`, `CohortRules` kept share, `ExitViews`, `OwnerViews`, `CodexViews`, `GrowthViews`, `WhyView.Business` | Left: `FromRatio` divides in 128 bits, so a numerator of any size is safe; the *result* is a share near 1 |
| **D. A quantity or a count** (grams, litres, people, seconds, points) | the rest | Left, measured: the biggest is a day's grams of grain or milk for the town; 20,000 people is about 10⁷, 200 times under the limit. 4B re-reads this when its sizes are set |
| **E. Already wide** | `Money.MulRate`, `Money.Value`, `Money.QuantityFor`, `MarketRules.Indexed` (all `BigInteger`) | Left |

`AdvisorWatch.Holds` named in the story is `AdvisorViews.Holds`.

## Decision

1. **Money never enters `Fixed`.** A coin amount stays a `long`. A coin amount times a rate is `Money.MulRate(amount, rate)`, a `long`, rounded to the nearest with ties away from zero, exactly as the `MulRatio(...).RoundToLong()` it replaces; so every result below the old limit is bit-identical and no golden replay moves.
2. **`Money.MulRate`, not a new `Wide` helper.** The story named the 128-bit helpers. `Money.MulRate` already multiplies in `BigInteger` (wider than 128 bits), is the helper the other 200 coin-times-rate sites use, and rounds the same way, so a second helper would only repeat it. `Wide` stays the engine inside `Fixed`. The sites are close-time and sheet-read code, not a hot loop (ADR 0132).
3. **No widening of `Fixed`** (ADR 0226 G7 option B, refused).
4. **A guard for the future:** `RichTownTests` runs a town of net worth 50 crore, 20,000 residents and a crore bond for four game years, and reads what the sheets read (the hub's band, every department's cap). The stress is in the balances and `BudgetAtCrore`: the City's daily flows stay under the old limit, so a new coin amount in a small flow would not fail it. The check on review: a `FromInt` or `FromRatio` whose argument is money is a defect.

## Tests (each fails on the old code)

| Test | Project | Covers |
| --- | --- | --- |
| `RichTownTests.TheTownIsRich`, `NoSystemFailed` (AC-a) | Core | the scenario is as rich as claimed; four game years, no `SystemFailed`, the hub's band and every cap read |
| `RichTownTests.LedgerExact` (AC-b) | Core | yours, the treasury's and every business's books reconcile to the coin |
| `RichTownTests.BudgetAtCrore` | Core | a department needing 3 crore: its cap is exactly 1.2 × its needs (`FromInt` threw) |
| `HubTests.BandAtCrore` (AC-d) | Core | the three debt bands at 5 crore (`Fixed result out of range`) |
| `KhataTests.GainAtCrore` | Core | the season's khata gain on 5 crore of credit |
| `AdvisorTests.HoldsAtCrore` (AC-d) | View | the *debt* note at 5 crore of assets |
| `ReplayTests` (AC-c) | Core | the golden replays 001, 003, 004 and 005 still match their pinned hashes |

## Consequences

- A rich town or a City treasury never skips a system's pass through a `Fixed` overflow.
- The golden replays, and every saved town, are bit-identical.
- Quantities (kind D) are bounded by population, not by wealth; spec 042 (the food plant) and 4B's City sizes re-read the figure when they add per-person goods.
