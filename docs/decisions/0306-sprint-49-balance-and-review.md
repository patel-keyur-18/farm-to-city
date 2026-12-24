# 0306. Sprint 49 balance pass and independent review

- Date: 2026-12-24
- Status: Proposed (for the owner's review of the pull request)
- Deciders: Claude; the flags below are the owner's
- Related: specs 042, 043 and 044, ADRs 0299 to 0305

## Balance

- **ADR 0016's 20% rule** (200 seeds, year 8): best/worst net worth 1.179, happiness 1.066. Under the 1.2 limit with little room.
- **The tailor and the carpenter** (200 seeds): tuned in content only, the village's pieces a person 0.004 to 0.0083 (tailor) and 0.001 to 0.0015 (carpenter). Hired at the usual price they earn about 8,200 and 8,400 a season (target 4,000 to 12,000).
- **The rest of the set:** CI ran every test, balance included, on the code before the review's fixes, and passed (1,528 simulation, 746 view, 9 services). A local run at 200 seeds was stopped part-way (a script kept `FTC_SEEDS=200` for the whole set); none of the tests that finished had failed. CI runs the full set again on the fixed code.
- **Your tractor for neighbours (ADR 0137):** the fee, diesel and wear by the acre are unchanged; a full 8-acre morning now needs 2 spare hours of the operator's day, and the sheet reckons on what is left.
- **The farm balancer (spec 013 §9, 8 seeds):** its *tractor bought* line reads "never made": the bot asks the co-op bank for 70% of the price in a Hamlet town, over that era's loan limit. The buying line is unchanged by this sprint, so a bought tractor's farm profit was not re-measured; the hire-out rule is held by `HireOutTests` and `OperatorTests.NoLoop`. The bot wants its own change.

## Independent review (Opus, high effort): no blocker, 10 important, 14 minor

Fixed, with tests where it is behaviour:

- A driver stayed on the wage bill for ever if a lease was given back and taken again within the hour.
- Naming an operator without diesel money left the machine idle after paying; it is now refused until the money is there.
- *Who works it?* now shows the diesel, the severance and the job post's fee; a lease's button says lease.
- A quality-first manager raised a tailor's or carpenter's grade, after which the price could not be changed.
- Care's *Why?*, the hand's sheet, the season page (an *Operators* line), the family's budget (*Household goods*, also in the rent set-aside) and hiring out's "Does it pay?" now count what this sprint added.
- A hired operator's ledger lines no longer show under a hand's name; posts and applicants go with the machine; holdings, stories, the Almanac, the recycling line on a family's needs, the market fee's words and the grace's diesel forecast.
- Missing tests for spec 044's acceptance criteria and spec 043 AC-11.

Flagged, not changed:

- **A driver paid at a close whose lease then cannot be paid** leaves with the season's wage kept. Both are due upfront at the same close.
- **AC-15:** no archetype bot owns a plough or tractor, so only the farm-tool bot names an operator, and the 200-seed run does not exercise the operator rules. Making an archetype buy a machine would move every measured number.
- **AC-2:** the plough's and tractor's rates are tested on the fields the test farm has, not the full 6 and 20 acres.
- **A tailor or carpenter in a shop-house** has no test of its own; shop-houses take any shop.
- **Render statistics:** US-326's reading of the whole map was 22% more draw calls than the one before; the next two readings are back at 1,170, so the Editor town's state is the likely cause.
- **On *Who works it?*,** when the one chosen is the one already on the machine, the button still offers to give it to them; it changes nothing.

## Carried, not fixed

The Township bot's foreclosure, the milk round's gain, the hardware store's slow payback in a quiet town and the election card's grammar, all from Sprint 48.
