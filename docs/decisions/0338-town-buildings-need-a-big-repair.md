# 0338. The town's buildings need a big repair every 5 game years

- Date: 2026-12-27
- Status: Accepted (owner; three questions closed one per message)
- Related: spec 046, ADR 0238 (roads: renewal and wear), ADR 0337 (the bills, built together), ADR 0319 (no new art)

## Context

The owner asked for maintenance of the town's buildings, paid by the treasury every 8 to 10 game years or whatever makes sense. They already paid a small upkeep a season and nothing more; only roads had a renewal.

## Decision

1. **Every 5 game years, 10% of what the building costs the town today (R1).** 17 buildings, from the village school to the embankment; those built with the district at the town's share. Not roads, the highway junction, your own buildings or the families' houses.
2. **Not paid, it wears (R2):** 75%, then 50% of what it gives, a step a season, never lower and never closed. *Repair now* at any time from the town's money or as your gift, in a day. Nothing wears while you are away.
3. **The town pays by itself at the close (R3),** after every department and the debts, from its own account in the books, warned of a season ahead. A repair so never takes a service's money.

A building out of use (standing by, stood down) doesn't age. Older towns' buildings count their age from when they were built; those already due take turns, a season apart, with two seasons' notice. No new pictures.

Rejected: 20% every 10 years (the same money, but the first repair around day 290, twice as big), closing a building until it is repaired, only a growing price, and ordering each repair by hand (a chore with 15 buildings or more).

## Consequences

- About 2,500 a season for a Township with the usual buildings and 9,000 for a Town with every one, against about 10,000 and 25,000 from the bills of ADR 0337: estimates, checked by the balance run.
- Save schema 41, shared with the bills; one Editor check, one balance run and one pull request for both.
