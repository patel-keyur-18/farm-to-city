# 0329. A manager is judged from the first full season

- Date: 2026-12-26
- Status: Accepted (owner, option A)
- Related: spec 028 §3.2 (amended), ADR 0157
- Found by: the Phase 3 Editor check, B27

## Context

At each close a manager is met or missed against a target for the whole season. One hired on a season's last day answered for all of it, was marked missed, and two misses in a row sour their mood.

## Options

- **A. Judged from the first full season** (recommended).
- B. The target shrunk to the days they had, on those days' profit only.

## Decision

Option A. Hired on a season's first day, a manager is judged at its close, as before. Hired later, that season has no target: the report says they started part-way through, and it is neither met nor missed. The next season is judged on the first season's target (last season's profit less their pay).

## Consequences

- No save change: it is worked out from the day they were hired (`ManagerRules.Judged`).
- A poor manager hired late goes unjudged a little longer.
- The general manager's targets (spec 043 §3.6) are unchanged.
- Tested by `ManagerTests.Judged_From_The_First_Full_Season` and `Phase3FindingsTests.B27_LateManagerNotJudged`.
