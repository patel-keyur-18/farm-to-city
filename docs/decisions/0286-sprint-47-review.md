# 0286. Sprint 47 balance pass and independent review

- Date: 2026-12-23
- Status: Accepted (the sprint-end routine, ADR 0025; the open point decided by the owner, 2026-12-23)
- Deciders: Claude; an independent Opus reviewer (high effort, read-only)
- Related: ADRs 0276 to 0285, spec 038 §3.6, spec 043 §3.2 to §3.5

## Balance, 200 seeds

All 16 target and exploit checks of the five stories pass. Hardware store: 21,035 a season in a growing town, 2,041 in a quiet one (payback 59 seasons, inside the spec's 0 to 15,000 but weak). Clinic: 10,650 at 494 served, a loss of 33,750 at 194. Dairy farm: 52,482 (8 cows), 35,462 (8 buffaloes), 2,17,447 (24 cows). Hotel: 53,000, 1,44,200, 2,36,570. Floods 0.30 and recessions 0.32 a year. No money loop.

The Township bot is foreclosed about 11 days after the Township on every seed from 1 to 6 (not only seed 1), while its businesses hold cash it never draws. `main` gives the same six results to the coin: it predates this sprint. Left for the Phase 4A balance.

## Review: no blocker, 7 important and 11 minor, all fixed

- Your build's kiln bricks left the yard twice (the store's leftover share first), so bricks came from nothing.
- The dairy farm's and clinic's books, closing and plan against actual used the mill's lines; 24 plan titles were never read.
- A dairy farm's kept plan was for the first animal listed, not the one chosen.
- A shut day left yesterday's hotel nights on the sheet; a rate set for a moment before 6:00 gave free stars; a clinic fee applied at once.
- The recession also lowered what your own businesses pay, against the owner's "only what you sell falls" (ADR 0278).
- Smaller: people waiting with grain at businesses that grind nothing; `SetBusiness` could break a hotel or clinic; numbers written into words; a money amount through `Fixed`; stale spec, GDD and test names; missing tests for AC-4, AC-5 and tourism's payment and repeal.

Changes of behaviour: hotel linen, water and power are booked as *Power*, as the plan counts them; a clinic's new fee waits in `Business.NextFee` (schema 38); hotel and clinic stars move after the day's takings, not at 6:00.

## The hotel on festival and poll days (the owner, 2026-12-23)

**The hotel stays open**: its guests sleep there whatever the town is doing, so it sells its nights on a festival's day and a poll morning. Amends ADR 0147 and ADR 0250, where only the stalls stayed open; every other business still rests.
