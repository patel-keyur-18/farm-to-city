# 0243. US-308 the market fee and tax ceilings, as built

- Status: Proposed (waits for the owner's review of US-308)
- Date: 2026-12-16
- Deciders: the owner (spec 040 G6, G8, G11 to G13, Preview 29); Claude (as built)
- Related: spec 040 (§3.6, §3.8, AC-9, AC-11), spec 022, ADRs 0109, 0226

## Context

Spec 040 gives the town a fee on shop sales and ceilings on its tax rates by the council's mood. Measured in a bot-played town, a 4% fee raised more than house and business tax together.

## Decisions

- **0 to 2% (G11):** ceilings hostile 1.5%, neutral 2%, supportive 2.5%. The default is 0%.
- **The shops' own price response (G12):** the fee is part of what a shopper pays, so fewer buy by each kind's elasticity; it changes neither stars nor which shop is picked.
- **Daily staples are free (G13):** grocery shops and the grocer's groceries pay nothing. Your vegetable stall pays on everything it sells, pav, paneer and curd included.
- **Never your money:** the fee is counted beside each shop, not in its cash or books, and reaches the town at the shop's close, or when it is closed or sold. It can't be short or drawn out.
- **The office collects its share** of it, as of every tax.
- **The village's shops** pay on fixed sales figures: grocer 1,80,000, village tea stall 90,000, each newcomer 70,000 a season, indexed.
- **Ceilings** replace the single maximum of spec 022. The mood is neutral until the first election (US-164). The house guard (15% of rent) stays on each bill, so a supportive 3.0% adds little above about 2.5%.
- **Town books** name each tax and fee payer (they read "business:3" before).

## Consequences

The market fee slider appears from the Town. Save schema 34 (unshipped).
