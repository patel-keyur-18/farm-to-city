# 0353. One device build at the end of a phase

- **Date:** 2026-12-28
- **Status:** Accepted (the owner's word)
- **Amends:** ADR 0025 (at most one device build a sprint) and ADR 0341's plan (builds in Sprints 54 and 56)

## Decision

The phone is tested once, at the end of the phase, as Phase 4A did in Sprint 51. A sprint in between makes no build unless the owner asks for one. So Phase 4B's Development build and phone checks are Sprint 58's (US-359), then its Release build.

## Consequences

- Sprints 54 and 56 make no build. Each sprint still ends with the Editor check, the independent review, CI, and the balance run when a rule or a number changed.
- What only the phone can show is added, sprint by sprint, to one list: `docs/test-checklists/s58-phase-4b-dev-build.md`. Sprint 54's rows are the first.
- **The risk:** a town of 2,500 people is not measured on the phone until Sprint 58 (spec 047 §3.6). The speed guard on CI and the Mac (72 hours away in under 2 seconds at 5,000 people) and `RenderStats` in the Editor watch it meanwhile; growth over 10% is still reported with its story.
