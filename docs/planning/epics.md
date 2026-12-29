# Epics

> All epics for all phases. Phase 4's stories are placed by ADR 0226 (4A Town) and ADR 0341 (4B City). Each feature has its own file in `features/` with its user stories and tasks. Sprint plans are in `sprints.md`. Rolling wave (ADR 0019): Phases 0–1 are broken down to tasks; later phases have stories, and their tasks are added when each phase's specs are written.

## Phase map

| Phase | Name | Epics | Exit gate |
| --- | --- | --- | --- |
| 0 | Pre-production | E00, E20 (start) | Economy model has no money loops; 2,000 agents at 60 fps (half frame budget on iPhone 13) |
| 1 | Vertical slice: Homestead to Hamlet unlock | E01–E10 | Part A (owner's solo week, ADR 0047): a reason to return each day, the Hamlet on day 5–9, no blocker, RC and CI pass. Part B (US-185, before Launch): fresh players back on day 2 and day 3 unprompted |
| 2 | Hamlet and Village | E11–E14, plus F02.4, F02.5 and F04.3 (the owner's enhancements, ADR 0052–0057, 0084) | Part A (owner's playtest from a day-14 Hamlet town, ADR 0101): the bots' Village pace, the Village within 3 weeks, a reason to return each day, no blocker, profit versus cash explained from the screens, build health. Part B (before Launch): fresh players explain profit versus cash |
| 3 | Township | E15–E16, plus F12.5–F12.7, US-103 and F10.3 (ADR 0107) | Part A (the owner's 4 weeks from a town just past the Village, ADR 0107 §11): the bots reach the Township in 9–11 weeks using credit, the owner within 4 weeks of the saved town, a reason to return each day, no blocker, public versus personal money explained from the screens, build health, no exploits (ADR 0016's rule and Phase 3's checks). Part B (before Launch): fresh players explain public versus personal money |
| 3.5 | Ad hoc (before Phase 4, ADR 0172) | E21 | The owner's review of each sprint; no gate. **Closed 2026-12-06 (ADR 0222)** |
| 4 | Town and City, in two halves (ADR 0226) | 4A Town: E17–E18's Town stories, F12.8, F10.4 and Phase 3's promises in E09, E11–E16, E20, E21. 4B City (ADR 0341): F17.1, F12.9, F10.5, F18.3, F18.5 and City stories in E02, E09, E11, E15, E17, E18, E20 and E21 | **4A, the Town gate:** part A (the owner's 4 weeks from a town at about day 228, ADR 0226 §15): the bots reach the Town at about day 260 (ADR 0269), the owner reaches it and sees its first election, a reason to return each day, no blocker, approval, a bond's cost and pollution explained from the screens, build health with memory in budget, no exploits (ADR 0016's rule on 200 seeds to year 12 and 4A's checks). Part B (before Launch): fresh players explain an election's result and a bond's cost. **4B (ADR 0341 §13, 0342):** 2,500 people at 60 fps and 72 h away in under 2 s on the iPhone 13; the bots reach the City at about day 400; the 20% rule at the City's day and no exploits on 1,000 seeds; the owner's 4 weeks |
| 5 | Polish | E19 | Owner's call |

## Epics

| Epic | Title | Phase | Goal | Features | Points |
| --- | --- | --- | --- | --- | --- |
| E00 | Delivery foundations | 0 | Everything needed before Phase 1 coding: build and CI, the Phase 1 specs, the economy model, the Unity project, the performance spike and the art style check. | [F00.1](features/F00.1-repository-build-and-ci.md), [F00.2](features/F00.2-phase-1-feature-specs.md), [F00.3](features/F00.3-economy-model.md), [F00.4](features/F00.4-unity-project-and-bootstrap.md), [F00.5](features/F00.5-performance-spike.md), [F00.6](features/F00.6-art-style-check.md) | 63 |
| E01 | Time and world | 1 | The real-time clock, calendar, scheduler, weather, forecast, away rules and developer time travel (spec 001). | [F01.1](features/F01.1-sim-foundations.md), [F01.2](features/F01.2-calendar-and-scheduler.md), [F01.3](features/F01.3-weather-and-forecast.md), [F01.4](features/F01.4-live-and-away-time.md), [F01.5](features/F01.5-developer-time-travel-sim.md) | 35 |
| E02 | Land and farming | 1; 4B | Land and soil, crops with seasonal sowing windows, the yield formula, inputs, pests, the kitchen garden and fruit trees. | [F02.1](features/F02.1-land-and-soil.md), [F02.2](features/F02.2-crops-and-yield.md), [F02.3](features/F02.3-fruit-trees.md), [F02.4](features/F02.4-village-map.md), [F02.5](features/F02.5-crop-ladder.md) (Phase 2) | 85 |
| E03 | Founder household | 1 | The founder as the first worker: labour, diet, rest, health and day labour (ADR 0010). | [F03.1](features/F03.1-founder-labour-and-routine.md) | 11 |
| E04 | Market and storage | 1 | Tradeable goods, the hourly market, the regional trader, the mandi trip, buying inputs, the hut store and spoilage. | [F04.1](features/F04.1-goods-market-and-regional-trader.md), [F04.2](features/F04.2-hut-store-and-spoilage.md), [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) (Phase 2) | 41 |
| E05 | Money and credit | 1 | The ledger with accrual accounting, seasonal P&L, net worth, lenders, credit score and foreclosure. | [F05.1](features/F05.1-ledger-and-seasonal-p-l.md), [F05.2](features/F05.2-credit-and-foreclosure.md) | 23 |
| E06 | People | 1 | Day labourers from neighbouring villages, the first resident hand, season contracts and standing orders (ADR 0022). | [F06.1](features/F06.1-day-labourers.md), [F06.2](features/F06.2-resident-farm-hand.md), [F06.3](features/F06.3-standing-orders.md) | 29 |
| E07 | Saves and platform services | 1 | Safety save points, export and import, local notifications and the local play log. | [F07.1](features/F07.1-save-system.md), [F07.2](features/F07.2-local-notifications.md), [F07.3](features/F07.3-local-play-log.md) | 16 |
| E08 | Presentation | 1 | The code-first Unity layer: map, field interaction, HUD, panels with Why?, localisation groundwork and the developer panel. | [F08.1](features/F08.1-map-and-field-interaction.md), [F08.2](features/F08.2-hud-and-panels.md), [F08.3](features/F08.3-localisation-and-formatting.md), [F08.5](features/F08.5-basic-feedback-sounds.md), [F08.4](features/F08.4-developer-panel-unity.md), [F08.6](features/F08.6-living-weather.md) (Phase 2, pending) | 37 |
| E09 | Onboarding and progression | 1; 4B | The first session, the grandparent's letter chapters across the first week (ADR 0015), and the Hamlet unlock that ends Phase 1. | [F09.1](features/F09.1-first-session.md), [F09.2](features/F09.2-letter-chapters.md), [F09.3](features/F09.3-hamlet-unlock.md), [F09.4](features/F09.4-era-unlocks-village-to-city.md) | 41 |
| E10 | Playtests and tuning | 1–4 | Release candidate, testers, play logs, tuning, and the Phase 1, 2, 3 and Town exit gates. | [F10.1](features/F10.1-playtest-and-tuning.md), [F10.2](features/F10.2-phase-2-playtest-and-gate.md) (Phase 2), [F10.3](features/F10.3-phase-3-playtest-and-gate.md) (Phase 3), [F10.4](features/F10.4-town-playtest-and-gate.md) (Phase 4A), [F10.5](features/F10.5-city-playtest-and-gate.md) (Phase 4B) | 50 |
| E11 | Citizens and households | 2; 4A; 4B | Citizens with skills, traits and life stages; households, needs and happiness; births, migration and family trees; full hiring. | [F11.1](features/F11.1-citizens-and-life-clock.md), [F11.2](features/F11.2-households-needs-and-happiness.md), [F11.3](features/F11.3-population-flows-and-family-trees.md), [F11.4](features/F11.4-full-hiring-and-hr.md) | 106 |
| E12 | Businesses | 2–3; 4A; 4B | Founding, running and failing businesses with their own books; production chains; services and customer choice; rivals. | [F12.1](features/F12.1-business-founding-and-books.md), [F12.2](features/F12.2-production-chains.md), [F12.3](features/F12.3-services-and-customer-choice.md), [F12.4](features/F12.4-rivals-and-competition.md), [F12.5](features/F12.5-invoices-and-payment-terms.md), [F12.6](features/F12.6-managers-valuation-and-exit.md), [F12.7](features/F12.7-township-businesses.md) (Phase 3), [F12.8](features/F12.8-town-businesses.md) (Phase 4A), [F12.9](features/F12.9-city-businesses.md) (Phase 4B) | 158 |
| E13 | Farm expansion | 2; 4A | Livestock, the irrigation and equipment ladders, whole-acre orchards and the granary. | [F13.1](features/F13.1-livestock.md), [F13.2](features/F13.2-irrigation-and-equipment.md), [F13.3](features/F13.3-orchards-and-granary.md) | 95 |
| E14 | Education and learning layer | 2; 4A | The founder-funded school, literacy, the Codex, advisors, the full financial statements and the personal finance hub. | [F14.1](features/F14.1-school-and-literacy.md), [F14.2](features/F14.2-codex-and-advisors.md), [F14.4](features/F14.4-personal-finance-hub-and-milestones.md), [F14.3](features/F14.3-financial-statements.md) | 71 |
| E15 | Town government | 3; 4A; 4B | The treasury, budget, taxes, policies, zoning, land value, utilities, construction, roads, map expansion, civic services, petitions and building upgrades. | [F15.1](features/F15.1-treasury-and-budget.md), [F15.2](features/F15.2-taxes-and-policies.md), [F15.3](features/F15.3-zoning-and-land-value.md), [F15.4](features/F15.4-utilities-and-construction.md), [F15.5](features/F15.5-roads-highway-and-hills.md), [F15.6](features/F15.6-civic-services-and-coverage.md), [F15.7](features/F15.7-petitions-reputation-crime-and-inequality.md), [F15.8](features/F15.8-building-upgrades-and-overlays.md) | 227 |
| E16 | Events and history | 3; 4A | The event engine, insurance, forward contracts, the Chronicle and the Town Almanac. | [F16.1](features/F16.1-event-engine.md), [F16.2](features/F16.2-insurance-and-forward-contracts.md), [F16.3](features/F16.3-chronicle-and-almanac.md), [F16.4](features/F16.4-citizen-stories.md) | 34 |
| E17 | Town and city scale | 4 | Transport and logistics, industry and pollution (4A); a City of about 2,500 real people (4B, ADRs 0341 and 0342). | [F17.1](features/F17.1-cohort-simulation.md) (4B), [F17.2](features/F17.2-transport-and-logistics.md), [F17.3](features/F17.3-industry-and-pollution.md) | 35 |
| E18 | Wealth and politics | 4 | Town bonds, elections you can lose (ADR 0227), public debt, tenders and scandal (4A); shares, the City's title and season contracts with other cities (4B, ADR 0341). | [F18.1](features/F18.1-investments.md), [F18.2](features/F18.2-elections-and-council-mood.md), [F18.3](features/F18.3-town-identity-and-districts.md) (4B), [F18.4](features/F18.4-public-debt-and-conflicts-of-interest.md), [F18.5](features/F18.5-trade-with-other-cities.md) (4B) | 48 |
| E19 | Polish and release readiness | 5 | Accessibility, the Blender art pipeline, scenarios and difficulty modes; store readiness if the owner decides. | [F19.1](features/F19.1-hindi-localisation.md), [F19.2](features/F19.2-accessibility.md), [F19.3](features/F19.3-art-pipeline.md), [F19.6](features/F19.6-audio-and-music.md), [F19.4](features/F19.4-scenarios-and-difficulty.md), [F19.5](features/F19.5-store-readiness-deferred.md) | 49 |
| E20 | Balancing and quality | 0–5 | The headless balancer, bots and health checks that gate every phase (ADR 0016). | [F20.1](features/F20.1-balancer-and-health-checks.md) | 43 |
| E21 | Ad hoc UX | 3.5; 4A | The owner's UX requests before Phase 4 (ADR 0172): UI fixes, a businesses hub, supply between businesses, two towns, a graphics redesign and the UI restyle; names, the founder's home, the loader and people indoors. | [F21.1](features/F21.1-ui-fixes-and-businesses-hub.md), [F21.2](features/F21.2-supply-between-businesses.md), [F21.3](features/F21.3-two-towns.md), [F21.4](features/F21.4-graphics-redesign.md), [F21.5](features/F21.5-names-home-loader.md), [F21.6](features/F21.6-founders-family.md) | 168 |

## Features

| Feature | Title | Epic | Phase | Spec | Status | Stories | Points |
| --- | --- | --- | --- | --- | --- | --- | --- |
| [F00.1](features/F00.1-repository-build-and-ci.md) | Repository, build and CI | E00 | 0 | ADR 0018, 0020, 0026 | Done | US-001–US-004 | 7 |
| [F00.2](features/F00.2-phase-1-feature-specs.md) | Phase 1 feature specs | E00 | 0 | GDD, ADR 0019 | Done | US-005–US-012 | 24 |
| [F00.3](features/F00.3-economy-model.md) | Economy model | E00 | 0 | GDD Balancing, ADR 0008, 0016 | Done | US-013–US-016 | 14 |
| [F00.4](features/F00.4-unity-project-and-bootstrap.md) | Unity project and bootstrap | E00 | 0 | ADR 0017, 0018, 0026 | Done | US-017–US-020 | 7 |
| [F00.5](features/F00.5-performance-spike.md) | Performance spike | E00 | 0 | GDD performance budget, ADR 0026 | Done | US-021–US-023 | 9 |
| [F00.6](features/F00.6-art-style-check.md) | Art style check | E00 | 0 | ADR 0007, 0017 | Done | US-024–US-024 | 2 |
| [F01.1](features/F01.1-sim-foundations.md) | Sim foundations | E01 | 1 | Spec 001 §3.1 | Done | US-025–US-028 | 9 |
| [F01.2](features/F01.2-calendar-and-scheduler.md) | Calendar and scheduler | E01 | 1 | Spec 001 §3.2–3.3 | Done | US-029–US-031 | 10 |
| [F01.3](features/F01.3-weather-and-forecast.md) | Weather and forecast | E01 | 1 | Spec 001 §3.5–3.6 | Done | US-032–US-033, US-184 | 10 |
| [F01.4](features/F01.4-live-and-away-time.md) | Live and away time | E01 | 1 | Spec 001 §3.4, §3.7 | Done | US-034–US-035 | 4 |
| [F01.5](features/F01.5-developer-time-travel-sim.md) | Developer time travel (sim) | E01 | 1 | Spec 001 §3.8 | Done | US-036–US-037 | 2 |
| [F02.1](features/F02.1-land-and-soil.md) | Land and soil | E02 | 1 | [Spec 002](../specs/002-land-and-soil.md) | Done | US-038–US-041 | 10 |
| [F02.2](features/F02.2-crops-and-yield.md) | Crops and yield | E02 | 1 | [Spec 003](../specs/003-crops-trees-and-founder-labour.md) (approved) | Done | US-042–US-046, US-177 | 20 |
| [F02.3](features/F02.3-fruit-trees.md) | Fruit trees | E02 | 1 | [Spec 003](../specs/003-crops-trees-and-founder-labour.md) (approved) | Done | US-047–US-049 | 7 |
| [F02.4](features/F02.4-village-map.md) | The village map | E02 | 2 | [Spec 010](../specs/010-map-village-and-edge.md) (approved) | Done | US-188–US-191 | 18 |
| [F02.5](features/F02.5-crop-ladder.md) | The crop ladder | E02 | 2; 4B | [Spec 020](../specs/020-crop-ladder.md) (approved); 4B: [spec 050](../specs/050-cotton-and-the-textile-mill.md) | Done | US-224–US-232; US-352 (Phase 4B, ADR 0341) | 27 + 3 |
| [F03.1](features/F03.1-founder-labour-and-routine.md) | Founder labour and routine | E03 | 1 | [Spec 003](../specs/003-crops-trees-and-founder-labour.md) (approved) | Done | US-050–US-053 | 11 |
| [F04.1](features/F04.1-goods-market-and-regional-trader.md) | Goods market and regional trader | E04 | 1 | [Spec 004](../specs/004-goods-market-and-storage.md) (approved); US-252 ADR 0107 §14 | Done; US-252 Phase 3 (S20) | US-181, US-054, US-055, US-056, US-178, US-179, US-180, US-252 | 20 |
| [F04.2](features/F04.2-hut-store-and-spoilage.md) | Hut store and spoilage | E04 | 1 | [Spec 004](../specs/004-goods-market-and-storage.md) (approved) | Done | US-057–US-058 | 4 |
| [F04.3](features/F04.3-trader-truck-and-supermarket-orders.md) | The trader's truck and supermarket orders | E04 | 2 | [Spec 011](../specs/011-trader-truck-and-supermarket-orders.md) (approved) | Done | US-192–US-195 | 17 |
| [F05.1](features/F05.1-ledger-and-seasonal-p-l.md) | Ledger and seasonal P&L | E05 | 1 | [Spec 005](../specs/005-ledger-and-credit.md) | Done | US-059–US-062 | 14 |
| [F05.2](features/F05.2-credit-and-foreclosure.md) | Credit and foreclosure | E05 | 1 | [Spec 005](../specs/005-ledger-and-credit.md) | Done | US-063–US-065 | 9 |
| [F06.1](features/F06.1-day-labourers.md) | Day labourers | E06 | 1 | [Spec 006](../specs/006-people.md) (approved) | Done | US-066–US-067 | 5 |
| [F06.2](features/F06.2-resident-farm-hand.md) | Resident farm hand | E06 | 1 | [Spec 006](../specs/006-people.md) (approved) | Done | US-068–US-070 | 9 |
| [F06.3](features/F06.3-standing-orders.md) | Standing orders | E06 | 1 | [Spec 006](../specs/006-people.md) (approved); US-241 ADR 0107 §10 | Done; US-241 Phase 3 (S20) | US-071, US-072, US-186, US-198, US-241 | 15 |
| [F07.1](features/F07.1-save-system.md) | Save system | E07 | 1 | [Spec 007](../specs/007-saves-notifications-and-play-log.md) (approved) | Done | US-073–US-075 | 11 |
| [F07.2](features/F07.2-local-notifications.md) | Local notifications | E07 | 1 | [Spec 007](../specs/007-saves-notifications-and-play-log.md) (approved) | Done | US-076–US-076 | 3 |
| [F07.3](features/F07.3-local-play-log.md) | Local play log | E07 | 1 | [Spec 007](../specs/007-saves-notifications-and-play-log.md) (approved) | Done | US-077–US-077 | 2 |
| [F08.1](features/F08.1-map-and-field-interaction.md) | Map and field interaction | E08 | 1 | Spec 008 (approved) | Done | US-078–US-079 | 8 |
| [F08.2](features/F08.2-hud-and-panels.md) | HUD and panels | E08 | 1 | Spec 008 (approved) | Done | US-080–US-084, US-182 | 21 |
| [F08.3](features/F08.3-localisation-and-formatting.md) | Localisation and formatting | E08 | 1 | Spec 008 (approved) | Done | US-085–US-086 | 4 |
| [F08.5](features/F08.5-basic-feedback-sounds.md) | Basic feedback sounds | E08 | 1 | Spec 008 (approved), ADR 0007 | Done | US-087 | 2 |
| [F08.4](features/F08.4-developer-panel-unity.md) | Developer panel (Unity) | E08 | 1 | Spec 001 §3.8, ADR 0023 | Done | US-088–US-088 | 2 |
| [F09.1](features/F09.1-first-session.md) | First session | E09 | 1 | Spec 009 (approved) | Done | US-089–US-090 | 7 |
| [F09.2](features/F09.2-letter-chapters.md) | Letter chapters | E09 | 1 | Spec 009 (approved) | Done | US-091–US-092 | 6 |
| [F09.3](features/F09.3-hamlet-unlock.md) | Hamlet unlock | E09 | 1 | Spec 009 (approved), GDD eras | Done | US-093–US-094 | 5 |
| [F10.1](features/F10.1-playtest-and-tuning.md) | Playtest and tuning | E10 | 1 | GDD Phase 1 gate, ADR 0047 | Done (Sprint 9; US-185 before Launch) | US-095–US-097, US-185 | 12 |
| [F10.2](features/F10.2-phase-2-playtest-and-gate.md) | Phase 2 playtest and gate | E10 | 2 | GDD Phase 2 gate, ADR 0101, ADR 0106 | Sprints 18–19 (closed 2026-11-13; A2–A5 in parallel) | US-237–US-239 | 9 |
| [F10.3](features/F10.3-phase-3-playtest-and-gate.md) | Phase 3 playtest and gate | E10 | 3 | GDD Phase 3 gate, ADR 0107 §11, ADR 0171 | Closed 2026-11-24 (ADR 0171; A2–A5 in parallel) | US-249–US-251 | 9 |
| [F20.1](features/F20.1-balancer-and-health-checks.md) | Balancer and health checks | E20 | 0–5; 4A; 4B | GDD Balancing, ADR 0016, 0045, 0107 §11–§12; 4B: ADR 0341 §13 | In progress (US-098 done; the rest in Phase 3, ADR 0107); 4B to do | US-098, US-099, US-100, US-101, US-248; US-298, US-300, US-331 (Phase 4A, ADR 0226); US-358 (Phase 4B, ADR 0341) | 22 + 13 + 8 |
| [F09.4](features/F09.4-era-unlocks-village-to-city.md) | Era unlocks: Village to City | E09 | 2–4 | Village: spec 018 (ADR 0077); Township: spec 023 (ADR 0116); Town: spec 036 (ADR 0226); City: spec 049 (approved) | US-102, US-103, US-104 done; US-338 to do (S55) | US-102, US-103, US-104, US-338 | 23 |
| [F11.1](features/F11.1-citizens-and-life-clock.md) | Citizens and life clock | E11 | 2; 4B | Spec 014 (approved, ADR 0063); 4B: spec 048 | Done (US-347 in Sprint 53) | US-105, US-106, US-208, US-212; US-347 (Phase 4B, ADR 0341) | 18 + 5 |
| [F11.2](features/F11.2-households-needs-and-happiness.md) | Households, needs and happiness | E11 | 2 | Spec 014 (approved, ADR 0063); US-240 ADR 0107 §8 | Done; US-240 Phase 3 (S20) | US-107, US-108, US-209, US-210, US-217, US-240 | 27 |
| [F11.3](features/F11.3-population-flows-and-family-trees.md) | Population flows and family trees | E11 | 2; 4B | Spec 014 (approved, ADR 0063); 4B: spec 047 | Done (US-344 in Sprint 53) | US-109–US-111, US-211; US-344 (Phase 4B, ADR 0341) | 19 + 5 |
| [F11.4](features/F11.4-full-hiring-and-hr.md) | Full hiring and HR | E11 | 2; 4A | Spec 015 (approved, ADR 0069) | Done; US-258, US-259 Phase 3 (S25–S26) | US-112, US-113, US-114, US-219, US-258, US-259 (US-335 cut to the backlog, ADR 0308) | 32 |
| [F12.1](features/F12.1-business-founding-and-books.md) | Business founding and books | E12 | 2 | Spec 016 (approved, ADR 0068) | Done | US-115–US-117 | 16 |
| [F12.2](features/F12.2-production-chains.md) | Production chains | E12 | 2 | Spec 016 (approved, ADR 0068) | Done | US-118, US-119, US-216 | 11 |
| [F12.3](features/F12.3-services-and-customer-choice.md) | Services and customer choice | E12 | 2 | Spec 017 (approved, ADR 0074) | Done; US-260 Phase 3 (S26) | US-120, US-121, US-260 | 16 |
| [F12.4](features/F12.4-rivals-and-competition.md) | Rivals and competition | E12 | 2 | Spec 017 (approved, ADR 0074) | Done | US-122–US-122 | 5 |
| [F12.5](features/F12.5-invoices-and-payment-terms.md) | Invoices and payment terms | E12 | 3 | Spec 028 (to write, ADR 0107) | Backlog | US-123 | 5 |
| [F12.6](features/F12.6-managers-valuation-and-exit.md) | Managers, valuation and exit | E12 | 3; 4A | Spec 028 (built in Sprint 25); 4A: spec 043 | Phase 3 done; US-321 to do | US-124, US-125, US-247; US-321 (Phase 4A, ADR 0226) | 18 + 5 |
| [F12.7](features/F12.7-township-businesses.md) | Township businesses | E12 | 3 | Specs 025 and 028 (025 built in Sprint 23; ADR 0107 §7) | In progress | US-243, US-244, US-245, US-246 | 18 |
| [F13.1](features/F13.1-livestock.md) | Livestock | E13 | 2; 4A | Spec 012 (approved, ADR 0060) | Done; US-254, US-255 Phase 3 (S23) | US-126, US-199, US-200, US-201, US-202, US-203, US-204, US-205, US-213, US-234, US-254, US-255; US-320 (Phase 4A, ADR 0226) | 49 + 5 |
| [F13.2](features/F13.2-irrigation-and-equipment.md) | Irrigation and equipment | E13 | 2; 4A | Spec 013 (approved, ADR 0075) | Done; US-256, US-257 Phase 3 (S23) | US-127, US-128, US-256, US-257; US-326 (US-333 cut to the backlog, ADR 0308) | 22 + 5 |
| [F13.3](features/F13.3-orchards-and-granary.md) | Orchards and granary | E13 | 2 | Spec 013 (approved, ADR 0075); US-242 spec 025 (ADR 0107 §9) | Done; US-242 Phase 3 (S23) | US-129, US-130, US-242 | 14 |
| [F14.1](features/F14.1-school-and-literacy.md) | School and literacy | E14 | 2; 4A | Spec 018 (ADR 0077, 0095) | Done (Sprint 17) | US-131–US-132; US-322 (Phase 4A, ADR 0226) | 13 + 5 |
| [F14.2](features/F14.2-codex-and-advisors.md) | Codex and advisors | E14 | 2 | Spec 018 (ADR 0077, 0095) | Done (Sprint 17) | US-133–US-134 | 13 |
| [F14.4](features/F14.4-personal-finance-hub-and-milestones.md) | Personal finance hub and milestones | E14 | 2 | Spec 019 (ADR 0078, 0083, 0101) | Done (Sprint 18) | US-135, US-136, US-221, US-235, US-236 | 30 |
| [F14.3](features/F14.3-financial-statements.md) | Financial statements | E14 | 2 | Spec 019 (ADR 0078, 0101) | Done (Sprint 18) | US-137 | 10 |
| [F15.1](features/F15.1-treasury-and-budget.md) | Treasury and budget | E15 | 3 | Spec 021 (to write, ADR 0107) | Backlog | US-138, US-139 | 13 |
| [F15.2](features/F15.2-taxes-and-policies.md) | Taxes and policies | E15 | 3; 4A | Spec 022 (built in Sprint 21); 4A: spec 040 | Phase 3 done; US-308 to do | US-140, US-141; US-308 (Phase 4A, ADR 0226) | 13 + 3 |
| [F15.3](features/F15.3-zoning-and-land-value.md) | Zoning and land value | E15 | 3; 4A | Spec 024 (built in Sprint 22); 4A: specs 036, 037, 043 | Phase 3 done; 4A to do | US-142, US-143, US-261; US-302, US-324, US-325 (US-334 cut to the backlog, ADR 0308; Phase 4A; spec 037 re-pointed US-325, ADR 0232 US-302) | 16 + 28 |
| [F15.4](features/F15.4-utilities-and-construction.md) | Utilities and construction | E15 | 3; 4A; 4B | Spec 025 (built in Sprint 23, ADR 0125); 4B: spec 049 | Done (Sprint 23); 4B to do | US-144, US-145; US-315, US-330 (Phase 4A, ADR 0226); US-341, US-342 (specs 045 and 046, ADRs 0337 and 0338); US-350, US-362 (Phase 4B, ADR 0341) | 16 + 8 + 10 + 5 + 3 |
| [F15.5](features/F15.5-roads-highway-and-hills.md) | Roads, highway and hills | E15 | 3; 4A | Specs 023 and 025 (US-253 built in Sprint 23; US-147 in Sprint 24) | In progress | US-146, US-147, US-253; US-301, US-306, US-309 (Phase 4A, ADR 0226) | 15 + 16 |
| [F15.6](features/F15.6-civic-services-and-coverage.md) | Civic services and coverage | E15 | 3; 4A; 4B | Specs 023 and 026 (built in Sprints 22 and 24); 4A: specs 036, 043; 4B: specs 047, 049 | Phase 3 done; 4A done; 4B to do | US-148, US-149; US-313, US-314 (Phase 4A, ADR 0226); US-346, US-348, US-349 (Phase 4B, ADR 0341) | 11 + 10 + 21 |
| [F15.7](features/F15.7-petitions-reputation-crime-and-inequality.md) | Petitions, reputation, crime and inequality | E15 | 3 | Spec 026 (to write, ADR 0107) | Backlog | US-150, US-151 | 8 |
| [F15.8](features/F15.8-building-upgrades-and-overlays.md) | Building upgrades and overlays | E15 | 3; 4A; 4B | Spec 024 (built in Sprint 23); 4A: spec 037; 4B: spec 047 | Phase 3 done; 4A done; 4B to do | US-152, US-153; US-303, US-323 (Phase 4A, ADR 0226; spec 037 re-pointed US-303); US-345 (Phase 4B, ADR 0341) | 10 + 16 + 8 |
| [F16.1](features/F16.1-event-engine.md) | Event engine | E16 | 3; 4A | Spec 027 (built in Sprint 24); 4A: spec 043 | Phase 3 done; US-318 to do | US-154; US-318 (Phase 4A, ADR 0226) | 8 + 5 |
| [F16.2](features/F16.2-insurance-and-forward-contracts.md) | Insurance and forward contracts | E16 | 3 | Spec 027 (to write, ADR 0107) | Backlog | US-155, US-156 | 8 |
| [F16.3](features/F16.3-chronicle-and-almanac.md) | Chronicle and Almanac | E16 | 3 | Spec 029 (written, ADR 0165) | Backlog | US-157, US-158 | 8 |
| [F16.4](features/F16.4-citizen-stories.md) | Citizen stories | E16 | 3 | Spec 029 (written, ADR 0165) | Backlog | US-159 | 5 |
| [F17.1](features/F17.1-cohort-simulation.md) | City scale: every person real | E17 | 4B | [Spec 047](../specs/047-growing-to-a-city.md) | Done (Sprint 53) | US-343 (US-160 withdrawn, ADR 0341) | 5 |
| [F17.2](features/F17.2-transport-and-logistics.md) | Transport and logistics | E17 | 4A; 4B | [Spec 039](../specs/039-roads-and-transport.md) (approved); 4B: spec 053 | 4A done; US-328 built | US-161, US-307; US-328 (Phase 4B, ADR 0341) | 12 + 5 |
| [F17.3](features/F17.3-industry-and-pollution.md) | Industry and pollution | E17 | 4A | Spec 042 (to write, ADR 0226) | Backlog | US-162, US-312 | 13 |
| [F18.1](features/F18.1-investments.md) | Investments | E18 | 4A (bonds), 4B (shares) | Spec 040 (ADR 0226); 4B: spec 053 (approved) | 4A done; 4B to do | US-163; US-357 (Phase 4B, ADR 0341) | 3 + 5 |
| [F18.2](features/F18.2-elections-and-council-mood.md) | Elections and council mood | E18 | 4A | Spec 041 (approved 2026-12-11) | Backlog | US-164, US-310, US-311 | 19 |
| [F18.3](features/F18.3-town-identity-and-districts.md) | The City's title | E18 | 4B | Spec 053 (to write, ADR 0341) | To do (S58) | US-165 | 3 |
| [F18.4](features/F18.4-public-debt-and-conflicts-of-interest.md) | Public debt and conflicts of interest | E18 | 4A | Specs 040, 041 (approved 2026-12-11) | Backlog | US-166, US-167 | 13 |
| [F18.5](features/F18.5-trade-with-other-cities.md) | Trade with other cities | E18 | 4B | Spec 052 (approved) | To do (S57) | US-168 | 5 |
| [F12.8](features/F12.8-town-businesses.md) | Town businesses | E12 | 4A | [Spec 038](../specs/038-township-employers.md) (approved); 043 (to write) | Backlog | US-304, US-305, US-316, US-317, US-319, US-329 | 38 |
| [F12.9](features/F12.9-city-businesses.md) | City businesses | E12 | 4B | Specs 050, 051, 052 (approved) | US-353, US-354 done (S56); US-355, US-356 to do (S57) | US-353, US-354, US-355, US-356 | 26 |
| [F10.4](features/F10.4-town-playtest-and-gate.md) | Town playtest and gate | E10 | 4A | ADR 0226 §15 | Backlog | US-332, US-336, US-337 | 9 |
| [F10.5](features/F10.5-city-playtest-and-gate.md) | City playtest and gate | E10 | 4B | ADR 0341 §13 | To do (S58, then beside Phase 5) | US-359, US-360, US-361 | 11 |
| [F19.1](features/F19.1-hindi-localisation.md) | Hindi localisation | E19 | 5 | Dropped (English only, ADR 0194) | Dropped | US-169–US-169 | 5 |
| [F19.2](features/F19.2-accessibility.md) | Accessibility | E19 | 5 | To write at the start of Phase 5 | Backlog | US-170–US-170 | 5 |
| [F19.3](features/F19.3-art-pipeline.md) | Art pipeline | E19 | 5 | ADR 0039 (Phase 1 sprites); the rest at the start of Phase 5 | In progress | US-171–US-172, US-183 | 18 |
| [F19.6](features/F19.6-audio-and-music.md) | Audio and music | E19 | 5 | To write at the start of Phase 5 | Backlog | US-173–US-173 | 5 |
| [F19.4](features/F19.4-scenarios-and-difficulty.md) | Scenarios and difficulty | E19 | 5 | To write at the start of Phase 5 | Backlog | US-174–US-175 | 8 |
| [F19.5](features/F19.5-store-readiness-deferred.md) | Store readiness (deferred) | E19 | 5 | To write at the start of Phase 5 | Backlog | US-176–US-176 | 8 |
| [F21.1](features/F21.1-ui-fixes-and-businesses-hub.md) | UI fixes and the businesses hub | E21 | 3.5 | Spec 030 | Done | US-265–US-267 | 11 |
| [F21.2](features/F21.2-supply-between-businesses.md) | Supply between your businesses | E21 | 3.5 | Spec 030 | Done | US-268–US-269 | 10 |
| [F21.3](features/F21.3-two-towns.md) | Two towns | E21 | 3.5 | Spec 031 | Done | US-270, US-272 | 8 |
| [F21.4](features/F21.4-graphics-redesign.md) | Graphics redesign | E21 | 3.5; 4A; 4B | Specs 032, 033 | US-340 done (S52, ADR 0340); the rest done (backlog open, ADR 0222) | US-271, US-273–US-286 (US-287 dropped, ADR 0204); US-299, US-327 (Phase 4A, ADR 0226); US-340 (Phase 4B, ADR 0319) | 77 + 8 + 3 |
| [F21.5](features/F21.5-names-home-loader.md) | Names, the founder's home, the loader and people indoors | E21 | 3.5 | Spec 034 | Done | US-288–US-291 | 26 |
| [F21.6](features/F21.6-founders-family.md) | The founder's family | E21 | 3.5; 4B | Spec 035; 4B: spec 049 | Done; 4B to do | US-292–US-295; US-351 (Phase 4B, ADR 0341) | 22 + 3 |

## Conventions (ADR 0025)

- **IDs:** epics `E00`, features `F01.2`, stories `US-001` (numbered across the project), tasks `US-001.T1`.
- **Points:** 1, 2, 3, 5, 8 (relative size). **Priority:** MoSCoW.
- **Status values:** To do · In progress · Done · Carried over. Feature status: Backlog · Ready · In progress · Done.
- **Definition of Ready:** spec approved, dependencies done, acceptance criteria mapped to named tests.
- **Definition of Done:** code written, acceptance tests pass, CI green, feature file and `STATUS.md` updated (GDD if changed), pushed; visible changes confirmed by the owner on the iPhone 13.
