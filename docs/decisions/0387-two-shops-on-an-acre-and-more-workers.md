# 0387. Two shops on an acre, and more workers

- **Date:** 2027-01-01
- **Status:** Accepted (the owner, 2027-01-01: "Preview 101 approved with these rules")
- **Related:** ADR 0074 and 0091 (shops, customer choice), 0093 (an acre's share of the village), 0163 (the restaurant), 0161 (the tuition centre), 0289 (shop-houses, moving a shop), 0378 (managers), 0383 (the supervisor); specs 017, 028 and 037 amended; US-371, US-372

## Context

The square has three pitches. Shops on your own acres were always possible, but the page said only "No rent; fewer pass by", one tea stall took a whole acre, and a shop could not move from a pitch to your acre. In a big town one cook makes 240 portions a day while people ask for thousands, and nothing could be done about it. The plans promised what customers asked for, even when one worker could never serve it.

## Options

1. **More pitches in the square.** Simple, but the square is the village's, its picture is full, and it teaches nothing.
2. **A second market to build near your homes.** A new place with its own rules, for what an acre can already do.
3. **Two small shops on an acre of yours, and more workers in a shop.** Chosen: the land, the shops and the customers stay as they are.

## Decision

### Where a shop stands

1. **Two small shops fit on one acre:** vegetables, tea, sweets, kirana, tailor and carpenter. A restaurant or a tuition centre keeps an acre to itself.
2. **Any empty acre of yours**, or beside a small shop that stands alone. From the Town the acre must be set for shops, as before.
3. **On a road**, every shop and the restaurant draws a little more (+0.10, `roadFrontScore`), as a shop-house does.
4. **Near your homes:** the nearer the middle of them, the more of your people come, as before. A tuition centre within 500 m gains up to a tenth more take-up (`nearShare`, `nearMetres`), up to its 40 places; never fewer than before.
5. **Two of a kind share their customers.** A plan counts your other shops of the kind as rivals, and the page says so.
6. **A shop moves to your own acre** as it moves to a pitch or a shop-house: stars, worker, books and stock kept, the old building sold, shut while the new one is built.
7. **Every place shows its figures:** what it would sell a day and an average season's profit, with a *Why?*. The best free place is marked.

### More workers

8. **The restaurant and the six small shops take up to 6 workers:** the first (you, a hire or a manager) and up to 5 more (`helpers.max`). Each of these serves as many as a worker of usual skill.
9. **They come by themselves:** your townspeople without work first, the nearest first, then from a village nearby.
10. **Cost:** the trade's usual wage, paid ahead for the season from the shop's cash (then yours when you hire), and once half the price of the shop's equipment (`helpers.equipmentShare`) for a place to work.
11. **The page decides with you:** it says what is wanted, what they can serve and what one more would leave a season, and the button closes when everybody is served.
12. **Letting one go** takes effect at the season's end, since the season is paid; until then you can keep them. If a shop can't pay them all at a close, the last ones go home and you are told.
13. **A manager never hires or lets go.** He works as the first of the six and sets the day for all. The supervisor stays for farm hands.
14. **Hired before the shop opens, they start that day; later, the next day.**

### Plans

15. **A plan never promises more than its workers can serve**, and shops' plans use an average season of the year.

## Consequences

- Save schema 49: the side of the acre a shop has and its helpers, written and hashed only once used, so an older town is unchanged.
- The estate, the textile mill, the mall, the IT firm and the export house are as before.
- In a large town shops earn more than they did. The 200-town check: below.

## The 200-town check (2027-01-01, run 53087260590: passed)

The same founder from the day his town is a City, each way for two game years, first-year coins: nothing new 3.66 crore, the mall 3.70, farming 3.72, shares 3.74, **every shop with the workers its page advises 3.77**, the mill 3.85, the IT firm 3.97, the mill with the export house 4.01. Best to worst 1.09 (ADR 0016 allows 1.20), so shops are one good way among others and need no change.
