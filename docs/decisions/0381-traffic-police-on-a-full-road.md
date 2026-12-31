# 0381. Traffic police: quick help on a full road

- **Date:** 2026-12-31
- **Status:** Accepted (the owner, 2026-12-30: "quick help on a full road"; Preview 98 approved with its rules, 2026-12-31)
- **Related:** spec 053 §3.5 (amended), spec 021 §3 (one more line in the Safety budget); ADR 0369 (traffic), 0270 and 0272 (the police station), 0364 (what waits for you); US-366

## Context

A busy or jammed road had two answers: let your buses serve it (half its people come off it), or make it an avenue (twice the room, for good). An avenue costs 15,000 an acre and takes days, and it needs a paved road in good condition first. Nothing helped at once.

The owner asked for traffic police from the station.

## Options

- **A. Quick help on a full road.** Constables stand on one road, and it takes more people for as long as the town pays them. Cheap and fast; the avenue stays the lasting answer, and nothing else about traffic changes.
- **B. A lasting need.** Busy roads would cost something too (accidents, slower loads), and even an avenue would need police. They would matter more, but every City would get a new cost and a new worry, and its balance would have to be measured again.

## Decision

**A.**

1. **When.** From the City, once the police station is open.
2. **Where.** On a named road that is laid and busy or jammed. Two roads at a time at most (`roads.json` `traffic.police.roads`). Not where the road would still jam with them there: the page says what would help instead.
3. **What they do.** The road takes a quarter more people (`room` 0.25): busy from 50 and jammed from 75 people an acre, in place of 40 and 60. On an avenue 100 and 150.
4. **From when.** 6:00 on the next morning. A jam they make enough room for ends at that moment, not at the season's close.
5. **What they cost.** 6,000 coins a season a road at first-year prices, from the town's Safety budget, paid at the close for the days they worked. They are the station's constables, so nobody is hired.
6. **Not paid.** If the close can't pay them in full they go back to the station, and the bell says so.
7. **Stopping.** At once, with a hold. The days they worked are still paid. The road's word is read again at the close, so it may jam again then.
8. **A rival in the chair** decides it, as every spending of the town.
9. **On screen (Preview 98).** A row on the road's page with *Post them* or *Stop*; a card for each; the roads they are on, on the police station's page; a constable in white at the crossing on the map by day, signalling, who goes in for the night, rain and heat as everybody does. A tap on them opens the road.

## Consequences

- The village lane (8 acres) at 64 people an acre: jammed without them, busy with them, with room for 120 more people.
- It costs less at first and more in the end: the lane's avenue costs the town 36,000, which is six seasons of traffic police.
- In a test town of 1,293 people one road costs 14,968 coins a season at that year's prices, about 4% of the 3,42,362 the town takes in, and the town still ends the season with money over.
- Two commands (`PostTrafficPolice`, `StopTrafficPolice`), one event, one treasury line (`trafficPolice`), four fields on a road's state within save schema 48, hashed once used.
- Four small pictures (0.3 computed MB): the constable standing and signalling, and a portrait.
- The bots post no traffic police.
