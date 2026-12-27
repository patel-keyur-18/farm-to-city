# 0336. A petition ends when the work is done, and warns before it lapses

- Date: 2026-12-27
- Status: Accepted (owner's request). Amends spec 026 §3.2 and ADR 0146
- Related: ADR 0311, ADR 0321, ADR 0334

## Context

The bell showed a petition only until it was answered. After a promise nothing was said: not when the work was finished, not before the promise fell due, not when it was broken (approval −8, the first line of the report card at a poll). A finished work also counted only at the promise's close, up to 4 seasons later, so a true "completed" message could not be given.

## Decision

- **Done when the work is done.** For the seven topics that something built or staffed answers (clinic, school, hall, watchman, playground, water, road), a petition ends the hour fewer families than it takes to raise it still have the need: *Kept* (+6) if promised, *Done* (+4) if not. Rents and work move from day to day, so the close still judges them. The topic then stays quiet as long as if the coming close had ended it, so nothing is gained by finishing early and being asked again sooner.
- **A warning** at the start of each of a season's last two days, for a promise its close would break and for a petition left unanswered to its last close: a short message and a phone note. The bell shows such a promise all through its last season, with the time left, what missing it costs, "and you lose votes" from the Town, and a button to the plot.
- **How it ended** (answered, kept, broken, unanswered): a short message, a row on the away card's first page (never under "and N more", like a festival), a phone note, and a line in the bell for a day.
- Under a rival chair none of this shows: they answer petitions, and approval doesn't move by them.

## Consequences

- No save change: everything is read from the petition's own state and the clock.
- Approval can move between closes, as it already did for a decline.
- `PetitionTests`, `TownLifeViewTests.Bell_Due_Kept_Broken`, `AwayCardShowsPetitions`.
