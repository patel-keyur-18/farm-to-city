# 0364. Sprint 56's independent review

- **Date:** 2026-12-29
- **Status:** Accepted; the findings fixed but for the two under *Kept*; three rules decided by the owner
- **Related:** ADRs 0361 to 0363, 0318 (a plan is the year's average season), 0170 (seasons end at the device's midnight), specs 050, 051 and 053

An independent agent (Opus, high effort) that hadn't written the code read the sprint against its plan, with its own tests in a copy of the project. One blocker, five important and twelve minor findings. No crash, no save fault, no unbalanced posting.

## Decided by the owner

1. **A season that ends while you sleep.** What waits for you happens when you next open the game. A season ends at midnight and one minute with the app shut counts as away, so for a player asleep at midnight the mall never changed: a shop told to go stayed for four more seasons, and the same names asked for ever. Now the shop leaves and others ask on return, and the away card or a message says so. Spec 053's company failures and road jams follow the same rule.
2. **A dividend is paid only on shares held since the last season's end** (spec 053 G8). 10,00,000 bought on a season's last evening and sold before 6:00 would have earned about 5,000 for nothing.
3. **You choose the City's title when several goals are reached** (spec 053 G10). By the most points, a medium mill (209% of its goal) was City of Weavers every year.

## Fixed

- **The mill's plan** took today's cotton price for the whole year: a small mill's profit read −1,51,660 to +4,78,538 a season by the day you looked, its payback 5 to 24 seasons. It is now an average season of the year, as the dairy farm's: 2,14,000 and about 8 seasons on every day. The food plant's plan follows the same rule.
- **"Nobody asks: the town is too small"** showed whenever the list was empty. It now shows only when no trade would come; else "Others ask when the season ends". A second floor that opens to an empty list draws one that day.
- **Closing or selling the mall partway** lost the season's rents (1,00,639 coins, half an hour before the close). The shops pay for their days first, and the town gets its land rent.
- **"It stays for 4 more seasons" could be false:** a hard last season no longer ends a lease that you kept.
- **A supermarket let 26 hours before the close** brought its crowd for the whole season. It counts for the hours it is open, as does each shop's share.
- The mall is out of the general manager's group and takes no opening hours from `SetBusiness`.
- *Plan vs actual* explains tax, repairs and wear by their own reasons on the mall, the hotel, the clinic and the dairy farm.
- Tests: a sleeping player over five closes, a kept lease, a late supermarket, closing and selling partway, no loop for the mill and the mall; the dark mall's sales within 2% (35% before); the rent against the spec's figures; the mill's targets within a third and the mall's payback within 12 to 14 seasons, as the specs say.
- Found in the Editor while checking: the away card hid the shops that left under "and N more" in a big town, so they now stand with the news that is never hidden; the mill's plan still said "at today's prices" above its average season.
- Stale planning rows, comments and a debug line.

## Kept, and said so

- **The mall's payback** is told two ways: 12 to 14 seasons before wear (spec 051's target, 13.4 measured) and about 19 on the plan page at 1,500 people, which counts wear. The page is what a player decides on, so it stays; the spec now says both.
- **No bot builds a mill or a mall yet**, so ADR 0016's 20% rule has not been run with either. That is US-358's in Sprint 58, with the rest of 4B's bots.
