# 0311. An average player can win the election; the screens now say how

- Date: 2026-12-24
- Status: Accepted (owner, Preview 60)
- Related: ADR 0226 §15 A7, ADR 0250, spec 026 §3.2, spec 041

## Context

US-331 measured the first election with the real Town bot instead of the stand-in. It lost 7 of 8: the bot answered no petition, and the old check had passed only because its stand-in promised everything just before the poll, before any promise fell due. Promising without delivering is far worse (approval near 0). The screens never said that petitions move the vote, and the approval *Why?* named happiness only, with "70 is neutral" where the game uses 65.

## What wins

Measured on 24 towns: building the community hall from the treasury and hiring its caretaker, then declining the rest, lost 0; the same hall with the rest never answered lost 0 (shares 58 to 100). No rule change is needed.

## Decision

Words only. Each waiting petition says what leaving it unanswered costs. The Promise sheet says how many of the asking families a hall, watchman's post, playground or water tower would reach from its plot (green when a promise could be kept, orange when not). The approval and election *Why?* name petitions, and the neutral happiness is read from content. The Town bot does the same (`GateTests.TownBotElections`).

## Flagged

The watchman's post, playground and water tower reach too few homes to answer their petitions in the bot's town (7, 3 and 1 of 15). Put to the owner as its own question.
