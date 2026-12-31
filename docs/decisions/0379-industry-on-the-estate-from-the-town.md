# 0379. From the Town, new industry goes on the industrial estate only

- **Date:** 2026-12-30
- **Status:** Accepted (the owner, 2026-12-30: option A, then Preview 96 with its rules)
- **Related:** spec 036 §3.2, §3.4, §3.5 (amended); ADR 0226 (*Jobs in town*), 0232 (the estate opens at the Town), 0267 (35 jobs); US-364

## Context

The owner could not tell which businesses the estate's plots are for: the estate's page listed six plots and nothing else, the list of businesses never said where each goes, and an industrial business could also stand on any land of yours changed to industrial use.

Six kinds are industrial: the brick kiln, the rice and oil mill, the construction firm, the truck company, the food processing plant and the textile mill. The estate has six plots, four of them of 2 acres.

The estate opens at the Town (about day 260). The kiln comes with the Village, and the mill, the firm and the truck company with the Township (about day 125). The Town asks for 35 of your people in jobs (ADR 0267), and the mill and the firm give many of them.

## Options

- **A. The estate only, once it opens.** Before the Town industry stands on your own industrial land, as before.
- **B. The estate only, always.** It opens at the Township, and the kiln waits for it. The map's ring would open earlier and the pace to the Town would have to be measured again.

## Decision

**A.**

1. From the Town a new industrial business is founded on a plot of the estate only: not on farmland, nor on land of yours already of industrial use.
2. From the Town no land of yours can be changed to industrial use.
3. What stands elsewhere stays, works and can be made larger where it is.
4. Land of industrial use with nothing on it can be changed to homes, shops or farmland for free, as before. An empty acre beside a mill on the same land stays industrial, and can be farmed.
5. A branch needs a plot of its own too.
6. **On screen:** the estate's page starts with what can open there. From the Township the list of businesses is grouped by the land each needs. Each business's page starts with *Where it goes*. Choosing the place lights the estate's plots only. *Change use* says where industry goes instead.

## Consequences

- The six kinds and six plots leave room for one of each. A branch takes another kind's place, unless some of yours stand outside the estate from before.
- The balance bots lease a plot of the estate for industry from the Town (`CityOwnerBot.Plot`).
- No new saved field. Save schema 48 (ADR 0378) already makes an older town its own replay base.
