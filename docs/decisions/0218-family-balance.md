# 0218. Sprint 37 balance: the founder's family

- **Date:** 2026-12-05
- **Status:** Proposed (awaiting the owner's review of the sprint)
- **Spec:** 035 §9; ADR 0016, 0112, 0210, 0213 to 0217

## Context

Spec 035 §9 asks for these checks:
- **Pace:** the Village and Township pace bots are unchanged (they never marry).
- **Archetypes:** the archetype bots marry and have children, and ADR 0016's 20% rule still holds at year 8.
- **The family's worth:** measured and reported. It should be a cost while the children grow, then grown members should be worth more than their living cost.
- **No loop:** a big family working outside makes no money loop.

Before this pass, no bot married. Every balance number still came from founders with no family.

## Decision

1. **The archetypes have a family** (`FounderFamily` in `Tools.Balancer/Archetypes.cs`, called by the agri-hub, merchant and education bots after their home step). At 10:00:
   - The bot takes Dadi's match once the wedding leaves the same 1,50,000 spare that the home upgrades keep (ADR 0210). The wish for a child comes on with the wedding.
   - It holds a grown child's match on the same terms. It answers Not yet when the home is full or the money isn't spare.
   - Grown members of working age **work outside**. The wife stays on the fields. Names stay as suggested.

   The pace bots and the stress bots never marry, as before.
2. **Why the bots send grown members outside.** I first measured with every member left on **Our fields**, the default. At year 16 the family then cost 12% of the agri-hub's net worth, 19% of the merchant's and 24% of the education town's.
   - A farm that already has its hands gains little from more hours.
   - Each son's wife and children still raise the living-cost scale, to as much as 450%.

   A player sees "Work outside · about 4,753 coins a day" on the son's card, and the bots now play as that player would. The rule (spec 035 §3.6) and the content are unchanged.
3. **Measured.** `ArchetypeTests.Family` (an explicit measure) runs each archetype with its family and again in a valley with no family content.
   - **When they marry:** the agri-hub around day 37–53, the merchant around day 53, the education town around day 55–69.
   - **The family's size:** 3 children in nearly every run, and up to 8 at home at year 16 (sons, their wives and grandchildren).
   - **What the family is worth** (median net worth with the family against without; 8 seeds; happiness within 2 points):

     | | Year 8 (32 seasons) | Year 16 (64 seasons) |
     | --- | --- | --- |
     | agri-hub | −1.8% | +15.7% |
     | merchant | −9.2% | +5.6% |
     | education | −6.9% | +6.5% |

     This is the curve §9 expects: a cost while the children grow, then a gain once sons and their wives earn outside. A family whose children are all daughters, who all marry away, stays a cost (merchant seeds 2 and 4).
   - **ADR 0016's rule** at 200 seeds to year 8 (`FTC_SEEDS=200`): best against worst archetype net worth **1.178** (1.121 before the family, ADR 0210), happiness **1.065**. Every stress bot is under 1.2 × the best archetype, and the random bot is below every archetype. The rule holds.
4. **No money loop.** The family's gain is bounded by 3 children and their wives, and by working age. A grown member outside earns the town's rate and still costs their share of living. The existing exploit checks (the stress bots) are unchanged and pass in the full run.

## Consequences

- **Headroom:** the archetypes' net-worth spread is now 1.178, against the limit of 1.20. The cause is the family's cost at year 8: the agri-hub marries earliest on farm cash and loses least (−1.8%), while the education town loses 6.9%. Any later change that widens the spread needs to be checked against this narrower margin. The full 1,000-seed run at the Phase 4 gate will show whether it holds.
- **No content or rule change**, and no save change. The golden replays don't move: the bots aren't in them.
- Spec 035 §9's rows record what was measured.
