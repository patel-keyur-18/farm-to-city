# 0234. The change-of-land-use fee is 4% of land value

- Status: Accepted (the owner, 2026-12-11, taking the recommendation)
- Date: 2026-12-11
- Deciders: Keyur Patel
- Amends: spec 036 §3.3 and its G3 (10%)
- Related: ADR 0226 §3.3, ADR 0232
- Stories: US-302

## Context

Spec 036 §9 expects land-use fees to be a visible but minor part of the town's income, about 5–10%. Measured with the Township bot on 6 seeds over 16 closes at the approved 10%, they were **18–24%**, and a town with every tax at 0 but with builders ended with 4–5 lakh in the treasury (about 1 lakh before): fees made taxes matter much less.

## Options

- **A.** Lower the fee to 4% of land value.
- **B.** Keep 10% and change the target.
- **C.** You pay 10%, builders pay nothing.

## Decision

**A.** `town.json` `landUse.feeRate` is 0.04, for you and for builders alike.

## Consequences

- A 3-acre field worth 4,18,000 pays about 16,700 to change use (41,800 before).
- Measured at 4% (12 seeds, 16 closes): fees are 8–11% of the town's income, median 10%; a zero-tax town with builders ends with 2.3–2.9 lakh (4–5 lakh at 10%, about 1 lakh before the fee existed): still richer than before, watched again at US-331.
