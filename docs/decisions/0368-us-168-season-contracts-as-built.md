# 0368. US-168 season contracts as built

- **Date:** 2026-12-29
- **Status:** Accepted; the story waits for the owner's review of the build (the owner approved Preview 89 the same day)
- **Related:** ADR 0341 (§9), 0367 (the export house), 0364 (what waits for you happens when you next open the game), 0315 (pop-ups one at a time); spec 052 §3.2 to §3.7

## Decided by the owner on Preview 89

1. **An offer has *Refuse* and *Sign*.** Refusing costs nothing; closing the page leaves the offer waiting until the season ends.
2. **Every city's page is always a tap away** from the house: from a contract, an offer, what your mills have made, or *Other cities*.
3. **The small notes in the *Why?* cards are shown** under their rows. Nine had been written for the mall and the IT firm and were never drawn; the season contracts' cards use them too.

## As built

1. **At a close, in this order:** what the house still owes, each contract's shortfall, each city's trust (once, by its worst contract), contracts that have run their year, every business's own close, then the offers. Offers are written on what was made in the season just closed.
2. **An offer's four prices are fixed the day it comes.** They follow the usual price and the price index, never a boom or a slump of that day.
3. **The shortfall is worked at the market of the season that has ended.** At midnight the new season's price already runs (chips differ by 15%), so the old season's is asked for by name.
4. **The last hundredth is forgiven in the trust, not in the money:** 99% counts as full, and the page then says what the house paid for the rest.
5. **Trust under 20:** ending a contract early takes only what trust there is, and the page says that number.
6. **A contract signed and not yet begun can be ended** for trust alone.
7. **The bell** tells of a contract that will fall short when two evenings are left, at the pace of the last evening, and stops when it is on time again. The phone note comes once.
8. **A season that fell short is told by a card when you are next there**, as the IT firm's client is; it stands for that season.
9. **Closing the house** ends every contract and pays what they cost from what its building brings; what is still missing becomes your bank loan with its other debts. **The house is not sold** while a contract runs or is signed, and none is signed while it is up for sale.
10. **Closing or selling the last mill that makes a promised good** says on its card that the contract goes on without it.
11. **On its books** what a city bought elsewhere has a line of its own (account 5036, the trader's contracts').
12. **The Chronicle** keeps the first contract and each city's full trust; the Codex has *A price agreed today*, its 44th card.
13. **Save schema 46** holds the offers, the last 8 seasons, each city's book and what is owed; `schema46-city.ftc` was written again.

## Money loops

`SeasonContractTests.NoMoneyLoop`: a boom on the day the cities write moves no price, and signing to end it at once, or before the evening, earns nothing. The 200-seed run at the sprint's end checks the bands (AC-11).
