# 0375. Sprint 58's independent review

- **Date:** 2026-12-30
- **Status:** Accepted
- **Related:** ADR 0371 to 0374; the owner's rule of 2026-11-18

An independent agent (Opus, high effort) that hadn't written the code read the sprint against its plan, ran 69 of its tests and wrote throwaway ones for what it suspected. **No blocker; 6 important findings and 13 minor.** Each was checked against the code before it was fixed.

## Fixed

1. **Net worth did not add up on screen.** Shares and town bonds were missing from the balance sheet, and with them the deposit and machines from the live *Why?* of net worth; the total was right. Every part has its row now, one list serves the page and the season's report (`ShareViewTests.NetWorthAddsUp`).
2. **"A flood closed the roads"** was said at the flood's warning, two days before it, and floods close no road. It says *a flood is feared*.
3. **The Buy page was empty after *All you may*:** what was left bought no whole share. It now says what one share costs and shows the amounts greyed with their reason.
4. **The bell** kept a recovery and a new company six hours when they landed at midnight; now a day at the least.
5. **Green City** is named in the *Why?* of sick days; the wholesaler, not every buyer, pays more for a City of Weavers' cloth; a full City of 2,500 is not promised more families.
6. **The checks:** the share trick sold at a moment that earned nothing and now steps round each season's end; the random commands of 4B are each held to no gain, not only their sum; four assertions that proved nothing were replaced; ADR 0016's rule plays its 1,000 towns in the weekly run too.
7. **Papers:** the GDD (the wait, where the title stands), specs 028 and 053, a test named that didn't exist, stale numbers and comments.

## Looked at and left

- **Branches as a way round the wait:** no better than reselling (1.05 to 1.12 of keeping), so no change (ADR 0373).
- **A closing can pay more than the books hold:** the shelf's goods sell at the trader's price. It is an ordinary margin, once, and a new building costs far more.
- **The titles check** chooses who goes for what, so it shows that whoever goes for a title mostly has it, not what a crowd of players would hold. ADR 0372 says so.

## The owner's decision

- **Foods' and Power's news** (a drought, a heatwave) need crops of the player's own in dry fields, which a City founder seldom has. **Left as it is** (the owner, 2026-12-30): their prices, dividends and yearly figures hold, they are only quieter. News that comes to every City can be added if the playtest shows the two feel dull.
