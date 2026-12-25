# 0313. Sprint 50 balance pass and independent review

- Date: 2026-12-24
- Status: Proposed (for the owner's review of the pull request); the archetype decision Accepted (owner)
- Related: ADR 0226 §15 A1 and A7, ADRs 0308 to 0312

## The 20% rule: judged at year 8, year 12 a known gap (owner)

ADR 0226 A7 asks for ADR 0016's rule on 200 seeds to game year 12. It had never been run that far. At year 8 it passes (best to worst net worth 1.179, happiness 1.066); at year 12 it is 1.299 on this branch and, to the coin, on `main`. The agri-hub bot owns 18 parcels whose value doubles from about 37 lakh to 76 lakh between those years, while the education bot owns 4 and holds 34 lakh idle.

- A: keep the rule at year 8, record year 12, tune it with the City half's own gate (1,000 seeds, about year 19).
- B: slow land value now, moving every measured figure before the Town playtest.

**Decision: A.** This amends A7 for 4A. The sprint's balance run uses the default 32 seasons.

## Favouring yourself: loses at least as many polls, not more (owner)

A7 asks that a favour-myself chair lose more elections than a fair one. On the Town bot neither lost any (0 of 19 polls each). The favouring bot put its own land into the plan and tendered 16 works to its own firm, reached a conflict score of 55 and ended 0.5% richer; no scandal came in four runs, and a careful town wins by a wide margin.

- A: restate the check as "loses at least as many, and ends at most 20% richer".
- B: make scandals bite harder (from a score of 20, or 15 points), a rule change before the playtest.

**Decision: A.** This amends A7 and spec 041 AC-13. Held by `GateTests.TownBotFavourMyself`.

## What you pay the town yourself is never its regular income (owner)

The review found that the betterment charge (ADR 0310) counted as town income, so taking a field out of the plan and widening it again could buy the Town's surplus goal. The same held, before this sprint, for your own land-use fee: change a field to homes, back to farmland, and again.

- A: file your own fee and charge like a gift; builders' fees stay income.
- B: leave the fee: it costs real money and buys only that one goal.

**Decision: A** (the charge was already moved as a review fix). Both post to the gifts account, so no new account or save change; the labels read "gifts and charges from you". Amends spec 036 §3.3 and ADR 0234's treatment of your own fee.

## The 200-seed run

- **A town with every tax at 0** came out 0.02 of 100 happier at the median than a taxed one (77.94 against 77.92; `main` passed). The test now allows half a point: the two are level.
- **The river** read foul after the sewage plant in some towns because a flood stops the plant for two days and the river recovers only 10 points a close. The test now allows those two days and two closes, after the build or a flood; past that it never may.
- **Bot foreclosures:** 4 of 200 Town-bot towns (disaster bills and floods; one on day 25). The game allows it, so the new test's limit is 1 town in 20; the playtest town has none.
- **One unpaid bill** (1 of 200): a town that lost a later poll, whose rival chair added three policies it could not pay. The stations check leaves out a rival's bills.
- **Zero-time coverage** depended on luck at 200 seeds; the first sequence now walks all 44 commands, and the kit towns draw the same commands however many bot towns run.

## Petitions a building can't answer (owner)

On 200 seeds, 17 towns (the first report, from a cut-off log, said 10) had 5 or 6 families outside the playground's or water tower's reach, where 4 keep the petition going (one town the hall's too).

- A: restate the check as "each building can answer its petition in at least 9 towns in 10" (91.5% today).
- B: widen again (playground 1,200 m, tower 1,800 m), moving balance, unmeasured.

**Decision: A.** This amends ADR 0312's check. The Promise sheet warns a player before promising, and the election is won with the hall.

## Flagged, not changed

- **Road upkeep:** skipping is dearer for the trucks, buses and a paved town, but not for a small mill (ADR 0241); A7's "never dearer to skip" carries that exception.
- **Narrowing the plan over unowned land:** an acre at the land value ceiling could be narrowed, bought and sold for about 6%. No screen offers narrowing land you don't own.
