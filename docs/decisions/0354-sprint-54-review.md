# 0354. Sprint 54's independent review

- **Date:** 2026-12-28
- **Status:** Accepted
- **Related:** ADRs 0350 to 0352; spec 046 §3.4 (wear), spec 049 §3.1, §3.4 and §3.10

An independent agent (Opus, high effort) read the whole sprint against its plan. **No blocker:** 6 important and 12 minor findings. US-345's and US-346's rules were sound; most findings were the solar park's and the evening light's.

## Fixed: rules

1. **A worn solar park now gives less,** as spec 046 says of every building: 75%, then 50% of its cheaper price, its power and its environment points. Its page said so already, but nothing changed.
2. **Closing or selling a business pays the evening light it owes.** It went unpaid.
3. **The light has an account of its own** (5860, *Electricity after 20:00*), in place of the account that also holds gas, firewood and diesel.

## Fixed: screens

4. The stopped park's banner says which of the two stopped it: an underpaid Utilities budget, or the grid. The first could never appear.
5. While it is stopped, each *Why?* says nothing, as its row does.
6. The environment score's *Why?* has a row for the park and one for the river, so its rows add up.
7. The mills' and the food plant's *Why?* use the price really paid with the park. The rice and oil mill's no longer says 0.00 a kilo (an older slip).
8. The light has its own line in every plan and in the books. The kirana's was called *Gas*, and the hotel's supplies no longer claim to include power.
9. What each business pays at the next close counts its light, and its pollution compliance (an older gap).
10. The price *Why?* of a big building says that a kutcha house gives nothing back and is worth making pucca first; a finished one gives a message, and its phone note says 16 flats; the night shift's row says what its light costs.

## Fixed: tests and documents

11. New tests: every way to pay for the park, the wear, the park in a rival's plan, all eight enlarged buildings serving more, a loan for a step, a fire in a big building, the environment score's sums.
12. Test names in spec 047, spec 046's table, `STATUS.md`, and three slips in specs 050 and 051.

## Said plainly, not changed

- **Lots:** the choice of your own lots on the row that issues a bond is the highway junction's alone. For every other work, the solar park too, you buy lots from the bond's page once it is issued.
- **Bonds for enlarging:** a bond needs a work of 3,00,000. The dearest step is 1,40,000, so a step can only be paid by a loan.

## Decided by the owner (2026-12-28)

- **No home loan for a big building** (option A). You pay it in cash: a town where one can stand usually has the 5 to 9 lakh. No page offers a loan; the command still accepts one (ADR 0350 §1), and nothing uses it.
