# 0362. US-353 the textile mill as built

- **Date:** 2026-12-29
- **Status:** Accepted with the story (the owner approved Preview 85 before the screens' code; G7 and G8 decided the same day)
- **Related:** ADR 0341 (§7), 0257 (the food plant's own rules, which it follows), 0244 (a rice mill's unanswered strike), 0302 (the tailor buys cloth), 0361 (cotton); spec 050 §3.2 to §3.6

## As built

1. **On the food plant's rules**, as one line with a second output: a kilo of cotton gives 2 m of cloth and 0.6 kg of cottonseed. The plant's definition gained `by`, `byYield`, `haulsOutput`, `needsSolar`, `headAnswers` and `cleaning`; the food plant uses none of them and is unchanged.
2. **Selling:** a day's cloth is kept back for your tailor and the village, and the wholesaler takes the rest and all the seed. Your tailor buys your mill's cloth first and the rest elsewhere when it runs short.
3. **Power:** it stands idle while the grid or the solar park is stopped, with one alert and the crew paid.
4. **The cleaning plant** is paid from the mill's own cash. It leaves a fifth of the load, ends compliance, adds its upkeep to the repairs and grows with the mill. It is built at once.
5. **A strike or breakdown you leave is dealt with by the mill's head** (G7, the owner): the quick repair or a second supplier, from the mill's cash or overdraft. Not when you run it yourself. The card shows what waiting costs, and the head's choice is the green button.
6. **It covers two acres side by side on one plot, at every size** (G8, the owner: "I like it big"). The estate's four long plots are two acres each, at the rent already paid. The second acre holds nothing else. Drawn along the road, or across it on your own land, its long front always to the camera.
7. **Everything stays inside the estate's wall** (the owner's finding in Preview 85): the first drawing's chimney stood on the back wall and the large hall went past the side one.
8. **Pictures:** twelve, 20.1 computed MB, within the 80 set aside for the City's four businesses. The icons' memory limit goes to 7.7 MB for cottonseed.
9. **Save schema 45** also holds the cleaning plant and the second acre.

## Measured (24 seeds, a town whose one business is the mill, so every event of a business lands on it)

| Size | Cards answered | Cards left to the head | No events |
| --- | --- | --- | --- |
| Small | 1,14,000 | 1,25,000 | 3,25,000 |
| Medium | 2,09,000 | 2,30,000 | 5,79,000 |
| Large | 3,04,000 | 3,35,000 | 8,34,000 |

Payback is 11 to 14 seasons in this hardest case and about 5 with no events; the spec's 9 to 11 lies between. The 200-seed run decides whether a number moves (`GateTests.TextileTargets`).

## Fixed with it (the owner, 2026-12-29)

- The food plant had the same fault as the mill's first drawing since Sprint 45: its base was wider than an acre, so the large one stood on the estate's wall and over the road's verge. It is redrawn at all three sizes to fit its acre.
- On the estate a business of one acre now stands further forward, off the back wall. The rice mill and the builder's yard were tight against it.
