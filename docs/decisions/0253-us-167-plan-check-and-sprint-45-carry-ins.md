# 0253. Sprint 45 carry-ins and US-167 plan check: tenders, the conflict score and scandal

- Status: Accepted
- Date: 2026-12-19
- Deciders: the owner (option A each, one question per message); Claude
- Related: spec 041 §3.8, §3.9, §10 (G26 to G30), spec 040 AC-12, AC-14, ADRs 0247, 0252, 0108, 0250

## Carry-ins from Sprint 44 (decided first)

1. **The populist's reserve** (first A, then A again after a measurement): the reserve was not the blocker. Her three policies cost about 72,000 in her first season against about 31,000 of grants, so her cash falls to 0 in 3 to 5 seasons. A plan item now needs only its cost in cash for every rival; the reserve is for festivals alone. All three build the watchman's post at their first close from a treasury of 1,00,000 (`RivalTests.AlwaysLosingOnItsOwnIncome`, three styles); later items wait for cash, for the builder's borrowing, or for you to *Pay the share*. ADR 0251 G23 stands (only the builder borrows).
2. **The 200-seed money-loop sweep and the scripted lots buyer** (spec 040 AC-14, ADR 0247) are built in Sprint 45, at its end, with the favour-myself bot and the plant: one `GateTests` run. Sprint 46 repeats it with the real Town bot.
3. **The count opens as a forced card** for every poll, win or loss: at the first live moment after the close, after the away card, one button *See the count* (like the naming and match cards); time is not held. The bell stays.
4. **AC-12** (the treasury pays you only your lots' coupon and principal) and **AC-13** (the favour-myself bot, tenders) run in the same balance pass.

## US-167 plan check (spec 041 G26 to G30)

1. **G26 The ceiling.** The council never pays more than its own price today (the masons' 1,000 a mason-day, or the gang's 1,500 when no mason is free), called the *estimate*. The lowest of your bid, the two outside bids and the estimate wins; with no bid under the estimate the work is built as today and you win nothing (score 0).
2. **G27 The bids.** Yours: **85%, 90% or 95% of the estimate** (or *Don't bid*). The two outsiders each bid 85% to 115% of it in 5% steps, secretly. You win only when strictly below both and the estimate; a tie goes to the council. An outsider "winning" means you lost: the council builds as today, never a third builder. (Replaces 900/1,100/1,300 and 1,000 to 1,500.)
3. **G28 Your share.** Only works that raise land value carry one: the water tower, the drains, the lanes, a paved road and the highway junction (spec formula: your gain ÷ your gain + terminal fees). The hall, playground, watchman's post and collection post show "No share: it serves people, not land" and add 0. The share is your acres' gain ÷ all acres' gain, read on a copy with the work standing.
4. **G29 Roads.** Paving is tendered like any building work; a winning firm is paid the whole paving price (the council's and the district's parts), disclosed as *Related party*. Its mason-days leave the pool when the work is commissioned, even if the build starts after the sanction.
5. **G30 The inquiry.** A scandal above a score of 70 holds the next close's district grant: it is paid in full at the close after (`HeldGrant`), together with that season's own. A thin treasury can go unpaid for one close; the close forecast shows the held amount.

## Set in the story without a question

- The outsiders' bids are rolled when the command is applied, keyed by the sim second, so a card's preview does not reveal the result (the card shows the chance, not the outcome); `TenderTests.PreviewDoesNotReveal`.
- The tender's money is two ledger lines naming each other: the treasury's *Works to your firm (tender)* and the firm's *Council contract*; the wall's sweep (spec 021 AC-11) allows exactly these and no other flow to you.
- A score adds when the work is commissioned, not when it is built; a tender win adds +10 on top of the work's share; widening adds +20 when the parcel is yours (one parcel a command).
- The rival chair's works are built as today (no tender, no firm).
- Save schema 36 holds the score, the scandals this term, the held grant and the day of the last roll.
