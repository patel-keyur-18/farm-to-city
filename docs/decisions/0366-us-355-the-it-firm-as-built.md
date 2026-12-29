# 0366. US-355 the IT firm as built

- **Date:** 2026-12-29
- **Status:** Accepted; the story waits for the owner's review of the build (the owner approved Preview 87, the campus and its two gates the same day)
- **Related:** ADR 0341 (§7), 0355 (the college), 0356 (the hospital), 0363 (the mall's plot, the same way), 0364 (what waits for you happens when you next open the game); spec 051 §3.5

## Decided by the owner on Preview 87

1. **Two acres of its own between the college and the hospital**, in place of a commercial acre of yours: always facing the highway, no farmland taken, no change of use. Only one acre was free between them, so **the hospital's plot is one acre further east** (tiles 405 and 406; the firm's 403 and 404). A town that already has a hospital finds it one acre further along.
2. **Rented from the town** at 6,000 coins a season at first-year prices, as the mall's two acres, for the hours it was open, to the treasury. Closing the firm gives the plot back.
3. **A green campus**, as India's are: lawns, hedges, palms, shade trees, flower beds, a fountain, tea tables. It grows on the same plot: two floors, three, then four with a second block over a glass bridge.
4. **A way in and a way out**, joined by a one-way drive that nothing stands on. They are the mall's gates. Nobody is drawn outside while it works, so no one stands on the drive.

## As built

1. **A crew whose posts only graduates take.** Other crews leave a graduate alone while the firm has a desk for them, empty now or held by someone from another city.
2. **People from other cities** come when it opens, when it grows and at a close. Everyone is paid ahead; with too little money for the season's pay they all leave, and come back at 6:00 once there is some.
3. **Clients pay by the hours worked**, with the head's output. A festival's day or a poll's morning costs nothing: the clients are elsewhere and pay by the season. An absent head or a stopped grid or solar park does cost.
4. **The roll** is made in the first hour of the season that you are there, or the moment you return. It is made after the old season is settled: a first version rolled at midnight itself and wiped out work already done (found by `ItFirmTests.LooksAhead`).
5. **No other event of a business falls on it** (strikes, breakdowns, inspections): its one risk is its client (spec 051 G6).
6. **Open 9:00 to 18:00**, so it has no evening light to pay. Three days to build and to enlarge; it works on while it grows.
7. **The price** is split into building and computers (3,50,000 and 4,50,000; 6,00,000 and 8,00,000; 11,00,000 and 15,00,000), which sets its wear.
8. **Its overdraft** is reckoned on its own size. Other crewed businesses keep theirs on the smallest size, as before.
9. **No phone note when a client leaves**: the roll is never made while the app is closed. The card, the bell and the away card tell it.
10. **Pictures:** six and the plot's sign, 14.7 computed MB; Phase 4B stands at about 74 of 240.
11. **Save schema 46**, begun here; `schema46-city.ftc` is written again when the sprint's other stories add to it.

## Measured (8 seeds, 20 desks on steady work, first-year coins a season, before wear, tax and the plot's rent)

| Graduates of yours | Left | Pays for itself |
| --- | --- | --- |
| 8 (and 12 from other cities) | about 1,16,000 | 12 seasons |
| 20 | about 2,48,000 | 5.6 seasons |

The spec expected 70,000 and 2,00,000. A usual hired head works 3 to 6% better than the plan's round figures, and on 12,00,000 of work that is 36,000 to 72,000. The plan page promises the lower figure. With no graduates of yours every size loses money, and the page says so. `GateTests.ItFirmTargets` on 200 seeds decides whether a number moves.

## Fixed with it

- *Jobs in town* said a mall would employ "0 to 0": it now counts its shops' jobs.
- A business's name keeps its capitals in the middle of a sentence ("Start an IT firm").
