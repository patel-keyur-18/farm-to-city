# 0339. A Treasury button on the map from the Township

- Date: 2026-12-27
- Status: Accepted (owner, Preview 71, option A). Amends ADR 0268's Council button
- Related: ADR 0174 (the Businesses button), ADR 0320 (the treasury's first page)

## Context

The owner asked for the town's treasury as a round button on the map. From the Town one already stood left of Businesses, called *Council*, and opened the treasury; a Township had to go through the council hall or the Town sheet.

## Options

- A: that button from the Township on, called *Treasury*, the name of the page it opens.
- B: a new one above Overlays. At 125% text it runs into the population card and Overlays, and it would move, or stand twice, at the Town.

## Decision

A. It shows once the town has a treasury. The number on it counts the petitions waiting for an answer (and, from the Town, a budget change waiting for a hostile council's vote); it opens on *Town life* when a petition waits, on *Budget* when a vote does, else on *This season*.

## Consequences

- One word and one condition; nothing moves for a town that already had it.
- `MayorViewTests.TreasuryButtonFromTheTownship`.
