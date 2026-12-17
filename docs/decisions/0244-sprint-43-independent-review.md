# 0244. Sprint 43 independent review

- Status: Accepted (the fixes); three questions open with the owner
- Date: 2026-12-16
- Deciders: Claude (Opus 5.5 reviewer, read-only); the owner for the open questions
- Related: specs 028, 039, 040, ADRs 0236, 0240 to 0243

## Context

The owner's rule of 2026-11-18: an independent agent reviews the whole sprint against its plan before the pull request.

## Found and fixed

No blocker.

- **Trucks:** every small load of yours took a whole leg, so a family house's bricks cost your businesses about 1,000 coins together. A day's loads now share legs.
- **Read-only screens:** asking your truck for a price rolled its day counter, so opening a screen changed the game's state.
- **A crash:** the land value *Why?* of an acre near a bus road had no text.
- **Buses** could be given a road that was never built.
- **The kirana** never took your flour mill's atta (spec 028 §3.10); the village now gets it only after your shops.
- **Cards:** a hand who lapsed left a raise card no one could answer ("A former worker").
- **The kitchen** could eat grain promised under a forward contract.
- **The day-ahead warning** counted grants the district takes back for its advance.
- **A bus** made shops off the map as near as your own.
- **Smaller:** the *Your Town* card listed only the bus company; an event button overflowed; a debt could read "0 seasons left".
- **Tests:** a situation holding the sprint's screens for the every-number-has-a-*Why?* and read-only checks (it found the two faults above), and tests for each fix, the rating's boundaries, the ceiling taking effect next season, free staples and worn roads.
- **Save fixtures:** a current-schema fixture was pinned before it was written; all are now written first.

## Left to the owner

- **Decided (owner, 2026-12-17, A):** an unanswered supplier strike hires a second supplier for a mill (1,000 coins, no extra price) instead of paying 30% more, which stopped a mill set to buy only while it pays. To be built after the full test run.
- Worker benefits are charged and counted for the head of a crewed business only.
- The sheets borrow a work's whole cost; spec 040 §3.1 allows any amount up to it, as Preview 28 did not show.

## Noted, not changed

Haulage beyond the overdraft goes unpaid while the goods move; a closing kiln's yard pays none; every resident near a served road, infants included, rides once a day (spec 039 §3.6 as written); a whole group of households counts as near a bus road by its centre.
