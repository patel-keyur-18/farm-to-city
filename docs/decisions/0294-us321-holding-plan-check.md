# 0294. US-321 plan check: the holding

- Date: 2026-12-23
- Status: Accepted (the owner, 2026-12-23: gap 1, A; the saving's size, A)
- Deciders: the owner; Claude
- Related: spec 043 §3.6, spec 028 §3.2, ADR 0164

## Context

Spec 043 §3.6 had the general manager apply a manager's style to businesses that keep their own workers, and cut their mis-set days. A hired worker never mis-sets a day, and a style sets only price, quality or stock, which the player sets free (and nothing at all on 9 of the 19 kinds). He would almost always have cost more than he earned.

## Decision

1. **He buys for all of them together.** What each business buys from outside (market and neighbours' goods, the commission agent's grain, fuel, power, supplies, repairs) comes back at the close by 1% at 1 star to 3% at 5, times 100, 90, 80 and 70% in the order they joined. It needs at least two businesses. His style still applies where it can; there are no mis-set days.

Smaller calls (Claude, told to the owner):

- The saving is settled at the close as money back (a volume rebate), on what was bought since the business joined. What your own farm or businesses sell it does not count, or money could be made from yourself.
- He is paid from your cash, not from any one business: the base (24,000 at skill 50, following his skill and prices) upfront each season, and 3% of the group's profit at the close. His wage rises with his skill at renewal; no separate raise request, sick day or course.
- One post on the board from the Town. One style for the group (his own); one target (profit or sales) judged business by business.
- A business you run yourself, or one with its own manager, can't join.
- No separate "form a holding" command: hire him, then add businesses.

2. **The saving is 1% to 3%, not 4% to 10%.** Measured in a young test town, the rice and mustard oil mill buys 26 lakh a season and earns 53,651: at 7% it would have got back 1,84,000 and earned about four times as much. Real bulk discounts on grain are a percent or two. So a holding pays only when a big buyer is in it.

## Consequences

Schema 39 holds the general manager and each business's membership and last saving.
