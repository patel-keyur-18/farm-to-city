# 0310. A betterment charge on your own land when it joins the town plan

- Date: 2026-12-24
- Status: Accepted (owner). Amends spec 036 §3.3 and AC-11
- Related: ADR 0226 §3 and §15 A7, ADR 0234 (the change-of-land-use fee), spec 041 §3.9

## Context

US-331's zero-time check found that widening the town plan raised your own field's value by the in-plan part at once, free, and narrowing it was free too. Buy a field beside the plan, widen, sell it slowly, narrow, buy it back: six rounds over 12 days on one 2-acre field made 1,43,381 coins with no work and no money at risk. The conflict score it builds costs approval, not coins.

## Options

- A: you pay the town the gain on your own land (a betterment charge, as town planning schemes levy).
- B: the plan only widens. The loop stops, but each new field beside the plan can still be planned and sold once for the gain.

## Decision

A. Widening onto your own parcel costs its gain in value, paid to the treasury with the land-use fees, added to the parcel's cost, and refused without the cash. Other parcels and narrowing cost nothing; nothing is refunded. Land already in the plan in an older save is not charged.

## Consequences

Planning your own land no longer makes money on its own; it still lets you build on it, and still feeds the conflict score. Held by `TownPlanTests.WidenShare` and `GateTests.WidenAndSellMakesNoMoney`. The widen card shows the charge and taking your own land out asks first (Preview 59).
