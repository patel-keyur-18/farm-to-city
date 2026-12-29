# 0370. Sprint 57's independent review

- **Date:** 2026-12-29
- **Status:** Accepted; the findings fixed but for those under *Kept*; two rules decided by the owner
- **Related:** ADRs 0366 to 0369, 0364 (Sprint 56's review), 0318 (a plan is the year's average season), 0148 (events), 0149 (insurance), specs 051, 052 and 053

An independent agent (Opus, high effort) that hadn't written the code read the sprint against its plan, with its own tests in a copy of the project. No blocker, four important and nine minor findings. No crash, no save fault, no unbalanced posting.

## Decided by the owner

**A city's prices allow for the usual rise in prices.** Each of an offer's four prices is still fixed the day it comes, but on the usual price it is likely to be by then: 1% more for each season ahead (4% a year, halfway between the least and the most). The page lists them in the order the seasons come.

- Before, the price stood on the day's index while the market the house pays the mill at went on rising. An offer that said about 95,800 a season for a large textile mill's cloth left 47,900 on average (12 towns), so the house lost about 8,000 a season after its head, plot and wear. The tests run with prices held still, so none could see it.
- Now 98,400 promised and 1,01,800 earned (6 towns, `SeasonContractTests.OffersAllowForRisingPrices`, with the content's own inflation). A year that rises more or less than usual still helps or hurts: the lesson of a fixed price stays.
- The plan before you build stays at today's prices on both sides: its margin is the same.

**The export house's overdraft limit stays as it is:** half a season's costs, as every business's (spec 016), with the goods it passes on counted. With one large textile mill that is 9,60,000 coins, more than the house cost. Counting only its own costs would give about 50,000: one season missed whole (about 2,23,000) would fill it, the head could not be paid and would leave, and the next season would be missed too.

## Fixed

- **The IT firm's client roll was used up while nobody sat at the desks.** A firm that couldn't pay its people at midnight and could by morning worked the whole season's projects with no risk. The roll now waits until somebody sits at a project desk.
- **The bell, the message and the phone note raised a false alarm after one evening with nothing sent** (a festival: "21,000 m short", about 1,83,700 coins; the season ended in full). One such evening is made up by a maker at work, up to what it makes in a day; a second one is told that evening.
- **Insurance that could never pay.** The IT firm, the export house and the brick kiln (since Sprint 23) offered a policy, and no fire or strike of the town's events can hit them. The row is gone, `SetBusinessInsurance` is refused for such a kind (`EventRules.Befalls`), and a policy already running on one ends at the next close with nothing charged.
- **The IT firm's figures count its loan:** the interest is in its costs and their *Why?*, and the card when a client leaves takes the loan's payment and the overdraft off what will be left.
- **What the house still owes a city** stands on its page until it is paid, and *End it* says how much it can pay now.
- **A season ended early** counts among the seasons you had a contract, not among those sent in full.
- **An unpaid IT firm no longer writes "hired" into its graduates' life stories** each morning: the pay is asked before anybody sits down.
- **With a rival in the chair,** the avenue's and the road's page name the rival, where they said the town had no money and offered a gift that couldn't help.
- Tests: a player who sleeps through 25 closes of the IT firm; a loan; one and two evenings missed; a contract ended early; the rival's chair; a policy refused.
- Stale planning rows and a checklist row.

## Kept, and said so

- **A desk is paid by the person, not by the seat:** whoever takes the desk of a graduate who left is paid for the days left (spec 051 now says so).
- **`CityGateTests.CityGrowth` counts homes, hardly any lorries:** no bot builds a mill in the City. The load of lorries is held by `TrafficTests.Lorries`.
