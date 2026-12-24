# 0307. Sprint 50 plan: the Coulds cut, ADR 0306's flags accepted, the Township bot's borrowing fixed

- Date: 2026-12-24
- Status: Accepted (owner)
- Related: ADR 0226 §15, ADR 0306, spec 043 §3.9 to §3.11

## Context

Sprint 50 held 23 points: US-331 and US-332 (Must) and three Coulds. The Town bot, which builds on the Township bot, was foreclosed once on each of seeds 1 to 3, so it would have handed the owner a playtest town with a foreclosure in it.

## Decision

1. **Order:** the Development build (every open *Device only* row of Sprints 42 to 49), then US-331, then US-332.
2. **The Coulds are cut:** US-333 (tractor hire, a cold store), US-334 (sharecropping, breed improvement) and US-335 (provident fund, town-wide strikes) go back to the backlog, unscheduled. Spec 043 §3.9 to §3.11 stay approved and unbuilt. The playtest gate needs none of them, and each would move balance with ADR 0016's rule at 1.179 of 1.2.
3. **ADR 0306's flags are accepted.** US-331 adds one scripted machine-owner check, because no archetype bot owns a machine.
4. **The Township bot's borrowing is fixed** as US-331's first task (the balance tool only). The Township's and the Town's pace are measured again after it.

## Consequences

Sprint 50 is 8 points. Spec 043 AC-12 to AC-15 have no tests until their stories are built, and AC-17's parts for insemination, shares and a strike settled wait with them.

## The borrowing fix, measured (24 seeds)

The co-op's loan is now held so that a season's payments stay within half the last season's net result. Foreclosures went from one in each of seeds 1 to 3 to none in 24 (`GateTests.TownBotKeepsItsLand`). A looser cap forecloses again: 3 of 24 at three quarters, 11 of 24 at the whole result.

Median days, old bot to fixed bot: Township, competent 101 to 125 (ADR 0120's 101 came partly from borrowing that ended in foreclosure); Town, competent 256 to 246; both savers unchanged (135 and 257); Village unchanged (41). The Township's target is set at about day 125 (ADR 0308).
