# 0291. US-323 plan check: the founder's bungalow

- Date: 2026-12-23
- Status: Accepted (the owner, 2026-12-23, two gaps closed one per message, A each)
- Deciders: the owner; Claude
- Related: spec 037 §3.7, ADR 0210 (the home ladder), ADR 0276 (your hardware store), ADR 0125 (building materials)

## Decision

1. **Materials come direct from the district.** The town trader sells 30 bags of cement a day; 600 bags would have waited about 20 days and starved every other build. All the bungalow's materials arrive when you pay, at the same price, and the trader's day is untouched. Your own kiln's bricks and your open store's stock are still used first.
2. **Steel is its own line:** 2,000 kg (1,20,000 coins), taken out of the fittings, which become 2,55,000. The total is unchanged.

Smaller calls (Claude, told to the owner):

- The 120 h is for one of your masons: 40 h with three, 180 h with the district's gang (at 1.5 times the pay, so about 9,76,000 instead of 9,00,000), by the rule every build follows.
- Your open hardware store makes the fittings cheaper by its own margin (0.87).
- The house is assessed for tax at 14,75,000 (the haveli's value and the project).
- The "it earns nothing" comparison uses today's prices.
- One art facing; on the hut's footprint.

## Consequences

Two new fields on a construction kind in `township.json`: `fittings` and `direct`. No new save state.
