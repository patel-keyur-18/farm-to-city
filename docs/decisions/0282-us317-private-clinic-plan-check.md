# 0282. US-317 plan check: the private clinic

- Date: 2026-12-22
- Status: Accepted (the owner, one question per message)
- Deciders: the owner; Claude
- Related: spec 043 §3.2, spec 023 §3.2 and §3.6 (the public clinic), spec 017 (stars), ADR 0161 (the tuition centre)

## Context

Spec 043 §3.2 said a visit happens "when a person is sick", but townspeople have no sick days, only a health score; the staff's 2% a day would give about 20 visits a season (3,000 coins) against a doctor's 48,000. And with a free public clinic, the shop rules would send almost nobody private.

## Decision

1. **About 1 visit a person a season**, more when health is low (up to 2). Fees **200, 300 or 450** a visit, medicines included; usual 300.
2. **About half the visits go private** at 300 with an average doctor, if the family's health money can pay. 200 draws more (+15 points), 450 fewer (−25), each star above or below 3 moves it 5 points. Visits the public clinic cannot fit come private too. The old village counts as your families do.

## Settled without a question

- One clinic, one size, on a commercial parcel; its own books; a hired doctor (you cannot run it). No doctor, or shut by a flood or fire: no visits.
- A family pays from its health money after the chemist's share: money it already spends, so none is created.
- While a doctor is in post it adds 250 people of capacity and its own 1,500 m reach to the clinic's effect; the health effect is the public clinic's.
- Stars move a tenth a day towards: 1 + the doctor's skill × 0.04, half a star up at 200 or down at 450, one down when it is full.
- Visits and fees are worked out each day; a new fee applies from the next day.

## Consequences

Spec 043 §3.2 is amended. No new save state (the fee is kept in the business's fee).
