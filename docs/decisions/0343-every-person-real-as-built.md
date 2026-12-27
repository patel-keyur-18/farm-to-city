# 0343. US-343 as built: every person real, at speed

- **Date:** 2026-12-27
- **Status:** Accepted (Preview 75 approved by the owner; the story waits for the owner's review)
- **Related:** ADR 0341 §3 and 0342 (the City's size), 0132 (the last speed work), 0133 and 0315 (pages); spec 047 §3.6

## Context

ADR 0341 kept every person real, against a simulation whose cost grew with the square of the people: 72 hours away took 1.2 s at 2,350 people and 5.2 s at 5,000 (the Mac). Two pages were worse: *Hire labourers* 4.9 s and the Town page 3.1 s at 5,000 people.

## The simulation

No rule changed: six 300-day bot towns, three large towns and the golden replays end in the same state to the bit.

1. **People, homes and buildings are found by halving a list in id order**, not by walking it. The lists always were in id order (ids only rise); `SpeedTests.ListsInIdOrder` holds that for every old save.
2. **The family tree is pruned in one pass** at a close, not by comparing everyone with everyone.
3. **The population is counted when somebody comes or goes.** `CitizensState.Depart` is the one way to stop living here.
4. **A free home, a town's bills and a shop's share** are each asked once for the whole walk, not once for each flat, family or good. The builders' houses are left out of your house tax before it is worked out.
5. **A small farm does less for nothing.** The 20 ms guards of ADR 0132 were brushing their limit on the Mac, on `main` too (20 to 30 ms while it was busy). Three causes, each work whose answer was thrown away: the fields were listed every hour to see which machine works them, on a farm with no machine; every vegetable's share of the town's basket was worked out for a town with nobody in it; prices were multiplied by exactly 1 the long way (`Fixed` now returns the other number, `SpeedTests.TimesOne`). Measured minutes apart on the same busy Mac: 17 to 19 ms now against 28 on `main` for two hands, 18 to 20 against 24 for the market. What is left is the price of 37 goods an hour; the budget stays 20 ms. An optimised build takes 2 ms.

| 72 hours away (the Mac) | Before | Now |
| --- | --- | --- |
| 2,352 people | 1,190 ms | about 100 ms |
| 5,002 people | 5,172 ms | about 200 ms |

`SpeedTests.FiveThousand` holds 2 s at 5,000 people, twice the largest City, and that twice the people cost less than three times the time. It fails on the old code.

## The pages (the owner's choices, Preview 75)

- **The Town page:** 20 families (least happy first), *Show 20 more*, five lines of the season's news with *Show all*, and *Find a family*.
- **Find a family:** by the start of anyone's name, the head's first, at most 20; a row found by another member says who ("Kavita lives here"). Coming back from a family keeps the text.
- **Hire labourers:** at most ten rows (1 to 6, 8, 10, 15, 20), ending at the number that gives the fields all the care they can use (the care cap, 1.1), marked *Enough for all your fields*. One row when they need nobody.
- `LargeTownViewTests.PagesOpenQuickly` holds 0.1 s a page at 2,500 people.

## Consequences

- Left as they are: a season close takes 100 to 200 ms in one go, one short hitch every four days, as in a smaller town before.
- Not measured on the phone: the next device build (Sprint 54) reads a 2,500-person town there.
- Any new walk over the whole town for each person in it fails the speed guard: profile first, then ask once.
