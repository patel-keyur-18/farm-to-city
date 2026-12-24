# 0302. The tailor and the carpenter: the plan check

- Status: Accepted (owner, 2026-12-24; three gaps closed one per message)
- Date: 2026-12-24
- Deciders: Keyur Patel
- Amends: spec 043 §3.8
- Related: ADR 0027; spec 017, spec 014, spec 043 (US-329)

## Context

Spec 043 §3.8 had a shirt's cloth (210) cost more than the stitching fee (180) without saying who pays for it, did not say whether a family's arrival is its own order, and gave the carpenter no prices.

## Decision

1. **The customer pays cloth plus stitching**, about 390 a shirt. The tailor buys the cloth first, so money is tied in stock before a sale.
2. **A new family orders once**, about four seasons of its household goods share, on top of the 3% every family spends through the year. It arrives with no savings, so it keeps the wish and orders at the first season close where its savings cover it. The owner first picked "on arrival, from its savings"; no arriving family has any, so this was asked again (2026-12-24).
3. **The carpenter sells one thing, a piece of furniture**, about 1,900, of which 1,200 is timber.

## Consequences

- Cloth is a new good. Timber is not a traded good: the carpenter pays the building material's price.
- The share of the clothing money that goes to stitching, and both fees, are balancing data.
