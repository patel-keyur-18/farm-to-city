# ADR 0269: the Town's pace target is about day 260

Date: 2026-12-22. Status: accepted (owner). Supersedes the Town pace of ADR 0226 §4 (day 150–180 using credit, about 30 weeks saving). The playtest town is saved at about day 228, since the bot reaches the Town at about 246 (ADR 0309, US-332).

## Context

With the gate of ADRs 0265 to 0267, `GateTests.TownGate` measures the Town at a median of day 265 (competent) and 262 (saver) over 12 seeds. Every run reaches it.

## Options

- A: keep 35 jobs and move the target to about day 260.
- B: 25 jobs: about day 240, still far from 150–180.
- C: cheaper big employers: unmeasured, and changes approved business balance.

## Decision

A, for the competent bot and the saver alike. The check allows a median of day 230 to 290.

## Consequences

- About 9 months of play to the Town, about 5 of them after the Township. The bots play well; an average player is likely slower.
- ADR 0226 §4's City at day 250–300 can no longer follow. It is set again when the City half (4B) is planned.
- The Town playtest (ADR 0226 A2: a town a few weeks before the Town, then 4 weeks of play, reaching the Town and its first election) starts at about day 245, not 140. From day 140 the Town would be out of reach.
- GDD, specs 036 and 037, F09.4, F10.4, F20.1, sprints.md and `GateTests.TownGate` updated. 200 seeds at Sprint 46's end.
