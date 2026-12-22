# ADR 0275: Sprint 46 independent review

Date: 2026-12-22. Status: accepted (the plant fallback by the owner; the rest are fixes to what was approved).

## Context

An independent review (Opus, high effort, read-only) checked Sprint 46 (US-313, US-104, US-314, US-315) against its plan, specs and ADRs before the pull request.

## Findings and decisions

1. **Blocker: older saves kept their old ground.** The new station and plant plots stayed ordinary acres in a town saved before the sprint. A load now takes each place tile's terrain and parcel from the map (schema 3 and later). Test: `MigrationTests.OlderSave_TakesTheMapsGround`.
2. **ADR 0273's backup could never work**, because the plant and the old step stopped at the same funding. **Decision (owner):** a plant works while the Utilities department's condition is at least 75% (`plantMinCondition`), the tower and drains down to 50%. Spec 042 §3.5 amended.
3. **The Town gate was checked only at a close or by some events**, so a job filled and lost between closes never counted. It is now also checked every hour while the Township waits for the Town. Test: `TownGateTests.JobsLatchBetweenCloses`.
4. **Plants and stations were missed by older rules:** fire water and crop-fire cover, the land-use water check, the watchman petition, the drains note, the Safety note, the crime and water overlays, the crime and river *Why?*s. All corrected.
5. **The station sheets** lacked the grant, borrow and top-up rows the other works have, and *Show the reach*; added. The budget's Infrastructure rows point at the plant once it is the next step.
6. **Docs:** test names, stale plant and Mayor text, the GDD's ladders and safety, status and sprint files brought in line; weak tests strengthened (gate unlock, surplus reset, canal yield).

7. **Spec 036 §3.7's jobs *Why?* was not built** (noted in ADR 0268). Built after Preview 44 (owner): jobs by kind, who is still looking, and each crewed business of the current era you don't own with its smallest to biggest crew; the same pop-up on *Becoming a Town* and the Town sheet.
8. **The 200-seed balance pass found one stuck run** (seed 174 of the competent Town bot: 8 of 35 jobs for good). The bot let a shop take the plot it had bought for industry, then never bought another because its second plot had no water. A bot fault, not a game one (a player can buy another plot or build the water tower). The bot now keeps its industrial plots for industry and doesn't count a dry one once the borewell is used. Measured again on 200 seeds: every run reaches the Town, median day 260 (the saver 261).
9. **The 200-seed checks ran out of memory** (173 threads, 18 GB on an 8 GB Mac): the parallel runs had no limit. `Runs.Each` now runs one town a core for every gate check.

## Measured

`GateTests.Services` on 200 seeds: both stations and both plants built in every run, no department unpaid, the treasury never below zero; happiness 82 with them and 78 without (medians), the river 85 to 95 with the plants and 25 to 35 without.

## Consequences

No save schema change. A town that underfunds Utilities loses the plant first and keeps water from a tower that stands.
