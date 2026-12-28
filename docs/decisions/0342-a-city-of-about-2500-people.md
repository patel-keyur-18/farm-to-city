# 0342. A City of at most about 2,500 people, so that most fields stay

- **Date:** 2026-12-27
- **Status:** Accepted (the owner, 2026-12-27: "I don't want the whole map overcrowded by houses")
- **Supersedes:** ADR 0341 §3 (about 5,000 people)
- **Amends:** ADR 0341 §6 (room), §12 (enlarging), §13 (the exit gate's town); specs 047 and 048
- **Related:** ADR 0226 §3 (density before sprawl, farmland between), US-343

## Context

ADR 0341 took 5,000 because it was far under the GDD's 20,000. How much of the map that covers had not been counted. Counted in test towns, about 8 families to an acre with a house (two storeys):

| People | Families | Acres with a house | Of the 330 farm acres |
| --- | --- | --- | --- |
| 1,102 (played) | 293 | 45 | 13% |
| 2,352 (played) | 764 | 101 | 30% |
| 5,002 (filled by hand) | 1,513 | 195 | 59% |

At 5,000 the map would hold more houses than fields. Speed was not the reason to change: US-343 brought 72 hours away at 5,000 people from 5.2 s to 0.2 s.

## Options

- **A: about 2,500 at most.** The City at 1,500 people (about day 400) and some months of growth after it; about 30% of the farmland, 20 to 25% with some four-storey houses.
- **B: 1,500 at most.** 15 to 20%, but the town stops growing the day it becomes a City.

## Decision

**A.**

1. **The City grows to about 2,500 people**, each one real. The gate stays at 1,500 residents, about day 400.
2. **It slows by itself.** From 2,000 residents fewer and fewer families come from outside, and none at 2,500; the Town page says so. Births and marriages go on, so the number is "about". Nobody is ever sent away.
3. **Fields stay.** Builders raise the houses that stand (flats, then two more floors) before they take a new plot, and only build on land you put in the town plan.
4. **Public buildings need at most two enlargements**, not three.
5. **4B's exit gate** is 2,500 people at 60 fps on the iPhone 13 and 72 hours away in under 2 seconds. The speed guard keeps its 5,000-person town: twice the largest City.

## Consequences

- All enlargements together cost a town about 9.5 lakh (25 before).
- Work: about 1,250 working-age adults at the largest, so the City's businesses employ a larger share.
- Long lists are still too long: about 780 families. The Town page and *Hire labourers* change (US-343.T5).
- ADR 0341's plan, stories and points stand.
