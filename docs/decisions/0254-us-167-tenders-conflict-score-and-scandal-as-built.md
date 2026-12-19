# 0254. US-167 tenders, the conflict score and scandal as built

- Status: Accepted (waits for the owner's review of the story)
- Date: 2026-12-19
- Deciders: the owner (Preview 35); Claude
- Related: spec 041 §3.8, §3.9, §7, AC-9, AC-10; ADRs 0253, 0252, 0250, 0108

## What was built

1. **Tenders (`TenderRules`).** The council's estimate is the masons' price (or the gang's when no mason is free); your firm bids 85, 90 or 95% of it against two secret outside bids of 85 to 115% in 5s; you win only strictly below both and below the estimate (a tie goes to the council). A win pays your firm the bid at the commission, takes its mason-days from the pool then, and is written in both books (*Works built by your firm, by tender*, *A council contract won by tender*); a loss builds the work as today. The draw is keyed by the sim second the command applies at; `Simulation.Previewing` copies draw nothing, so a card never shows the result (`TenderTests.PreviewDoesNotReveal`). `CommissionWorks.Tender` and `PaveRoad.Tender` carry the bid; commands codec tags `CommissionWorksTender`, `PaveRoadTender`.
2. **Roads.** Paving is tendered the same way; a win pays the whole paving price at the commission, the build later starts with the firm (`RoadWayState.TenderPay`, `BuildQuote.Served`).
3. **The conflict score (`ConflictRules`).** Points at the commission: a work's share (the tower, drains, lanes, a paved road: your acres' land-value gain ÷ all acres', read on a copy with the work standing; the junction: your gain ÷ (your gain + fees)): 30 from 50%, 15 from 25%; +20 widening onto your parcel; +10 a tender win. In opposition nothing adds and the score only fades (5 a close). The roll is owed at each close in the chair and made once at the first live hour (or on return from away), whatever the number of closes missed.
4. **Scandal.** At a score over 40, (score − 40)%: a newspaper (`SeeScandal`), approval −8, the election card −8 for each scandal this term, the score halves; over 70 the inquiry holds the next close's grant, paid in full at the close after (`HeldGrant`, `GrantHeld`); a rich town's grant already waits, so nothing is held. `PoliticsState` schema 36 (`Conflict`, `TermScandals`, `ClosesToRoll`, `HeldGrant`, `HoldNextGrant`, `ScandalUnseen`, `ScandalScore`, `ScandalInquiry`), `FirmState` gains a *Council* kind, `RoadWayState.TenderPay`; each is hashed only once used.
5. **Screens (Preview 35).** *Who builds it* on the civic plots, the tower and drains and the road (the masons' row beside your three bids; with borrowing rows only the bids are added), your share and its points on every work that can lift land, the bid's confirm card (six rows, never the result), a toast with the outside bids, the Town life section, the newspaper and the count card that now open by themselves (`MaybeOpenPolitics`, once each, after the away card), the held grant on the This-season tab, *Council contracts* on the firm's sheet, *Built by your firm, by tender* in the books, two Chronicle kinds and two Codex cards (*Tenders*, *Conflict of interest*), and every number's *Why?*.
6. **Carry-ins.** The populist's reserve: a plan item needs only its cost in cash (the reserve is for festivals), ADR 0253.

## Differences from Preview 35

- The masons' row with its own Build shows only where nothing else has one (the civic plots and a utility that isn't paid by borrowing); on a sheet with *How to pay* rows only the bids are added, and they are paid from the town's cash.
- A road's bids are for the petition (the council's share, the district's part when sanctioned); *Pay in full* has no bid.
- The bid card has six rows (the materials and the cash now were cut: the card overflowed a 720-pixel screen), and the warning is one sentence.
- The newspaper is a sheet like the count (an X closes it; the Town life row *Read it* reopens it), not a free-standing card.

## Checks

`TenderTests` (9), `ConflictScoreTests` (10), `TenderViewTests` (10); Sim.View 652 and Game.Services 9 pass; a Sim.Core subset passes (the full run is at the sprint's end). The Editor by scripted touch on the owner's town taken to the Town (saves restored and diffed): the hall's sheet, the bid card, a lost and a won tender (the toasts, Codex *Tenders*), the newspaper opening by itself, the Town life section, the count card opening by itself after the season report with its scandals line; `SheetLayoutCheck` 120 sheets, 0 problems; render statistics recorded (all 1,162 draw calls, village 346: no growth; the farm view flags +14% triangles and 5 → 8 set-pass calls against the last reading, the Editor town's weather and time, no new art). Captures `docs/art/s45-167-*.png`.

## Flagged

- The newspaper has an X; closing it leaves the scandal unseen (the card does not reopen in the session; *Read it* does, and the next poll's card or a load opens it again).
- A rival chair's works never go to your firm (spec 041 §3.8); the favour-myself bot and AC-13 are at the sprint's end.
