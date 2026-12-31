# 0380. More watchman's posts, where the player chooses, and police outposts

- **Date:** 2026-12-30
- **Status:** Accepted (the owner, 2026-12-30: option A; Preview 97, made from the finished game, approved 2026-12-31)
- **Related:** spec 023 §3.7, spec 026 §3.2 and §3.5, spec 043 §3.1, spec 046 §3.1 (amended); ADR 0270 and 0312 (amended), 0334 (one hall, one playground: unchanged); US-365

## Context

The watchman's post watches 1,000 m and there was only one, on its plot in the village. As the town spread, the homes past it had no watch, and the families asked for a watchman the player could not give.

In a Township one post reaches 102 of the 182 acres where homes can stand. In a Town the police station (1,500 m) reaches 163 of 330. In the 1,250-person test town the post misses 81 of 296 homes.

## Options

- **A. More posts, beside any road the player chooses.** Each costs what the first did.
- **B. A second plot at a fixed place.** Simple, but the place would be right for some towns only.
- **C. A longer reach.** One post would watch the whole map, as the hall does (ADR 0334), and crime would no longer have a place.

## Decision

**A.**

1. **Where.** Beside any open acre of the town's six named roads, on the verge: it takes no land. Not where the highway's truck terminal stands.
2. **How many.** Four in all, the first with them (`township.json` `civic.watchman.posts`).
3. **When.** Once the first post stands, or once the police station is open.
4. **Cost.** The first one's: bricks, cement, timber and masons from the town's money, 48 h of building, then its upkeep and its watchman's wage from Safety every season. The same rules hold: not on poll day, not from opposition.
5. **What it does.** A home within 1,000 m of any staffed post is watched. The posts share the town: `min(1, 300 × staffed posts ÷ people served)`. A second post in reach of the same home adds capacity, not a second effect.
6. **Pay.** One Safety line pays all the wages and one all the upkeep. When the wages can't all be paid the first post is paid first. A watchman unpaid at two closes running leaves, each on their own count.
7. **Big repair.** One repair for all the posts together, at 10% of what they all cost.
8. **Taking one down.** A further post can be taken down. Its watchman and its upkeep go, its place in the four is free, and nothing of its cost comes back: what is left of it is written off in the town's books.
9. **Police outposts.** Once the police station opens the watchmen go home. Every post that stands, the first with them, carries the station's protection to the homes within its own 1,000 m, for its upkeep only. The station's 800 people stay as they are: an outpost gives reach, not capacity. New outposts can be built the same way.
10. **On screen (Preview 97).** Each post's page lists the town's posts, how many homes are watched now, and *Another watchman's post* with *Choose a place*. While choosing, the map moves out, the places are lit and the homes the post would newly reach are blue; the bar gives the count. The place offered first reaches the most unwatched homes. A petition for a watchman says how many of the asking families the best place would reach, and its button starts the choosing. The bell says when a new post waits for its job to be posted.

## Consequences

- Reach over the acres where homes can stand, each post at its best place:

| Posts | Township (182 acres) | Town (330 acres) | Town with the police station |
| --- | --- | --- | --- |
| 1 | 102 | 103 | 185 |
| 2 | 167 | 226 | 295 |
| 3 | 180 | 281 | 295 |
| 4 | 182 | 309 | 310 |

- The first post's upkeep goes on after the police station opens (it stopped before): 1,500 a season at first-year prices, for 22 more acres watched.
- Two new commands (`BuildWatchPost`, `TakeDownWatchPost`) and a list of posts in the Township's state, within save schema 48, hashed once a further post was built. Older towns load as they were.
- Four small pictures (0.7 computed MB): the cabin and its building site, for a road along the map's rows and one along its columns.
- The bots build no further posts.
