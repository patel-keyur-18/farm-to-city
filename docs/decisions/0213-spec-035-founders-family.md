# 0213. Spec 035: the founder's family

- **Date:** 2026-12-05
- **Status:** Proposed (ten gaps closed with the owner one per message, 2026-12-05); accepted when the owner approves spec 035
- **Amends:** ADR 0003 (the founder marries; his children are citizens; still no succession)
- **Related:** ADR 0010, 0063, 0070, 0077, 0097, 0120, 0188, 0207 (option B), 0208, 0210, 0211
- **Spec:** 035

## Context

ADR 0207 chose option B for the founder's family: the founder marries once, his wife is ageless with him, and his children are real citizens who age, go to school and work. He never dies, and there is no succession. Spec 034 gave each step of the founder's home a *family room* (4 / 6 / 8 / 12) for this spec to read. ADR 0003 kept the founder outside the citizen model, and spec 014's citizens, births and marriages (ADR 0063, 0070) are the model the family joins.

## Decision

1. **G1. The founder's wedding:** from the Hamlet, Dadi's letter adds a page, "A match for you", followed by a card on which the player names the bride. **Not yet** pays nothing. A *Find a match* row opens the card at any time, and the page and card come back a game year (4 seasons) after each Not yet until he marries. An older town already in the Hamlet gets them at its load.
2. **G2. Weddings cost 30,000 × the price index:** the founder's and each grown child's. A wedding is paid only on **Hold the wedding**, into account 5295 *Weddings*, outside farm profit. With too little cash it is locked, with no loan or overdraft. There is no dowry.
3. **G3. The wife:** ageless. On her card the player picks **Our fields** (the default: 4 h a day at the founder's nutrition, 2 h while her youngest is under a life-year) or **Home only** (no hours). The day-labour share is the founder's hours only.
4. **G4. Living costs:** the plan's cost × the OECD-modified scale (the founder 1, each other adult at home 0.5, each child 0.3) × the index. The scale is set at each season close, and the food allowance follows it.
5. **G5. Births:** a *We'd like a child* switch, on from the wedding. With the switch on, a child comes with 0.35 a season, at least 2 seasons apart, at most 3 children, only while the home has family room (the founder counted).
6. **G6. Counting:** the family counts in the population, literacy and the employment rate. It never counts in the era gates' households, town happiness, rent, leases, moving out, the town's food basket, the hiring board or the labourer draw. The pace stays as measured.
7. **G7. Grown children's work:** **Our fields** (the default: 8 h × nutrition × health, no wage) or **Work outside** (spec 014's outside rate, into 4100). Hiring family for a wage is backlog, because it would open a business-tax loophole.
8. **G8. Grown children's weddings:** a match at 0.25 a season from 22 to 30, asked by a card. A son's bride joins the household (the wedding is locked with no room at home); a daughter marries into her husband's village and stays in the tree. Grandchildren follow spec 014's rule within the home's room. It is a joint family under one roof.
9. **G9. Names:** the player names the wife and each of his own children (a card at the birth, which waits on the return if the child was born while away). The names follow spec 034's rules, are free and have no rename. Sons' wives and grandchildren are named by the draw.
10. **G10. Looks:** the wife gets a look of her own (`wife`: 12 map pictures and a portrait, Preview 49 before rendering). Everyone else in the family uses the existing art.
11. **Plan:** Sprint 37, 22 points: US-292 the wedding and the wife (6), US-293 children (5), US-294 grown children (5), US-295 the family on screen with the wife's look (6). Save schema 28. Previews 47 to 49 before UI or art code.

## Consequences

- Save schema 28: every new field is hashed only once used, so the goldens don't move.
- The pace bots never marry, so the Village and Township pace is unchanged. The archetype bots marry and want children, and ADR 0016's 20% rule is re-measured.
- New balance and exploit checks: a family is a cost for its first 18 seasons, then a worker; a big family working outside is no money loop.
- The GDD's founder text names the family.
