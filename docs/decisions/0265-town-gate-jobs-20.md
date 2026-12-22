# ADR 0265: the Town's jobs goal is 20%, counted once the town has its people

Date: 2026-12-22. Status: accepted (owner); the 20% share superseded by ADR 0267 (35 jobs). Its timing rule stands. Amends ADR 0226 §5, ADR 0264 (goals latch) and spec 036 §3.8.

## Context

The gate asked for *Jobs in town* at 85%. Measured with a Town bot (US-104): 1–2% in towns that met every other goal (about 220 adults seeking work).
Before the unlock the employers offer about 59 jobs (rice and oil mill 20, construction firm 20, trucks 5, about 10 shops, a few others), about 27%;
the food plant and bus company open only with the Town. Because a goal once met stays met, a tiny town (5 jobs for 14 adults) could also meet the
goal by chance and keep it.

## Options

- A: 20%, counted only once the population goal is met.
- B: 25%, same timing. Needs both crews at full size and nearly every shop.
- C: keep 35% and latch whenever met. Easy while small, unreachable after.

## Decision

A.

## Consequences

- `town.json` `gate.jobs` 0.20. `TownGateRules.Holds(Jobs)` is false until the population goal is met; once met, jobs latches as any goal.
- The election report card moves with it: `elections.json` `jobsGood` 35 (+5), `jobsBad` 20 (−5); 35% needs the food plant or bus company,
  which open with the Town.
- GDD, specs 036, 038 and 041 and F09.4 updated. No save change.
