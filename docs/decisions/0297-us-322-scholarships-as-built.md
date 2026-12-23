# 0297. US-322 as built: scholarships and locally trained professionals

- Date: 2026-12-23
- Status: Proposed (waiting for the owner's review)
- Deciders: Claude (as built); the owner (Preview 54)
- Related: spec 043 §3.7, ADR 0296 (plan check)

## Decision

- `ScholarshipRules` and `Scholarship` (on `CitizensState`, with this close's offers), schema 39, hashed once used; numbers in `content/scholarships.json`.
- Commands `SponsorStudent`, `DeclineScholarship`, `StopScholarship`, `AnswerScholarPost`. At the close, after the wages and the school: a season of study is paid or the student comes home, the bonded are checked for their post, new graduates are offered.
- No new job value: a student or waiting professional is kept out of other work by their scholarship.
- Screens: the card at a close, the subjects, *Your students* in the secondary school's sheet, the card when a graduate is back, the confirm cards, the citizen card's job, the hiring board's line, the away rows, the Codex card *Scholarship and bond* (the 41st).

Differences from Preview 54:

- The two cards are sheets (a close button, the buttons along the bottom), as the election count is.
- The subjects use the game's own pictures.
- A tap on a student's row opens their citizen card.
- A subject whose job already has someone on the way says so.

Also fixed: a refresh landing while a sheet slid away brought it back and then lost track of it (every sheet that closes after a button, not only these).

## Checked

`ScholarshipTests` (AC-10: `Offer`, `Study`, `Bond`, and `Nurse`, `Post`, `Engineer`, `Doctor`, `Saved`), `ScholarshipViewTests`. Editor by scripted touch: the card, its *Why?*, the subjects and their *Why?*, the sponsor card, *Your students*, the stop card, the return card and its *Why?*, give the job, the citizen card, the hiring board, the away row and its *Why?*, the Codex card. `SheetLayoutCheck` clean at 80, 100 and 125% with the scholarship sheets queued by hand (its tile sampling skips the school), the two confirm cards at 125%. Render reading: no metric grew over 10%.

Not done: the schema 39 fixture and the exploit and target checks (`GateTests.Services`, 200 seeds) run at the sprint's end.
