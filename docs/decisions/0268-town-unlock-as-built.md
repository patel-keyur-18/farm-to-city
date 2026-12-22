# ADR 0268: US-104 as built, the Town unlock

Date: 2026-12-22. Status: accepted (the owner approved the story, 2026-12-22). Plan check: ADR 0264. Gate numbers: ADRs 0265, 0266, 0267.

## As built

- `TownGateRules` and `TownGateState`: four goals that latch (350 residents, the secondary school, 35 town jobs counted only once the population is met, two surplus closes with every department paid), checked at each close and when a goal changes. `eras.json` `town` carries `townGate`; numbers in `town.json` `gate`. Save schema 37, hashed once used.
- At the unlock: the ring and the estate open (already keyed to the Town), the first poll is set (ADR 0250), the title reads Mayor, the letter *A Town*, the celebration, the Codex card *A town council* and the Chronicle line.
- Screens: *Becoming a Town* on the progress sheet (the jobs row says "counts from 350 people" until then, Preview 41), its *Why?*s, the Council button in the bottom row (owner's change to Preview 40's pill title).
- `TownBot` and its saver (`tools/Tools.Balancer/TownBot.cs`): grows the school, four shops, the construction firm and the rice mill; `GateTests.TownGate`.

## Differences from the plan

- The Council button opens the town's treasury, not the Town sheet.
- The Mayor's *Why?* is on the council hall's "The chair" row.
- Spec 036 §3.7's jobs *Why?* does not list jobs by kind or the people still looking. To be added with the next preview. *Built at the sprint's end (Preview 44, ADR 0275).*
- The gate asks a number of jobs, not a share (ADR 0267).

## Measured

- Town at a median of about day 263 (competent) and 261 (saver), 12 seeds; every run gets there. The target moved from day 150–180 to about day 260 (ADR 0269). 200 seeds at the sprint's end.
- Render statistics: the whole map 1,116 draw calls against 936 at US-313 (+19%, flagged), but 1,100 to 1,182 in the three readings before that, so it follows the town's state.
- `SheetLayoutCheck` 110 sheets at 80, 100 and 125%: 0 problems.
