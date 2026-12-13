# 0239. Sprint 42 independent review

- Status: Accepted
- Date: 2026-12-13
- Deciders: Claude (the review's fixes); the owner decides the flagged spec points
- Related: ADR 0236, 0237, 0238; specs 038, 039, 042, 043; CLAUDE.md (independent sprint review)

## Context

The sprint's stories (US-304 mill, US-305 firm, US-306 roads) and specs 042 and 043 were approved. An independent reviewer (Opus 5.5, high effort, read-only) read the whole sprint against `sprints.md`: 8 important findings and about 25 minor ones.

## Fixed

- **Sales record bug:** the rice and oil mill booked everything it paid you for as paddy; each grain is now booked under its own good (`MillTests.YourSalesByGood`, red first).
- **AC-7 (*Fix the road*) had no test:** `RoadWayTests.Petitioned`. `NothingLost` strengthened (the trader factor is exactly 1 and the transport cost today's before the link road); `Effects` checks the land value's "surface" part for each condition. `PaddyTests.NeitherEatsNothing` for spec 038 AC-3.
- **Views:** a track, sanctioning or building road's *Why?* names its state (was always "Paved"); a road being resurfaced says so (was "Not needed"); `CanPave` and `CanRepair` no longer change state (the command mends first).
- **Numbers into content:** `petitionReach` (`roads.json`) and `usualBuildersPercent` (`businesses.json`).
- **Gate bands** for the mill tightened to spec 038 §3.3 (40–80k, 1,30–1,90k, 2,50–3,20k; payback 5–12). `GateTests.Roads` runs 16 seeds and spec 039 AC-13 now says so.
- **Fixture:** `schema33-employers.ftc` (firm, a house waiting for a family, a worn lane). A schema 32 fixture cannot be written once 33 exists.
- **Specs and docs:** AC rows name the real tests (038, 039); preview numbers renumbered (039's trucks and bus are 26 and 27); stale status lines, cross-references and sums (specs 014, 023, 042, 043; ADR 0237, 0238); the device checklist's wrong rows (mill grain, the For sale sign, who pays, the road names, where the list is, away row) corrected and Build to sell, mill settings and *Fix the road* rows added.
- Code nits: a ternary with equal arms, a doc comment on the wrong method.

## Not changed (flagged to the owner)

Spec 043 §3.4, §3.5, §3.9 and spec 042 §3.1 set targets their own numbers cannot reach (a hotel night and a litre of milk are not rescaled to the four-day season; a tractor at 550 an acre against ADR 0137's 80 and its 8-acre cap; a cold store's keeper and power against its saving; a food plant ten times its target; contract grain and milk order unspecified; scholarships for the old village's cohort, which has no citizens). They change formulas and need the owner's word: the coding of those stories waits for it. `LetToSell` stays an Everyday command (the owner approved the card at Preview 12).

## Consequences

Sprint 42's tests: Sim.Core 1,179 (Balance included, before the fixes) and 1,097 without Balance after them, Sim.View 607, Game.Services 9, all passing; the changed gates (`GateTests.Roads`, `FirmTargets`, `MillTargets`) re-run.
