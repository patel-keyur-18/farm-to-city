# 0357. US-338 the City unlock as built

- **Date:** 2026-12-28
- **Status:** Accepted with the story (the owner approved Preview 82 before the code)
- **Related:** ADR 0341 (§1 the gate), 0342 (at most about 2,500 people), 0268 (the Town's gate, the pattern this follows), 0227 and 0251 (the rival chair), 0352, 0355 and 0356 (the three buildings); spec 049 §3.6 to §3.8

## As built

1. **Four goals:** 1,500 residents counted as the Town's (`town.json` `cityGate`), the college open, the hospital open, the solar park open and working. Checked every hour from the Town, each kept once met (`TownshipState.CityMet`, in save schema 44), in any order, whoever holds the chair. The `city` era unlocks once and is the last.
2. **Nothing is torn down and no tax, rent, grant or price changes.** What opens with the City is read from the content, so each of its four businesses joins the list when it is built. Until then the list says only that the city goes on growing, to about 2,500 people.
3. **On screen** (Preview 82): *Becoming a City*, each goal with what the town has, a *See* button to where you act on it and a green Done after; the banner; Dadi's letter; the Codex card *A City*; a Chronicle line; *Your City* in place of the goals; "A City" on the Town page and in *Your towns*. The people row says how many live in the old village, because the Town page counts only yours. A park that stands but isn't paid says *Built, but not working*.
4. **The rival's plan** ends with the solar park, the hospital and the college: one a game year from the treasury's cash, or at once if you pay the share.

## Measured

| | Result |
| --- | --- |
| The City, a developing mayor (8 seeds) | median day 392, 369 to 410: in every town the same day as its 1,500th resident, the three buildings stand before |
| The treasury | never below zero |

## Open

- The solar park and the hospital need the grid, and the hospital clean water. Under a rival only he may order those, and they are not in his plan, so a town without them waits for the next poll or a motion. Spec 049 §3.8 says a lost election never blocks the City. Put to the owner.
