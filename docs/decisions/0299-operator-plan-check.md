# 0299. Who works the plough and the tractor: the plan check

- Status: Accepted (owner, 2026-12-24; G9 and G10 closed one per message)
- Date: 2026-12-24
- Deciders: Keyur Patel
- Amends: spec 044 §3.3, §3.5; ADR 0137 (who drives for neighbours)
- Related: ADR 0081, 0082, 0089, 0137; spec 015, spec 044 (US-326)

## Context

The plan check of US-326 found two places where spec 044 was silent or disagreed with itself. ADR 0137 lets the tractor work for neighbours when "a hired hand" can drive it, at no cost in that hand's hours, while spec 044 counts the neighbours' acres in the operator's day. And §3.7 stopped an unpaid operator's machine at once while §3.5 had him leave at the next close.

## Decision

1. **G9:** the tractor's operator (a hand, a hired Driver or you) drives for neighbours, after your own fields. Neighbours get the whole acres the hours left allow, up to 8, with fee, diesel and wear by the acre. The "needs a hand" test stays only for the tempo.
2. **G10:** a hired operator you cannot pay at a close leaves at that close and the machine stops. Nothing is owed. Nobody works unpaid.

Build details, inside the spec's rules:

3. A hired operator is a `Worker` (spec 015's record, so raises, sick leave, courses and renewals come with it) whose place is a negative number, one for each machine kind; a townsperson's `CitizenJob` is the new `Machine`. A commuter is a worker with no citizen, as at a business.
4. A machine holds only who works it (founder, hand or hired) and the end of its grace. Hours and acres worked today are worked out when asked, not saved (§4's two "today" fields are dropped).
5. Buying with an operator named is the purchase followed by the naming, both on the one press.

## Consequences

- Save schema 40.
- A town with a hired Driver and no farm hand can hire the tractor out.
- A town that hired out with a hand who is now busy elsewhere may earn less than before: the neighbours' acres cost time.
