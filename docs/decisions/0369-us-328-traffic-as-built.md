# 0369. US-328 traffic and avenues as built

- **Date:** 2026-12-29
- **Status:** Accepted; the owner approved Preview 90 and the build (2026-12-29)
- **Related:** ADR 0341 (§11), 0231 (traffic moved to the City), 0238 (the six roads), 0241 (the bus company), 0240 (haulage), 0364 (what waits for you happens when you next open the game), 0340 (pictures); spec 053 §3.5 and §3.6

## Decided by the owner on Preview 90

1. **The road's page, the avenue's page and the Traffic layer** as previewed: the word, how full the road is, who fills it, then what makes room.
2. **The road crossings are mended.** Where paved roads crossed, the map drew a square of dirt; clean, worn and potholed crossings are now drawn.

## As built

1. **A home belongs to its nearest road** by the way one walks, across and along the acres. Of two as near, the first in `roads.json`. A road whose lane is not laid yet has nobody.
2. **A load counts on each named road it uses, once,** whether your truck or a hired lorry takes it. The page and the close use the loads of the season just closed.
3. **The word is read at the close, a step at most.** The page shows today's fullness beside it, and says what this season's end will do when the two differ. A worse step waits while you are away and lands before the away card is made; a better one doesn't wait.
4. **A jam costs what the spec says and nothing more:** a quarter more for your loads, a quarter fewer bus trips. The trader's price, travellers and the land beside the road stay as they are.
5. **An avenue is a job on the road, not a new kind of road:** 4 days for the district's yes, then the masons; no materials and no tender. The road stays open, and keeps its condition, wear and renewal.
6. **When it opens, a jam or a busy road it has room for is over at once,** not a season later: you paid for the room.
7. **A dirt road is paved first and a worn one repaired first.** The page says which, and why the avenue can't be asked for yet.
8. **Told by** a message, the bell for a day and the away card. The council hall lists each road's word.
9. **Save schema 46** holds each road's step, a step that waits, the loads of two seasons and the avenue; `schema46-city.ftc` was written again.

## Measured

- The City bot answers a busy road by its page's first step (pave, repair, avenue). On 4 seeds, run to day 600 with about 2,470 people: no road jammed in any season, 2 or 3 avenues a town. With its busy roads left as dirt, 2 of the same 4 towns had a jam for 8 seasons. The check is in `CityGateTests.CityGrowth`. On 200 seeds: no road jammed at the end in any town, 40 towns with a jam at some time, 2.6 avenues a town.
- Pictures: 11 new (avenue tiles, worn and potholed, three crossings), about 11 computed MB; **Phase 4B has used about 91 of its 240 MB**.
- Rendering: 1,495 draw calls with the whole town in view; no reading grew over 10%.
