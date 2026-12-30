# Sprint plan

> 1-week sprints (ADR 0025). Each sprint: at most 2 specs for the owner to review and 1 device build; ends with a test checklist (when there is a build) and one pull request that the owner merges. Dates are planned and shift if a sprint carries over. Phases 2–5 are planned in detail at the start of each phase (ADR 0019). Phase 2's specs are reviewed two per sprint, each a sprint before its code, with the owner's enhancements first (ADR 0057); points for Sprints 12–18 come from the feature files and are re-pointed when each spec is written.
>
> **Notes:** Story points show relative size only; the real capacity limit is the owner's review and device-testing time. Phase 1 features start in Phase 0 sprints as soon as their spec is approved, because most don't need Unity. Phase 0's exit gate is still checked at the end of Sprint 3. Corrections from the pre-implementation audit are recorded in ADR 0027.
>
> **From Phase 4 (ADR 0226 §2):** 1-week sprints, at most 2 specs a sprint, each approved a sprint before its code. Phase 4 runs in two halves: 4A (the Town, Sprints 39–51; its gate is decided after the playtest that runs beside 4B, ADR 0314) and 4B (the City, from Sprint 52: the picture compression first, then its plan, ADR 0319).

## Overview

| Sprint | Dates (planned) | Phase | Goal | Points | Specs to review | Device build |
| --- | --- | --- | --- | --- | --- | --- |
| S0 | 19–25 Oct 2026 | 0 | Foundations in place and spec 001 fully implemented and tested from the terminal; specs 002 (land) and 005 (ledger and credit) written. | 44 | 002, 005 | No (no Unity project yet) |
| S1 | 26 Oct – 1 Nov 2026 | 0 | Ledger core and land implemented; Unity project created and a "hello iPhone" build running; specs 003 and 004 written. | 28 | 003, 004 | Yes: hello iPhone (date, time, weather) |
| S2 | 2–8 Nov 2026 | 0 | Crops, the kitchen garden, fruit trees, founder labour and accrual accounting implemented; economy model running with anchor numbers; specs 006 and 007 written. | 53 | 006, 007 | No |
| S3 | 9–15 Nov 2026 | 0 | Market, the mandi trip and storage implemented; performance spike, on-device determinism and art check on the iPhone 13; specs 008 and 009 written; Phase 0 gate review. | 52 | 008, 009 | Yes: spike and determinism build |
| S4 | 16–22 Nov 2026 | 1 | Credit and foreclosure; first playable build: the homestead map with sow and harvest, a minimal HUD and Store sheet, string tables and number formatting, and the dev panel. | 24 | — | Yes: first playable |
| S5 | 23–29 Nov 2026 | 1 | People: day labourers, the resident hand and standing orders, with their UI. | 21 | — | Yes |
| S6 | 30 Nov – 6 Dec 2026 | 1 | Saves, notifications and the play log; regulars; every sprite, the ground, icons and walk cycles rendered in Blender (ADR 0041). | 26 | — | Yes |
| S7 | 7–13 Dec 2026 | 1 | Full HUD, panels with Why?, While-you-were-away and settings; hourly weather spells (ADR 0042). | 19 | — | Yes |
| S8 | 14–20 Dec 2026 | 1 | Onboarding: first session, letter chapters and the Hamlet unlock; Phase 1 balancer bots and health checks. | 21 | Spec 009 amendment (ADR 0045) | Yes: feature-complete Development build |
| S9 | 21–27 Dec 2026 | 1 | Playtest week, tuning and the Phase 1 gate review. | 8 | — | Yes: playtest build |
| S10 | 4–10 Jan 2027 | 1 | Playtest fixes: the hand works every season, labourers till harvest (ADR 0048). | 6 | Spec 006 amendment (ADR 0048) | Yes: Development build |
| S11 | 11–24 Jan 2027 (2 weeks, ADR 0057) | 2 | ADRs 0052–0057; specs 010 and 011 approved; the village map, the trader's truck, daily prices and supermarket orders built. | 35 | 010, 011 | Yes: the village map, the truck and orders |
| S12 | 25 Jan – 7 Feb 2027 (2 weeks, as S11) | 2 | Spec 012 approved (ADR 0060) and built: buffalo and cows, the shed, fodder, straw, milk to the co-op; the village redrawn with the dairy co-op and a living valley (ADR 0061, 0062). Spec 014 written and approved. | 52 (re-pointed with spec 012 and ADRs 0061–0062, 0064) | 012, 014 | Yes: cattle |
| S13 | 8–21 Feb 2027 (2 weeks, as S12) | 2 | Citizens and the life clock, the family house, homes and people art; households, needs, happiness, work and food, your people on screen (F11.1, F11.2; spec 014, ADR 0063). | 39 | 016, 015 | Yes |
| S14 | 22 Feb – 7 Mar 2027 (2 weeks, as S13) | 2 | Population flows and family trees, population balance (F11.3); founding a business (the flour mill) and its books (F12.1); save schema 10. | 33 | 017, 013 | Yes |
| S15 | 8–21 Mar 2027 (2 weeks, ADR 0076) | 2 | Production chains: the bakery and the dairy (F12.2); full hiring and HR (F11.4); save schema 11; the developer panel's Next era; the owner's requests US-219 to US-222 (ADR 0083, save schema 12). | 55 | 018, 019 | Yes |
| S15b | 22–28 Mar 2027 (ad hoc, owner 2026-10-31) | 2 | The crop ladder: six real crops give every season a crop for about 1, 2, 4, 6–8 and 15 hours; the sow sheet shows when each is ready and what it earns an hour; a crop calendar; clearer time card; no formula changes (F02.5; spec 020, ADR 0084; save schema 13). Ad hoc: dry soil dries slower (US-233, ADR 0085). | 30 | 020, 002 (amended) | Yes |
| S16 | 29 Mar – 11 Apr 2027 (2 weeks) | 2 | Shops, customer choice and rivals (F12.3, F12.4); irrigation, equipment, orchards and the granary (F13.2, F13.3); save schema 14 (ADR 0076, 0083, 0084). | 37 (re-pointed, ADR 0076) | — | Yes |
| S17 | 12–25 Apr 2027 (2 weeks, ADR 0095) | 2 | The school and literacy, the Codex and advisors, the Village unlock, rival entry (F14.1, F14.2, US-102, US-122); save schema 15. | 36 (re-pointed, ADR 0095) | — | Yes |
| S18 | 26 Apr – 9 May 2027 (2 weeks, ADR 0101) | 2 | Every amount due, confirm cards and Your land (US-235); statements, the finance hub, the savings deposit and milestones (F14.3, F14.4); the playtest town and the Release build (F10.2); save schema 16. | 36 (ADR 0101) | — | Yes: Development build, then the Release playtest build |
| S19 | 10–30 May 2027 (up to 3 weeks, ADR 0101) | 2 | The Phase 2 playtest from a day-14 Hamlet town, tuning and the gate decision (F10.2); Phase 3's spec writing may start alongside (docs only). | 6 + fixes | Up to 2 (Phase 3) | Fixes only, if needed |
| S20 | 31 May – 13 Jun 2027 (2 weeks, ADR 0107) | 3 | The Phase 3 plan (ADR 0107); specs 021 and 022 approved; rent realism (US-240), part-harvests for hands (US-241) and a mandi trip with several crops (US-252, owner request); the archetype bots (US-099); the Editor's rendering statistics and the first Development build's frame times and golden replays on the phone (US-101); save schema 18. | 22 | 021, 022 | Yes: Development build |
| S21 | 14–27 Jun 2027 (2 weeks) | 3 | The treasury and the budget cycle, taxes and policies (F15.1, F15.2). | 26 | 023, 024 | Yes |
| S22 | 28 Jun – 11 Jul 2027 (2 weeks) | 3 | The clinic, the link road, the Township unlock with the old village joining (US-148, US-146, US-103); zoning, land value and leasing land out (US-142, US-143, US-261); era-gate reachability (US-100); the carried items (US-263). | 43 | 025 (026 in S23) | Yes |
| S23 | 12–25 Jul 2027 (2 weeks, ADR 0125, 0126) | 3 | The map's ring (US-253); construction and the brick kiln (US-145, US-243); utilities (US-144); kutcha to pucca and the overlays (F15.8); the cold store (US-242); the farm's promises moved in by the owner: calves, silage and sheds, your tractor for neighbours, solar pumps (US-254 to US-257, cut first). | 49 | 026, 027 | Yes: frame time with the ring |
| S24 | 26 Jul – 8 Aug 2027 (2 weeks, ADR 0144) | 3 | Festivals, petitions, reputation, crime and inequality (US-149, F15.7); events, insurance and forward contracts (F16.1, F16.2); the mill's atta at the local market (US-264); hill parcels and apples (US-147). | 35 | 028 | Yes |
| S25 | 9–22 Aug 2027 (2 weeks) | 3 | Invoices, managers, sell or expand, investors and buy-outs (F12.5, F12.6); the tuition centre, tempo and restaurant (F12.7); benefits and night shifts (US-258). | 39 | 029 | Yes |
| S26 | 23 Aug – 5 Sep 2027 (2 weeks) | 3 | The Chronicle, the Almanac and citizen stories (F16.3, F16.4); the Phase 3 exploit checks (US-248); the playtest town and the Release build (US-249); your kirana, marketing and khata (US-260); supervisors, associations, conflicts and accidents (US-259, Could). | 31 | — | Yes: Development, then Release |
| S27 | 6 Sep – 3 Oct 2027 (4 weeks, ADR 0107 §11) | 3 | The Phase 3 playtest from a town just past the Village, tuning and the gate decision (F10.3). **Closed 2026-11-24 (ADR 0171): the owner's parallel play, findings ad hoc.** | 6 + fixes | Phase 4's, if the owner says | Fixes only |
| S39 | 9–15 Dec 2026 | 4A | The Phase 4 plan (ADR 0226, 0227); specs 036 and 037 written and approved. | — | 036, 037 | No |
| S40 | 16–22 Dec 2026 | 4A | `Fixed` at City-scale money (US-298); the F21.4 bugs (US-299); the first device build and the memory gauge (US-300); the Town ring (US-301). | 18 | 038, 039 | Yes: Development (the memory gauge, frame time) |
| S41 | 23–29 Dec 2026 | 4A | Land uses, the town boundary, the CLU fee, the industrial estate and the buffer rule (US-302); the two-storey pucca house, floor rents and builders' floors (US-303). | 21 | 040, 041 | No |
| S42 | 30 Dec 2026 – 5 Jan 2027 | 4A | The rice and oil mill (US-304) and the construction firm (US-305), the Township's employers; roads between areas, petitions, upkeep and wear (US-306). | 27 | 042, 043 | Yes |
| S43 | 6–12 Jan 2027 | 4A | Truck transport (US-161) and the bus company (US-307); bonds, municipal loans and the credit rating (US-166); sales tax and the tax ceiling (US-308). | 23 | 044 | No |
| S44 | 13–19 Jan 2027 | 4A | The highway tier (US-309); town bonds for you (US-163); elections and the council mood (US-164); losing, the rival chair and no-confidence (US-310). | 22 | — | Yes |
| S45 | 20–26 Jan 2027 | 4A | Tenders, the conflict score and scandal (US-167); protests and council votes (US-311); the food processing plant (US-162); pollution and noise (US-312). | 21 | — | No |
| S46 | 27 Jan – 2 Feb 2027 | 4A | The secondary school (US-313); the Town unlock (US-104); police and the fire station (US-314); the treatment and sewage plants (US-315). | 23 | — | Yes |
| S47 | 3–9 Feb 2027 | 4A | The hardware store (US-316); the private clinic (US-317); river floods, the embankment and recession (US-318); the hotel and tourism (US-319); the dairy farm and the third shed (US-320). | 23 | — | No |
| S48 | 10–16 Feb 2027 | 4A | The holding (US-321); scholarships (US-322); the founder's bungalow (US-323); shop-houses (US-324); farmland that pays (US-325). | 26 | — | Yes |
| S49 | 17–23 Feb 2027 | 4A | Who works the plough and the tractor (US-326); the yard sheet and polish (US-327); the tailor and the carpenter (US-329, Could); recycling (US-330, Could). | 16 | — | No (moved to S50) |
| S50 | 24 Feb – 2 Mar 2027 | 4A | The 4A exploit checks and balance (US-331); the Town playtest town and the Release build (US-332); the Coulds (cut, ADR 0308): tractor hire and own cold store (US-333), sharecropping and breed improvement (US-334), pensions and strikes (US-335). | 8 | — | Yes: Release (the playtest) |
| S51 | from 2026-12-25 | 4A | Every Phase 4 checklist row in the Editor, fixes, then the Development and Release builds (ADR 0314). The 4-week Town playtest (US-336, US-337) runs beside 4B with no sprint number. | — | — | Yes: Development, then Release |
| S52 | from 2026-12-27 | 4B | Every picture compressed on the phone (US-340); Phase 4B's plan check (ADR 0341). | 3 | 047, 048 | Yes: Development, then Release |
| S53 | after S52 | 4B | Every person real, at speed (US-343); families and materials grow with the town (US-344); names (US-347). | 15 | 049 | No |
| S54 | after S53 | 4B | The big building, 16 flats on an acre (US-345); public buildings enlarged (US-346); the solar park (US-350); electricity after 20:00 (US-362). | 24 | 050, 051 | No (ADR 0353) |
| S55 | after S54 | 4B | The college (US-348); the hospital (US-349); your children at college (US-351, Should); the City unlock (US-338). | 21 | 052 | No |
| S56 | after S55 | 4B | Cotton (US-352); the textile mill (US-353); the mall (US-354). | 19 | 053 | No (ADR 0353) |
| S57 | after S56 | 4B | The IT firm (US-355); the export house (US-356); season contracts (US-168); traffic (US-328, Should). | 20 | — | No |
| S58 | after S57 | 4B | Shares (US-357, Should); the City's title (US-165, Should); 4B's exploit checks and balance (US-358); the Editor check, the playtest town and the builds (US-359). | 21 | — | Yes: Development, then Release |

**Phase 4 closes, 4A and 4B, when Sprint 58's pull request #80 is merged (ADR 0377).** The Town and City playtests (US-336, US-360) go on at the owner's pace with no sprint number and hold nothing back.

## Sprint 0 · 19–25 Oct 2026 · Phase 0

