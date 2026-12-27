# 0335. The community hall serves 600 people and the playground 150 children

- Date: 2026-12-27
- Status: Accepted (owner). Amends spec 023 §3.7
- Related: ADR 0334

## Context

A building shares its benefit when more people than its capacity live in town. In a test town of 458 people and 121 children the hall (250) worked at 55% and the playground (60) at 50%. The tower, drains and collection post are crowded too, but each has a next step in the Town: the treatment plant, the sewage plant and the recycling yard. The hall and playground had none.

## Options

- A: serve more people: the hall 600, the playground 150, at the same cost and upkeep.
- B: an Extend button that makes them bigger for a price: new screens and a save change for about 2 happiness points a home.

## Decision

A. Every saved test town fits (the largest has 554 people and 142 children). It is realistic: 600 people share a hall, but not all at once.

## Consequences

- In that town the hall gives each home about 4 happiness points instead of 2.2, the playground a home with children 1.5 instead of 0.7.
- A City of 3,000 outgrows both: bigger city buildings belong to the Phase 4B plan.
- Content only (`township.json`), no save change. The weekly balance run on `main` checks it.
