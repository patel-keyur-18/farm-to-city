# 0321. The festival's page says what it costs, gives and takes, before, on and after its day

- Date: 2026-12-26
- Status: Accepted (owner, Preview 63, option A)
- Related: spec 026 §3.1 and §7 (amended), ADR 0147, ADR 0286
- Found by: the Phase 3 Editor check, A4, B7 to B14

## Context

A festival is a whole day on which the town's work stops, and the game hardly said so. The cost, the hours and what it does were below the fold and the green button had no price. Once booked, the page read "Tomorrow" and nothing more. The question before paying left out the festival's name, its hours, what is gained and what is given up. The bell had no hours; the green label on the day did nothing when tapped; the day after, nothing said it was over; the away card hid it under "and N more"; no phone note was sent. The words said "only the stalls and your hotel stay open", while every shop does, and "80 coins for each of 222 people" for a cost of 32,883.

## Options

- **A. A new page** (recommended): figures and choices first, and the same page after booking, on the day and the day after (Preview 63).
- B. Keep the page, put the price on the button and one block of text after booking.

## Decision

Option A.

1. *Planning* opens on three tiles, each with its *Why?*: **Cost**, **Happiness that day**, **Day of rest 0:00–24:00**. The three choices stand under them, named at their left. The button says the day and the price.
2. *On the day* names your own staffed businesses: who rests, what stays open, what sells more.
3. The question has the name, the hours, the place, what you gain, what you give up, the cost, and what the treasury (or you) has after, with whether the town still pays its bills.
4. *Booked*: when, where and what was paid, **Starts in** or **Ends in**, and the same *On the day*. *Over*: that it is over, what it gave, and the next festival and when its day can be chosen.
5. The bell has a line the day before, on the day and the day after, first among the notes, and on the first day of a season when none is booked. The green label on the map opens the page. The People page says who is resting. *When you're a Township* lists festivals.
6. The away card shows a festival right under the money, and a phone note is sent on the day's morning (`NotifyKind.FestivalDay`, information).
7. The words change, not the rule: every shop and a hotel stay open (`FestivalRules.StaysOpen`).

## Also fixed

A festival booked on a season's last days falls in the next season. A second one could then be booked over it: both were paid for and one was never held. `CanSchedule` now refuses while one is still to come.

## Consequences

- No number and no save format changes. The one rule change is the refusal above; it can only stop a payment for nothing.
- `SheetVm.Page` names a sheet's page, so one that takes another's place opens at its top. Choices use `replace:` and leave no back arrow.
- Tested by `FestivalViewTests` and `FestivalTests.BookedAcrossTheClose_OneAtATime`.
- The Monsoon festival's name (finding B15) is a separate decision.