- **Status:** Done: merged (PR #4, 2026-10-17). Specs 002 and 005 approved by the owner the same day
- **Branch:** `sprint/00-foundations-time-weather`
- **Done:** 44 of 44 points
- **Goal:** Foundations in place and spec 001 fully implemented and tested from the terminal; specs 002 (land) and 005 (ledger and credit) written.
- **Points:** 44
- **Specs for the owner to review:** 002, 005
- **Device build:** No (no Unity project yet)
- Owner: review and approve specs 002 and 005.

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-001 | Solution skeleton | [F00.1](features/F00.1-repository-build-and-ci.md) | 3 | Must | Done |
| US-002 | Continuous integration | [F00.1](features/F00.1-repository-build-and-ci.md) | 2 | Must | Done |
| US-003 | SessionStart hook | [F00.1](features/F00.1-repository-build-and-ci.md) | 1 | Must | Done |
| US-004 | Repository hygiene | [F00.1](features/F00.1-repository-build-and-ci.md) | 1 | Must | Done |
| US-005 | Spec 002: land and soil | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-006 | Spec 005: ledger and credit | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-025 | Fixed-point numbers | [F01.1](features/F01.1-sim-foundations.md) | 3 | Must | Done |
| US-026 | Counter-based RNG | [F01.1](features/F01.1-sim-foundations.md) | 2 | Must | Done |
| US-027 | State hash | [F01.1](features/F01.1-sim-foundations.md) | 1 | Must | Done |
| US-028 | Clock and weather content | [F01.1](features/F01.1-sim-foundations.md) | 3 | Must | Done |
| US-029 | Calendar and life clock | [F01.2](features/F01.2-calendar-and-scheduler.md) | 2 | Must | Done |
| US-030 | Scheduler | [F01.2](features/F01.2-calendar-and-scheduler.md) | 5 | Must | Done |
| US-031 | Commands and replay | [F01.2](features/F01.2-calendar-and-scheduler.md) | 3 | Must | Done |
| US-032 | Weather spells | [F01.3](features/F01.3-weather-and-forecast.md) | 3 | Must | Done |
| US-033 | Forecast | [F01.3](features/F01.3-weather-and-forecast.md) | 3 | Must | Done |
| US-034 | Live, away and anomalies | [F01.4](features/F01.4-live-and-away-time.md) | 3 | Must | Done |
| US-035 | Upcoming jobs for notifications | [F01.4](features/F01.4-live-and-away-time.md) | 1 | Must | Done |
| US-036 | Time-travel commands | [F01.5](features/F01.5-developer-time-travel-sim.md) | 1 | Must | Done |
| US-037 | Performance guard | [F01.5](features/F01.5-developer-time-travel-sim.md) | 1 | Should | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025)
- [x] Test checklist written in `docs/test-checklists/` (if there is a build): no build this sprint
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; the owner merged it to `main` (PR #4, 2026-10-17)

**Review (owner's device results):** No device build this sprint. Terminal results: 72 tests pass in Debug and Release; CI green on every push; all 29 spec 001 acceptance criteria have their named tests. The owner approved specs 002 and 005 with every recommended answer, which produced ADR 0028 (Hamlet pace, land priced by earning power, land-purchase loans).

**Retro (Claude's draft, owner to amend):**
- Went well: asking the four spec 001 questions up front kept coding unblocked, and pinning the RNG and hash golden values from an independent Python implementation verified them on the first run.
- Improve: NUnit 4.6 needs C# 10+ in tests, which ADR 0018 didn't foresee (now noted in ADR 0018's status line). Golden replay hashes moved three times during the sprint; later specs should add their state before pinning their golden files. Writing specs 002 and 005 exposed a pacing conflict in the GDD (ADR 0028); future specs should check their numbers against the pacing targets.

## Sprint 1 · 26 Oct – 1 Nov 2026 · Phase 0

- **Status:** Done (2026-10-18). 28 of 28 points. Specs 003 and 004 approved in the open-question review (2026-10-17), with ADRs 0030 and 0031; the hello-iPhone build confirmed on the device (2026-10-18)
- **Branch:** `sprint/01-ledger-land-unity`
- **Goal:** Ledger core and land implemented; Unity project created and a "hello iPhone" build running; specs 003 and 004 written.
- **Points:** 28
- **Specs for the owner to review:** 003, 004
- **Device build:** Yes: hello iPhone (date, time, weather)
- Owner: install Unity (latest LTS) and Git LFS, and create the Unity project at the start of the sprint.
- This de-risks Unity + Xcode 27.1 + free signing early (ADR 0027).

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-007 | Spec 003: crops, fruit trees and founder labour | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-008 | Spec 004: goods, market and storage | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-017 | Create the Unity project | [F00.4](features/F00.4-unity-project-and-bootstrap.md) | 1 | Must | Done |
| US-018 | Pin the Unity version | [F00.4](features/F00.4-unity-project-and-bootstrap.md) | 1 | Must | Done |
| US-019 | Code-first bootstrap | [F00.4](features/F00.4-unity-project-and-bootstrap.md) | 3 | Must | Done |
| US-020 | Build-and-install guide | [F00.4](features/F00.4-unity-project-and-bootstrap.md) | 2 | Must | Done |
| US-038 | Inherited land | [F02.1](features/F02.1-land-and-soil.md) | 2 | Must | Done |
| US-039 | Soil properties | [F02.1](features/F02.1-land-and-soil.md) | 3 | Must | Done |
| US-040 | Buy adjacent land | [F02.1](features/F02.1-land-and-soil.md) | 3 | Must | Done |
| US-041 | Tree slots | [F02.1](features/F02.1-land-and-soil.md) | 2 | Must | Done |
| US-059 | Exact ledger | [F05.1](features/F05.1-ledger-and-seasonal-p-l.md) | 5 | Must | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025)
- [x] Test checklist written in `docs/test-checklists/` (if there is a build): `s01-hello-iphone.md`, with `how-to-build-ios.md`
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; owner merges to `main`

**Review (owner's device results, 2026-10-18, iPhone 13):** installed with `how-to-build-ios.md` alone, no issues. The app opens in landscape at the native 2532 × 1170 and shows `Year 1 · Spring · Day 1`, the live time (08:17) and the weather (Sun) on the cream card, clear of the notch. Checks 1, 2, 3 and 6 of `s01-hello-iphone.md` pass; checks 4, 5 and 7–10 weren't reported and are re-checked with the next device build.

**Retro:** The Unity Pipeline CLI let Claude verify Unity work (compile, play mode, screenshots, the iOS build) without waiting for the owner, and caught the missing-font bug before the device run. The open-question review turned up a pacing conflict that reshaped the start of the game (ADR 0030); doing that review before merging kept all the decisions in one pull request.

## Sprint 2 · 2–8 Nov 2026 · Phase 0

- **Status:** Done (58 of 58 points, 2026-10-18). Specs 006 and 007 approved with all 13 open questions answered
- **Branch:** `sprint/02-crops-trees-founder` (or the branch the session assigns)
- **Goal:** Crops, the kitchen garden, fruit trees, founder labour and accrual accounting implemented; economy model running with anchor numbers; specs 006 and 007 written.
- **Points:** 58 (53 planned; +5 from the Sprint 2 planning review, ADR 0032: the spec 004 core and the health formula moved in)
- **Specs for the owner to review:** 006, 007
- **Device build:** No
- Economy model v0 prints seasonal cash flow from content data.

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-009 | Spec 006: people | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-010 | Spec 007: saves, notifications and play log | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-013 | Seasonal farm cash-flow model | [F00.3](features/F00.3-economy-model.md) | 5 | Must | Done |
| US-014 | Anchor numbers in content | [F00.3](features/F00.3-economy-model.md) | 3 | Must | Done |
| US-042 | Sow in season | [F02.2](features/F02.2-crops-and-yield.md) | 3 | Must | Done |
| US-043 | Growth and ready to harvest | [F02.2](features/F02.2-crops-and-yield.md) | 3 | Must | Done |
| US-044 | Yield formula | [F02.2](features/F02.2-crops-and-yield.md) | 5 | Must | Done |
| US-045 | Seeds and fertiliser | [F02.2](features/F02.2-crops-and-yield.md) | 3 | Must | Done |
| US-047 | Plant a sapling | [F02.3](features/F02.3-fruit-trees.md) | 2 | Must | Done |
| US-048 | Maturity and fruiting | [F02.3](features/F02.3-fruit-trees.md) | 3 | Must | Done |
| US-050 | Labour capacity | [F03.1](features/F03.1-founder-labour-and-routine.md) | 3 | Must | Done |
| US-051 | Household plan | [F03.1](features/F03.1-founder-labour-and-routine.md) | 4 | Must | Done |
| US-053 | Day labour and subsistence | [F03.1](features/F03.1-founder-labour-and-routine.md) | 2 | Must | Done |
| US-060 | Accrual and prepaid costs | [F05.1](features/F05.1-ledger-and-seasonal-p-l.md) | 3 | Must | Done |
| US-061 | Season close and P&L | [F05.1](features/F05.1-ledger-and-seasonal-p-l.md) | 3 | Must | Done |
| US-062 | Net worth | [F05.1](features/F05.1-ledger-and-seasonal-p-l.md) | 3 | Must | Done |
| US-177 | Kitchen garden | [F02.2](features/F02.2-crops-and-yield.md) | 3 | Must | Done |
| US-181 | Goods, prices and inputs at use (core) | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 2 | Must | Done |
| US-057 | Store and capacity (from S3) | [F04.2](features/F04.2-hut-store-and-spoilage.md) | 2 | Must | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025)
- [x] Test checklist written in `docs/test-checklists/` (if there is a build): no device build this sprint
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; owner merges to `main`

**Review (owner's device results):** no device build this sprint. Specs 006 and 007 reviewed and approved (2026-10-18).

**Retro:**
- A planning review before coding found 10 gaps (8 before, 2 from the economy model); answering them one by one with the owner (ADRs 0032 and 0033) kept the code free of rework.
- Pulling the spec 004 core forward was right: crops, the household and net worth all needed goods, prices and the store.
- The real-sim economy model (a bot on the actual simulation) and the scratch moisture model found what tables couldn't: the land-payback measure and that moisture needed realistic climate weights, not a rule change.
- To watch: `git add -A` swept an Editor-local Unity file into a commit; stage paths explicitly when the Editor may be open.

## Sprint 3 · 9–15 Nov 2026 · Phase 0

- **Status:** Done (2026-10-18). **Phase 0 gate passed** (ADR 0035)
- **Branch:** `sprint/03-market-spike-gate` (or the branch the session assigns)
- **Goal:** Market, the mandi trip and storage implemented; performance spike, on-device determinism and art check on the iPhone 13; specs 008 and 009 written; Phase 0 gate review.
- **Points:** 47 (52 planned; −5 to Sprint 2, ADR 0032)
- **Specs for the owner to review:** 008, 009
- **Device build:** Yes: spike and determinism build
- Phase 0 gate: money-loop checks pass, the spike fits 8.3 ms, and golden replays match on the iPhone.

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-011 | Spec 008: HUD, presentation and localisation | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-012 | Spec 009: onboarding | [F00.2](features/F00.2-phase-1-feature-specs.md) | 3 | Must | Done |
| US-015 | Money-loop checks | [F00.3](features/F00.3-economy-model.md) | 3 | Must | Done |
| US-016 | Viability checks | [F00.3](features/F00.3-economy-model.md) | 3 | Must | Done |
| US-021 | 2,000-agent spike | [F00.5](features/F00.5-performance-spike.md) | 5 | Must | Done |
| US-022 | Record the result | [F00.5](features/F00.5-performance-spike.md) | 1 | Must | Done |
| US-023 | On-device determinism | [F00.5](features/F00.5-performance-spike.md) | 3 | Must | Done |
| US-024 | CC0 style check | [F00.6](features/F00.6-art-style-check.md) | 2 | Should | Done |
| US-046 | Pests and spraying | [F02.2](features/F02.2-crops-and-yield.md) | 3 | Should | Done |
| US-049 | Tree value and payback | [F02.3](features/F02.3-fruit-trees.md) | 2 | Should | Done |
| US-052 | Health and sick days | [F03.1](features/F03.1-founder-labour-and-routine.md) | 2 | Should | Done |
| US-054 | Price index and fixed-point powers | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 2 | Must | Done |
| US-055 | Hourly clearing | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 5 | Must | Done |
| US-056 | Sell and buy | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 3 | Must | Done |
| US-058 | Spoilage | [F04.2](features/F04.2-hut-store-and-spoilage.md) | 2 | Must | Done |
| US-178 | Mandi trip | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 3 | Must | Done |
| US-179 | Buy inputs ahead | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 1 | Must | Done |
| US-180 | Minimum-price offers | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 1 | Should | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025): 47 of 47 points
- [x] Test checklist written in `docs/test-checklists/` (`s03-spike-determinism.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened (PR #15); owner merges to `main`

**Planning review (2026-10-18):** 9 gaps closed with the owner, ADR 0034.

**Done this session (Claude):** US-054, 055, 056, 058, 178, 179, 180 (spec 004 fully implemented); US-046, 049, 052 (spec 003 fully implemented); goldens 003 and 004; US-015 and US-016 (the money-loop and viability gate checks pass on 1,000 seeds); the economy model on real commands; the spike and determinism build (Unity Editor: all goldens pass; Xcode Release compiles); the style check; specs 008 and 009 written. 182 tests.

**Review (owner's device results):**
- *Round 1 (2026-10-18, iPhone 13):* the spike runs smoothly with all 2,000 agents on the whole map; GPU 2.7 ms (whole map) and 3.4 ms (during the heat run), well inside 8.3 ms. The CPU figure was negative (a measurement bug: the present wait was subtracted from a time that already excludes it), and the buttons didn't stop a running check, so the style check drew over the heat run. The style check itself renders as designed. Golden replays and the result panels weren't captured. Both bugs fixed (4d9199a).
- *Round 2 (2026-10-18):* **golden replays 001, 003 and 004 all PASS on the iPhone 13 with the exact `dotnet test` hashes** (IL2CPP determinism proven); 72 h catch-up 1.8 ms (budget 2,000). Spike: main thread p95 7.45 ms (whole map), 3.5 ms (play zoom); GPU p95 2.8 ms; render thread p95 14.5–15.2 ms; "frames over 16.7 ms" 36% (the threshold counted normal 60 Hz vsync jitter). Heat run (5 min): the same numbers, the phone stayed cool. Style check approved (the low-poly look). Citizen stub avg 2.1–2.6 ms, max 11.6 ms.
- *Round 3 (2026-10-18):* every view about 60 fps with under 1% of frames over 25 ms; main thread p95 at most 7.59 ms, GPU p95 at most 2.81 ms. The map with **no agents** shows the same render-thread time (10.2 ms avg), so that figure is the wait for the 60 Hz screen, not work. **The spike passes; the Phase 0 gate passes** (owner, ADR 0035).

**Retro:**
- *Went well:* closing the 9 planning gaps before code meant no rework on the market; the gate checks and the stress bots found real design issues (subsistence dominance, free field storage, a dead mandi, edge-tree dominance) before any player could; determinism held on IL2CPP first time.
- *To improve:* my device measurements needed three rounds (a wrong CPU field, overlapping checks, a bad dropped-frame threshold). Next time: validate a measurement's semantics in the Editor against a known baseline before it goes to the phone, and design each check to stop the previous one.
- *Carry over:* remove or hide the Phase 0 bar (Sprint 4, F08.4); instancing for agents later (ADR 0035).

## Sprint 4 · 16–22 Nov 2026 · Phase 1

- **Status:** Done (24 of 24 points; device runs 2 and 3 passed on the iPhone 13, 2026-10-19). Planning review (2026-10-18): 12 gaps closed with the owner, ADR 0038
- **Branch:** `sprint/04-credit-first-playable` (or the branch the session assigns)
- **Goal:** Credit and foreclosure; first playable build: the homestead map with sow and harvest, a minimal HUD and Store sheet, string tables and number formatting, and the dev panel.
- **Points:** 24 (23 planned; US-078 +1 minimal HUD with Collect all, US-079 +1 Store sheet −1 ghost preview moved to US-068, ADR 0038)
- **Specs for the owner to review:** —
- **Device build:** Yes: first playable

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-063 | Borrow | [F05.2](features/F05.2-credit-and-foreclosure.md) | 3 | Must | Done |
| US-064 | Repayments and penalties | [F05.2](features/F05.2-credit-and-foreclosure.md) | 3 | Must | Done |
| US-065 | Foreclosure | [F05.2](features/F05.2-credit-and-foreclosure.md) | 3 | Must | Done |
| US-078 | Homestead map and minimal HUD | [F08.1](features/F08.1-map-and-field-interaction.md) | 6 | Must | Done |
| US-079 | Tap to act and Store sheet | [F08.1](features/F08.1-map-and-field-interaction.md) | 3 | Must | Done |
| US-085 | String tables | [F08.3](features/F08.3-localisation-and-formatting.md) | 2 | Must | Done |
| US-086 | Number formatting | [F08.3](features/F08.3-localisation-and-formatting.md) | 2 | Must | Done |
| US-088 | Dev panel | [F08.4](features/F08.4-developer-panel-unity.md) | 2 | Must | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025); the UI stories are verified in the Editor, the device run is the owner's
- [x] Test checklist written in `docs/test-checklists/` (`s04-first-playable.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; owner merges to `main`

**Review (owner's device results):** run 1 found three touch and layout bugs (fixed the same day); run 2 passed all checks but 11 (empty tree places not tappable; fixed, with the owner's sheet changes); run 3 passed all checks, with golden replays 001, 003, 004 and 005 PASS on the device. The owner rates the art as placeholder and wants it improved by all means (free only, ADR 0007).

**Retro (Claude):**
- *Went well:* the gap review found real loopholes before code: collateral could be sold while the loan stayed, and the protected plot made unsecured default nearly free. The stress bots then measured the default loophole at about +4% (not +20%), so ADR 0038's rules are a safety margin. `Simulation.Preview` made every greyed button show the sim's own reason with no duplicated rules. The painter gave a cohesive look with no art assets; the Editor loop (taps and captures through the `unity` CLI) caught layout problems before any phone build.
- *To improve:* the Editor stops the game when unfocused and reloads the domain when sim sources change, so each check cost restarts; Unity's post-build step crashes on macOS 27 over an existing Xcode project (a batch build with `Builds/iOS` deleted works). The look is a stand-in: judge it on the device, then decide how much waits for the Blender sprites. Sprint 4 was far larger than its 23 planned points of work: plan sheets and art as their own stories.
- *Carry over:* the placement ghost (US-068, Sprint 5); Blender pipeline (US-171, Sprint 6; owner installs Blender); the loan, *Why?* and season-report screens (Sprint 7).

## Sprint 5 · 23–29 Nov 2026 · Phase 1

- **Status:** Done (25 of 25 points; device runs 1 and 2 passed on the iPhone 13, PR #10 merged). Planning review 2026-10-19: 11 decisions with the owner (ADR 0039)
- **Branch:** `sprint/05-people`
- **Goal:** People: day labourers, the resident hand and standing orders, with their UI; the first Blender renders.
- **Points:** 25 (US-069 +1 for `PostJob`; US-068 +1 for the placement ghost, ADR 0038; ADR 0039: US-183 +5, US-182 +1, US-067 −2 to Sprint 6)
- **Specs for the owner to review:** —
- **Device build:** Yes

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-066 | Hire a day labourer | [F06.1](features/F06.1-day-labourers.md) | 3 | Must | Done |
| US-068 | Build a hand's hut | [F06.2](features/F06.2-resident-farm-hand.md) | 3 | Must | Done |
| US-069 | Hire a resident hand | [F06.2](features/F06.2-resident-farm-hand.md) | 4 | Must | Done |
| US-070 | Season contract | [F06.2](features/F06.2-resident-farm-hand.md) | 3 | Must | Done |
| US-071 | Define standing orders | [F06.3](features/F06.3-standing-orders.md) | 3 | Must | Done |
| US-072 | Execute orders | [F06.3](features/F06.3-standing-orders.md) | 3 | Must | Done |
| US-182 | People-only While you were away | [F08.2](features/F08.2-hud-and-panels.md) | 1 | Must | Done |
| US-183 | Blender pipeline slice | [F19.3](features/F19.3-art-pipeline.md) | 5 | Must | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025); the UI is verified in the Editor with touch (mouse removed), the device run is the owner's
- [x] Test checklist written in `docs/test-checklists/` (`s05-people.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; owner merges to `main`

**Review (owner's device results):** the owner approved the Blender style checkpoint and the redone people (2026-10-19). Device run 1: all checks passed (golden replays 001, 003, 004, 005 PASS on the iPhone 13; 72 h in 2.9 ms); the owner asked for a roomier yard, hands' huts off the fields, orders that start at once and people who work: built the same day as ADR 0040 (2-acre yard, labour quarters, immediate orders, work poses and patrols). Device run 2 passed (golden replays 001, 003, 004, 005 PASS on the device); the ADR 0040 changes approved (2026-10-19).

**Retro (Claude):**
- *Went well:* the gap review caught two money loopholes (part-day regulars, lapse-and-renew) before any code, and the lapse-gamer stress bot then proved the fix (0.997 × competent). The gate checks found a real balance problem (a hand didn't pay over 11 years) and the owner settled it with numbers in hand (30,000 a season, ADR 0039 §11). The Blender rig renders in seconds, so the owner's feedback on people (size, clothes, men and women) was turned around in one round.
- *To improve:* three Editor-only traps cost time: fast enter-play-mode keeps static caches whose runtime textures are gone (fixed in the sprite banks), the Game view's toolbar skews `Screen.height` for touch aiming (fixed in `TouchDriver`), and a UI bar built inside a click handler never got touch clicks (placement now starts on the next UI tick). `DebugAdvance` only takes fixed steps: scripts must check its result.
- *Carry over:* regulars (US-067) and the full Blender re-render with icons (US-171) to Sprint 6; walk and hoe animation frames later; the loan screen (Sprint 7) replaces the dev panel's loan button.

## Sprint 6 · 30 Nov – 6 Dec 2026 · Phase 1

- **Status:** Done (26 of 26 points; device runs 1 and 2 passed, 2026-10-20). Planning review 2026-10-19: 8 gaps decided with the owner (ADR 0041)
- **Branch:** `sprint/06-saves-notifications`
- **Goal:** Saves, notifications and the play log; regulars; every map sprite, the ground, every icon and the walk cycles rendered in Blender (ADR 0039, ADR 0041).
- **Points:** 26 (16 + US-067 2 + US-171 8; ADR 0041: US-171 4 → 8 for the ground and walk cycles)
- **Specs for the owner to review:** —
- **Device build:** Yes

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-073 | Serialise the game | [F07.1](features/F07.1-save-system.md) | 5 | Must | Done |
| US-074 | Safety save points | [F07.1](features/F07.1-save-system.md) | 3 | Must | Done |
| US-075 | Save now, export, import, new game | [F07.1](features/F07.1-save-system.md) | 3 | Must | Done |
| US-076 | Ready notifications | [F07.2](features/F07.2-local-notifications.md) | 3 | Must | Done |
| US-077 | Record and export | [F07.3](features/F07.3-local-play-log.md) | 2 | Must | Done |
| US-067 | Regulars | [F06.1](features/F06.1-day-labourers.md) | 2 | Should | Done |
| US-171 | Blender pipeline: the full re-render, ground, icons and walk cycles | [F19.3](features/F19.3-art-pipeline.md) | 8 | Should | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025); the UI is verified in the Editor with touch (mouse removed), the device run is the owner's
- [x] Test checklist written in `docs/test-checklists/` (`s06-saves-notifications.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened (#11); owner merges to `main`

**Done this sprint (Claude):** the save codec (one write path with the hash, content by id, gzip and checksum; a 10-year save is 116 KB, written in 12 ms and read in 3 ms), live-`Sync` compaction and the log checkpoint, atomic save points with hourly and daily backups and recovery, autosave, export, import from a list, new game, notifications planned from a simulated absence (ranked, grouped, quiet hours, no daily cap), the first-ask card, the play log, regulars, a gear button and Settings sheet; every sprite, the ground, the icons and 4-frame walk cycles rendered in Blender (the style checkpoint approved). 249 `Sim.Core` and 46 `Sim.View` tests pass; golden hashes unchanged. Verified in the Editor with touch: save and relaunch, Settings, export, import and replace, new game, the notification ask and scheduling (moved out of quiet hours), the restored and unreadable cards, the play log, the art and walk cycles. **Not verified in the Editor:** the regular's card (covered by the sim tests; check 19 on the device).

**Review (owner's device results):** device run 1 (2026-10-20): golden replays 001, 003, 004, 005 PASS on the iPhone 13 (72 h in 1.4 ms); saves, relaunch, export and import, the renders and Settings work; notifications to be confirmed later (not a blocker). Owner's changes, built the same day: smaller, spaced hands' huts (and a loaded town no longer drew each hand's hut twice); a Store row for goods at the market with **Take off market** (a hand's market order in a glut had left the player with a greyed *Sell* and a wrong reason) and the order's default minimum rounded down; Settings switches as a green **On** / red **Off**; short texts no longer wrap over the line below (Settings, the sow sheet). Then: the sow sheet shows one sowing's Spend, Sells for and Profit (it showed a season's earnings per acre) with fertiliser cards that say what each does; people no longer go under the land at a tile's back or the map's edge. **Device run 2 (2026-10-20): every check passed**, notifications included (checks 12–17). The first build of run 2 had no developer panel: it was made without the Development option (a Release build compiles the panel out); rebuilt with `--options '["Development"]'`.

**Retro (Claude):**
- *Went well:* one write path for the hash and the save means a field can't be hashed and not saved, and the round-trip property test proved it on 50 towns. Planning notifications on a copy of the town made them exact (AC-13 matches a real absence event for event) with no new rules. The Blender rig took the full re-render in a few rounds after the style checkpoint.
- *To improve:* the device build's Development flag: `unity command build --options` needs a JSON array (`'["Development"]'`). A plain string is rejected, and `build_status` then still shows the previous build's success. Check a build's options and time before handing it over.
- *Carry over:* migrations with tests from the Sprint 9 playtest build (ADR 0041 §2); the letter takes over the notification ask (Sprint 8); the Menu entry for Settings (Sprint 7).

## Sprint 7 · 7–13 Dec 2026 · Phase 1

- **Status:** Done (25 of 25 points; PR #12 merged). Device run 1 passed with seven changes, built the same day (ADR 0044); device run 2 (checks 29–34) passed 2026-10-20. Planning review 2026-10-20 (ADR 0043: 11 gaps); spec 001's weather sections re-approved the same day
- **Branch:** `sprint/07-hud-panels`
- **Goal:** Full HUD, panels with Why?, While-you-were-away and settings.
- **Points:** 25 (19, then ADR 0043: US-081 3 → 5 for *Why?* on every number, US-082 4 → 6 for the founder, money-and-loans, market and mandi panels, US-084 1 → 3 for text size and the iOS plugin). Order: US-184, US-081, US-082, US-080, US-083, US-084, US-087; US-087 is cut first if time runs short
- **Specs for the owner to review:** spec 001 §3.5–3.6, §4, §8, §9 (the US-184 amendment, ADR 0042 and ADR 0043)
- **Device build:** Yes

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-080 | HUD | [F08.2](features/F08.2-hud-and-panels.md) | 3 | Must | Done |
| US-081 | Why? breakdowns | [F08.2](features/F08.2-hud-and-panels.md) | 5 | Must | Done |
| US-082 | Panels | [F08.2](features/F08.2-hud-and-panels.md) | 6 | Must | Done |
| US-083 | While you were away | [F08.2](features/F08.2-hud-and-panels.md) | 2 | Must | Done |
| US-084 | Settings | [F08.2](features/F08.2-hud-and-panels.md) | 3 | Must | Done |
| US-087 | Feedback sounds | [F08.5](features/F08.5-basic-feedback-sounds.md) | 2 | Could | Done |
| US-184 | Hourly weather spells, per-weather persistence (ADR 0042) | [F01.3](features/F01.3-weather-and-forecast.md) | 4 | Should | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025); the UI is verified in the Editor with touch (mouse removed), the device run is the owner's
- [x] Test checklist written in `docs/test-checklists/` (`s07-hud-panels.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; owner merges to `main`

**Done this sprint (Claude):**
- **US-184:** 1-hour weather spells with persistence per weather and season, draw weights derived from the unchanged shares, the forecast rolled per run (spec 001 amended, re-approved); save schema 2; goldens re-pinned in their own commit; the balance gate re-run on 1,000 seeds (every check passes; loam moisture in band in every season; rainy Monsoon hours 51.1%, as before the change).
- **US-081:** `WhyView`, a *Why?* in words for every number (causes with "N% more / less / no change", never a factor), swept over four seeded situations by `WhyTests.EveryNumberHasWhy`.
- **US-082:** the Menu, Buy land with Show, Money and loans (borrow by amount then term with payments and total interest, repay, the report, buy with a bank loan), You and your family, a good's sheet with offers and minimums, Buy inputs in acres, the mandi with load rows.
- **US-080:** the HUD's weather run and forecast sheet, cash and store tap / hold, the Menu, alerts (the ! button and list). **US-083:** the full away card (only when something new happened), the report at a live season close, Collect all's sell-the-rest card, the event map. **US-084:** numbers, text size, reduced motion (iOS default), sound, haptics (an iOS plugin). **US-087:** seven Kenney CC0 sounds.
- 249 `Sim.Core` and 57 `Sim.View` tests pass. **Verified in the Editor with touch:** every new sheet and card (captures `docs/art/s07-*.png`), text at 125% and 150%, the old save refused and kept. Development build: Unity build succeeded (the developer panel, golden files and the plugin are in it).

**Review (owner's device results):** device run 1 (2026-10-20): golden replays 001, 003, 004, 005 PASS on the iPhone 13 with the re-pinned hashes (72 h in 3.1 ms); everything else fine apart from seven points, built the same day as **ADR 0044**:
1. A **←** back button on every sheet opened from another sheet (the Store from the Menu, the mandi trip from the Store), returning the way it came.
2. Sounds only for town events (sowing, harvest, coins, ready, urgent): the tap and sheet sounds and their clips are gone.
3. A *Why?* opens only from its **?**. It had popped up in the Store from a finger resting on a row while scrolling, and from a slow tap on the store pill. The store's *Why?* moved to an "In the store" row.
4. Repaying all of a loan left it open with 0 coins owing: the amount was fixed when the sheet was drawn while interest accrued each second. It is now worked out at the press.
5. Net worth checked: no error. 9 acres at today's price are 10,55,664 of a new town's 11,50,735. Money and loans now shows "Of that, your land" under it.
6. Text size Small 80% / Normal / Large 125% (150% removed).

**Device run 2 (2026-10-20): checks 29–34 (the ADR 0044 changes) all pass.** Back button, borrow return, repay all, *Why?* only from its ?, net worth's land row, silent taps.

**Retro (Claude):**
- *Went well:* a coverage test over every row made "every number has a *Why?*" checkable instead of a promise; it found the job-post and garden rows nobody had listed. Pricing Collect all's leftovers on a copy of the town made the prompt exact with no new rules.
- *To improve:* editing any script while the Editor is playing reloads the domain and breaks the session: batch the fixes, stop, recompile, play. Captures can be a frame stale: capture twice. A card built inside a click handler misses its first touch: open it on the next UI tick (now done for *Why?*).
- *Carry over:* alert dismissals if playtesters ask (spec 008 §10 note 8); Blender icons for the Menu, alerts and the trolley (the sheets use the basket for now).
- *Device review lesson:* a view model that bakes a money amount into a button goes stale while time runs, and an unchanged sheet isn't redrawn. Commands that settle "everything owed" compute it at the press. Sheets reached from another sheet need a way back from the start.

## Sprint 8 · 14–20 Dec 2026 · Phase 1

- **Status:** Done. Device run passed 2026-10-21; three findings fixed (ADR 0046), re-check passed (checks 33–36, 2026-10-21); PR #13 merged. Planning review 2026-10-20 (ADR 0045: 5 gaps); spec 009 amended and re-approved the same day
- **Branch:** `sprint/08-onboarding-hamlet`
- **Goal:** Onboarding: first session, letter chapters and the Hamlet unlock; Phase 1 balancer bots and health checks.
- **Points:** 21
- **Specs for the owner to review:** spec 009 §3.2, §7, §8, §10 (the ADR 0045 amendment; re-approved)
- **Device build:** Yes: a feature-complete Development build (ADR 0045 §5; the release candidate is Sprint 9's US-095)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-089 | The letter | [F09.1](features/F09.1-first-session.md) | 2 | Must | Done |
| US-090 | Guided first actions | [F09.1](features/F09.1-first-session.md) | 5 | Must | Done |
| US-091 | Guided-once triggers | [F09.2](features/F09.2-letter-chapters.md) | 3 | Must | Done |
| US-092 | Chapters | [F09.2](features/F09.2-letter-chapters.md) | 3 | Must | Done |
| US-093 | Era unlock check | [F09.3](features/F09.3-hamlet-unlock.md) | 3 | Must | Done |
| US-094 | Hamlet celebration | [F09.3](features/F09.3-hamlet-unlock.md) | 2 | Must | Done |
| US-098 | Phase 1 bots and checks | [F20.1](features/F20.1-balancer-and-health-checks.md) | 3 | Must | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025); the UI is verified in the Editor with touch (mouse removed), the device run is the owner's
- [x] Test checklist written in `docs/test-checklists/` (`s08-onboarding-hamlet.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; owner merges to `main`

**Done this sprint (Claude):**
- **Sprint 7 closed** (checks 29–34 passed). **Planning review** (ADR 0045, spec 009 re-approved): nudges and the tour, the long crop on any acre, the `comeBack` ask with the card as fallback, AC-11 to AC-16, the Phase 1 health checks with measured thresholds, a feature-complete Development build.
- **US-093:** `content/eras.json`, `EraState`, `EraRules` (after each field harvest and season close), `EraProgress` and `EraUnlocked`; save schema 3. The onboarding and era content load with the people content, so the frozen golden content has neither and **the golden hashes are unchanged**. `GateTests.HamletPace`: 100 of 100 seeds unlock, median day 5.4 (target 7 ± 2).
- **US-098:** the cautious saver, random and recovering bots; `NeverStuck` (credit refused: 1,000 of 1,000 profitable by season 2), `RecoverableBankruptcy` (84 of 84 foreclosed towns profitable the next season; the Hamlet's conditions again in a median of 8 days, max 9.6), `ExactLedger`, `BoundedPrices` (rail 0.000%). Median season farm profit 26,048, inside spec 003 §9's band: nothing tuned.
- **US-089 to US-092, US-094 (`Sim.View`):** `Guide` (steps, chapters once in priority order, nudges, the tour), `Letter.Page` and `Letter.List`, `Hints.Season` from content, `ProgressSheet` with its *Why?*, the notification card as the fallback. **Unity:** the letter page, the nudge pill, the gold arrow, Menu → Dadi's letter, Becoming a Hamlet, the warm light and banner.
- **Editor tour with touch** (captures `docs/art/s08-*.png`) found and fixed: "Welcome back" over no away card (trigger `awayCard`), the first-basket and trader pages before their moment (`pageAfter`), the footer wrapping beside three buttons, the pill over the arrow (now bottom centre), the arrow over the ready marker, Show me when reading again, "ready at", the season titles, a Sprint 7 "work work".
- **Carry-over:** Blender icons for the letter, the Menu (a *bahi-khata* ledger), the alerts (a bell) and the mandi trolley.
- 264 `Sim.Core` and 69 `Sim.View` tests pass. Development build: Unity build succeeded (the developer panel, the golden files, the new content).

**Review (owner's device results, 2026-10-21):** every check passed; the first session (checks 1 to 12) took 10 minutes (target 15–20 ± 5). Three findings, fixed the same day (**ADR 0046**; spec 008 §3.9 and AC-8, spec 009 §10, the GDD):
1. A letter page dimmed only the safe area, not the whole screen. Every veil now reaches past the safe area (`UiKit.Veil`): cards, letter pages, *Why?*, the away card, the developer panel.
2. The away card and "Welcome back" came after an hour away: the house eats every day, so something always "happened". The owner asked for the card only at the 72 h cap; on the recommendation, the card now needs **8 hours away** or the cap (`awayCardMinHours` in `content/ui.json`), so a day or two away still gets its summary.
3. After **Away cap**, "Open the Store and sell to the trader" stayed with the store bouncing and nothing to sell (the house had eaten the inherited grain). The sale nudge now shows only while the trader would buy something. Also: the developer panel opens above the nudge, and its new **Away +1 hour** tests the threshold.
- Verified in the Editor with touch: the veil past a simulated inset (`docs/art/s08-letter-veil-full-screen.png`), no card after an hour away, the card after a day. Re-check on the phone: checks 33–36 **PASS** (2026-10-21).

**Retro (Claude):**
- *Went well:* gating the onboarding content on the people content kept the goldens untouched with no special case. Measuring each health check before fixing its threshold gave thresholds that are realistic and still fail on a regression. The bot that follows the highlights made the first session testable end to end.
- *To improve (device review):* the Editor has no notch, so a veil inside the safe area looked right there; check overlays with a simulated inset. A step goal that the world can make impossible (the store emptied by the house) needs its nudge to check that it's still possible.
- *To improve:* the spec's step pages mixed "before" and "after" texts; only playing them showed it. Read each page against the moment it opens when a spec gives texts. Editing any file Unity watches during play mode reloads the domain (the sim's sources included): stop first, always.
- *Carry over:* save migrations from the Sprint 9 playtest build (ADR 0041 §2); alert dismissals if playtesters ask; the guide's memory of events is per launch (spec 009 §10 notes) if playtesters hit it.

## Sprint 9 · 21 Dec 2026 – 3 Jan 2027 · Phase 1 (2 weeks, ADR 0047 §6)

- **Status:** Done. Closed by the owner on 2026-10-21 (PR #14 merged): Phase 1 declared complete from the owner's own play. The play log and diary weren't filed; the playtest's findings came as a bug report, fixed in Sprint 10 (ADR 0048)
- **Branch:** `sprint/09-playtest`
- **Goal:** Release candidate, the owner's solo playtest week, tuning and the Phase 1 gate review (part A).
- **Points:** 10
- **Specs for the owner to review:** — (spec 007 §3.1, §3.6, AC-14, AC-15 and spec 009 §10 amended with ADR 0047)
- **Device build:** Yes: a Development and a Release build from the release-candidate commit; a tuned Release build only if tuning changes something
- **Gate (ADR 0047 §5, part A):** A1 a reason to return on at least 4 of days 2–7 (3 by the game, from the diary); A2 at least 2 notification returns, none in quiet hours; A3 the Hamlet on day 5–9; A4 no blocker; A5 the RC passes; A6 CI green. Part B (fresh players) is US-185, later.

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-095 | Release candidate | [F10.1](features/F10.1-playtest-and-tuning.md) | 4 | Must | Done |
| US-096 | Playtest week | [F10.1](features/F10.1-playtest-and-tuning.md) | 3 | Must | Done (owner's play; no log filed) |
| US-097 | Tune and decide | [F10.1](features/F10.1-playtest-and-tuning.md) | 3 | Must | Done (owner: Phase 1 complete) |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), as closed by the owner
- [x] Test checklist written in `docs/test-checklists/` (`s09-release-candidate.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; owner merged to `main` (PR #14)

**Planning review (2026-10-21, ADR 0047):** the owner is the only playtester (free account, iPhone 13); the play log adds `tz`, `fromNote` and the first-session steps, with a daily diary; migrations from the RC (`minSchema` frozen at 3, a fixture per schema); a Development build for regression and frame time, a Release build for the playtest, and the blocker definition; the gate split into part A (this sprint) and part B (US-185); 2 weeks, 10 points.

**Done this sprint (Claude):**
- **Sprint 8 closed** (checks 33–36 passed). **Planning review** (ADR 0047).
- **US-095:** `MigrationTests` on the frozen `saves/schema3.ftc` (spec 007 AC-14); the developer panel's **Measure frame time (20 s)** and frame-timing stats in Development builds; `s09-release-candidate.md` (Part A: 57 rows from s04–s08; Part B: the Release smoke list).
- **US-096:** the play log's `tz`, `fromNote`, `step` and `firstSessionDone` (spec 007 AC-15), a session line for a new town; Part C, the diary.
- Verified in the Editor with touch: Play log On → New game → Replace → Continue (the log's `newGame`, `step`, `tz`); the frame-time button, countdown and result.
- 268 `Sim.Core` and 69 `Sim.View` tests pass. Development and Release Unity builds succeeded from `33afedb`.

**Carry over (from Sprint 8):** the first session's 10 minutes (recorded by the play log, not gated: ADR 0047 §5); alert dismissals and the guide's per-launch memory only if the playtest hits them.

**Review (owner's device results, 2026-10-21):** the owner played the build on the iPhone 13 and declared Phase 1 complete. Gate part A wasn't measured from a log (A1–A3 by the owner's judgement; A4–A6: no blocker reported, the RC built, CI green). Three people findings, fixed in Sprint 10 (ADR 0048): the hand stayed at his hut until the owner sowed by hand; he didn't sow or care in other seasons; day labourers left mid-crop.

**Retro (Claude):**
- *Went well:* the migration fixture paid off at once: Sprint 10's schema 4 migration was tested against the frozen RC town on day one.
- *To improve:* every-season orders were only tested with crops sown in every season (test content), so the real calendar's idle seasons never showed. Test rules on the real content's calendar too. A hand's work that the map didn't show read as no work at all: what the sim does must be visible.
- *Carry over:* gate part B (US-185) before Launch.

## Sprint 10 · 4–10 Jan 2027 · Phase 1 (playtest fixes)

- **Status:** Done. The owner's device check passed on 2026-10-21 (ADRs 0048–0051); PR #15 merged 2026-10-21
- **Branch:** `sprint/10-people-fixes`
- **Goal:** The owner's Phase 1 playtest findings: the hand works every season and is seen working; labourers stay till harvest.
- **Points:** 6
- **Specs for the owner to review:** spec 006 §3.2, §3.3, §3.8, §3.9, §5, §6, §8 (ADR 0048; decided with the owner in the session)
- **Device build:** Yes: Development build (`s10-people-fixes.md`)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-186 | The hand works every season | [F06.3](features/F06.3-standing-orders.md) | 3 | Must | Done |
| US-187 | Labourers till harvest | [F06.1](features/F06.1-day-labourers.md) | 3 | Must | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025); the owner's device check passed
- [x] Test checklist written in `docs/test-checklists/` (`s10-people-fixes.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; the owner merged it to `main` (PR #15, 2026-10-21)

**Done this sprint (Claude):**
- **Sprint 9 closed** at the owner's word (Phase 1 complete). **Root cause** of the idle hand: an every-season order sowed only its own crop, so out of season it waited all season (wheat waits through Spring, Summer and the Monsoon); and the map walked a hand only to his own order fields with work, though his hours tended every growing field. Labourers were paid to the daily pass and left there.
- **US-186:** the hand's best in-season pick by profit per season on the field's soil and moisture (`FarmRules.BestCrop` on the sow sheet's `FarmRules.Estimate`), "Let Manoj choose" in the order sheet, the map walking a paid hand round every growing field.
- **US-187:** `HireLabourers(tile, count)` until the crop's ready hour; they harvest it and go; hired from the growing field's sheet; save schema 4 (schema 3 migrated; `saves/schema4.ftc`).
- Unity compiles the sim (C# 9). **Editor tour with touch** on the RC town imported 72 hours on: the hand had sowed 14 fields and brought in 14 harvests, because lentils are out of season in the Monsoon. Then: the field sheet's hire rows, cost and *Why?*; two labourers hired; the order sheet's **Let Manoj choose** → Every season → Sell to the trader; the map with Manoj and both labourers working; 4 hours on, the labourers harvested field 19 and left, and Manoj re-sowed it; the People and hand sheets. No console errors. Captures are in `docs/art/s10-*.png`.
- **Fixed during the tour:**
  - Hiring closed the field sheet. It now stays open, like Spray, to show "Labourers on this crop".
  - Dadi's "More hands" page and three labels still described hiring for a day.
  - An order line now names the hand's pick when it differs from the order's crop ("Keep Lentils (Rice now)").
- 270 `Sim.Core` (balance gate and goldens unchanged) and 70 `Sim.View` tests pass.

**Review (owner, 2026-10-21; ADR 0049):** three changes, made the same day.
1. **People were drawn under the crops near a field's edges.** Crops now have their own layer, below everyone and everything standing on the land.
2. **An order on a second field waited up to an hour**, because a hand did one action an hour. `orderActionsPerHour` is now 6, so every order acts at once; Care still limits what a hand manages. This exposed a bug: sowing by hand and changing the order lost the player's sowing. The player's sowing now runs first.
3. **Hiring is back in People** ("till the crops are in"). Labourers stay until the last growing crop's ready hour and bring in every ripe field that has no hand's order. The field sheet no longer hires.
- **Verified in the Editor with touch:** the People hire rows and costs; 2 labourers hired, standing on top of the rice at the field's edge (`docs/art/s10-people-on-top-of-crops.png`); a field sheet without hire rows; two orders given through the order sheet, one after the other, both sown at once. No console errors.
- All 270 `Sim.Core` tests (balance gate included) and 70 `Sim.View` tests pass.

**The owner's follow-up: "the hand still waits in his hut" (ADR 0050).** Reproduced: the hand's choice ignored cost, so once the inherited seed potato was gone, a Spring order waited for potato seed (about 3,400 coins) that cash couldn't cover, while radish seed costs about 50. The hand now picks the best crop he can pay for, and an order's own crop falls back to that pick. Verified in the Editor with touch at 2,000 coins: an every-season wheat order through the order sheet in the Monsoon was sown with rice at once, and Manoj walked straight to it (`docs/art/s10-hand-works-with-little-cash.png`). 271 `Sim.Core` and 70 `Sim.View` tests pass.

**The owner's follow-up: "compost doesn't improve the field" (ADR 0051).** Checked: the rules ran as specified, but compost's +2 a season was less than wheat, rice or potato take out (4–5), so a composted field still fell, and whole-number fertility hid every change. Approved fix: compost +6 a season; the soil under a growing composted crop dries 20% more slowly; fertility to one decimal; each sow row shows the soil before and after ("Soil 46.5 → 46.6", amber when it falls); the fertiliser chips say "+5% harvest · holds water" and "+25% harvest". Chemical unchanged. The gate's defaulter check now asks that every default is foreclosed (with richer soil the bot repays in some runs). Verified in the Editor: the sow sheet with compost and chemical, the moisture *Why?* ("Compost holds water: dries slower by 20%") and the fertility *Why?* in points. 272 `Sim.Core` and 70 `Sim.View` tests pass.

**Review (owner's device check, 2026-10-21):** passed on the iPhone 13 ("looks good"). Sprint 10 is closed when PR #15 is merged.

**Phase 2 planning started in the same session.** The owner's enhancement requests were decided one at a time and recorded in `STATUS.md` (Next up) for the Phase 2 ADRs and specs: a 16 × 12 map growing by era; the village layout with road acres and neighbours not for sale; the trader's 4 t truck (6:00 to midnight, a daily price, the stall paused at night); daily supermarket orders (fresh today, rice and potato in 15 h, the hand delivering first); and buffalo and cows (cut-and-carry green fodder, a straw stack, a feed room).

## Sprint 11 · 11–24 Jan 2027 · Phase 2 (planning, the village, the truck and orders; 2 weeks, ADR 0057)

- **Status:** Done: merged (PR #16, 2026-10-22). The owner's device check passed (2026-10-22, frame time p95 5.37 ms). The device review's US-196–US-198 (ADR 0059) done and Editor-tested; follow-up Development build made (`s11b-device-review-sheets.md`)
- **Branch:** `sprint/11-phase2-planning`
- **Goal:** Phase 2's decisions recorded (ADRs 0052–0057), specs 010 and 011 approved, the Phase 2 sprints planned, and the village map, the trader's truck, daily prices and supermarket orders built and playable on the iPhone.
- **Points:** 42 (35 planned + 7 from the device review)
- **Specs for the owner to review:** 010 (approved 2026-10-21), 011 (approved 2026-10-21)
- **Device build:** Yes: Development build (`s11-village-truck-orders.md`)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-188 | The 16 × 12 map and the village layout | [F02.4](features/F02.4-village-map.md) | 3 | Must | Done |
| US-189 | Save schema 5: remap tile ids, the farm lane takes `s5` | [F02.4](features/F02.4-village-map.md) | 5 | Must | Done |
| US-190 | The village on screen: camera, edge, places, neighbours' fields | [F02.4](features/F02.4-village-map.md) | 5 | Must | Done |
| US-191 | Village and edge art in Blender | [F02.4](features/F02.4-village-map.md) | 5 | Must | Done |
| US-192 | The truck's day, the daily price and the stall at night | [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) | 5 | Must | Done |
| US-193 | Supermarket orders | [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) | 5 | Must | Done |
| US-194 | Rice and potato in 15 hours; balance re-measured | [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) | 2 | Must | Done |
| US-195 | Orders and truck on screen | [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) | 5 | Must | Done |
| US-196 | One row per supermarket order (device review, ADR 0059) | [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) | 1 | Must | Done |
| US-197 | The Store in sections (device review, ADR 0059) | [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) | 3 | Must | Done |
| US-198 | A hand's field order starts with the sow sheet (device review, ADR 0059) | [F06.3](features/F06.3-standing-orders.md) | 3 | Must | Done |

**Owner request after the sprint's review (2026-11-12, ADR 0103):** the godown sheet says how goods get there, and the rented space can be stopped from the next season in one tap; no points (a follow-up to US-237's device check, on the sprint branch). Also ADR 0105 (the Store's room by crop; part harvest, save schema 17) and ADR 0104: the Store's mandi-trip line and *Your land → For sale* only for land that is for sale.

**Order of work:** US-188 → US-189 (the map and its migration) → US-192 → US-193 → US-194 (the sim) → US-191 → US-190 → US-195 (art and screens) → the device build.

**Sprint end checklist**

- [x] ADRs 0052–0057 written; GDD and `CLAUDE.md` updated
- [x] Specs 010 and 011 written, every gap closed with the owner, approved
- [x] Phase 2 sprints planned (this file), feature files F02.4 and F04.3 with stories and tasks; `epics.md` updated
- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; [x] the owner's device check passed (US-190.T6 measured there, 2026-10-22)
- [x] Test checklists written in `docs/test-checklists/` (`s11-village-truck-orders.md`; follow-up `s11b-device-review-sheets.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened; the owner merged it to `main` (PR #16, 2026-10-22)

**Done this sprint (Claude):**
- ADRs 0052–0057 (the map grows by era, the village layout, the truck, supermarket orders, cattle, the Phase 2 spec cadence); GDD and `CLAUDE.md` updated.
- Spec 010 (map, village and edge): 6 gaps closed with the owner (the for-sale layout; a full river-bank strip with the commons in its west half; `s5` paid at 2 × its price; soils and location by geography; the dealer and tappable places; neighbours' seasonal fields). Specs 002 and 008 amended.
- Spec 011 (the trader's truck and supermarket orders): 6 gaps closed (a daily price at 6:00; the market clears overnight; delivery at the collection point, paid at 6:00 next morning, shown in the Store; two crop orders plus a small greens order; the hand sells held produce at 6:00; the first sale at any hour, orders after the first session). Specs 003–007 and 009 amended.
- US-188–US-191 (the 16 × 12 village map, its migration, the village on screen, the Blender village art), US-192 (the truck, daily prices, the stall at night), US-193 (supermarket orders), US-194 (15-hour rice and potato; ADR 0058 balance: orders 0.5–1 acre's sowing, 14.8% of sales), US-195 (orders and the truck on screen; the truck and van in Blender). 303 + 80 tests; Editor tours with touch; Development build.

## Sprint 12 · 25–31 Jan 2027 · Phase 2 (cattle; spec 014 written)

- **Status:** Done. The owner's device check on the iPhone 13 passed (2026-10-24); PR #17 merged to `main`. Spec 012 approved 2026-10-22 (ADR 0060); US-126 done and approved by the owner (2026-10-22); US-206 added (ADR 0061); US-126 and US-199–US-202 done and approved; US-203 done and approved (2026-10-23); ADR 0064 the cattle acre (US-213) and US-204 done and approved; US-206 done and approved (ADR 0065; the dairy sheet restyled like the Orders and Store sheets); US-207 done and approved; US-205 done (owner to review on the device); the Development build made (owner), device check next
- **Branch:** `sprint/12-cattle-citizens`
- **Goal:** Spec 012 approved and built: buffalo and cows in a shed, milk to the co-op every morning, fodder, straw and feed, playable on the iPhone. Spec 014 (citizens, households and population) written and approved; its code comes in Sprints 13–14.
- **Points:** 49 (spec 012 re-pointed the ~15 estimate to 36; US-206 adds 8 (ADR 0061), US-207 5 (ADR 0062); runs 2 weeks as Sprint 11 did)
- **Specs for the owner to review:** 012 (approved 2026-10-22), 014
- **Device build:** Yes: Development build (`s12-cattle.md`)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-126 | Raise animals: the shed, buying and selling, milk and the lactation cycle | [F13.1](features/F13.1-livestock.md) | 5 | Must | Done |
| US-199 | Feeding: the feed room, the straw stack, the compost pit, hunger and health | [F13.1](features/F13.1-livestock.md) | 5 | Must | Done |
| US-200 | Green fodder: berseem and sorghum cut daily, sold standing, the fodder order | [F13.1](features/F13.1-livestock.md) | 5 | Must | Done |
| US-201 | Health and help: vaccination, disease and the vet, the animals order | [F13.1](features/F13.1-livestock.md) | 3 | Must | Done |
| US-202 | The books: accounts, the dairy loan, foreclosure, save schema 7 | [F13.1](features/F13.1-livestock.md) | 3 | Must | Done |
| US-203 | Balance: a dairy bot and payback | [F13.1](features/F13.1-livestock.md) | 2 | Must | Done |
| US-213 | The cattle acre (ADR 0064) | [F13.1](features/F13.1-livestock.md) | 3 | Must | Done |
| US-204 | Cattle art in Blender | [F13.1](features/F13.1-livestock.md) | 5 | Must | Done |
| US-205 | Cattle on screen | [F13.1](features/F13.1-livestock.md) | 8 | Must | Done (passed the device check 2026-10-24) |
| US-206 | The village redrawn: a middle street, buildings from all sides, the dairy co-op (ADR 0061, 0065) | [F02.4](features/F02.4-village-map.md) | 8 | Must | Done |
| US-207 | A living valley: varied neighbours' land, farmsteads, your land at a glance (ADR 0062) | [F02.4](features/F02.4-village-map.md) | 5 | Must | Done |

**Order of work:** US-126 → US-199 → US-200 → US-201 → US-202 (the sim, each reviewed by the owner) → US-203 (balance) → US-204, US-206 and US-207 (art, the village redrawn, the valley) → US-205 (screens, Editor tour) → spec 014 written alongside, its gaps closed with the owner → the device build.

**Sprint end checklist**

- [x] Spec 012 written, every gap closed with the owner, approved (ADR 0060); GDD, `CLAUDE.md` and the amended specs updated
- [x] Spec 014 written, every gap closed with the owner, approved (ADR 0063); F11.1–F11.3 broken into stories and tasks (55 points: S13 39, S14 16)
- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch
- [x] Test checklist `docs/test-checklists/s12-cattle.md`; Development build (made by the owner 2026-10-23, checked: content identical, `UNITY_DEVELOPER_BUILD`, same bundle id); the owner's device check passed (2026-10-24)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened with labels and the milestone; owner merged it to `main` (PR #17)

## Sprint 13 · 8–21 Feb 2027 · Phase 2 (citizens; specs 015 and 016 written; 2 weeks, as S12)

- **Status:** Done (device check passed 2026-10-25; PR #18). The owner's two requests done and approved (2026-10-24, ADR 0066): fodder stands no longer keep labourers hired (US-214), the People sheet in the Store's layout (US-215, checked on the iPhone). US-105 done and approved; US-106 done and approved; US-107 done and approved; US-108 done and approved; US-209 done and approved; US-208 done; US-212 done, layout approved (ADR 0067: 2 houses an acre); US-210 done; spec 016 approved (ADR 0068, 2026-10-25: the mill, the bakery and a dairy, own books); spec 015 approved (ADR 0069, 2026-10-25: one hiring board, fair pay, output, HR events)
- **Branch:** `sprint/13-citizens`
- **Goal:** Spec 014 built (ADR 0063): citizens and the life clock, the family house, homes and people art, household budgets, needs and happiness, work and food, your people on screen; save schema 9 with its migration and fixture. Specs 015 (full hiring and HR) and 016 (businesses and production) written and approved; their code comes later.
- **Points:** 39 planned + the owner's two requests
- **Specs for the owner to review:** 015, 016
- **Device build:** Yes: Development build

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-214 | Fodder stands don't keep labourers hired (owner, 2026-10-24) | [F06.1](features/F06.1-day-labourers.md) | 1 | Must | Done |
| US-215 | The People sheet like the Store and Orders sheets (owner, 2026-10-24) | [F08.2](features/F08.2-hud-and-panels.md) | 3 | Must | Done |
| US-105 | Citizens: the model, Phase 1 hands as citizens, save schema 9 | [F11.1](features/F11.1-citizens-and-life-clock.md) | 5 | Must | Done |
| US-106 | The life clock: ageing and retirement | [F11.1](features/F11.1-citizens-and-life-clock.md) | 3 | Must | Done |
| US-208 | The family house: build, rent, unlock and placement | [F11.1](features/F11.1-citizens-and-life-clock.md) | 5 | Must | Done (2 an acre, ADR 0067) |
| US-212 | Homes and people art in Blender | [F11.1](features/F11.1-citizens-and-life-clock.md) | 5 | Must | Done (layout approved, ADR 0067) |
| US-107 | Household budgets: Engel's law, food met, savings | [F11.2](features/F11.2-households-needs-and-happiness.md) | 3 | Must | Done |
| US-108 | Needs and happiness | [F11.2](features/F11.2-households-needs-and-happiness.md) | 5 | Must | Done |
| US-209 | Work and food: outside work, your labourers first, the town's food demand | [F11.2](features/F11.2-households-needs-and-happiness.md) | 5 | Must | Done |
| US-210 | Your people on screen | [F11.2](features/F11.2-households-needs-and-happiness.md) | 8 | Must | Done (the family card and flow lines moved to US-109, US-110) |

**Order of work:** US-214 and US-215 (approved by the owner first) → US-105 → US-106 → US-107 → US-108 → US-209 (the sim, each reviewed by the owner) → US-208 and US-212 (the family house and its art; the layout previewed to the owner first) → US-210 (screens, Editor tour) → specs 015 and 016 written alongside, their gaps closed with the owner one per message → the device build.

**Sprint end checklist**

- [x] US-214 and US-215 approved by the owner (2026-10-24)
- [x] Specs 015 and 016 written, every gap closed with the owner, approved; GDD and `CLAUDE.md` updated (016: ADR 0068; 015: ADR 0069)
- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch
- [x] Save schema 9: migration, `saves/schema9` fixture (checked current 2026-10-25), every older schema loads
- [x] Test checklist `docs/test-checklists/s13-citizens.md`; Development build made by the owner; device check passed on the iPhone 13 (2026-10-25: frame time main p95 5.32 ms, GPU p95 6.54 ms, 60 fps, 0.08% over 25 ms)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request opened with labels and the milestone `Phase 2 · Hamlet & Village` (PR #18); the owner merges it to `main`

## Sprint 14 · 22 Feb – 7 Mar 2027 · Phase 2 (population flows, the flour mill; specs 017 and 013 written; 2 weeks, as S13)

- **Status:** Done (the owner's device check passed, PR #19 merged; checks 7, 8, 21, 25 and 27 finished in the Editor on 2026-10-27). US-217 done and approved; US-109 done and approved (ADR 0070 marriage is patrilocal); US-110 done and approved (save schema 10); US-111 done and approved; US-211 done (ADR 0071 the home loan, re-pointed 3 → 6)
- **Branch:** `sprint/14-flows-and-mill`
- **Goal:** Spec 014 finished (F11.3): families move in and out, a hand brings his family, births, marriages and gentle deaths, the bounded family tree, every bot reaches the Village's households. Spec 016's first part built (F12.1): found the flour mill on an owned acre, its own books, the overdraft and closing. Save schema 10 with its migration and fixture. Specs 017 (shops, customer choice and rivals) and 013 (irrigation, equipment, orchards and granary) written and approved; their code comes in Sprint 16.
- **Points:** 36 (F11.3 19 with the home loan, F12.1 16, US-217 1)
- **Specs for the owner to review:** 017, 013
- **Device build:** Yes: Development build

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-217 | The citizen card's *Lives in* says "alone" for someone living alone (owner, 2026-10-25) | [F11.2](features/F11.2-households-needs-and-happiness.md) | 1 | Must | Done |
| US-109 | Births, marriages and deaths | [F11.3](features/F11.3-population-flows-and-family-trees.md) | 5 | Must | Done |
| US-110 | Migration: families in and out, a hand's family, every path | [F11.3](features/F11.3-population-flows-and-family-trees.md) | 5 | Must | Done |
| US-111 | The family tree | [F11.3](features/F11.3-population-flows-and-family-trees.md) | 3 | Should | Done |
| US-211 | Balance: population bots and gates; the home loan (ADR 0071) | [F11.3](features/F11.3-population-flows-and-family-trees.md) | 6 | Must | Done |
| US-115 | Found a business: the flour mill | [F12.1](features/F12.1-business-founding-and-books.md) | 8 | Must | Done |
| US-116 | Business books | [F12.1](features/F12.1-business-founding-and-books.md) | 5 | Must | Done |
| US-117 | Overdraft and failure | [F12.1](features/F12.1-business-founding-and-books.md) | 3 | Must | Done |

**Order of work:** US-217 → US-109 → US-110 → US-111 → US-211 (the sim, each reviewed by the owner; the family card and away lines Editor-tested) → US-115 sim (schema 10) → US-116 → US-117 → the mill's art and layout (previewed to the owner first) → US-115 screens (Editor tour) → specs 017 and 013 written alongside, their gaps closed with the owner one per message → the device build.

**Sprint end checklist**

- [x] Specs 017 and 013 written, every gap closed with the owner, approved (ADR 0074, 0075); GDD, `CLAUDE.md`, F12.3, F12.4, F13.2 and F13.3 updated with tasks
- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch
- [x] Save schema 10: migration, `saves/schema10` fixture, every older schema loads
- [x] The mill's layout previewed to and approved by the owner
- [x] Test checklist `docs/test-checklists/s14-flows-mill.md`; Development build; the owner's device check
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, the milestone `Phase 2 · Hamlet & Village` and the project `FarmToCity` (status In Progress); the owner merges it to `main` (PR #19)

## Owner requests pending after Sprint 15 (raised 2026-10-28)

The owner takes these up once Sprint 15 is done. **Owner, 2026-10-29: they're built in Sprint 15 itself, on the same branch and PR #20, before the device check, so one build covers both.** Each story keeps its pushbacks. **Planned into Sprint 15 (2026-10-29, ADR 0083: 18 gaps closed with the owner, re-pointed 3 + 2 + 7 + 6 = 18).**

| ID | Story | Feature | Points | Note |
| --- | --- | --- | --- | --- |
| US-219 | Your townspeople at work on your fields | [F11.4](features/F11.4-full-hiring-and-hr.md) | 3 | US-112 (this sprint) already lets you hire a townsperson as a hand with orders; unpaid work for housing would be bonded labour, so this adds housing as part of pay |
| US-220 | Your townspeople seen at work as labourers | [F06.1](features/F06.1-day-labourers.md) | 2 | Presentation gap |
| US-221 | Your season, earned and spent | [F14.4](features/F14.4-personal-finance-hub-and-milestones.md) | 7 | Amends spec 019 (Sprint 18's statements and hub) rather than building it twice |
| US-222 | The weather on the map | [F08.6](features/F08.6-living-weather.md) | 6 | Look previewed first; reduced motion; frame time on the iPhone 13 |

## Sprint 15 · 8–21 Mar 2027 · Phase 2 (the bakery and the dairy, full hiring and HR; specs 018 and 019 written; 2 weeks, ADR 0076)

- **Status:** Done: merged (PR #20, 2026-10-31). The owner's device check passed 2026-10-31 (plan approved by the owner, 2026-10-27). Before it: Sprint 14's checklist finished in the Editor (checks 7, 8, 21, 25, 27 pass; the field sheet's home loan fixed)
- **Branch:** `sprint/15-chains-and-hr`
- **Goal:** Spec 016's production chains built (F12.2): recipes, the bakery (pav and rusk from your atta) and the dairy (paneer, curd and ghee from your milk), each with its art, screens and buyers. Spec 015 built (F11.4): one hiring board for every role, interviews, references and negotiation, output from skill, motivation and fatigue, courses and four traits, HR events and employer reputation. Save schema 11 with its migration and fixture (ADR 0076). The developer panel's Next era. Specs 018 (school, literacy, Codex, advisors, the Village unlock) and 019 (statements, the finance hub, milestones) written and approved; their code comes in Sprints 17 and 18.
- **Points:** 56 (F12.2 16 with US-223, F11.4 21, US-218 1; the owner's requests 18, ADR 0083: US-219 3, US-220 2, US-221 7, US-222 6)
- **Specs for the owner to review:** 018, 019
- **Device build:** Yes: Development build

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-218 | The developer panel's Next era (ADR 0076) | [F08.4](features/F08.4-developer-panel-unity.md) | 1 | Must | Done (approved) |
| US-118 | Recipes | [F12.2](features/F12.2-production-chains.md) | 5 | Must | Done (approved) |
| US-119 | The bakery | [F12.2](features/F12.2-production-chains.md) | 5 | Must | Done (ADR 0079) |
| US-216 | The dairy: paneer, curd and ghee | [F12.2](features/F12.2-production-chains.md) | 5 | Must | Done (ADR 0080) |
| US-112 | Hiring board | [F11.4](features/F11.4-full-hiring-and-hr.md) | 8 | Must | Done |
| US-113 | Productivity and training | [F11.4](features/F11.4-full-hiring-and-hr.md) | 8 | Must | Done |
| US-114 | HR events | [F11.4](features/F11.4-full-hiring-and-hr.md) | 5 | Should | Done (ADR 0082) |
| US-219 | Your townspeople at work on your fields (owner request, ADR 0083) | [F11.4](features/F11.4-full-hiring-and-hr.md) | 3 | Should | Done (approved) |
| US-220 | Your townspeople seen at work as labourers (owner request, ADR 0083) | [F06.1](features/F06.1-day-labourers.md) | 2 | Should | Done (approved) |
| US-221 | Your season, earned and spent (owner request; spec 019 amended, ADR 0083; save schema 12) | [F14.4](features/F14.4-personal-finance-hub-and-milestones.md) | 7 | Must | Done (approved) |
| US-222 | The weather on the map (owner request, ADR 0083) | [F08.6](features/F08.6-living-weather.md) | 6 | Should | Done (approved; device check passed) |
| US-223 | Whoever works a business is seen there (owner, device check) | [F12.2](features/F12.2-production-chains.md) | 1 | Should | Done |

**Order of work:** specs 018 and 019 drafted first, their gaps closed with the owner one per message alongside the code → US-218 (Next era, so the Village businesses can be reached) → US-118 recipes (sim) → US-119 and US-216 sim → the bakery's and the dairy's art and layouts (previewed to the owner first) → their screens (Editor tours) → US-112 (save schema 11 holding the workers and the bakery's and dairy's settings; the Hire screen) → US-113 (golden replays regenerated once) → US-114 → balance with the bots (spec 015 §9, spec 016 §9) → the whole checklist in the Editor → the device build. **Then the owner's requests (ADR 0083):** specs 008, 014, 015 and 019 amended and approved → US-219 → US-220 → US-221 (save schema 12) → the weather look previewed and approved → US-222 → their checks added to `s15-chains-hr.md` and run in the Editor → one new Development build (the 2026-10-29 build superseded) → the owner's device check.

**Sprint end checklist**

- [x] Specs 018 and 019 written, every gap closed with the owner, approved; GDD and `CLAUDE.md` updated; F14.1–F14.4 and US-102 broken into tasks (018 approved 2026-10-27, ADR 0077; 019 approved 2026-10-27, ADR 0078)
- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch
- [x] Save schema 11: migration, `saves/schema11` fixture, every older schema loads
- [x] The bakery's and the dairy's layouts previewed to and approved by the owner
- [x] Balance: spec 015 §9 and spec 016 §9 measured with the bots; targets recorded in an ADR, contradictions flagged to the owner (ADR 0082: a refused raise loses the worker, a day away, the dairy's bounds widened; `GateTests.Hr`)
- [x] Test checklist `docs/test-checklists/s15-chains-hr.md`, every non-device check run in the Editor; Development build; the owner's device check (checklist rows 27–39 added for US-219 to US-222 and run in the Editor by touch 2026-10-30; one new Development build made 2026-10-30, superseding the 2026-10-29 one, Xcode compile check passed; **the owner's device check passed 2026-10-31, checks 1–40; their one change built as US-223, check 41**)
- [x] `STATUS.md`, feature files and this file updated
- [x] The owner's requests US-219 to US-222 (ADR 0083): gaps closed with the owner (18, done), specs 008, 014, 015 and 019 amended and approved, each story Editor-tested by scripted touch and reviewed; save schema 12 with migration and `saves/schema12`; the weather look approved before code (all four approved 2026-10-30)
- [x] Pull request with labels, the milestone `Phase 2 · Hamlet & Village` and the project `FarmToCity` (status In Progress); the owner merged it to `main` (PR #20, 2026-10-31)

## Sprint 15b · 22–28 Mar 2027 · Phase 2 (the crop ladder, ad hoc, owner 2026-10-31)

- **Status:** Done. Every story approved; the owner's device check passed on the iPhone 13 (2026-11-03); PR #21 merged 2026-11-03
- **Branch:** `sprint/15b-crop-ladder`, from `main` after PR #20
- **Goal:** Every season has a crop for every return. Six real Indian crops, no formula changes, the sow sheet compares crops fairly, every balance gate holds.
- **Points:** 30 (Must 29, Could 1); US-233 added ad hoc (owner, 2026-11-02)
- **Specs for the owner to review:** 020 and ADR 0084 as a whole; spec 002's amendment and ADR 0085 (US-233, approved 2026-11-02)
- **Device build:** Yes: Development build, `docs/test-checklists/s15b-crop-ladder.md`
- **Milestone and labels:** `Phase 2 · Hamlet & Village`; `type:spec`, `type:adr`, `type:feature`, `type:balance`; `area:content`, `area:sim`, `area:ui`, `area:art`, `area:tooling`; `documentation`
- **Why a "b":** Sprints 16–18 keep their numbers, because other documents refer to them; their dates move a week later.
- Owner: close the gaps; approve the spec and ADR; approve the Blender previews (US-229.T2); run the device checklist; merge the pull request.

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-224 | The crop-ladder spec and ADR approved, the GDD updated | [F02.5](features/F02.5-crop-ladder.md) | 2 | Must | Done |
| US-225 | Six crops in content, true to the farm's rules | [F02.5](features/F02.5-crop-ladder.md) | 5 | Must | Done |
| US-226 | Balanced: the rule, the ladder and diversifier bots, every gate | [F02.5](features/F02.5-crop-ladder.md) | 5 | Must | Done |
| US-227 | No crop named in code | [F02.5](features/F02.5-crop-ladder.md) | 2 | Must | Done |
| US-228 | The sow sheet as a ladder: order, ready time, an hour's earnings, notes | [F02.5](features/F02.5-crop-ladder.md) | 3 | Must | Done |
| US-229 | The new crops drawn in Blender, seen in the Editor | [F02.5](features/F02.5-crop-ladder.md) | 5 | Must | Done |
| US-230 | Neighbours grow maize | [F02.5](features/F02.5-crop-ladder.md) | 1 | Could | Done |
| US-231 | The time card's words | [F02.5](features/F02.5-crop-ladder.md) | 1 | Must | Done |
| US-232 | The crop calendar, and only this season's crops on the sow sheet | [F02.5](features/F02.5-crop-ladder.md) | 3 | Must | Done |
| US-233 | Dry soil dries slower (ad hoc, owner 2026-11-02; ADR 0085) | [F02.1](features/F02.1-land-and-soil.md) | 3 | Must | Done |

**Order of work:** US-224 (gaps, approval, GDD) → US-225 → US-227 → US-226 → US-229's previews, approved before they go in → US-228 → US-232 (layout previewed first) → US-231 → US-229's Editor tour → US-230 if there's room → the checklist's non-device checks in the Editor → one Development build. One stop for the owner's review after each story.

**Definition of Ready (ADR 0025)**

- [x] G1–G14 answered (2026-10-26)
- [x] G15–G20 answered (2026-10-31)
- [x] G21 and G22 answered (2026-10-31)
- [x] The spec and ADR approved as a whole (2026-10-31)
- [x] Each story's acceptance criteria name their tests

**Sprint end checklist**

- [x] `dotnet build` and `dotnet test` green in CI; every existing gate at its threshold; the golden replays' content untouched
- [x] The balancer's before-and-after numbers recorded in spec 020 §9
- [x] Every schema change has a migration, a fixture and a test
- [x] The Editor tour done with scripted touch, every capture looked at; the Editor saves restored and identical
- [x] Device checklist, one Development build, the unsigned Xcode compile check; the owner's device check
- [x] Feature file, this file, `STATUS.md`, `GDD.md` and `CLAUDE.md`'s ADR table updated; the adhoc folder gone
- [x] Pull request with labels and the milestone; the owner merged it to `main` (PR #21, 2026-11-03)
- [x] After the merge, Sprint 16's section and plan updated for what the crops change (spec 020 G15, G18)

## Sprint 16 · 29 Mar – 11 Apr 2027 · Phase 2 (irrigation, machines, orchards and the granary; shops, customer choice and rivals; 2 weeks, ADR 0076)

- **Status:** Done: merged (PR #22, 2026-11-07). Plan approved by the owner, 2026-10-31. The crop ladder (Sprint 15b) is merged (PR #21); the plan is checked against it first (spec 020 G15, G18)
- **Branch:** `sprint/16-shops-and-farm` (`main` merged in after PR #21, 2026-11-03)
- **Goal:** Spec 013 built (F13.2, F13.3): the irrigation ladder, machines to buy, lease or hire, whole-acre orchards and the granary. Spec 017 built (F12.3): a vegetable stall, a tea stall and a sweet shop, customers choosing between shops, and stars (rivals, F12.4, in Sprint 17, ADR 0088). Save schema 14 with its migration and fixture (ADR 0076, 0083, 0084).
- **Points:** 43 (US-127 5 → 8 with the borewell; US-130 3 → 6 with renting and letting; owner 2026-11-03. US-234 a second cattle shed (5) in, US-122 Rival entry (5) moved to Sprint 17; ADR 0088, owner 2026-11-04)
- **Specs for the owner to review:** none (013 and 017 approved 2026-10-27)
- **Device build:** Yes: Development build

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-130 | Granary | [F13.3](features/F13.3-orchards-and-granary.md) | 6 | Must | Done |
| US-127 | Irrigation ladder | [F13.2](features/F13.2-irrigation-and-equipment.md) | 8 | Must | Done |
| US-234 | A second cattle shed | [F13.1](features/F13.1-livestock.md) | 5 | Should | Done |
| US-128 | Equipment | [F13.2](features/F13.2-irrigation-and-equipment.md) | 8 | Should | Done |
| US-129 | Orchard acre | [F13.3](features/F13.3-orchards-and-granary.md) | 5 | Should | Done |
| US-120 | Customer choice | [F12.3](features/F12.3-services-and-customer-choice.md) | 8 | Must | Done |
| US-121 | Reputation | [F12.3](features/F12.3-services-and-customer-choice.md) | 3 | Should | Done |

**Order of work:** the farm first, because a normal town can use it now, while shops open only with the Village (its gate comes in Sprint 17, so until then through the developer panel's **Next era**). The art is previewed to the owner before each story's code: the granary (approved 2026-11-03: a godown in the mandi town, bought or rented, and let out) → US-130 → the canal, channels, drip lines, the pump on the well and the borewell (approved 2026-11-04) → US-127 → bullocks and plough, tractor and harvester (approved 2026-11-04: drawn at work and at 70%, ADR 0088) → the second cattle acre's layout → US-234 → US-128 → orchard rows → US-129 → the handcart, tea stall, sweet shop and pitches → US-120 → US-121 → balance with the bots (spec 013 §9, spec 017 §9) → the whole checklist in the Editor → the device build. One stop for the owner's review after each story. Schema 14 grows on this branch and ships once, with the device build.

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch
- [x] Save schema 14 (13 was the crop ladder's, ADR 0084): migration, `saves/schema14` fixture, every older schema loads
- [x] Art previewed to and approved by the owner before each story's code
- [x] Balance: spec 013 §9 and spec 017 §9 measured with the bots; contradictions flagged to the owner (ADR 0093: chai 12, sweets 300 and 360, the vegetable stall at the mandi, an acre shop's share shown; the canal +3–8%, drip without power and fertigation +15%, the granary on rice, maize and mustard; `GateTests.Shops`, `GranaryTests.Rice_Waits_Pays`)
- [x] Test checklist `docs/test-checklists/s16-shops-and-farm.md`, every non-device check run in the Editor (done 2026-11-06: checks 2–43); Development build (done 2026-11-06); the owner's device check (passed 2026-11-07; frame time main p95 4.93 ms, GPU p95 9.21 ms, 60 fps, 0.00% over 25 ms, under ADR 0094's GPU line)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, the milestone `Phase 2 · Hamlet & Village` and the project `FarmToCity` (status In Progress); the owner merges it to `main` (PR #22 merged 2026-11-07)

## Sprint 17 · 12–25 Apr 2027 · Phase 2 (the school and literacy, the Codex and advisors, the Village unlock, rival entry; 2 weeks, ADR 0095)

- **Status:** Plan approved by the owner, 2026-11-07 (plan check: 11 gaps closed one per message, ADR 0095). Started 2026-11-07: the school's art approved; US-131 and US-132 approved (2026-11-08); the newcomers' carts and spot approved; US-122 approved (2026-11-10, ADR 0096); the `village` letter approved; US-102 approved (2026-11-10; ADR 0097: the Village at 4–5 weeks); the Codex's art approved; US-133 approved (2026-11-10, ADR 0098); the advisors' portraits approved; US-134 approved (2026-11-10, ADR 0099); the balance step (ADR 0100), the checklist in the Editor and the Development build done (2026-11-10). **Done:** the owner's device check passed every check (2026-11-10; frame time main p95 5.09 ms, GPU p95 8.72 ms); ADR 0100 accepted; PR #23 merged
- **Branch:** `sprint/17-school-and-village`, from `main` after PR #22
- **Goal:** Spec 018 built (F14.1, F14.2, US-102): the school on its plot as a gift to the village, literacy from pupils and adult classes, the Codex's cards with the player's numbers, three advisors, and the Village unlocked by its gate. US-122 built (F12.4): newcomers on a gap or when your shop prices above the village's, on a free pitch or as a cart on the lane, and the grocer's and tea stall's price cuts, so that overpricing no longer pays (ADR 0093). Save schema 15 with its migration and fixture.
- **Points:** 36 (re-pointed, ADR 0095: US-131 5 → 8, US-132 3 → 5, US-133 5 → 8, US-134 3 → 5, US-102 2 → 5, US-122 5)
- **Specs for the owner to review:** none (018 approved 2026-10-27; 017 and 018 filled in by ADR 0095)
- **Device build:** Yes: Development build, `docs/test-checklists/s17-school-and-village.md`
- **Milestone and labels:** `Phase 2 · Hamlet & Village`; `type:feature`, `type:spec`, `type:adr`, `type:balance`; `area:sim`, `area:content`, `area:ui`, `area:art`, `area:tooling`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-131 | First school | [F14.1](features/F14.1-school-and-literacy.md) | 8 | Must | Done |
| US-132 | Literacy | [F14.1](features/F14.1-school-and-literacy.md) | 5 | Must | Done |
| US-122 | Rival entry | [F12.4](features/F12.4-rivals-and-competition.md) | 5 | Should | Done (approved) |
| US-102 | Village unlock | [F09.4](features/F09.4-era-unlocks-village-to-city.md) | 5 | Must | Done (approved) |
| US-133 | Codex | [F14.2](features/F14.2-codex-and-advisors.md) | 8 | Must | Done (approved) |
| US-134 | Advisors | [F14.2](features/F14.2-codex-and-advisors.md) | 5 | Must | Done (approved) |

**Order of work:** the school's art and its plot's layout previewed → US-131 → US-132 → the newcomer's cart spot previewed → US-122 → the `village` letter's text previewed → US-102 → the Codex's icons previewed → US-133 → the advisors' portraits previewed → US-134 → balance with the bots (`GateTests.Village` homes first 28–40 and 50–64 days, every order reachable, ADR 0097; `GateTests.Shops` with newcomers and price cuts, a stall at 1.1 no better than at 1.0; literacy at the Village 50–70% (restated about 45%, ADR 0100); Codex cards 12–18 by the Village; town happiness about 72) → the whole checklist in the Editor by scripted touch → the device build, writing down both frame-time p95s (ADR 0094: main ≤ 8.3 ms, GPU ≤ 11 ms; about 1.8 ms of GPU room). One stop for the owner's review after each story. Schema 15 grows on this branch and ships once, with the device build.

**If it runs over,** cut in spec 018 §11's order: the advisors' alert lines, then adult classes, then Codex cards beyond the Money and Business groups. US-122 stays (ADR 0093 needs it).

**Definition of Ready (ADR 0025)**

- [x] Every story, task and acceptance criterion checked against specs 017 and 018, ADRs 0076, 0077, 0088, 0093, 0094 and the code after Sprint 16
- [x] G1–G11 answered (2026-11-07, ADR 0095)
- [x] Each story's acceptance criteria name their tests

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch
- [x] Save schema 15: migration, `saves/schema15` fixture, every older schema loads
- [x] Art and layouts previewed to and approved by the owner before each story's code
- [x] Balance: spec 018 §9 and spec 017 §9's newcomers measured with the bots; ADR 0093's overpricing check passes; contradictions flagged to the owner (ADR 0100: literacy's target restated, in the pull request)
- [x] Test checklist `docs/test-checklists/s17-school-and-village.md`, every non-device check run in the Editor (done 2026-11-10); Development build (done 2026-11-10); the owner's device check with both frame-time p95s written down (passed 2026-11-10: main p95 5.09 ms, GPU p95 8.72 ms, 60 fps, 0.00% over 25 ms)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, the milestone `Phase 2 · Hamlet & Village` and the project `FarmToCity` (status In Progress); the owner merges it to `main` (PR #23 merged 2026-11-10)

## Sprint 18 · 26 Apr – 9 May 2027 · Phase 2 (statements, the hub, the deposit, milestones; every amount due, confirm cards, Your land; the playtest town; 2 weeks, ADR 0101)

- **Status:** **Done and closed (2026-11-12).** Merged in PR #24 (docs close in #25). Plan check 2026-11-11 (ADR 0101); every story approved by the owner, US-237 included; owner requests after review: ADRs 0103 (godown), 0104 (mandi line, For sale) and 0105 (the trader's room by crop, part harvest, save schema 17). The owner installed the Release build (`9974013`) on the iPhone, found everything good, and closed the sprint; later findings are taken up as fixes. **Not measured:** the two frame-time p95s (they need a Development build): carried to Sprint 19's gate A6
- **Branch:** `sprint/18-statements-and-playtest` (merged to `main`)
- **Goal:** The money screens finished (spec 019): everything the close takes shown before it takes it; the season page with three statements, every row itemised; *Your wealth* as the hub; a savings deposit used only with the player's consent; milestones. The owner's safety requests: confirm cards as Hay Day's, and *Your land* in the Menu with *Sell* only there. A playtest town and a Release build for Sprint 19. Save schema 16 with its migration and fixture.
- **Points:** 36 (US-235 8, US-137 10, US-135 7, US-236 5, US-136 3, US-237 3)
- **Specs for the owner to review:** none (019 approved 2026-10-27 and re-approved 2026-10-30; 019 and 008 amended by ADR 0101)
- **Device build:** Yes: a Development build for the checklist (`docs/test-checklists/s18-statements-savings-milestones.md`), then the Release build with the playtest town (US-237)
- **Milestone and labels:** `Phase 2 · Hamlet & Village`; `type:feature`, `type:spec`, `type:adr`, `type:bug`, `type:balance`; `area:sim`, `area:content`, `area:ui`, `area:tooling`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-235 | Every amount due, confirm cards, Your land | [F14.4](features/F14.4-personal-finance-hub-and-milestones.md) | 8 | Must | Done (approved) |
| US-137 | Statements | [F14.3](features/F14.3-financial-statements.md) | 10 | Must | Done (approved) |
| US-135 | Finance hub | [F14.4](features/F14.4-personal-finance-hub-and-milestones.md) | 7 | Must | Done (approved) |
| US-236 | The savings deposit and the warning before the close | [F14.4](features/F14.4-personal-finance-hub-and-milestones.md) | 5 | Must | Done (approved) |
| US-136 | Wealth milestones | [F14.4](features/F14.4-personal-finance-hub-and-milestones.md) | 3 | Should | Done (approved) |
| US-237 | The playtest town and the Release build | [F10.2](features/F10.2-phase-2-playtest-and-gate.md) | 3 | Must | Done (approved) |

**Order of work:** the confirm cards and *Your land* previewed → US-235 (every amount due first, so the fix reaches the phone with this sprint's first build) → the season page's three tabs and *Your books* previewed → US-137 → *Your wealth* previewed → US-135 → the savings sheet and the warning card previewed → US-236 → US-136 → balance with the bots (spec 019 §9; the deposit no money loop; `StatementTests.NothingUnsorted` on every bot; the save's size with 8 seasons of entries) → the whole checklist in the Editor by scripted touch → the Development build and the owner's device check (both frame-time p95s, ADR 0094) → US-237: the playtest town shown to the owner, then the Release build. One stop for the owner's review after each story. Schema 16 grows on this branch and ships once.

**If it runs over,** cut in spec 019 §11's order: *Your year*, then the trend chart (keep the number), then milestones beyond the first lakh and debt-free. Never cut: US-235, the deposit's consent and warning, statements that reconcile.

**Definition of Ready (ADR 0025)**

- [x] Every story, task and acceptance criterion checked against spec 019, the GDD, ADRs 0078, 0083 and 0097 and the code after Sprint 17
- [x] G1–G11 and the owner's two requests answered (2026-11-11, ADR 0101)
- [x] Each story's acceptance criteria name their tests

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch
- [x] Save schemas 16 and 17 (ADR 0105): migrations, `saves/schema16` and `schema17` fixtures, every older schema loads
- [x] Layouts previewed to and approved by the owner before each story's code
- [x] Balance: spec 019 §9 measured with the bots; no money loop through the deposit; contradictions flagged to the owner (ADR 0102)
- [x] Test checklist `docs/test-checklists/s18-statements-savings-milestones.md`, every non-device check run in the Editor; Development build; the owner's device check (2026-11-12). Both frame-time p95s and the golden replays were read on later builds, not on this one (ADR 0221; figures in ADR 0319: main 4.62 ms, GPU 7.50 ms, all replays pass)
- [x] The playtest town shown to the owner (seed 2, approved); the Release build made; its smoke list is the owner's to run (`s19-phase-2-playtest.md`)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, the milestone `Phase 2 · Hamlet & Village` and the project `FarmToCity` (status In Progress); the owner merges it to `main` (PR #24 merged 2026-11-12)

## Sprint 19 · 10–30 May 2027 · Phase 2 (the Phase 2 playtest and gate; up to 3 weeks, ADR 0101)

- **Status:** **Closed 2026-11-13 (ADR 0106).** Started 2026-11-12. **A1 passed** (`GateTests.Village`); CI green; the owner's phone checks done. US-239 done (ADR 0106). US-238, the owner's play, continues in parallel with Phase 3's planning: A2–A5 are confirmed by the owner only if something fails, and findings are ad hoc tasks (`docs/playtest/findings.md`). Deferred: both frame-time p95s and the phone's golden replays (a Development build); gate part B (before Launch)
- **Goal:** The owner plays from the day-14 Hamlet town to the Village (or 3 weeks) on the Release build, with the play log and a daily diary; findings tuned; the Phase 2 gate's part A decided (A1–A6). Phase 3's spec writing (docs only, at most 2 specs to review) may run alongside; no Phase 3 code before the gate decision.
- **Points:** 6 (US-238 3, US-239 3) plus fixes as found

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-238 | The Phase 2 playtest | [F10.2](features/F10.2-phase-2-playtest-and-gate.md) | 3 | Must | Ongoing (the owner's play, ADR 0106) |
| US-239 | Tune and the gate decision | [F10.2](features/F10.2-phase-2-playtest-and-gate.md) | 3 | Must | Done (ADR 0106) |

## Sprint 20 · 31 May – 13 Jun 2027 · Phase 3 (the plan; specs 021 and 022; rent realism, part-harvests, archetype bots, frame time; 2 weeks, ADR 0107)

- **Status:** Done: merged (PR #30, 2026-11-14). Plan check done and approved (ADR 0107 §1–§15, owner 2026-11-13; the plan merged in PR #29). **Built and approved story by story (2026-11-13)**: specs 021 and 022, US-240, US-241, US-252, US-101.T1, US-099; the balance step; the checklist's Editor rows; the Development build (Xcode BUILD SUCCEEDED); CI green. **Device rows 13–15 passed on the phone (owner, 2026-11-14): main p95 4.76 ms, GPU p95 8.23 ms, goldens all pass, catch-up fine.** Row 16 (the phone's number pad) is the one check left; the owner's hand-orders bug fixed in the sprint (US-262, ADR 0113).
- **Branch:** `sprint/20-treasury-and-taxes`, made fresh from `main` after PR #29 (the plan) is merged
- **Goal:** Phase 3 planned (ADR 0107). Specs 021 (treasury and budget) and 022 (taxes and policies) written and approved, so Sprint 21 can build them. The carried rules built: rents that follow the kind of house, its place and a yearly lease (US-240); hands and labourers taking part-harvests (US-241); the owner's request, a mandi trip with several crops (US-252). The archetype bots for the balance rule (US-099). The Editor's rendering statistics, and the first Development build's frame times and golden replays on the phone, closing Phase 2's deferred items (US-101). Save schema 18 with its migration and fixture.
- **Points:** 22 (US-240 5, US-241 3, US-252 3, US-099 8, US-101 3) plus two specs
- **Specs for the owner to review:** 021, 022 (spec 014 and 006 amended inside US-240 and US-241, as ADR 0107 decided)
- **Device build:** Yes: a Development build (`docs/test-checklists/s20-rent-harvests-frame-time.md`, device-only rows marked)
- **Milestone and labels:** `Phase 3 · Township`; `type:adr`, `type:spec`, `type:feature`, `type:balance`; `area:sim`, `area:content`, `area:ui`, `area:tooling`; `documentation`
- **Device-only rows (owner rule, ADR 0107 §11):** both frame-time p95s, golden replays on the phone, the phone's number pad on the savings and mandi sliders; everything else is checked in the Editor in its story

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-240 | Rent: kutcha houses, location, yearly leases | [F11.2](features/F11.2-households-needs-and-happiness.md) | 5 | Must | Done (approved 2026-11-13; the Village at day 28–45, ADR 0110 §8) |
| US-241 | Hands and labourers take part-harvests | [F06.3](features/F06.3-standing-orders.md) | 3 | Must | Done (approved 2026-11-13) |
| US-252 | A mandi trip with several crops | [F04.1](features/F04.1-goods-market-and-regional-trader.md) | 3 | Must | Done (approved 2026-11-13) |
| US-099 | Archetype bots | [F20.1](features/F20.1-balancer-and-health-checks.md) | 8 | Must | Done (approved 2026-11-13; ADR 0112) |
| US-101 | Device performance, and the Editor's rendering statistics | [F20.1](features/F20.1-balancer-and-health-checks.md) | 3 | Must | Done (T1 approved 2026-11-13; T2 passed on the phone 2026-11-14) |

**Order of work:** the plan approved → spec 021 written → spec 022 written (both to the owner for review, alongside the code) → the renewal card previewed → US-240 → US-241 → the mandi sheet previewed → US-252 → US-101's Editor helper and its first reading → US-099 → balance (the Village's pace with the new rents, ADR 0107 §8; the archetypes' 20% rule) → the checklist's Editor rows by scripted touch → the Development build (both p95s, golden replays on the phone). One stop for the owner's review after each story and each spec.

**If it runs over,** US-099 moves to Sprint 21 (it gates nothing until US-248). Never cut: the two specs, US-240, US-252.

**Definition of Ready (ADR 0025)**

- [x] Every Phase 3 story, task and acceptance criterion checked against the GDD, the ADRs and the code after PR #28 (ADR 0107)
- [x] G1–G12 answered (2026-11-13, ADR 0107)
- [x] The plan approved by the owner (2026-11-13), §13–§15 included
- [x] US-240 and US-241's acceptance criteria name their tests (spec 014 and 006 amendments in the stories)

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; only device-only checks left for the phone
- [x] Specs 021 and 022 approved
- [x] Save schema 18: migration, `saves/schema18` fixture, every older schema loads
- [x] Balance: the Village's pace with the new rents (a slip past 5 weeks to the owner), the archetypes, contradictions flagged
- [x] Test checklist with device-only rows marked; Development build; both frame-time p95s and golden replays on the phone written down (row 16, the number pad, still to run)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, the milestone `Phase 3 · Township` and the project `FarmToCity` (status In Progress); the owner merges it (PR #30 merged 2026-11-14)

## Sprint 21 · 14–27 Jun 2027 · Phase 3 (the treasury and the budget cycle, taxes and policies; specs 023 and 024 written; 2 weeks, ADR 0107)

- **Status:** Done: merged (PR #31, 2026-11-17). Started 2026-11-14 (Sprint 20 merged, PR #30). This section written and shown to the owner before any code
- **Branch:** `sprint/21-treasury-and-taxes`, from `main` after PR #30
- **Goal:** The town has a second wallet that isn't the player's (spec 021, ADR 0108): a treasury that lives on grants, pitch rents and taxes, pays six departments in a priority order the player sets, and lets a service decay when it can't pay, with its own three statements and a budget with its windows. The player sets a house tax and a business tax and up to three policies (spec 022, ADR 0109), seeing before every change who pays and what it does, and a town left alone always works. The treasury never pays the player and never goes below zero. Specs 023 (the Township) and 024 (zoning, land value, rentals, upgrades) written and approved. Save schema 19 with its migration and fixture.
- **Points:** 26 (US-138 8, US-139 5, US-140 5, US-141 8) plus two specs
- **Specs for the owner to review:** 023, 024 (021 and 022 approved in Sprint 20; spec 021 §3.4 gains its seventh department, *Policies*, by spec 022 §10, so the state holds seven from the start)
- **Device build:** Yes: a Development build (`docs/test-checklists/s21-treasury-taxes-policies.md`, device-only rows marked: both frame-time p95s, golden replays, 72 h catch-up on the phone; everything else checked in the Editor)
- **Milestone and labels:** `Phase 3 · Township`; `type:feature`, `type:spec`, `type:adr`, `type:balance`; `area:sim`, `area:content`, `area:ui`, `area:tooling`; `documentation`
- **Device-only rows (ADR 0107 §11):** both frame-time p95s (main ≤ 8.3 ms, GPU ≤ 11 ms; Sprint 20: 4.76 and 8.23), golden replays on IL2CPP, the 72 h catch-up with a treasury open

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-138 | Treasury | [F15.1](features/F15.1-treasury-and-budget.md) | 8 | Must | Done (approved 2026-11-14; ADR 0114) |
| US-139 | Budget cycle | [F15.1](features/F15.1-treasury-and-budget.md) | 5 | Must | Done (approved 2026-11-14; ADR 0115) |
| US-140 | Taxes | [F15.2](features/F15.2-taxes-and-policies.md) | 5 | Must | Done (approved 2026-11-17; ADR 0117) |
| US-141 | Policies | [F15.2](features/F15.2-taxes-and-policies.md) | 8 | Must | Built and Editor-checked (2026-11-17; preview approved, ADR 0118) |

**Order of work:** the Town treasury sheet previewed as an artifact that looks exactly like the game → US-138 (content and loader, accounts, `TreasuryState` and schema 19, the opening on the Township era, the close's two passes, gifts, works, the wall's sweep, the three statements, then the sheet and cards by scripted touch) → the Budget tab and the window card previewed → US-139 → **spec 023 drafted once the sim for US-138 and US-139 is under way** (one gap per message with a recommendation) → the Taxes and Policies tabs previewed → US-140 (house tax, business tax, owed tax, your side's rows) → US-141 (the five policies' effects and their hooks into specs 014, 006, 015, 017 and US-240; the night market last) → **spec 024 drafted** (same way) → balance with the bots (spec 021 §9, spec 022 §9: `TaxGateTests`, hands-off town, the 20% rule in `ArchetypeTests`, the Village at 28–45 days) → the whole checklist in the Editor by scripted touch, reading the render statistics for each of the three views → the Development build. One stop for the owner's review after each story and each spec. Schema 19 grows on this branch and ships once, with the device build.

**If it runs over,** cut in spec 021 §11's order (the Codex cards, the planner's notes, the books' year-on-year columns, the Budget tab's last-season columns, the land line), then spec 022 §11's (the night market, the second tour chapter, the subsidy's hangover, the preview's happiness estimate). Never cut: the wall, never below zero, the warning, a hands-off town that works, every number's *Why?*.

**Carried risks:** the Township's pace (day 63–77, ADR 0107 §5) after the lower rents (ADR 0110 §8): US-100 measures it in Sprint 22, and this sprint's bots must not slow the Village past day 45. The treasury opens by the developer panel's *Next era* until spec 023 builds the gate, so the town planner, taxes and policies are checked there in the Editor.

**Definition of Ready (ADR 0025)**

- [x] Every story, task and acceptance criterion checked against specs 021 and 022, ADRs 0107 to 0113 and the code after PR #30
- [x] Specs 021 and 022 approved (2026-11-13), their gaps closed (ADR 0108, 0109)
- [x] Each story's acceptance criteria name their tests (spec 021 §8, spec 022 §8)
- [x] This section approved by the owner (2026-11-14)

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; only device-only checks left for the phone
- [x] Spec 023 approved (ADR 0116); spec 024 approved in Sprint 22 (2026-11-17, ADR 0119)
- [x] Save schema 19: migration, `saves/schema19` fixture, every older schema loads (an open-treasury fixture is a Sprint 22 task)
- [x] Sheets and cards previewed to and approved by the owner before each story's code (the Policies sheet's artifact is the Editor's own captures, 2026-11-17)
- [x] Balance: the 20% rule on 24 seeds (in the full run) and 200 seeds (1.13× net worth, 1.07× happiness, ADR 0112's numbers); the Village at 28–45 days (`GateTests`); the stress checks of spec 022 §9 that need no clinic (`TaxGateTests`); the rest carried to spec 023 §12
- [x] Render statistics read for the three views and any growth over 10% reported (US-141: 1092 / 609 / 392, the village +10%)
- [x] Test checklist with device-only rows marked; Development build (2026-11-17, Xcode compile passed). Both frame-time p95s and the golden replays were read on later builds, not on this one (ADR 0221; figures in ADR 0319: main 4.62 ms, GPU 7.50 ms, all replays pass)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, the milestone `Phase 3 · Township` and the project `FarmToCity` (status In Progress); the owner merged it (PR #31, 2026-11-17)

## Sprint 22 · 28 Jun – 11 Jul 2027 · Phase 3 (the Township: road, clinic, unlock and old village, civic buildings, era-gate reachability; then land value, zoning and leasing out; 2 weeks, ADR 0107)

- **Status:** Done: merged (PR #32, 2026-11-18). Started 2026-11-17 (Sprint 21 merged, PR #31). **Plan shown to the owner before any code and approved 2026-11-17** (size 43, order, cut line; my recommendations on spec 026 in Sprint 23 and on measuring the policy balance first stand).
- **Branch:** `sprint/22-the-township`, from `main` after PR #31
- **Goal:** The village can earn the Township (spec 023, ADR 0116): a paved link road on the player's petition, a clinic with its doctor, the gate with its progress sheet and letter, the old village joining as a cohort, the treasury opening on the real gate (the developer panel's *Next era* stays), and the watchman's post, hall and playground. Every service has reach, capacity and staff. Then land has a value you can explain, and the player can zone it, lease it out or sell it slowly (spec 024, once its gaps are closed). The carried items from Sprint 21 are closed. Save schema 20 ships once, with a fixture for every new part.
- **Points:** 43 = US-103 5, US-146 5, US-148 8, US-100 3, US-142 8, US-143 5, US-261 3 (ADR 0107's 37) + **US-263 6** (new: the carried items below, ADR 0118 §18–20 and spec 023 §12)
- **Specs for the owner to review:** spec 024's eight gaps (G1–G8) plus three new ones found while planning (below), one per message with a recommendation, **before any zoning, land value or leasing code**; spec 025 (utilities, construction, the ring, hills, the cold store) is written in this sprint for Sprint 23. Spec 026 (festivals, town life) waits for Sprint 23's start (one sprint before its code, ADR 0057), which keeps this sprint's review load to one new spec and spec 024's gaps. *The owner may say write both.*
- **Device build:** Yes: a Development build (`docs/test-checklists/s22-township.md`; device-only rows: both frame-time p95s, golden replays, a 72 h catch-up with a Township open)
- **Milestone and labels:** `Phase 3 · Township`; `type:feature`, `type:spec`, `type:adr`, `type:balance`; `area:sim`, `area:content`, `area:ui`, `area:tooling`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-263 | Carried from Sprint 21 (the items below) | [F15.2](features/F15.2-taxes-and-policies.md) | 6 | Must | Done (2026-11-18; the balance numbers are in ADR 0124) |
| US-146 | Roads and highway: the paved link road | [F15.5](features/F15.5-roads-highway-and-hills.md) | 5 | Must | Approved (2026-11-17) |
| US-148 | Civic buildings: the clinic, then the watchman's post, hall and playground | [F15.6](features/F15.6-civic-services-and-coverage.md) | 8 | Must | Approved (2026-11-18): the clinic and the civic buildings; the independent review's fixes (a doctor's death, the school's reach) are in ADR 0124 |
| US-103 | The Township unlock and the old village | [F09.4](features/F09.4-era-unlocks-village-to-city.md) | 5 | Must | Approved (2026-11-18) |
| US-100 | Era-gate reachability | [F20.1](features/F20.1-balancer-and-health-checks.md) | 3 | Must | Approved (2026-11-18): pace and solvency measured, gate eased to 15 households (ADR 0120) |
| US-143 | Land value | [F15.3](features/F15.3-zoning-and-land-value.md) | 5 | Must | Approved (2026-11-18, ADR 0121) |
| US-142 | Zoning | [F15.3](features/F15.3-zoning-and-land-value.md) | 8 | Must | Approved (2026-11-18, ADR 0122); the commercial zone and builders' pucca cut |
| US-261 | Lease land out | [F15.3](features/F15.3-zoning-and-land-value.md) | 3 | Should | Approved (2026-11-18, ADR 0123); leasing stays below hiring (ADR 0124) |

**US-263, the carried items (6 points; each is also ticked in its own story's tasks):**

| # | Item | Where it lands |
| --- | --- | --- |
| 1 | A schema-19 save fixture with an **open treasury, policies enacted and owed tax**, added **before** schema 20 is begun, so the 19 → 20 migration is tested on a real open treasury (`MigrationTests.Schema19_OpenTreasury`) | **Done 2026-11-17** (`saves/schema19-open.ftc`, `FTC_UPDATE_OPEN=1` writes it once at schema 19) |
| 2 | **Owed tax in net worth**: a field in the report's net-worth snapshot (schema 20) and the net-worth row | with US-103 (schema 20's first write) |
| 3 | **Health and tenant-happiness hooks**: tenants feel Health and Education through their *Healthcare* and *School* rows (spec 022 §3.3.2); **the doctor leaves at `healthLeaveBelow`** | with the clinic (US-148 T1, T2, T4) |
| 4 | **`TaxTests.Burden`**: the old village's tax comes from leisure and savings before food | with the cohort (US-103 T3) |
| 5 | **A planner note for a paused policy**, and **a *Why?* that names the minimum wage** wherever a wage is asked | with the civic buildings (US-148 T3, the planner's notes) |
| 6 | **Builders' houses billed to their owner, not you**: `TaxRules.YourHouseBill` gets an owner check (a building's `Owner`, schema 20) | **Done 2026-11-18** with zoning (US-142) |
| 7 | **`TaxGateTests`: every tax at 0** (services decay, happiness at least 5 lower within 8 seasons, never stuck), **every tax at the cap**, and **the 200-seed hands-off Township** with every service at 100% on default rates and no policy (the full run, in the background, no content edits while it runs) | with US-100 |
| 8 | **The policy-affordability balance** (decided with the owner, see "Decisions I need" below) | **Done 2026-11-18** (`GateTests.PolicyAffordability`: every policy affordable alone, no service below 100%; ADR 0124) |

**Order of work** (one stop for the owner's review after each story and each spec; every sheet previewed as an artifact that looks exactly like the game before its UI code):

1. **Branch and fixture:** item 1 above; the schema-19 fixture is committed before any schema change.
2. **Preview 1 (spec 023 §7):** the map with the clinic, quarters and the three civic plots and the paved road; the owner fixes the plots (ADR 0064) before any code.
3. **US-146** the link road (`RoadState`, `PetitionRoad`, the share as a gift, 4 days, the tier and every price's *Why?*, the season page's line, the council hall's row and card). Schema 20 begins here.
4. **US-148, part 1: the clinic** (`ClinicState`, the clinic and quarters, the doctor, the five effects, the coverage rule for the school and the clinic, appointments, the doctor leaving and returning; items 3).
5. **US-103** the gate, the *Becoming a Township* sheet, the letter, the unlock in its order (treasury, cohort, takeover), the cohort and the Town sheet's row, `TaxTests.Burden`, owed tax in net worth (items 2, 4); the `schema20` fixture.
6. **US-148, part 2: the civic buildings** (watchman's post, hall, playground, *Safety*, the budget guard on the commission card, appointments), the planner note and the minimum-wage *Why?* (item 5).
7. **US-100** `TownshipBot` and its saver, `GateTests.Township` (competent day 63–77, saver about 100–110, never stuck), `TaxGateTests` (item 7), `TownshipSolvent`, the exploit checks, **the policy-affordability numbers** (item 8). **The Township's pace is measured here, before spec 024's code**: a slip past the target comes to the owner with its numbers (ADR 0110 §8).
8. **Spec 024's gaps** are closed one per message *in parallel with steps 3–7* (so the owner is never waiting on me); the three stories start only when all are closed: **US-143** land value (rent's place, the house tax's base, land price), **US-142** zoning and builders (item 6), **US-261** leasing out.
9. **Spec 025** written for the owner's review.
10. **Balance** (the 20% rule on 24 seeds and 200 seeds, the Village still 28–45 days, the Township's pace), **the checklist in the Editor by scripted touch**, render statistics at the most crowded views, Editor saves backed up before and restored and diffed after, **Development build**, **an independent Opus 5.5 high-effort review** (what it reviewed, found and fixed, written in the pull request), ADRs 0120+ (the Township as built; spec 024's decisions as closed), `STATUS.md`, feature files, this file, the pull request.

**If it runs over,** cut in this order: US-261 (Should), then spec 024 §11's (the commercial zone's shops, builders' pucca, the slow sale's cancel), then spec 023 §11's (the soft reach ring on the map, the old-village *Why?* rows beyond happiness, the playground, the road's season-page line), then the second half of US-143 (the house tax's base on land value, kept as the kind's value). **Never cut:** the gate, the unlock, the doctor's rules, the coverage rule, a hands-off town that works, the carried items 1, 2, 7, every number's *Why?*. US-142 and US-143 may slide to Sprint 23 *as a pair* if the owner would rather spend this sprint on the Township alone (Sprint 23 is 39 points already, so that would move a Should out of it).

**Decisions I need from the owner** (details in the reply that showed this plan):

1. Approve the sprint's size (43), the order and the cut line.
2. Spec 024's gaps, one per message: G1–G8 of spec 024 §10, plus **G9** land value starts with the Township (so Phases 1–2's prices, the Village's pace and the goldens are untouched), **G10** AC-7 (*a town left alone grows on the ring*) cannot pass before the ring (US-253, Sprint 23): until then builders buy the neighbours' acres on the current map and the ring joins in Sprint 23, **G11** "water" for a builder before spec 025's tower: a well within 300 m, any tower once it exists.
3. The map preview's plots (step 2).
4. The policy-affordability balance (item 8): my recommendation is to measure first and decide with numbers at step 7.
5. Spec 026 now or in Sprint 23.

**Carried risks:** the Township's pace (day 63–77) after the lower rents (ADR 0110 §8) is measured in step 7, with the road and clinic built for real; the 200-seed hands-off run takes about 15 minutes (the full `Sim.Core` suite likewise), run in the background; the ring's frame cost is Sprint 23's.

**Definition of Ready (ADR 0025)**

- [x] Every story checked against specs 023 and 024, ADRs 0107, 0116, 0118, 0119 and the code at `main` (00474ac)
- [x] Spec 023 approved (ADR 0116)
- [x] Spec 024's gaps closed (G1–G11, owner, 2026-11-17, ADR 0119 accepted) before US-143, US-142, US-261
- [x] This section approved by the owner (2026-11-17)

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; only device-only checks left for the phone (final integrated Editor smoke 2026-11-18)
- [x] Spec 024 approved and ADR 0119 accepted (2026-11-17)
- [x] Save schema 20: migration, `schema19` open-treasury fixture, `schema20` fixture (clinic, road, cohort, posts, gate, owed tax, zones, leases, owners), every older schema loads
- [x] Sheets and cards previewed to and approved by the owner before each story's code
- [x] Balance (ADR 0124): the 20% rule, the Village 28–45 days, the Township's pace, `TownshipSolvent`, the tax extremes, the 200-seed hands-off Township, contradictions flagged
- [x] Render statistics read for each visible story and any growth over 10% reported (none grew; row 19)
- [x] Test checklist with device-only rows marked; Development build (2026-11-18, Xcode compile BUILD SUCCEEDED); both frame-time p95s and golden replays on the phone written down (the owner)
- [x] Independent Opus 5.5 high-effort review: what was reviewed, found and fixed, in the pull request and ADR 0124
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, the milestone `Phase 3 · Township` and the project `FarmToCity` (status In Progress); the owner merged it (PR #32, 2026-11-18)


## Sprint 23 · 12–25 Jul 2027 · Phase 3 (the ring, construction and the kiln, utilities, pucca houses and overlays, the cold store, the farm's promises; 2 weeks, ADR 0125 and 0126)

- **Status:** Done: merged (PR #34, 2026-11-20). Started 2026-11-18 (Sprint 22 merged, PR #32). Spec 025's gaps G1–G8 closed with the owner one per message (ADR 0125). **Plan shown to the owner before any code and approved 2026-11-18** (size 49, order, cut line, and the builders' neighbour rule; ADR 0126).
- **Branch:** `sprint/23-utilities-ring`, from `main` after PR #32
- **Goal:** The town runs into what it cannot see on a plan: bricks, masons, water, power, drains and room. The map's ring is in the map and opens with the Township; every new building needs materials and says why when it is held; the treasury builds utilities on a confirm card that counts their upkeep; the generator's smoke lowers the land around it; homes upgrade to pucca; overlays show what is hidden; the cold store keeps potato. The farm's Phase 3 promises (calves, silage, your tractor for neighbours, solar pumps) ride at the end, cut first. Save schema 21 ships once, with a fixture for every new part.
- **Points:** 49 = US-253 5, US-145 8, US-243 5, US-144 8, US-152 5, US-153 5, US-242 3 (the table's 39) + US-254 3, US-255 2, US-256 3, US-257 2 (the owner moved them in from Sprint 24, a few points more being fine). **The committed core is 42** (39 + US-254); US-255, US-256 and US-257 are the stretch.
- **Specs to write and review:** spec 025 (amended, for approval with this plan); **spec 026 (festivals, petitions, reputation, crime, inequality)** approved 2026-11-18 (`docs/specs/026-town-life.md`, G1–G8 closed, ADR 0127) and **spec 027 (events, insurance, forward contracts)** approved 2026-11-20 (`docs/specs/027-events-insurance-contracts.md`, G1–G9 closed, ADR 0141), both written in this sprint for Sprint 24 (ADR 0057); spec 028 goes to Sprint 24.
- **Device build:** Yes: a Development build (frame time with the ring; both p95s; golden replays; a 72 h catch-up with a Township open)
- **Milestone and labels:** `Phase 3 · Township`; `type:feature`, `type:spec`, `type:adr`, `type:balance`; `area:sim`, `area:content`, `area:ui`, `area:tooling`, `area:art`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-253 | The map's ring (24 × 18, locked until the Township, lanes, hills drawn and locked) | [F15.5](features/F15.5-roads-highway-and-hills.md) | 5 | Must | Approved (2026-11-18) |
| US-145 | Construction: bricks, cement, timber, masons, held builds | [F15.4](features/F15.4-utilities-and-construction.md) | 8 | Must | Approved (2026-11-18) |
| US-243 | Brick kiln | [F12.7](features/F12.7-township-businesses.md) | 5 | Must | Approved (2026-11-19) |
| US-144 | Utilities | [F15.4](features/F15.4-utilities-and-construction.md) | 8 | Must | Approved (2026-11-19) |
| US-152 | Building upgrades: kutcha to pucca | [F15.8](features/F15.8-building-upgrades-and-overlays.md) | 5 | Must | Approved (2026-11-19) |
| US-153 | Overlays | [F15.8](features/F15.8-building-upgrades-and-overlays.md) | 5 | Must | Approved (2026-11-19) |
| US-242 | The cold store | [F13.3](features/F13.3-orchards-and-granary.md) | 3 | Should | Approved (2026-11-19) |
| US-254 | Raise calves and grow the herd | [F13.1](features/F13.1-livestock.md) | 3 | Should | Approved (2026-11-19) |
| US-255 | Silage, a chaff cutter and more sheds | [F13.1](features/F13.1-livestock.md) | 2 | Could | Approved (2026-11-19; the third shed moved to Phase 4) |
| US-256 | Your tractor for neighbours (with a demand cap) | [F13.2](features/F13.2-irrigation-and-equipment.md) | 3 | Could | Approved (2026-11-19) |
| US-257 | Solar pumps (the tube well is the borewell) | [F13.2](features/F13.2-irrigation-and-equipment.md) | 2 | Could | Done (owner approved 2026-11-19; kept in Sprint 23 at the spec's numbers, payback 75 seasons, to balance later) |

**Order of work** (one stop for the owner's review after each story and each spec; every sheet previewed as an artifact that looks exactly like the game before its UI code):

1. **Branch, ADR 0125 (done), this section, ADR 0126.**
2. **Preview 1:** the 24 × 18 map with the ring's lanes, hills (locked), meadow, highway, and every new plot (water tower, drains, collection post, generator on an edge plot, grid on the highway side, the kiln's suggested acres); the owner fixes the plots before any code (ADR 0064). Spec 026 is written in parallel.
3. **US-253** the ring: schema 21 begins (the map at 24 × 18 from the start, tile ids stay and the ring's tiles follow (ADR 0125 addendum), locked parcels not simulated, the camera cap at 85%, lane sections as treasury works, `RingOpened` at the unlock, hill parcels locked); frame time read.
4. **US-145** construction (goods *brick*, *cement*, *timber*, *kiln fuel*; the trader's daily limit shared in order; masons on the hiring board; the gang at 1.5×; held builds with a day's number; builders wait; AC-5 walks every building).
5. **US-243** the kiln (smoke footprint on the ghost, the card's list, the fuel good; targets set by the bots).
6. **US-144** utilities (four ladders; the top-up card and the upkeep-aware budget guard; the smoke; one water reach; the Infrastructure section).
7. **US-152** pucca upgrades (needs materials and water), then **US-153** overlays (the coverage overlay shows the smoke).
8. **US-242** the cold store.
9. **US-254, US-255, US-256, US-257** (the stretch, in this order; US-257 only if its payback holds).
10. **Spec 027** written and approved (2026-11-20, ADR 0141).
11. **The builders' neighbour rule** (ADR 0126 §2) lands with US-145, where builders first wait for bricks.
12. **Balance** (the 20% rule on 24 and 200 seeds; the Village 28–45 days; the Township's pace; the kiln's, generator's and cold store's targets; land payback at the land value actually paid on ring acres; the zone-and-flip and buy-and-hold bots acting, with a developer cash command; `BuildersCarryAZeroTaxTown` re-run; the 200-seed hands-off Township on the ring), **the checklist in the Editor by scripted touch**, render statistics at the three views, Editor saves backed up before and restored and diffed after, **Development build**, **an independent Opus 5.5 high-effort review**, ADRs (as built), `STATUS.md`, feature files, this file, the pull request.

**If it runs over,** cut in this order: US-257, US-256, US-255, US-254, then the cold store's fruit, the kiln's trader sales, the collection ladder, the soft ring on utilities, the happiness overlay. **Never cut:** water, construction's *held with a reason*, the ring, a town left alone that works, every number's *Why?*, the schema 21 fixtures.

**Carried risks:** the ring's migration and construction both touch every tile-keyed and every build path (schema 21 is written once at the end); the full `Sim.Core` run and the 200-seed hands-off run take about 15–20 minutes each (background, no content edits while they run); the ring's frame cost (zoom cap first, baked ground as the fallback); the kiln's economics at the hand's wage (set by the bots; a miss comes to the owner).

**Definition of Ready (ADR 0025)**

- [x] Every story checked against spec 025 (amended), spec 024 (upgrades, overlays), ADRs 0107, 0124, 0125 and the code at `main` (9a3bdaf)
- [x] Spec 025's gaps closed (G1–G8, owner, 2026-11-18, ADR 0125)
- [x] This section approved by the owner (2026-11-18)

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; only device-only checks left for the phone
- [x] Spec 025 approved (ADR 0125); specs 026 and 027 written and approved (ADR 0127, 0141)
- [x] Save schema 21: migration, fixtures for every new part (completed by the review, ADR 0142), every older schema loads
- [x] Sheets, cards and the ring's layout previewed to and approved by the owner before each story's code
- [x] Balance (ADR 0142): the 20% rule 1.107, the Village and the Township's pace unchanged, the kiln's targets a test, the generator's and the cold store's by arithmetic in spec 025, land payback unchanged, the land stress bots level with plain play; the four contradictions flagged (ADR 0143). The 200-seed Township ran in Sprint 24
- [x] Render statistics read for each visible story, growth over 10% reported (the farm's triangles +12%, reported in the checklist)
- [x] Test checklist with device-only rows marked (`s23-utilities-ring.md`, `s23-crash-fix-build.md`); Development build. Both frame-time p95s and the golden replays were read on later builds, not on this one (ADR 0221; figures in ADR 0319: main 4.62 ms, GPU 7.50 ms, all replays pass)
- [x] Independent Opus 5.5 high-effort review: what was reviewed, found and fixed, in the pull request and an ADR (ADR 0142)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, milestone `Phase 3 · Township` and the project `FarmToCity`; the owner merged it (PR #34, 2026-11-20)

## Sprint 24 · 26 Jul – 8 Aug 2027 · Phase 3 (town life, events, insurance and contracts; the mill's atta; hills and apples; spec 028; 2 weeks, ADR 0144)

- **Status:** Done: merged (PR #35, 2026-11-21). Started 2026-11-20 (Sprint 23 merged, PR #34). **Plan shown to the owner before any code and approved 2026-11-20** (order, size, the two leftovers; ADR 0144).
- **Branch:** `sprint/24-town-life-events`, from `main` after PR #34
- **Goal:** The town answers what the player does and tests what the player prepared. Citizens petition, remember whether they were heard, hold festivals, and give the town a name that draws families; crime and inequality show fairness. Events, disasters, insurance and forward contracts teach a small sure cost against a large uncertain one. The mill's atta reaches the local market as spec 016 said. The hills open for apples. Save schema 22 ships once with a fixture for every new part.
- **Points:** 35 = US-151 5, US-150 3, US-149 3, US-154 8, US-155 5, US-156 3, US-147 5 (the table's 32) + **US-264 3** (new, ADR 0144 §3)
- **Specs to write and review:** **spec 028 (business growth: invoices, managers, sell or expand, investors and buy-outs, the tuition centre, tempo and restaurant, benefits and night shifts, supervisors and associations, your kirana)** written in this sprint for Sprint 25 (ADR 0057), [written as `docs/specs/028-business-growth.md`](../specs/028-business-growth.md), G1–G11 closed one per message (2026-11-20 and 21), approved by the owner 2026-11-21 (ADR 0153); the apple figures of spec 025 §3.5 re-approved (four gaps) before US-147.
- **Device build:** Yes: a Development build
- **Milestone and labels:** `Phase 3 · Township`; `type:feature`, `type:spec`, `type:adr`, `type:balance`; `area:sim`, `area:content`, `area:ui`, `area:art`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-151 | Reputation, approval, crime and inequality | [F15.7](features/F15.7-petitions-reputation-crime-and-inequality.md) | 5 | Must | Done (owner approved 2026-11-20, ADR 0145) |
| US-150 | Petitions | [F15.7](features/F15.7-petitions-reputation-crime-and-inequality.md) | 3 | Must | Done (owner approved 2026-11-20, ADR 0146) |
| US-149 | Festivals | [F15.6](features/F15.6-civic-services-and-coverage.md) | 3 | Should | Done (owner approved 2026-11-20, ADR 0147) |
| US-154 | Events and disasters | [F16.1](features/F16.1-event-engine.md) | 8 | Must | Done 2026-11-21 (ADR 0148; approved by the owner; the fire sprite on the building is US-154.T7) |
| US-155 | Insurance | [F16.2](features/F16.2-insurance-and-forward-contracts.md) | 5 | Must | Done (owner approved 2026-11-21, ADR 0149) |
| US-156 | Forward contracts | [F16.2](features/F16.2-insurance-and-forward-contracts.md) | 3 | Should | Done (owner approved 2026-11-21, ADR 0150; `GateTests.RiskExploits` at the sprint-end balance pass) |
| US-264 | The mill's atta at the local market (owner, 2026-11-20) | [F12.2](features/F12.2-production-chains.md) | 3 | Should | Done (owner approved 2026-11-21, ADR 0151) |
| US-147 | Hill parcels and apples | [F15.5](features/F15.5-roads-highway-and-hills.md) | 5 | Should | Done (owner approved 2026-11-21, ADR 0152) |

**Order of work** (one stop for the owner's review after each story and each spec; every sheet previewed as an artifact that looks exactly like the game before its UI code):

1. **Branch, ADR 0144, this section.**
2. **Preview 12** (events: the card, the disaster warning, the Events sheet, the away lines) and **Preview 13** (the Money page's Insurance section, the business and sow sheet rows, the close card, the Store sheet's trader offers), approved before their UI code; **Preview 14** (Town life tab, petition cards, the festival card, the crime overlay) before US-151's screens; **Preview 15** (hills and apples) before US-147's.
3. **Spec 028** in parallel: its gaps one per message, so the owner is never waiting on me.
4. **US-151** (schema 22 begins: `TownLifeState`; the pull on migration; the Safety part; the land-value term; the crime overlay), then **US-150**, then **US-149**.
5. **US-154** (the engine, the nine effect kinds, `Crop.EventHealth`, fire and the epidemic), then **US-155**, then **US-156**.
6. **US-264** (a gap on how the mill's atta shares the local demand with your own offers; the mill's targets re-measured).
7. **US-147** after its four gaps (yield and price, sapling and years to fruit, keeping time and the cold store, how the hills open).
8. **Balance** (the 20% rule; the Village 28–45 days; the Township's pace 101.5 and 135.6; `crimeBase` so a typical town sits near 50; `eventPart` from measured shortfalls; insure-everything and accept-every-contract bots; the mill's re-measure; the **200-seed hands-off Township on the ring**), **the checklist in the Editor by scripted touch**, render statistics, Editor saves backed up before and restored and diffed after, **Development build**, **independent Opus 5.5 high-effort review**, ADRs (as built), `STATUS.md`, feature files, this file, the pull request.

**If it runs over,** cut in this order: spec 027 §11 (the Events history, business-strike cover, the social and workforce events), US-156, US-264, US-147, then spec 026 §11. **Never cut:** the engine, its mercy rules and the away rules, crop insurance, fire with property insurance, every number's *Why?*, the schema 22 fixtures, the exploit checks.

**Carried risks:** `Crop`'s written form may move the goldens (re-pinned once, said in the commit); new systems inside the per-system guard, the fixed order and the 72 h catch-up guards; the 200-seed run takes 15–20 minutes (background, no content edits while it runs); the Sprint 23 Development build's device-only rows are still with the owner.

**Definition of Ready (ADR 0025)**

- [x] Every story checked against specs 026, 027, 025 §3.5 and the code at `main` (9e9e69d)
- [x] Specs 026 and 027 approved (ADR 0127, 0141)
- [x] This section approved by the owner (2026-11-20)
- [x] US-264's gap and US-147's four gaps closed before their code

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; only device-only checks left for the phone
- [x] Spec 028 written and approved; the apple figures re-approved
- [x] Save schema 22: migration, fixtures for every new part (`schema22.ftc`, `schema22-townlife.ftc`, `schema22-risk.ftc`), every older schema loads
- [x] Sheets and cards previewed to and approved by the owner before each story's code
- [x] Balance: the 20% rule, the Village, the Township's pace, crime, `eventPart`, the exploit bots, the mill, the 200-seed Township (ADR 0154)
- [x] Render statistics read for each visible story, growth over 10% reported (`docs/planning/render-stats.json`; the review's changes are numbers and text only)
- [x] Test checklist with device-only rows marked (`docs/test-checklists/s24-town-life-events.md`); the Development build is the owner's to make
- [x] Independent Opus 5.5 high-effort review: what was reviewed, found and fixed, in the pull request and an ADR (ADR 0154)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, milestone `Phase 3 · Township` and the project `FarmToCity`; the owner merged it (PR #35, 2026-11-21)

## Sprint 25 · 9–22 Aug 2027 · Phase 3 (business growth: invoices, managers, sell or expand, investors, benefits and night shifts, the tuition centre, the tempo and the restaurant; spec 028; 2 weeks, ADR 0155)

- **Status:** Done: merged (PR #36, 2026-11-23). Started 2026-11-21 (Sprint 24 merged, PR #35). **Plan shown to the owner before any code and approved 2026-11-21** (ADR 0155).
- **Branch:** `sprint/25-business-growth`, from `main` after PR #35 (c32cecb4)
- **Goal:** The player grows from owning businesses to running an empire. Sales between businesses carry terms, so a profitable business can run out of cash; a manager runs a business and costs a share of profit; a business has a value, can be sold, branched or part-owned by an investor or partner; benefits keep good people; a richer town gets a tuition centre, a tempo and a restaurant. Save schema 23 ships once, with a fixture.
- **Points:** 39 = US-123 5, US-124 8, US-125 5, US-247 5, US-258 3, US-244 5, US-245 5, US-246 3
- **Specs to write and review:** none (spec 028 approved, ADR 0153); spec 029 (the Chronicle, the Almanac, citizen stories) is written in this sprint for Sprint 26 (ADR 0057); its gaps one per message
- **Device build:** Yes: a Development build
- **Milestone and labels:** `Phase 3 · Township`; `type:feature`, `type:adr`, `type:balance` (and `type:spec` if spec 029 or a spec 028 correction lands); `area:sim`, `area:content`, `area:ui`, `area:art`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-123 | Invoices | [F12.5](features/F12.5-invoices-and-payment-terms.md) | 5 | Must | Done 2026-11-21, approved (ADR 0156) |
| US-124 | Managers | [F12.6](features/F12.6-managers-valuation-and-exit.md) | 8 | Must | Done 2026-11-22, approved (ADR 0157) |
| US-125 | Sell or expand | [F12.6](features/F12.6-managers-valuation-and-exit.md) | 5 | Should | Done 2026-11-22, approved (ADR 0158) |
| US-247 | Investors, partners and buy-outs | [F12.6](features/F12.6-managers-valuation-and-exit.md) | 5 | Should | Done 2026-11-22, approved (ADR 0159) |
| US-258 | Benefits and night shifts | [F11.4](features/F11.4-full-hiring-and-hr.md) | 3 | Should | Done 2026-11-22, approved (ADR 0160) |
| US-244 | Tuition centre | [F12.7](features/F12.7-township-businesses.md) | 5 | Should | Done 2026-11-22, approved (ADR 0161) |
| US-245 | Tempo transport | [F12.7](features/F12.7-township-businesses.md) | 5 | Should | Done 2026-11-23, approved (ADR 0162) |
| US-246 | Restaurant | [F12.7](features/F12.7-township-businesses.md) | 3 | Could | Done 2026-11-23, approved (ADR 0163) |

**Order of work** (one stop for the owner's review after each story; every sheet previewed as an artifact that looks exactly like the game before its UI code):

1. **Branch, ADR 0155, this section.** Owner approves the plan.
2. **Preview 16** (the business sheet's *Orders and invoices* tab, the hiring board's manager post and card, the manager's close report), **Preview 17** (*Sell or expand*, the investor's offer card, the shares ledger, a buy-out card), **Preview 18** (the tuition centre's Today, the tempo on the Equipment sheet and the mandi sheet's "who carries it" line, the restaurant menu, the Benefits and night shift section): made first, each approved before its screens; the sim code does not wait for them.
3. **The Editor re-check** of what Sprint 24's review changed (event card, banner, the Money page's premiums), in the first Editor session.
4. **US-123** (gaps 1 to 4 closed first; schema 23 begins: the receivable and payable accounts, invoices, terms), then **US-124** (gaps 5 to 8), **US-125** (gap 9; ADR 0154's closed-policy fix), **US-247** (gap 10), **US-258**, **US-244**, **US-245**, **US-246**.
5. **Balance** (the 20% rule; the pace; the new shops' targets; managed against hired; the exploit bots; the 200-seed hands-off Township), the checklist in the Editor by scripted touch, render statistics, Editor saves backed up before and restored and diffed after, **Development build**, **independent Opus 5.5 high-effort review**, ADRs (as built), `STATUS.md`, feature files, this file, the pull request.

**If it runs over,** cut in this order (spec 028 §11): US-246, US-245, US-244, US-258 (the night shift goes first inside it), US-247, US-125. **Never cut:** US-123 and US-124, every number's *Why?*, the schema 23 fixture, the exploit checks.

**Carried risks:** new hot paths (a daily invoice pass, the growth pass at the close) inside the fixed order, the per-system guard and the 72 h catch-up guards; the 200-seed run takes 15–20 minutes (background, no content edits while it runs); the device-only rows of the Sprint 23 and 24 checklists are still with the owner; the goldens must not move (every new field hashed only when used).

**Definition of Ready (ADR 0025)**

- [x] Every story checked against spec 028 and the code at `main` (c32cecb4); ten gaps listed with recommendations (ADR 0155)
- [x] Spec 028 approved (ADR 0153)
- [x] This section approved by the owner (2026-11-21)
- [x] Each story's gaps closed before its code (ten gaps, ADR 0155)

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; only device-only checks left for the phone
- [x] Save schema 23: migration, the fixture `schema23-growth.ftc`, every older schema loads, goldens unmoved (the review found the schema 23 block hashed for towns using no feature; fixed, ADR 0164)
- [x] Previews 16, 17 and 18 approved before their screens
- [x] Balance: the 20% rule, the pace, the new businesses' targets, managed against hired, the exploit bots, the 200-seed Township (ADR 0164; `KhataWorst` and `MarketingSpiral` wait for US-260)
- [x] Render statistics read for each visible story (`docs/planning/render-stats.json`)
- [x] Test checklist with device-only rows marked (`docs/test-checklists/s25-business-growth.md`)
- [x] Independent Opus 5.5 high-effort review: what was reviewed, found and fixed, in the pull request and an ADR (ADR 0164: nine findings, all fixed or answered)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, milestone `Phase 3 · Township` and the project `FarmToCity`; the owner merged it (PR #36, 2026-11-23)

## Sprint 26 · 23 Aug – 5 Sep 2027 · Phase 3 (the Chronicle, the Almanac and citizen stories; supervisors, associations, conflicts and accidents; your kirana, marketing and khata; the Phase 3 exploit checks; the playtest town and the Release build; spec 029 and spec 028's last two stories; 2 weeks, ADR 0166)

- **Status:** Done: merged (PR #37, 2026-11-24). Started 2026-11-23 (Sprint 25 merged, PR #36). **Plan shown to the owner before any code and approved 2026-11-23** (ADR 0166).
- **Branch:** `sprint/26-chronicle-business-growth-2`, from `main` after PR #36 (`097c19fe`)
- **Goal:** The town remembers and the businesses get their people and their customers. Every important moment is written down in a warm voice; each Winter closes with an Almanac (the year's best return, its costliest loss, a person to remember); four small arcs follow a few of the town's people. Bigger workplaces have supervisors, accidents, conflicts and associations; a kirana of your own competes with the village grocer, with marketing and khata. Every Phase 3 money path has an exploit check, and the owner gets a town just past the Village on a Release build for the 4-week playtest. Save schema 24 ships once, with a fixture.
- **Points:** 31 = US-157 5, US-158 3, US-159 5, US-260 5, US-259 5, US-248 5, US-249 3
- **Specs to write and review:** none to write; spec 029 (written in Sprint 25) is approved with this plan; spec 028 (approved, ADR 0153) carries US-259 and US-260
- **Device build:** Yes: a Development build at the sprint's end (frame time, golden replays, the 72 h cap), then the **Release build** with the playtest town (US-249)
- **Milestone and labels:** `Phase 3 · Township`; `type:feature`, `type:adr`, `type:balance`, `type:spec`; `area:sim`, `area:content`, `area:ui`, `area:art`, `area:tooling`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-157 | Chronicle | [F16.3](features/F16.3-chronicle-and-almanac.md) | 5 | Must | Done 2026-11-24 (Preview 19 and the story approved) |
| US-158 | Almanac | [F16.3](features/F16.3-chronicle-and-almanac.md) | 3 | Must | Done 2026-11-24 (approved) |
| US-159 | Citizen stories | [F16.4](features/F16.4-citizen-stories.md) | 5 | Should | Done 2026-11-24 (approved) |
| US-260 | Your kirana, marketing and khata | [F12.3](features/F12.3-services-and-customer-choice.md) | 5 | Should | Done 2026-11-24 (Preview 21 and the story approved) |
| US-259 | Supervisors, worker associations, conflicts and accidents | [F11.4](features/F11.4-full-hiring-and-hr.md) | 5 | Could | Done 2026-11-24 (Preview 20 and the story approved) |
| US-248 | Phase 3 exploit checks | [F20.1](features/F20.1-balancer-and-health-checks.md) | 5 | Must | Done 2026-11-24 (approved) |
| US-249 | The playtest town and the Release build | [F10.3](features/F10.3-phase-3-playtest-and-gate.md) | 3 | Must | Done 2026-11-24 (gap 14 and the town approved, ADR 0169; Release build from the final commit; checklist `s26-phase-3-playtest.md`) |

**Order of work** (one stop for the owner's review after each story; every sheet previewed as an artifact that looks exactly like the game before its UI code; each preview made at the start of its story's slot):

1. **Branch, ADR 0166, this section.** The owner approves the plan and spec 029 (gap 1; the GDD's "first graduate" lines become "first adult reader" with it) and corrects the preview numbers (gap 2).
2. **The first Editor session:** the re-check of what Sprint 24's review changed (the event card, the banner, the Money page's premiums, checklist rows 7 and 11 to 12) and the `WeatherPresenter.LateUpdate` fix; Editor saves backed up first.
3. **US-157 Chronicle** (gaps 10 and 12 closed first; Preview 19; schema 24 begins: `ChronicleState`), then **US-158 Almanac**, then **US-159 Citizen stories** (gap 11 first).
4. **US-260 kirana, marketing and khata** (gaps 6 to 9 first; Preview 21; `KhataWorst` and `MarketingSpiral` built with it), then **US-259 supervisors, associations, conflicts and accidents** (gaps 3 to 5 first; Preview 20).
5. **US-248 exploit checks** (gap 13 first: the table of nine checks against named tests, the missing ones added, 200 seeds to game year 8).
6. **Balance** (the 20% rule; the pace; the kirana's targets; the hand's stall rate; the Chronicle's size; the exploit bots; the 200-seed hands-off Township), the checklist in the Editor by scripted touch, render statistics, Editor saves restored and diffed, **independent Opus 5.5 high-effort review**, fixes, both test projects, **Development build**, then **US-249** (gap 14: the playtest town at the close after the Village unlock, shown to the owner, then the Release build from the final commit), ADRs (as built), `STATUS.md`, feature files, this file, the pull request.

**If it runs over,** cut in this order: US-259; spec 029 §11's items (the hand's stall and its notice, then the long-life arc, then the Almanac's crop returns); US-260 (marketing, then khata, then the kirana). **Never cut:** the Chronicle's record and its sheet, the Almanac card, US-248, US-249, every number's *Why?*, the schema 24 fixture, the exploit checks (`KhataWorst` and `MarketingSpiral` go with US-260 if it is cut).

**Carried risks:** the 200-seed run takes 15 to 20 minutes (background, no content edits while it runs); the Chronicle and the Almanac read many events (a per-system guard, the fixed order and the 72 h catch-up guards must hold); the goldens must not move (every new field hashed only when used); the hand's stall is the one rule that costs the player a worker; the device-only rows of the Sprint 23 to 25 checklists are still with the owner.

**Definition of Ready (ADR 0025)**

- [x] Every story checked against its spec and the code at `main` (`097c19fe`); fourteen gaps listed with recommendations (ADR 0166)
- [x] Spec 029 approved by the owner (gap 1, 2026-11-23)
- [x] This section approved by the owner (2026-11-23)
- [x] Each story's gaps closed before its code (gaps 10 and 12 before US-157 and US-158, 11 before US-159, 6 to 9 before US-260, 3 to 5 before US-259, 13 before US-248; 14 before US-249)

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested with touch; only device-only checks left for the phone
- [x] Save schema 24: migration, the fixture `schema24-people.ftc` (`MigrationTests.Schema24_People`), every older schema loads, goldens unmoved
- [x] Previews 19, 20 and 21 approved before their screens
- [x] Balance (2026-11-24, ADR 0168): the 20% rule (`Archetypes_WithinTwentyPercent`), the pace (competent median day 102, 90th percentile 144 on 48 seeds; 200 seeds hands-off solvent), the kirana's targets (hired 10,700 a season at the Township in today's coins, no effect on households), the hand's stall rate (2 stalls in 60 seasons, now from the Township), the exploit bots, the supervisor's price (15,000 and +1.2% a star), the Chronicle's size (about 6 entries a game year in a bot town, 86 at season 60, under 2 KB), the 200-seed Township; the full Balance category 66 of 66, Perf 6 of 6, Core 936, View 435
- [x] Render statistics read for each visible story, growth over 10% reported
- [x] Test checklist with device-only rows marked (`docs/test-checklists/s26-chronicle-business-growth-2.md`)
- [x] Independent Opus 5.5 high-effort review: what was reviewed, found and fixed, in the pull request and an ADR
- [x] The playtest town shown to the owner; the Release build made from the final commit
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels, milestone `Phase 3 · Township` and the project `FarmToCity`; the owner merged it (PR #37, 2026-11-24)

## Sprint 28 · Phase 3.5 · Ad hoc (UI fixes, one business run by you, the Businesses hub, supply between your businesses; specs 030 and 031; ADR 0172)

- **Status:** Done: merged (PR #39, 2026-11-27). Built and approved story by story 2026-11-26 (US-265 to US-269); the independent Opus 5.5 review done and its fixes made (ADR 0177); the checklist is `docs/test-checklists/s28-business-hub-supply.md`; its Development build came with Sprint 38. Started 2026-11-25. **Plan approved by the owner 2026-11-25** (ADR 0172, every gap closed one per message).
- **Branch:** `sprint/28-business-hub`, from `main` after PR #38 (`5e5a4301`)
- **Goal:** Every business at a glance from one button, with its money and its supply; only one business run by you; what you send your businesses from your farm is yours to set, and a hand grows for the vegetable stall; the HUD and sheets never cut or wrap. Save schema 25 ships once, with a fixture. Goldens don't move.
- **Points:** 21 = US-265 3, US-266 3, US-267 5, US-268 5, US-269 5
- **Specs to write and review:** spec 030 (this sprint's stories) and spec 031 (two towns, for Sprint 29), both reviewed before any code
- **Device build:** Yes: a Development build at the sprint's end
- **Milestone and labels:** `Phase 3.5 · Ad hoc`; `type:feature`, `type:spec`, `type:adr`; `area:sim`, `area:content`, `area:ui`, `area:tooling`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-265 | UI fixes: Collect all, tabs, badges, overflow check | [F21.1](features/F21.1-ui-fixes-and-businesses-hub.md) | 3 | Must | Done 2026-11-26, approved |
| US-266 | One business run by you | [F21.1](features/F21.1-ui-fixes-and-businesses-hub.md) | 3 | Must | Done 2026-11-26, approved (ADR 0173) |
| US-267 | The Businesses hub | [F21.1](features/F21.1-ui-fixes-and-businesses-hub.md) | 5 | Must | Done 2026-11-26, approved (ADR 0174) |
| US-268 | Today's supply, Automatic or Manual | [F21.2](features/F21.2-supply-between-businesses.md) | 5 | Must | Done (ADR 0175, approved 2026-11-26) |
| US-269 | Grow for the vegetable stall | [F21.2](features/F21.2-supply-between-businesses.md) | 5 | Should | Done (ADR 0176, approved 2026-11-26) |

## Sprint 29 · Phase 3.5 · Ad hoc (two towns, notifications from both, the graphics samples; specs 031 and 032; ADR 0172)

- **Status:** Done: merged (PR #40, 2026-11-27). Started 2026-11-27. **All three stories done and approved by the owner 2026-11-27:** US-270 (ADR 0178), US-272 (ADR 0179), US-271 (ADR 0180: realistic, Option B; spec 032 approved). The test checklist and the independent review are done (ADR 0181). **Plan check done 2026-11-27** (two gaps closed one per message, six calls recorded in spec 031).
- **Branch:** `sprint/29-two-towns`, from `main` after PR #39
- **Goal:** Two towns on one phone, each its own save, clock, play log and away card, switched from Settings; notifications from both; three graphics samples rendered for the owner to pick, then spec 032. No sim change, no save schema change, goldens don't move.
- **Points:** 11 = US-270 5, US-272 3, US-271 3
- **Specs:** 031 (approved), 032 (written after the owner picks a sample, reviewed before any art code)
- **Device build:** No Development build until the owner asks
- **Milestone and labels:** `Phase 3.5 · Ad hoc`; `type:feature`, `type:spec`, `type:adr`; `area:ui`, `area:tooling`, `area:art`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-270 | Two towns: slots, Your towns, the switch | [F21.3](features/F21.3-two-towns.md) | 5 | Must | Done (ADR 0178, approved 2026-11-27) |
| US-272 | Notifications from both towns, a play log each | [F21.3](features/F21.3-two-towns.md) | 3 | Must | Done (ADR 0179, approved 2026-11-27) |
| US-271 | The three graphics samples, then spec 032 | [F21.4](features/F21.4-graphics-redesign.md) | 3 | Must | Done (ADR 0180, approved 2026-11-27) |

**Next sprints (ADR 0172; detailed before Sprint 28's code, 2026-11-26):**

| Sprint | Branch | Stories | Points | Spec |
| --- | --- | --- | --- | --- |
| 29 | `sprint/29-two-towns` | US-270 two towns (5); US-272 notifications from both, a play log each (3); US-271 the three samples and spec 032 (3) | 11 | 031, 032 (both approved) |
| 30 | `sprint/30-art-land` | **US-283 the device check (2, first; done 2026-11-27, ADR 0182, 0183)**; US-273 ground and terrain (5; done and approved 2026-11-28, ADR 0184), US-274 crops and garden (5; done and approved 2026-11-28, ADR 0185), US-275 trees and orchards (4; done and approved 2026-11-28, ADR 0186) | 16 | 032 |
| 31 | `sprint/31-art-people` | US-276 people and portraits, new 6-head bodies (13; approved 2026-11-28, ADR 0188), US-277 animals and machines, with the neighbours' cow and buffalo (3; approved 2026-11-28, ADR 0189) | 16 | 032 |
| 32 | `sprint/32-art-town` | US-278 your farm (6; done and approved 2026-12-01, ADR 0191), US-279 businesses and stalls (6; done and approved 2026-12-01, ADR 0192), US-280 the village and town (6; done and approved 2026-12-02, ADR 0193); spec 033 (the UI restyle) written and approved 2026-12-02 (ADR 0194) | 18 | 032, 033 |
| 33 | `sprint/33-art-finish` | US-281 the map's code-drawn pictures and markers (3; done and approved 2026-12-03, ADR 0196), US-282 effects and the weather's look (2; the markers moved to US-281 at the owner's word, 2026-12-02; done and approved 2026-12-03, ADR 0197, with the map's loops held still by reduced motion); the phase's Development build (its tasks: F21.4, "The phase build's tasks"; read 2026-12-03, ADR 0198: PASS art check on and off, the sprite memory gap left open); spec 033 already approved (ADR 0194); the independent review (ADR 0199) | 5 | 032 |
| 34 | `sprint/34-ui-frames` | US-284 the UI skin: the glossy look recoloured, the madder ribbon and word tags (8; done and approved 2026-12-03, ADR 0200; the material frames planned first were rejected at Preview 37), US-285 the 78 icons (6; done and approved 2026-12-03, ADR 0201); the independent review (ADR 0202) | 14 | 033 |
| 35 | `sprint/35-ui-pass` | US-286 the pass over every screen (5); ~~US-287 Dadi beside her letter (3)~~ dropped 2026-12-04 (ADR 0204); the phase's last Development build if the owner asks | 5 + review | 033 |

The art stories are sized from the inventory ([docs/art/inventory.md](../art/inventory.md)) and were sized again after the pick (spec 032 §12, ADR 0180: 55 points over Sprints 30 to 33; Phase 4 starts about three sprints later than ADR 0172 planned). Sprint 30 opens with the device check (one Development build, both frame-time p95s and memory on the iPhone); a GPU p95 over 11 ms means Option A (no baked shadows). The phase's last art build reads both p95s again (ADR 0172 §8).

**Merged by the owner:** Sprint 28 PR #39 and Sprint 29 PR #40 (2026-11-27), Sprint 30 PR #41 and Sprint 31 PR #42 (2026-11-28), Sprint 32 PR #43 (2026-12-02), Sprint 33 PR #44 (2026-12-03), Sprint 34 PR #45 (2026-12-03), Sprint 35 PR #46 (2026-12-04).

## Sprint 34 · Phase 3.5 · Ad hoc (the UI restyle: the UI skin and the 78 icons; spec 033; ADR 0194, 0200, 0201)

- **Status:** Done: merged (PR #45, 2026-12-03). Started 2026-12-03 on the owner's word. US-284's plan check done 2026-12-03; its gaps are closed one per message before any render or UI code. Preview 37 (material frames) rejected; Preview 38 picks: sheets, cards and buttons A (today's glossy look, deeper and sun-baked), HUD cards as today, HUD words on cream tags (W3). US-284 built and approved 2026-12-03 (ADR 0200). US-285: five gaps closed one per message (weather and stars with no disc, health a green cross, cattle from the map models, the business icon at 224 px); Preview 39 and its second round approved (gold coin, store T2, savings S2, business B1); built, Editor-checked and approved 2026-12-03 (ADR 0201). Both stories done. The independent review (Opus 5.5, high effort): no blocker, 6 important and 12 minor findings, fixed or flagged (ADR 0202).
- **Branch:** `sprint/34-ui-frames`, from `main` after PR #44 (`f6b282f0`)
- **Goal:** Every sheet, card and button in today's glossy look recoloured deeper and sun-baked from one skin, sheet titles on a rendered madder ribbon, the HUD's words on cream tags (ADR 0200; the planned material frames, 14 frames in timber, paper, enamel and brass, were rejected at Preview 37), and the 78 icons rendered realistic (ADR 0201). Art and UX only: no sim, rule, balance or save change; goldens don't move; no new shaders or lights.
- **Points:** 14 = US-284 8, US-285 6
- **Spec:** 033 (approved 2026-12-02, not reviewed again)
- **Device build:** No Development build unless the owner asks
- **Milestone and labels:** `Phase 3.5 · Ad hoc`; `type:feature`, `type:adr`; `area:ui`, `area:art`, `area:tooling`; `documentation`

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-284 | The UI skin: `ui-skin.json` and `UiSkin`, `UiKit` on the skin, the glossy look recoloured, the madder ribbon (`real_ui.py`, its one rendered frame), the HUD's word tags | [F21.4](features/F21.4-graphics-redesign.md) | 8 | Should | Done, approved 2026-12-03 (ADR 0200) |
| US-285 | The 78 icons: 33 goods, 29 objects (a business icon added), 7 weather, 3 stars, 6 medallions (the Overlays button one of them) | [F21.4](features/F21.4-graphics-redesign.md) | 6 | Should | Done, approved 2026-12-03 (ADR 0201) |

## Sprint 35 · Phase 3.5 · Ad hoc (the UI restyle: the pass over every screen; Dadi beside her letter dropped; spec 033)

- **Status:** Done: merged (PR #46, 2026-12-04). Started 2026-12-04 on the owner's word (PR #45 merged as `0fbf04da`). US-286: four plan-check gaps and three found in the pass, closed one per message; Previews 40 and 41 approved; built, Editor-checked and approved 2026-12-04 (ADR 0203). US-287: five plan-check gaps closed (spec 033 §3.8), Preview 42 shown, then **dropped by the owner** ("it does not look good or how I intended", ADR 0204); nothing built. The checklist `s35-ui-pass.md`; the independent review's fixes (ADR 0205; the round buttons step aside while an overlay is up, Preview 43 approved).
- **Branch:** `sprint/35-ui-pass`, from `main` after PR #45 (`0fbf04da`)
- **Goal:** Every screen the player sees checked and finished in the Sprint 34 skin (every sheet, toasts, cards, the letter, the away card, the confirm card and the generic decision card carried from Sprint 34, the guide (its extra pass cut, spec 033 §11), the Why? sheet; contrast; text sizes; the faint list pictures). Dadi's figure beside her letter (US-287) was dropped (ADR 0204). Art and UX only: no sim, rule, balance or save change; goldens don't move; no new shaders or lights; fonts, English only, one look for every era; the skin and the 78 icons kept.
- **Points:** 5 = US-286 5 (US-287's 3 dropped, ADR 0204)
- **Spec:** 033 (approved 2026-12-02)
- **Device build:** The phase's last Development build only if the owner asks
- **Milestone and labels:** `Phase 3.5 · Ad hoc`; labels set from what the pull request holds

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-286 | The pass over every screen: every sheet, toasts, cards (the away, confirm and generic decision cards from ADR 0202), the letter, the guide, the Why? sheet; contrast; text sizes; the faint list pictures; `SheetLayoutCheck`; `RenderStats` with a sheet open | [F21.4](features/F21.4-graphics-redesign.md) | 5 | Should | Done, approved 2026-12-04 (ADR 0203) |
| US-287 | Dadi beside her letter: a waist-up figure of Kamla (`elder_f`) beside each page, four faces (warm, explaining, proud, concerned) picked per page; the letter stays paper only | [F21.4](features/F21.4-graphics-redesign.md) | 3 | Should | Dropped 2026-12-04 at Preview 42 (ADR 0204) |

## Sprint 36 · Phase 3.5 · Ad hoc (names, the founder's home, the loader and people indoors; spec 034; ADR 0206, 0207)

- **Status:** Started 2026-12-04 on the owner's word (PR #46 merged as `9f93f74a` at `7b92857d`; Sprint 35's seven later commits carried on this branch). Eleven gaps closed one per message; spec 034 approved 2026-12-04. All four stories done and approved by 2026-12-05; the test checklist `s36-names-home-loader.md` and the independent review (ADR 0212, every finding fixed) done; **merged as PR #47 (`ddd26846`, 2026-12-05)**.
- **Branch:** `sprint/36-names-home-loader`, from `main` after PR #46 (`9f93f74a`)
- **Goal:** The player names the founder and the town (one paid rename each, then locked); the game opens on its own farm-to-city loader instead of Unity's splash; the founder's mud hut is upgraded to a khaprail (Hamlet), a pucca house (Village) and a haveli (Township) for money and building time; people on the map go in at night, in heavy rain and the heat. Save schemas 26 (names) and 27 (the home); goldens unchanged (new fields hashed once used).
- **Points:** 26 = US-288 6, US-289 7, US-290 8, US-291 5
- **Spec:** 034 (approved 2026-12-04)
- **Device build:** none; the Phase 3.5 Development build is Sprint 38, after spec 035 (the founder's family) in Sprint 37
- **Milestone and labels:** `Phase 3.5 · Ad hoc`; labels set from what the pull request holds

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-288 | Names: the naming card, one paid rename each, the town's name everywhere, save schema 26 | [F21.5](features/F21.5-names-home-loader.md) | 6 | Must | Done (ADR 0208) |
| US-289 | The loader: the splash off, the launch image, the panorama loader, the boot over frames, the catch-up in slices | [F21.5](features/F21.5-names-home-loader.md) | 7 | Must | Done (ADR 0209) |
| US-290 | The founder's home: khaprail, pucca, haveli with cost and building time | [F21.5](features/F21.5-names-home-loader.md) | 8 | Must | Done (ADR 0210) |
| US-291 | People indoors: night, weather and a daily rhythm | [F21.5](features/F21.5-names-home-loader.md) | 5 | Should | Done (ADR 0211) |

## Sprint 37 · Phase 3.5 · Ad hoc (the founder's family; spec 035; ADR 0207)

- **Status:** Done: merged (PR #48, 2026-12-05). Started 2026-12-05 on the owner's word (PR #47 merged as `ddd26846`). Spec 035 drafted; gaps G1–G10 closed with the owner one per message (2026-12-05); **spec 035 and the plan approved by the owner 2026-12-05 (ADR 0213)**. Preview 47 approved; US-292 done and approved (2026-12-05, ADR 0214). Preview 48 approved; US-293 done and approved (2026-12-05, ADR 0215). US-294 done and approved (2026-12-05, ADR 0216). Preview 49 approved (B); US-295 done and approved (2026-12-05, ADR 0217). Balance (ADR 0218), the test checklist, the independent review's fixes (ADR 0219); every test project passes.
- **Branch:** `sprint/37-founders-family`, from `main` after PR #47 (`ddd26846`)
- **Goal:** The founder marries in the Hamlet (his wife ageless with him), and his children are real citizens: born by the family's wish within the home's room, named by the player, at the village school, then working on the fields or outside and marrying. Living costs grow with the family. Save schema 28; goldens unchanged (new fields hashed once used).
- **Points:** 22 = US-292 6, US-293 5, US-294 5, US-295 6
- **Spec:** 035 (approved 2026-12-05)
- **Device build:** none; the Phase 3.5 Development build is Sprint 38
- **Milestone and labels:** `Phase 3.5 · Ad hoc`; labels set from what the pull request holds

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-292 | The wedding and the wife: Dadi's match, the ageless wife, her hours, the living-cost scale, save schema 28 | [F21.6](features/F21.6-founders-family.md) | 6 | Must | Done, approved 2026-12-05 (ADR 0214) |
| US-293 | Children: the wish switch, births within the home's room, the naming card, school | [F21.6](features/F21.6-founders-family.md) | 5 | Must | Done, approved 2026-12-05 (ADR 0215) |
| US-294 | Grown children: work, matches and weddings, grandchildren | [F21.6](features/F21.6-founders-family.md) | 5 | Should | Done, approved 2026-12-05 (ADR 0216) |
| US-295 | The family on screen: the wife's own look, the Family section, cards and tree, the map, the Chronicle | [F21.6](features/F21.6-founders-family.md) | 6 | Must | Done, approved 2026-12-05 (ADR 0217) |

## Sprint 38 · Phase 3.5 · Ad hoc (the Development build; ADR 0221)

- **Status:** Done: merged (PR #49, 2026-12-06). Closed on the owner's report; Phase 3.5 closed with it (ADR 0222). The owner built and installed the Development build himself; the frame check is under ADR 0094's limits, the golden replays and every "Device only" row of `s34` to `s37` passed. Memory gauge deferred (ADR 0198 stays open).
- **Branch:** `sprint/38-dev-build`, from `main` after PR #48 (`d22d0d0a`); `43d215c7` (the Sprint 37 test counts) cherry-picked. No pull request (the owner's word).
- **Goal:** one device read of everything since ADR 0198: the UI skin and icons, the pass over every screen, names, the loader, the founder's home, people indoors and the founder's family (save schema 28).
- **Points:** 0 built (the plan check proposed US-296 build and checklist, 4, and US-297 the phone's read, 3; the owner did both himself and no checklist was written)
- **Device build:** Development, made and installed by the owner (commit not given)

## Sprint 39 · 9–15 Dec 2026 · Phase 4 · Town & City (4A: the Phase 4 plan; specs 036 and 037)

- **Status:** Done: merged (PR #52, 2026-12-09). Plan check done and approved (ADR 0226, 0227; owner 2026-12-09); spec 036 approved (owner, 2026-12-09, G1–G7); spec 037 approved (owner, 2026-12-09, G1–G6 and G5b); the stories of both specs broken into tasks
- **Branch:** `sprint/39-phase-4-plan`, from `main` after PR #51 (`5ea4f2cf`)
- **Goal:** The Phase 4 plan (ADR 0226, 0227); specs 036 and 037 written and approved.
- **Points:** —
- **Specs for the owner to review:** 036, 037
- **Device build:** No
- **Milestone and labels:** `Phase 4 · Town & City`; `type:adr`, `type:spec`; `area:sim`, `area:content`, `area:ui`, `area:tooling`; `documentation`

**Order of work:** the session routine → the plan check, fifteen gaps closed one per message (ADR 0226 G1–G15) → the plan approved → ADR 0226 and 0227, the GDD, `epics.md`, the feature files, this file, `STATUS.md` and CLAUDE.md in one commit → the owner's review → spec 036 → spec 037, each with its gaps closed one per message before it is final.

**Independent review (Opus 5.5, high effort, 2026-12-09):** 1 blocker, 9 important, 4 minor findings; all fixed except one flagged to the owner. Fixed: Sprint 40's Definition of Ready (US-298 to US-300's tasks with named tests, the draft checklist `s40-phase-4a-foundations.md` with the memory gauge's steps; the no-spec stories' placeholders dated); the Town gate check at the end of the treasury's close, the builders where they run today; spec 036's schema split (29 ring, 30 with the flats, Sprint 46's fields later); spec 037's move-out rent (lost only with relatives), the bungalow's parts summing to 9,00,000 (fittings 3,75,000), the road-front score (+0.10), the house tax per flat paid by the owner, the milk round in spec 014's units, the never-cut list; spec 036's land uses for the bakery and dairy, pitches exempt, the in-plan land value part (+0.10), the buffer read on built tiles, both builders' fees; feature and epic point totals; stale GDD, CLAUDE.md, ADR 0019, epics and STATUS lines; test and command names. **Flagged:** a let shop's rent (5,500 earns what the two flats it replaces would; spec 037 §10).

**Definition of Ready for Sprint 40:** spec 036 approved; US-298 to US-301's acceptance criteria name their tests; the memory gauge's steps written into the checklist.

**Sprint end checklist**

- [x] The independent review (Opus 5.5, high effort) against this plan: 1 blocker, 9 important, 4 minor, all fixed but one flagged to the owner
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #52, 2026-12-09)


## Sprint 40 · 16–22 Dec 2026 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #54, 2026-12-11)
- **Branch:** `sprint/40-…`, made fresh from `main` after the previous sprint's pull request is merged
- **Goal:** `Fixed` at City-scale money (US-298); the F21.4 bugs (US-299); the first device build and the memory gauge (US-300); the Town ring (US-301).
- **Points:** 18
- **Specs for the owner to review:** 038, 039
- **Device build:** Yes: Development (the memory gauge, frame time)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-298 | `Fixed` at City-scale money, and the rich-town test | [F20.1](features/F20.1-balancer-and-health-checks.md) | 5 | Must | Done |
| US-299 | The F21.4 bugs: two pop-ups, the kiln queue, taps on tall pictures, the Crime line | [F21.4](features/F21.4-graphics-redesign.md) | 5 | Must | Done |
| US-300 | The first device build and the memory gauge | [F20.1](features/F20.1-balancer-and-health-checks.md) | 3 | Must | Done (ADR 0230, the panel's memory line included) |
| US-301 | The Town ring | [F15.5](features/F15.5-roads-highway-and-hills.md) | 5 | Must | Done |

**If it runs over,** US-301 moves to Sprint 41 (the ring is needed by the Town unlock in Sprint 46). Never cut: US-298, US-300.

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run (Sim.Core.Tests in the background, Sim.View.Tests, Game.Services.Tests); no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence
- [x] Test checklist with device-only rows marked (when there is a build)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #54, 2026-12-11)


## Sprint 41 · 23–29 Dec 2026 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #55, 2026-12-11)
- **Branch:** `sprint/41-land-uses-and-flats`, from `main` after PR #54 (`ffa8f315`)
- **Goal:** Land uses, the town boundary, the CLU fee, the industrial estate and the buffer rule (US-302); the two-storey pucca house, floor rents and builders' floors (US-303).
- **Points:** 26 (US-303 re-pointed from 8 to 13 by spec 037; US-302 from 8 to 10 by ADR 0232; US-339 added, ADR 0233)
- **Specs for the owner to review:** 040, 041
- **Device build:** No
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-302 | Land uses, the town boundary, the CLU fee, the industrial estate and the buffer rule | [F15.3](features/F15.3-zoning-and-land-value.md) | 10 | Must | Done |
| US-303 | The two-storey pucca house, floor rents, builders' floors | [F15.8](features/F15.8-building-upgrades-and-overlays.md) | 13 | Must | Done |
| US-339 | One line of buttons in every pop-up | [F21.4](features/F21.4-graphics-redesign.md) | 3 | Must | Done |

**Order of work:** US-302 (sim and tests, Previews 2 and 3, UI, art, Editor) → the owner's review → US-339 → US-303 (the same, Preview 5) → the owner's review → the balance re-run → the review and pull request. Specs 040 and 041 are written alongside, their gaps closed one per message.

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run (Sim.Core.Tests in the background, Sim.View.Tests, Game.Services.Tests); no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence
- [x] Test checklist: none, no build this sprint
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #55, 2026-12-11)


## Sprint 42 · 30 Dec 2026 – 5 Jan 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #56, 2026-12-13). Started 2026-12-11; the plan check done (four gaps, ADR 0236); US-304 and US-305 done and approved; US-306 done and approved (2026-12-13); specs 042 and 043 written and approved (2026-12-13); the balance pass and the independent review done (ADR 0239)
- **Branch:** `sprint/42-employers-and-roads`, from `main` after PR #55 (`499e1c96`)
- **Goal:** The rice and oil mill (US-304) and the construction firm (US-305), the Township's employers; roads between areas, petitions, upkeep and wear (US-306).
- **Points:** 27 (US-304 re-pointed from 8 to 11 by spec 038)
- **Specs for the owner to review:** 042, 043
- **Device build:** Yes
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-304 | The rice and oil mill | [F12.8](features/F12.8-town-businesses.md) | 11 | Must | Done |
| US-305 | The construction firm | [F12.8](features/F12.8-town-businesses.md) | 8 | Must | Done |
| US-306 | Roads between areas: petitions, upkeep, renewal and wear | [F15.5](features/F15.5-roads-highway-and-hills.md) | 8 | Must | Review |

**Carried in:** profile the Town ring's off-screen sprites on the device build (ADR 0229); the rice and oil mill's part of spec 036 AC-8 with US-304 (ADR 0232).

**Order of work:** US-304 (sim and tests, Preview 9, UI, art, Editor) → the owner's review → US-305 (Previews 11 and 12) → review → US-306 (Preview 13) → review → the balance pass, the device checklist, the independent review and pull request. Specs 042 and 043 are written alongside, their gaps closed one per message. US-306's haulage and bus parts close with US-161 and US-307 (ADR 0236).

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run (Sim.Core.Tests in the background, 1,179 with Balance before the review's fixes, 1,097 without after; Sim.View.Tests 607; Game.Services.Tests 9); no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence (ADR 0239)
- [x] Test checklist with device-only rows marked (`docs/test-checklists/s42-employers-and-roads.md`; the device build waits for the end of Phase 4A)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #56, 2026-12-13)


## Sprint 43 · 6–12 Jan 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #57, 2026-12-17). Started 2026-12-13. Spec 044 written and approved 2026-12-13 (gaps G1 to G8 closed one per message; its code is Sprint 49's)
- **Branch:** `sprint/43-trucks-bonds-tax` (from `main` after PR #56, `233750e6`)
- **Goal:** Truck transport (US-161) and the bus company (US-307); bonds, municipal loans and the credit rating (US-166); sales tax and the tax ceiling (US-308).
- **Points:** 23 (US-161 re-pointed from 5 to 7 by spec 039)
- **Specs for the owner to review:** 044
- **Device build:** No
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-161 | Haulage and truck transport | [F17.2](features/F17.2-transport-and-logistics.md) | 7 | Must | Done |
| US-307 | The bus company | [F17.2](features/F17.2-transport-and-logistics.md) | 5 | Must | Done |
| US-166 | Bonds, municipal loans and the credit rating | [F18.4](features/F18.4-public-debt-and-conflicts-of-interest.md) | 8 | Must | Done |
| US-308 | Sales tax and the tax ceiling | [F15.2](features/F15.2-taxes-and-policies.md) | 3 | Should | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run: Sim.Core.Tests 1,236, Sim.View.Tests 616, Game.Services.Tests 9; no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence (ADR 0244)
- [x] Test checklist with device-only rows marked (`s43-trucks-bonds-fee.md`; no build this sprint)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #57, 2026-12-17)


## Sprint 44 · 13–19 Jan 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #58, 2026-12-19). Started 2026-12-17.
- **Branch:** `sprint/44-highway-bonds-elections` (from `main` after PR #57, `62172d73`)
- **Goal:** The highway tier (US-309); town bonds for you (US-163); elections and the council mood (US-164); losing, the rival chair and no-confidence (US-310).
- **Points:** 22
- **Specs for the owner to review:** —
- **Device build:** Yes
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-309 | The highway tier | [F15.5](features/F15.5-roads-highway-and-hills.md) | 3 | Must | Done (approved 2026-12-18) |
| US-163 | Town bonds for you | [F18.1](features/F18.1-investments.md) | 3 | Should | Done (approved) |
| US-164 | Elections and the council mood | [F18.2](features/F18.2-elections-and-council-mood.md) | 8 | Must | Done (approved 2026-12-19) |
| US-310 | Losing: the rival chair, opposition and no-confidence | [F18.2](features/F18.2-elections-and-council-mood.md) | 8 | Must | Done (approved 2026-12-19) |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run: Sim.Core.Tests 1,280, Sim.View.Tests 642, Game.Services.Tests 9; no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence (ADR 0252)
- [x] Test checklist with device-only rows marked (`s44-highway-bonds-elections.md`; no build this sprint)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #58, 2026-12-19)


## Sprint 45 · 20–26 Jan 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #59, 2026-12-21). Started 2026-12-19; all four stories approved; balance and review ADR 0261.
- **Branch:** `sprint/45-tenders-votes-plant` (from `main` after PR #58, `4980cc64`)
- **Goal:** Tenders, the conflict score and scandal (US-167); protests and council votes (US-311); the food processing plant (US-162); pollution and noise (US-312).
- **Points:** 21
- **Specs for the owner to review:** —
- **Device build:** No
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-167 | Tenders, the conflict score and scandal | [F18.4](features/F18.4-public-debt-and-conflicts-of-interest.md) | 5 | Must | Done and approved (ADR 0254) |
| US-311 | Protests and council votes | [F18.2](features/F18.2-elections-and-council-mood.md) | 3 | Should | Done (ADR 0256) |
| US-162 | The food processing plant and power need | [F17.3](features/F17.3-industry-and-pollution.md) | 8 | Must | Done and approved (ADR 0258) |
| US-312 | Pollution and noise, pollution limits, the pollution overlay | [F17.3](features/F17.3-industry-and-pollution.md) | 5 | Must | Done and approved (ADR 0260) |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run: Sim.Core.Tests 1,332, Sim.View.Tests 668, Game.Services.Tests 9; no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its 22 findings fixed or flagged with evidence (ADR 0261)
- [x] Test checklist with device-only rows marked (`s45-tenders-votes-plant-pollution.md`; no build this sprint)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #59, 2026-12-21)


## Sprint 46 · 27 Jan – 2 Feb 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #60, 2026-12-22). Built; all four stories approved (2026-12-22); review fixes (ADR 0275), the 200-seed balance pass and every test project done
- **Branch:** `sprint/46-secondary-school-town-unlock`, from `main` after PR #59
- **Goal:** The secondary school (US-313); the Town unlock (US-104); police and the fire station (US-314); the treatment and sewage plants (US-315).
- **Points:** 23
- **Specs for the owner to review:** —
- **Device build:** No (owner, 2026-12-21: waits for the end of Phase 4A)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-313 | The secondary school | [F15.6](features/F15.6-civic-services-and-coverage.md) | 5 | Must | Done (approved) |
| US-104 | The Town unlock | [F09.4](features/F09.4-era-unlocks-village-to-city.md) | 8 | Must | Done (approved 2026-12-22) |
| US-314 | Police and the fire station | [F15.6](features/F15.6-civic-services-and-coverage.md) | 5 | Must | Done (approved 2026-12-22) |
| US-315 | The treatment and sewage plants | [F15.4](features/F15.4-utilities-and-construction.md) | 5 | Should | Done (approved 2026-12-22) |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run (Sim.Core.Tests in the background, Sim.View.Tests, Game.Services.Tests); no failure left
- [x] The independent review (Opus 5.6, high effort; ADR 0275) against this plan; its findings fixed or flagged with evidence
- [x] Test checklist with device-only rows marked (when there is a build)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #60, 2026-12-22)


## Sprint 47 · 3–9 Feb 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #61, 2026-12-23). All five stories approved, the balance pass and the independent review (ADR 0286) done
- **Branch:** `sprint/47-hardware-clinic-floods-hotel-dairy` (from `main` after PR #60)
- **Goal:** The hardware store (US-316); the private clinic (US-317); river floods, the embankment and recession (US-318); the hotel and tourism (US-319); the dairy farm and the third shed (US-320).
- **Points:** 24 (US-316 re-pointed from 3 to 4 by spec 038)
- **Specs for the owner to review:** —
- **Device build:** No
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-316 | The hardware store | [F12.8](features/F12.8-town-businesses.md) | 4 | Should | Done |
| US-317 | The private clinic | [F12.8](features/F12.8-town-businesses.md) | 5 | Should | Done |
| US-318 | River floods, the embankment, recession | [F16.1](features/F16.1-event-engine.md) | 5 | Should | Done |
| US-319 | The hotel and tourism promotion | [F12.8](features/F12.8-town-businesses.md) | 5 | Should | Done |
| US-320 | The dairy farm and the third shed | [F13.1](features/F13.1-livestock.md) | 5 | Should | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run: Sim.Core.Tests 1,317 and 134 balance, Sim.View.Tests 713, Game.Services.Tests 9; no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence (ADR 0286)
- [x] Test checklist with device-only rows marked (`s47-hardware-clinic-floods-hotel-dairy.md`; no build this sprint)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #61, 2026-12-23)


## Sprint 48 · 10–16 Feb 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #62, 2026-12-24). Started 2026-12-23; review ADR 0298.
- **Branch:** `sprint/48-holding-shophouses` (from `main` after PR #61)
- **Goal:** The holding (US-321); scholarships (US-322); the founder's bungalow (US-323); shop-houses (US-324); farmland that pays (US-325).
- **Points:** 26 (US-325 re-pointed from 3 to 8 by spec 037)
- **Specs for the owner to review:** —
- **Device build:** No (owner, 2026-12-23): the Development build and device checks wait for the end of Phase 4A (owner, 2026-12-13); s46 and s47 Device-only rows stay open for it
- **Story order (owner, 2026-12-23):** US-325, US-324, US-323, US-321, US-322. US-323 carries spec 037's AC-18 and AC-19 (the sprint's last of the three)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-321 | One manager for several businesses (a holding) | [F12.6](features/F12.6-managers-valuation-and-exit.md) | 5 | Should | Approved (2026-12-23) |
| US-322 | Scholarships and locally trained professionals | [F14.1](features/F14.1-school-and-literacy.md) | 5 | Should | Approved (2026-12-23) |
| US-323 | The founder's bungalow | [F15.8](features/F15.8-building-upgrades-and-overlays.md) | 3 | Should | Approved (2026-12-23) |
| US-324 | Shop-houses | [F15.3](features/F15.3-zoning-and-land-value.md) | 5 | Should | Approved (2026-12-23) |
| US-325 | Farmland that pays | [F15.3](features/F15.3-zoning-and-land-value.md) | 8 | Should | Approved (2026-12-23) |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run (Sim.Core.Tests in the background, Sim.View.Tests, Game.Services.Tests); no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence
- [x] Test checklist with device-only rows marked (`docs/test-checklists/s48-holding-shophouses.md`; no build this sprint)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #62, 2026-12-24)


## Sprint 49 · 17–23 Feb 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #63, 2026-12-24). Order: US-326, US-327, US-329, US-330 (owner)
- **Branch:** `sprint/49-machines-yard-crafts-recycling`, from `main` after PR #62 (`0ca6d752`)
- **Goal:** Who works the plough and the tractor (US-326); the yard sheet and polish (US-327); the tailor and the carpenter (US-329, Could); recycling (US-330, Could).
- **Points:** 16 (US-328 moved to 4B, ADR 0231)
- **Specs for the owner to review:** —
- **Device build:** No (owner, 2026-12-24): the Development build waits for Sprint 50, before the Release build; the s46 to s49 Device-only rows stay open for it
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-326 | Who works the plough and the tractor | [F13.2](features/F13.2-irrigation-and-equipment.md) | 5 | Should | Done, approved 2026-12-24 |
| US-327 | The yard sheet, the nudges' and toasts' pass, a disabled button's reason | [F21.4](features/F21.4-graphics-redesign.md) | 3 | Should | Done, approved 2026-12-24 |
| US-328 | Traffic and the traffic overlay | [F17.2](features/F17.2-transport-and-logistics.md) | 3 | Should | Moved to 4B (ADR 0231) |
| US-329 | The tailor and the carpenter | [F12.8](features/F12.8-town-businesses.md) | 5 | Could | Done |
| US-330 | Recycling | [F15.4](features/F15.4-utilities-and-construction.md) | 3 | Could | Done |

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run (Sim.Core.Tests in the background, Sim.View.Tests, Game.Services.Tests); no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence
- [x] Test checklist with device-only rows marked (`s49-machines-crafts-recycling.md`; no build this sprint)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #63, 2026-12-24)


## Sprint 50 · 24 Feb – 2 Mar 2027 · Phase 4 · Town & City (4A: Phase 4A)

- **Status:** Done: merged (PR #65, 2026-12-25). Order: the Development build, US-331, US-332; the Coulds cut (ADR 0308)
- **Branch:** `sprint/50-exploits-playtest-release`, from `main` after PR #63 (`9e4d8bf5`)
- **Goal:** The 4A exploit checks and balance (US-331); the Town playtest town and the Release build (US-332).
- **Points:** 8 (US-333 to US-335 cut, ADR 0308)
- **Specs for the owner to review:** —
- **Device build:** Yes: Development first (`s50-phase-4a-dev-build.md`), then Release (the playtest)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-331 | The 4A exploit checks and balance | [F20.1](features/F20.1-balancer-and-health-checks.md) | 5 | Must | Done |
| US-332 | The Town playtest town and the Release build | [F10.4](features/F10.4-town-playtest-and-gate.md) | 3 | Must | Town agreed; builds with the owner |
| US-333 | Tractor hire as a business, owning a cold store | [F13.2](features/F13.2-irrigation-and-equipment.md) | 5 | Could | Cut (ADR 0308) |
| US-334 | Sharecropping and breed improvement | [F15.3](features/F15.3-zoning-and-land-value.md) | 5 | Could | Cut (ADR 0308) |
| US-335 | Pensions and provident fund, town-wide strikes | [F11.4](features/F11.4-full-hiring-and-hr.md) | 5 | Could | Cut (ADR 0308) |

**If 4A runs over** (ADR 0226): cut every Could first (US-329, US-330, US-333, US-334, US-335), then Should in this order: US-322, US-323, US-325, US-324, US-319, US-317, US-320, US-321, US-316, US-326, US-311, US-163, US-308.

**Sprint end checklist**

- [x] All Must stories meet the Definition of Done (ADR 0025), Editor-tested by scripted touch (back up the saves, wait about 10 s after `editor_stop`, restore and diff); render statistics read (US-101)
- [x] Every test project run (Sim.Core.Tests in the background, Sim.View.Tests, Game.Services.Tests); no failure left
- [x] The independent review (Opus 5.5, high effort) against this plan; its findings fixed or flagged with evidence
- [x] Test checklist with device-only rows marked (when there is a build)
- [x] `STATUS.md`, feature files and this file updated
- [x] Pull request with labels and the milestone `Phase 4 · Town & City`; the owner merged it (PR #65, 2026-12-25)


## Sprint 51 · Phase 4 · Town & City (4A: the checks and the builds, ADR 0314)

- **Status:** Done: merged (PR #66, 2026-12-25). Started 2026-12-25.
- **Branch:** `sprint/51-editor-checks-and-builds`, from `main` after PR #65
- **Goal:** Every Phase 4 checklist row passed in the Editor, the owner's device-only rows, then the Release build.
- **Points:** — (closes US-332.T4)
- **Specs for the owner to review:** —
- **Device build:** Yes: Development, then Release (the owner)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

**Tasks**

- [x] T1 Every row of s40 and s42 to s50 checked in the Editor by scripted touch, pass or fail, with its evidence
- [x] T2 Every failure fixed and checked again (rule or design changes to the owner first): 58 findings, all fixed and seen again (`s51-editor-check-findings.md`; ADRs 0315 to 0318)
- [x] T3 The Development build and the device-only rows (the owner, 2026-12-25): all pass; the memory guard is reached, so no new art until the memory work (ADR 0319)
- [x] T4 The Release build: made 2026-12-25 (`61d103ee`, 0 errors), and again 2026-12-27 with every picture compressed (`4d36dd20`, ADR 0340); installed and its smoke list passed (the owner, reported 2026-12-29)

**The Town playtest** (US-336, US-337) runs beside Phase 4B with no sprint number; its findings are ad hoc work (ADR 0314). Sprint 52 onwards is Phase 4B.


## Ad hoc before Sprint 52 · The Phase 3 Editor check (no sprint number)

Asked for by the owner on 2026-12-25: as a player, they find the Township confusing (festivals, the treasury, the businesses). Branch `fix/phase-3-editor-check`, from `main` after PR #67. No story points.

- [x] **Part 1, check (2026-12-25, 100 findings):** every row of the Phase 3 checklists (`s20` to `s26`, `s28`) by scripted touch, a pass or a fail; the average-player test on every Township screen, card, alert, toast and *Why?* and on every business kind up to the Township. Findings in `docs/test-checklists/phase-3-editor-check-findings.md`. Nothing fixed while checking.
- [x] **The owner's review** of the findings.
- [x] **Part 2, fix (2026-12-26, 106 findings with F1 to F6):** every finding at its cause, tests first, seen right in the Editor again; rule and screen-design changes to the owner first, one at a time.
- [x] The Release-only compile and the independent review (no blocker, all fixed; ADR 0331).
- [x] `balance.yml` at 200 seeds on the final code (run 51927460992, all four parts pass), the pull request (#68).
- [x] Added to it (owner, 2026-12-26): people come asking for work while the player is away (ADR 0332), the balance run weekly (ADR 0333).

## Ad hoc before Sprint 52 · Town buildings cover the whole map (no sprint number)

Asked for by the owner on 2026-12-27. Branch `fix/town-buildings-cover-map`, from `main` after PR #68. No story points.

- [x] The community hall, playground, water tower and drains reach every acre (ADR 0334), with their words, tests and specs.
- [x] The hall serves 600 people and the playground 150 children (ADR 0335).
- [x] A petition ends when its work is done, and warns before it lapses (ADR 0336, the owner's request).
- [x] The Editor check and the pull request. No balance run by hand (the owner): the weekly run on `main` checks it.

## Ad hoc before Sprint 52 · Water and electricity bills, big repairs (no sprint number)

Asked for by the owner on 2026-12-27. Branch `spec/045-utility-bills`. US-341 and US-342, 5 points each.

- [x] Spec 045 written and approved (ADR 0337).
- [x] Preview 69 approved. Spec 046, big repairs, written and approved (ADR 0338).
- [x] Preview 70 approved; the code of both, seen right in the Editor (100% and 125% text).
- [x] The pull request (#70, merged 2026-12-27, `d66b911a`).
- [x] `balance.yml` at 200 seeds (run 52064512308, passed 2026-12-27).

## Ad hoc before Sprint 52 · A Treasury button on the map (no sprint number)

Asked for by the owner on 2026-12-27. Branch `fix/treasury-button`, from `main` after PR #70. No story points.

- [x] The round button left of Businesses is *Treasury* and stands from the Township (ADR 0339, Preview 71); seen right in the Editor (an earlier town, a Township and a Town; 100% and 125% text; hidden under an overlay).

## Sprint 52 · Phase 4 · Town & City (4B: picture compression, then the plan)

- **Status:** Done: merged (PR #73, 2026-12-27)
- **Branch:** `sprint/52-picture-compression-and-4b-plan`, from `main`
- **Goal:** Every picture really compressed on the phone, read on the phone; then Phase 4B planned from that reading.
- **Points:** 3 (US-340); the plan check has none
- **Specs for the owner to review:** none for US-340 (spec 032 §3.2 already asks for ASTC 4×4; the build did not give it). 4B's first two, written in this sprint: 047 *Growing to a City* and 048 *Names*
- **Device build:** Yes: Development for US-340's reading (read 2026-12-27), then a Release build for the Town playtest
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-340 | Every picture compressed on the phone | [F21.4](features/F21.4-graphics-redesign.md) | 3 | Must | Done (2026-12-27, ADR 0340) |

**Order of work**

- [x] 1. US-340, first and alone: no new picture is added before it is done and read on the phone (ADR 0319)
- [x] 2. The memory reading sets 4B's art budget: 240 computed MB (ADR 0340, the owner's pick; it replaces ADR 0230's)
- [x] 3. Phase 4B's plan check with the owner, gaps one per message (ADR 0341, approved 2026-12-27)
- [x] 4. Specs 047 and 048 written, their open rules closed with the owner one per message, approved (2026-12-27)
- [x] 5. The independent review of the sprint (no blocker, 10 important, the rest minor), its findings fixed, the pull request

## Sprint 53 · Phase 4 · Town & City (4B: real people at speed, growth, names)

- **Status:** Done: merged (PR #74, 2026-12-28). Started 2026-12-27.
- **Branch:** `sprint/53-real-people-growth-names`, from `main` after PR #73 (`aed75fce`)
- **Goal:** A City of about 2,500 real people runs at speed (ADR 0342; tested at 5,000), a Town keeps growing by itself, and everyone has a name of their own.
- **Points:** 15
- **Specs:** 047 and 048 (approved). **For the owner to review this sprint:** 049 The City's gate (the college, the hospital, the solar park, your children at college, the City unlock)
- **Device build:** No (Sprint 58, ADR 0353)
- **Save schema:** 42 (US-344 and US-347 together, with one fixture)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-343 | Every person real, at speed | [F17.1](features/F17.1-cohort-simulation.md) | 5 | Must | Done (approved 2026-12-27, ADR 0343) |
| US-344 | Families and building materials grow with the town | [F11.3](features/F11.3-population-flows-and-family-trees.md) | 5 | Must | Done (approved) |
| US-347 | Names: more first names, and family names | [F11.1](features/F11.1-citizens-and-life-clock.md) | 5 | Must | Done (approved) |

**Order of work**

- [x] 1. US-343 first: the riskiest. A miss of 2 seconds comes to the owner before US-344 (0.2 s at 5,000 people)
- [x] 2. US-344, with Preview 73's Town page row approved before its UI (ADR 0344; 1,500 people on median day 404)
- [x] 3. US-347, with Preview 74 approved before its UI (ADR 0345)
- [x] 4. Spec 049 written, its open rules closed one per message, approved (2026-12-28)
- [x] 5. `balance.yml` at 200 seeds (run 52215200714, passed), the independent review (ADR 0346), the pull request (PR #74, merged 2026-12-28)

## Sprint 54 · Phase 4 · Town & City (4B: the big building, bigger public buildings, the solar park, electricity after 20:00)

- **Status:** Done: merged (PR #75, 2026-12-28). Started 2026-12-28.
- **Branch:** `sprint/54-floors-enlarging-solar`, stacked on `sprint/53-real-people-growth-names` (PR #74; ADR 0348)
- **Goal:** A town grows upward instead of over its fields, its public buildings keep up with it, and it gets its own clean power.
- **Points:** 24
- **Specs:** 047 (US-345, US-346) and 049 (US-350, US-362), approved. **For the owner to review this sprint:** 050 Cotton and the textile mill, 051 The mall and the IT firm
- **Device build:** No: the phone is tested once, at the end of Phase 4B (ADR 0353); this sprint's rows are in `docs/test-checklists/s58-phase-4b-dev-build.md`
- **Save schema:** 43 (all four stories, one fixture)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-345 | The big building: 16 flats on an acre | [F15.8](features/F15.8-building-upgrades-and-overlays.md) | 8 | Must | Done |
| US-346 | Public buildings enlarged | [F15.6](features/F15.6-civic-services-and-coverage.md) | 8 | Must | Done |
| US-350 | The solar park | [F15.4](features/F15.4-utilities-and-construction.md) | 5 | Must | Done |
| US-362 | Electricity after 20:00 | [F15.4](features/F15.4-utilities-and-construction.md) | 3 | Must | Done |

**Order of work**

- [x] 1. US-345 first: the riskiest, because a taller house hides more of the map. Preview 72 decided (one big building an acre, ADR 0349), Preview 76 approved, built (ADR 0350), approved by the owner 2026-12-28
- [x] 2. US-346, with its pages previewed before their UI: Previews 77 and 78 approved, built (ADR 0351), approved by the owner 2026-12-28
- [x] 3. US-350 and US-362 together: Preview 79 approved with the park on three acres, built (ADR 0352), approved by the owner 2026-12-28
- [x] 4. Specs 050 and 051 written, their open rules closed one per message, approved by the owner 2026-12-28
- [x] 5. The independent review and its fixes (ADR 0354); `balance.yml` at 200 seeds (run 52270678175, passed); the pull request (PR #75, merged 2026-12-28)

## Sprint 55 · Phase 4 · Town & City (4B: the college, the hospital, your children at college, the City)

- **Status:** Done: merged (PR #77, 2026-12-28). Started 2026-12-28.
- **Branch:** `sprint/55-college-hospital-city`, stacked on `sprint/54-floors-enlarging-solar` (PR #75; ADR 0348)
- **Goal:** A Town becomes a City when it can teach, heal and power its own people.
- **Points:** 21
- **Specs:** 049 (all four stories), approved. **For the owner to review this sprint:** 052 The export house and season contracts
- **Device build:** No (Sprint 58, ADR 0353); phone-only rows go to `docs/test-checklists/s58-phase-4b-dev-build.md`
- **Save schema:** 44 (all four stories, one fixture)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-348 | The college | [F15.6](features/F15.6-civic-services-and-coverage.md) | 8 | Must | Done |
| US-349 | The hospital | [F15.6](features/F15.6-civic-services-and-coverage.md) | 5 | Must | Done |
| US-351 | Your children at college | [F21.6](features/F21.6-founders-family.md) | 3 | Should | Done |
| US-338 | The City unlock | [F09.4](features/F09.4-era-unlocks-village-to-city.md) | 5 | Must | Done |

**Order of work**

- [x] 1. US-348: Preview 80 approved, built (ADR 0355), approved by the owner 2026-12-28
- [x] 2. US-349: Preview 81 approved, built (ADR 0356), approved by the owner 2026-12-28
- [x] 3. US-338: Preview 82 approved, built (ADR 0357, 0358), approved by the owner 2026-12-28
- [x] 4. US-351: Preview 83 approved, built (ADR 0359), approved by the owner 2026-12-28
- [x] 5. Spec 052: its seven rules closed one per message, approved by the owner 2026-12-28
- [x] 6. The independent review and its fixes (ADR 0360); `balance.yml` at 200 seeds (run 52326194639, passed 2026-12-28); the pull request (PR #77, merged 2026-12-28)

## Sprint 56 · Phase 4 · Town & City (4B: cotton, the textile mill, the mall)

- **Status:** Done: merged (PR #78, 2026-12-29). All three stories and spec 053 approved; the independent review ADR 0364; the owner's town ADR 0365
- **Branch:** `sprint/56-cotton-mill-mall`, stacked on `sprint/55-college-hospital-city` (PR #77; ADR 0348)
- **Goal:** The City gets its two big landmarks of work and trade: a mill that turns cotton into cloth, and a mall you let shop by shop.
- **Points:** 19
- **Specs:** 050 (US-352, US-353) and 051 §3.1 to §3.4 (US-354), both approved 2026-12-28. **Approved this sprint (2026-12-29):** 053 Shares, the City's title and traffic
- **Device build:** No (Sprint 58, ADR 0353); phone-only rows go to `docs/test-checklists/s58-phase-4b-dev-build.md`
- **Save schema:** 45 (the mill and the mall, one fixture)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-352 | Cotton | [F02.5](features/F02.5-crop-ladder.md) | 3 | Must | Done (ADR 0361) |
| US-353 | The textile mill | [F12.9](features/F12.9-city-businesses.md) | 8 | Must | Done (ADR 0362) |
| US-354 | The mall | [F12.9](features/F12.9-city-businesses.md) | 8 | Must | Done (ADR 0363) |

**Order of work**

- [x] 1. US-352: Preview 84 (cotton in a field, its sow row; approved), then its code (ADR 0361)
- [x] 2. US-353, its pages and three sizes previewed (Preview 85, approved): it needs cotton (ADR 0362)
- [x] 3. US-354, its two floors and pages previewed
- [x] 4. Spec 053 written, its open rules closed one per message, approved (2026-12-29)
- [x] 5. The independent review and its fixes (ADR 0364); the pull request (PR #78, merged 2026-12-29)
- [x] 6. `balance.yml` at 200 seeds (run 52463927258, passed 2026-12-29): the mill earns 1,19,251, 2,17,702 and 3,16,271 a season by size with its events in, back in 13 seasons; the mall 74,641
- [x] 7. The owner's questions on their own town: the planner's advice and the dairy on a festival's day (ADR 0365)

## Sprint 57 · Phase 4 · Town & City (4B: the IT firm, the export house, season contracts, traffic)

- **Status:** Done (2026-12-29); PR #79 merged 2026-12-30
- **Branch:** `sprint/57-it-firm-contracts-traffic`, on `main` since PR #78 merged (PR #79; ADR 0348)
- **Goal:** The City's last two businesses and its trade with other cities, and roads that show how full it has become.
- **Points:** 20
- **Specs:** 051 §3.5 (US-355), 052 (US-356, US-168) and 053 §3.5, §3.6 (US-328), all approved. None to write: Sprint 58's specs are approved too
- **Device build:** No (Sprint 58, ADR 0353); phone-only rows go to `docs/test-checklists/s58-phase-4b-dev-build.md`
- **Save schema:** 46 (all four stories, one fixture)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-355 | The IT firm | [F12.9](features/F12.9-city-businesses.md) | 5 | Must | Done, approved |
| US-356 | The export house | [F12.9](features/F12.9-city-businesses.md) | 5 | Must | Done, approved |
| US-168 | Season contracts with three cities | [F18.5](features/F18.5-trade-with-other-cities.md) | 5 | Must | Done, approved |
| US-328 | Traffic and avenues | [F17.2](features/F17.2-transport-and-logistics.md) | 5 | Should | Done, approved |

**Order of work**

- [x] 1. US-355: its page and three sizes previewed (Preview 87), approved, then its code (ADR 0366)
- [x] 2. US-356: its plan and page previewed (Preview 88), approved, then its code (ADR 0367)
- [x] 3. US-168: the offer, a city's page and the season report previewed (Preview 89), approved, then the code (ADR 0368)
- [x] 4. US-328: the road's page and the Traffic layer previewed (Preview 90), approved, then the code (ADR 0369)
- [x] 5. The independent review and its fixes (ADR 0370); the pull request out of draft
- [x] 6. `balance.yml` at 200 seeds (run 52571780800, passed 2026-12-29): the export house 52,505 a season on a first contract and 2,88,733 with full trust; the IT firm 1,15,895 with 8 graduates of 20 and 2,47,895 with 20; the Town on day 254, 1,500 people on day 391; no road jammed at the end in any town, 40 of 200 had a jam at some time; ADR 0016's rule 1.195 of 1.20, as after Sprint 56

## Sprint 58 · Phase 4 · Town & City (4B: shares, the City's title, the exploit checks, the playtest town and the builds)

- **Status:** In progress (started 2026-12-30)
- **Branch:** `sprint/58-shares-title-checks-builds`, on `main` since PR #79 merged (draft PR #80; ADR 0348)
- **Goal:** Phase 4B's last two features, every trick of the City checked, and a sound build and town for the owner's playtest.
- **Points:** 21
- **Specs:** 053 §3.1 to §3.4 (US-357, US-165), approved 2026-12-29. None to write
- **Device build:** Yes: Development, then Release (ADR 0353); the rows are in `docs/test-checklists/s58-phase-4b-dev-build.md`
- **Save schema:** 47 (US-357 and US-165, one fixture)
- **Milestone and labels:** `Phase 4 · Town & City`; labels by what the pull request holds (CLAUDE.md)
- **Pictures:** about 101 of Phase 4B's 240 computed MB used (six road shapes added at US-359)

| Story | Title | Feature | Points | Priority | Status |
| --- | --- | --- | --- | --- | --- |
| US-357 | Shares | [F18.1](features/F18.1-investments.md) | 5 | Should | Done, approved |
| US-165 | The City's title | [F18.3](features/F18.3-town-identity-and-districts.md) | 3 | Should | Done, approved |
| US-358 | 4B's exploit checks and balance | [F20.1](features/F20.1-balancer-and-health-checks.md) | 8 | Must | Done, approved |
| US-359 | The Editor check, the playtest town and the builds | [F10.5](features/F10.5-city-playtest-and-gate.md) | 5 | Must | Done |

**Order of work**

- [x] 1. US-357: the shares page, a company's page and the buy card previewed (Preview 91), approved, then the code (ADR 0371)
- [x] 2. US-165: the title's page, its banner and the choice previewed (Preview 92), approved with the goals, then the code (ADR 0372)
- [x] 3. US-358: the 1,000-seed run split and timed, the City's bots with their mill and mall, the checks and their fixes (ADR 0374)
- [x] 4. The independent review and its fixes (ADR 0375); the pull request comes out of draft after US-359
- [x] 5. US-359: every 4B checklist row in the Editor, the towns, the Development build for the phone, then the Release build
- [ ] 6. The balance run on the sprint's last code read in the background
