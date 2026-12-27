# 046. Big repairs for the town's buildings

- Status: In review (R1 and R2 closed; R3 open, one at a time with the owner; no code before approval)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Public money (the treasury), Buildings (condition)
- Related ADRs: 0108 (the treasury), 0238 (roads: upkeep, renewal, wear), 0337 (water and electricity bills, built together with this)
- Depends on specs: 021 (the treasury and its close), 023 (civic buildings), 025 (utilities), 039 (§3.2 a road's renewal, the pattern this follows), 042 and 043 (the Town's plants and stations), 045
- Stories: US-342 (big repairs), ad hoc before Sprint 52, in the same branch and balance run as US-341

## 1. Goal

A public building is not paid for once: every few years the town must repair it, and a town that puts it off gets less from it.

## 2. Scope

**In:** a big repair, on a clock of its own, for every building the treasury keeps up.

**Out:** roads (their renewal every 2 game years, spec 039), the highway junction (the district's), your own buildings and the families' houses.

## 3. Rules and formulas

| Rule | Behaviour | Default | Status |
| --- | --- | --- | --- |
| How often (R1) | every `repairSeasons` from the day it is built or last repaired | 20 seasons, 5 game years | closed (owner, 2026-12-27) |
| Cost (R1) | `repairShare` × what the town paid to build it, at today's prices | 0.10 | closed (owner, 2026-12-27) |
| Buildings | community hall, playground, watchman's post, school, clinic, water tower, drains, treatment plant, sewage plant, generator, grid, collection post, recycling yard; and at the town's share police station, fire station, secondary school, embankment | | recommended |
| Who pays | the town treasury at the close, as a line of the building's department, like a road's renewal; seen a season ahead | | recommended |
| Not paid (R2) | at each close a due repair goes unpaid the building drops one step: full strength, then `worn` 75%, then `wornOut` 50%. Never lower, never closed. The step multiplies its strength (what it gives, and what it bills, spec 045) | 0.75, 0.50 | closed (owner, 2026-12-27) |
| Repair now (R2) | from the building's page at any time: the repair's price, from the town or as your gift; 24 h, then full strength and a new clock | 24 h | closed (owner, 2026-12-27) |
| While you are away (R2) | no building drops a step: a missed one waits for your return, as a road's does (spec 039 §3.2) | | closed (owner, 2026-12-27) |
| Warning (R2) | in the bell from the season before a repair is due | | closed (owner, 2026-12-27) |
| How it is paid | | | R3, open |

*Why 5 years and 10%:* the same money overall as 20% every 10 years, but a hall built around day 130 has its first repair around day 210, not day 290, and the bill is half as big when it lands. A Township with the grid, hall and playground pays 34,000 every 5 years, about 1,700 a season of an income of about 100,000.
