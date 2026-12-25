# 0312. The watchman, playground and water tower reach far enough to answer their petitions

- Date: 2026-12-24
- Status: Accepted (owner). Amends spec 023 §3.6, spec 025 AC-2 and ADR 0125's "one water reach (the tower's 400 m)"
- Related: ADR 0311

## Context

Their plots are fixed, and their reaches left most homes outside: in the Town bot's town the watchman covered 7 of 15 homes, the playground 3 and the water tower 1. A player could pay for the building and still get the same petition.

## Options

- A: longer reaches, so each building can answer its petition.
- B: leave them; the Promise sheet warns, and the election is still won with the community hall.

## Decision

A. Watchman's post 700 to 1,000 m, playground 600 to 1,000 m, water tower 400 to 1,500 m. Content only. Held by `GateTests.PetitionsCanBeMet`: from the bot's towns, the homes outside each building's reach are fewer than it takes to raise the petition, in at least 9 towns in 10 (ADR 0313).

## Consequences

More homes gain what these buildings give (safety, leisure, clean water and the land value that follows), so the pace and election checks were run again. The tower's reach also halves fire damage over that wider area (spec 027) and spreads the water part of land value, which feeds your share of a work's benefit (the conflict score); ADR 0130 §5's 400 m is amended too.
