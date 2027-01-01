# 0386. Empty roads at night

- **Date:** 2026-12-31
- **Status:** Accepted (the owner, 2026-12-31: no vehicles moving after 8 PM until 6 AM; on a festival's evening a little more traffic by the town's population, slowing from 9 PM and none after 10 PM)
- **Related:** ADR 0382 (moving traffic, amended: point 3), 0381 (traffic police, home from 19:00), 0147 (festivals); US-370

## Context

ADR 0382 kept an eighth of the day's traffic on the roads all night. The owner wants a quiet night.

## Decision

| Time | An ordinary day | A festival's day |
| --- | --- | --- |
| 20:00 to 6:00 | empty | empty until 6:00 |
| 6:00 to 7:00 | half | half |
| 7:00 to 17:00 | all of it | all of it |
| 17:00 to 19:00 | all of it | more: a tenth more in a village, half as much again at 2,000 people |
| 19:00 to 20:00 | thins out to nothing | as from 17:00, to 21:00 |
| 21:00 to 22:00 | empty | thins out to nothing |
| 22:00 on | empty | empty, as the festival's crowd has gone home |

1. **Nobody comes and everybody leaves.** At the hour no vehicle comes into view, buses stop turning round and drive on, and whoever is parked before the mall, the IT firm or the export house drives home. The last are gone within a minute.
2. **Opened at night, the roads are empty at once.**
3. **The trader's truck** still waits by the road until midnight, or until it is full. If it goes at night it is simply gone; nobody sees it drive.
4. Rain and storms thin the traffic as before.

## Consequences

- A picture only, as before: no state, no number, no save change. A road's page keeps its word (busy, jammed), which is the day's.
- The night's map draws less.
