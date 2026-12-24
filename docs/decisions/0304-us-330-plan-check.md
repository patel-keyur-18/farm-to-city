# 0304. Recycling: the plan check

- Status: Accepted (owner, 2026-12-24; two gaps closed one per message)
- Date: 2026-12-24
- Deciders: Keyur Patel
- Amends: spec 042 §3.5 (G5: recycling is added to collection, it does not replace it)
- Related: ADR 0273; spec 025; US-330

## Context

Spec 042 §3.5 had recycling replace waste collection. The post costs the town 18,000 a season (upkeep 6,000, collector 12,000); recycling costs 4,000 and earns 1,500. As written, recycling was far cheaper than what it replaced, and nobody would keep the post. A sorting centre also does not collect waste.

## Decision

1. **Recycling is added on top of collection.** It needs the post standing; the post and the collector go on and are paid. It works only while the post works. It gives Belonging +0.03, earns the treasury 1,500 a season, and raises the people collection serves from 400 to 1,000.
2. **It stands on the post's own acre**, on the same sheet. No map change.

Taken from the spec without a question: the Town era; 1,20,000 built with materials and masons; 4,000 a season upkeep; the income at today's prices and counted as the town's own.

## Consequences

- A treasury work, an upkeep line and an income account; save schema 40 (no new saved field).
- Collection with recycling costs about 20,500 a season net, against 18,000 without it.
