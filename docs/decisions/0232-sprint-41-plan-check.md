# 0232. Sprint 41 plan check: the town era from US-302, a parcel in the plan as a whole, the move-out penalty, no shop-house yet, the estate's pictures, the let shop's rent

- Status: Accepted (the owner, 2026-12-11: six gaps decided one at a time, all option A)
- Date: 2026-12-11
- Deciders: Keyur Patel
- Amends: spec 036 (§3.2, §3.3, §3.5, §4, §5, §6, §8, §12), spec 037 (§3.1, §3.3, §3.4, §3.5, §4, §6, §8, §9, §10)
- Related: ADR 0114 (the Township reached by the developer panel first), 0122 (builders), 0131 (pucca upgrades), 0226, 0229 (the ring and its stand-ins), 0230 (the art budget)
- Stories: US-302, US-303, US-324, US-104, US-310

## Context

Before any Sprint 41 code, the plan was checked against specs 036 and 037, the feature files and the code on `main` after PR #54. Several things were unachievable, undefined or missing.

## Decisions

1. **The `town` era exists from US-302**, reached only by the developer panel's *Next era* until US-104 builds the gate in Sprint 46 (as ADR 0114 did for the Township). Without it the estate (US-302) could not be reached or Editor-tested.
2. **A parcel is in the town plan as a whole.** The first plan takes every parcel with any acre holding a home or business, or touching one; *Widen the town plan* adds a whole parcel touching the plan. Measured on the village alone, road-fronting for-sale land is 23 acres this way and 9 acres if every acre had to be inside (before the water check).
3. **The move-out penalty is 0.10 of Belonging** (a need from 0 to 1, a fifth of happiness: about 2 points) for that season. Spec 037's "−2" was on no scale the game has.
4. **No shop-house in US-303.** It builds *Four flats* and *One family*; the save reserves the shop-house's value; its choice, `NotRoadFront` and its conversions come with US-324 (Sprint 48).
5. **The estate's wall, gate and plot signs are US-302's**, previewed first, within spec 036's art budget. US-302 is re-pointed from 8 to 10; Sprint 41 is 23 points. The bus stand's and truck stop's pictures stay spec 039's.
6. **A let shop pays 8,250 a season** (was 5,500). The shop takes the space of two ground flats, which already pay 5,500, so letting it would never have paid. With 8,250 a shop-house lets for 14,190 (5.9% on 2,40,000; an upgrade pays back in about 15 seasons, inside spec 037's 15–25).

7. **The inherited acres never change use** (asked while building US-302). Spec 024's rule stands under spec 036: from the Township a new shop or home goes on bought land (a shop also on the square's pitches); the flour mill still stands on farmland. A use is per parcel, so converting would flip up to 4 family acres at once.

## Smaller corrections made with them

- The ready-plot test (spec 036 AC-8) names kinds that don't exist yet: US-302 tests the needs table and founds only the brick kiln; the rice and oil mill's part closes with US-304 (S42), the truck depot's with US-161 (S43).
- The "not the chair" refusal (spec 036 AC-11) cannot happen before elections: it is US-310's (S44).
- Builders' permit fee is **2% of the land's price, once a parcel**, as the code has it (spec 036 §3.3 said "on each home").
- The upgrade's income check tests **the rent the staying family would pay** (a flat's), not the whole pucca house's 7,000.
- Parcels already zoned residential join the first town plan.
- A parcel may change use when whatever stands on it belongs to the new use; today anything on it refuses.
- A parcel of another use with nothing built can still be farmed, as today.
- The house tax of a flat is assessed on 60,000 (2,40,000 ÷ 4) × land value, within 15% of its rent.
- US-302's tasks gain AC-18 and AC-19; the sprint gains a balance re-run (the Township's pace, the archetypes, a town left alone).
- ADR 0229's profiling of off-screen sprites is a task of Sprint 42's device build.

## Consequences

Specs 036 and 037, the feature files, `sprints.md`, `epics.md` and `STATUS.md` are updated in this commit. The GDD needs no change: it names none of these numbers or rules.
