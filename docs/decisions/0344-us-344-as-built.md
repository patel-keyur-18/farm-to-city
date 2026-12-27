# 0344. US-344 as built: families and building materials grow with the town

- **Date:** 2026-12-27
- **Status:** Accepted (the owner approved Preview 73; the story waits for the owner's review)
- **Related:** ADR 0341 §2 and 0342 (growth, the City's size), 0122 and 0128 (builders), 0129 (materials), 0131 and 0235 (pucca), 0145 (pull); spec 047 §3.1 and §3.2

## Context

A Town grew by the Hamlet's numbers: a family every 18 hours, the district's bricks for one town of any size, two houses raised a season. It would have reached a City in more than two years, and nothing on screen said why it was so slow.

## The rules (spec 047 §3.1, approved)

1. **One factor, read at 6:00 from the Town on:** 1 at 350 residents, 1 more for every 350, at most 5. Families come that many times as often, and the trader sells that many times the bricks, cement, timber and steel. The price doesn't change.
2. **From 2,000 residents fewer families come, at 2,500 none.** Births go on, nobody is sent away, and they come again if the town shrinks.
3. **Builders raise more houses at a close** (2 times the factor) and the count of waiting families grows with it. New plots stay one a season. `buildersUpgradesPerClose` and `parcelsPerSeason` are gone: one number, `zoning.worksPerClose`.
4. **An offer of a house to a hand holds only that house** from the Town. Before, one unanswered offer stopped every family.
5. **Everything before the Town is unchanged to the coin** (the golden replays and the earlier eras' bots).

## The line (Preview 73)

The Town page's first row, from the Township, says what holds growth back now: homes standing empty, homes being built and the good they wait for, no free plot with a road and water, builders at the season's end, too few families, or nothing. *See* opens Building materials, the Land use overlay or Town life. Its *Why?* shows all four things growth needs. Two wordings changed from the preview, both by the house rules: "3.6 times a small town's" (never "×"), and "The next bricks come".

## Measured

| `CityBot`, 8 towns, 600 days | |
| --- | --- |
| The Town | day 254, as before |
| 1,500 people | median day 404 (386 to 412) |
| Most residents | 2,381 to 2,440 |
| Farm acres with a house | 27 to 30% |
| The treasury below zero | never |

A mayor who builds no water works and no lane after the Town stops at about 460 people (454 to 485): every plot with a road and water has a house, 20 families wait, and the treasury holds about a million coins. The first draft of the spec guessed 500. It stays: the line names the reason, and one water tower opens the next plots.

The 200-seed run on the branch is read before the pull request.

## Consequences

- **Save schema 42:** the residents read at 6:00, hashed once read. An older town has none until its next 6:00. US-347 shares the schema.
- `TownshipState.Clone` must copy every new field: a save goes through a copy, and the first build lost the reading there. Five save tests caught it.
- `CityGateTests` (category Balance) runs in the *others* job, since the gates' job already takes three hours.
