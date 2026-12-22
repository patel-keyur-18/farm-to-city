# ADR 0266: the Town gate asks for 350 residents

Date: 2026-12-22. Status: accepted (owner). Amends ADR 0226 §4 and §5 and spec 036 §3.8.

## Context

The gate asked for 500 residents and the Town is meant at about day 150–180 (the Township arrives about day 100). Measured in bot runs: 500 residents
came on day 222–350, some runs had not reached it by day 350, and growth stopped at about 87 households (about 500 people), so the gate sat at the
town's ceiling. In the one run traced, 350 residents came about day 180 and 400 about day 195.

## Options

- A: 350 residents.
- B: keep 500 and move the target to about day 270. Some towns may never get there.
- C: keep 500 and have builders grow faster (changes spec 024, not measured).

## Decision

A. Confirm on 200 seeds before the sprint ends.

## Consequences

- `town.json` `gate.population` 350. The GDD's Township range is 80–350 people and the Town's 350–3,000.
- The jobs goal (ADR 0265) asks about 28 jobs at this size.
- GDD, specs 036 and 037 and F09.4 updated. No save change.
