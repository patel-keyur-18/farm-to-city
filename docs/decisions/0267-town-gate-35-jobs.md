# ADR 0267: the Town asks for 35 jobs, a count and not a share

Date: 2026-12-22. Status: accepted (owner). Supersedes ADR 0265's 20% (its rule that jobs count only once the population goal is met stands).

## Context

The owner found 20% too low. A share grows harder the longer a player takes: about 125 adults seek work at 350 residents (about day 180) and over 200
at 470 (about day 220), so 30% would be 38 jobs on day 180 and over 60 forty days later.

## Options

- A: a count, 35 town jobs (about 28% at 350 residents), never moving.
- B: keep a share, 25% (31 jobs at 350 residents, about 55 by day 220).

## Decision

A.

## Measured (12 seeds, competent and saver bots, `GateTests.TownGate`)

- Every run reaches the Town. Median Town day about 263 (competent) and 261 (saver); 25 jobs would be about 240, 30 about 258.
- The other goals come earlier: the school about day 105, 350 residents about day 185, the surplus about day 105.
- Opening the estate at the Township did not shorten it (median about 262), so the delay is money, not land.
- The pace target of ADR 0226 §4 (day 150–180) was not met; moved to about day 260 (ADR 0269).

## Consequences

- `town.json` `gate.jobs` is an int (35). The row reads "22 of 35 jobs". The election report card stays in percentages (35 / 20).
- GDD, specs 036 and 038 and F09.4 updated. No save change.
