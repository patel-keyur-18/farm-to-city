# 0300. US-326 as built: who works the plough and the tractor

- Status: Accepted (owner approved Preview 55, 2026-12-24)
- Date: 2026-12-24
- Deciders: Claude (as built); the owner (Preview 55)
- Related: ADR 0299 (plan check), ADR 0137; spec 044

## Context

Spec 044 was built as ADR 0299 sets out. Building and checking it on screen settled some details.

## Decision

1. **Diesel with the naming.** A purchase with nobody named buys no diesel; the first naming in a season pays it. So "Decide later" costs no diesel, and naming later is not free.
2. **You drive first.** The machine takes your hours before day labour, which gets its share of what is left.
3. **An idle tractor's trolley does not go to the mandi:** it is not running.
4. **The row on Menu → Equipment** weighs your own fields' hours against what they save; neighbours' hours are shown apart.
5. **"Who works it?" is one sheet** for buying (cash or loan), leasing and changing, with rows and two bottom buttons; no second confirm card. With word already out for an operator, its button opens the hiring board.
6. **An offer's confirm card is worked out, never read off a preview** of the command: a preview rolls the applicant's answer, and a refusal showed as "0 coins". It shows the cost (wage, and for an operator the diesel) and the cash after it: yours, or the business's own (with any overdraft) for a business's worker or manager. This was wrong for every offer of work.
7. A commuting operator has no citizen card, as a commuter at a business: the Equipment sheet is where you see and change them.

## Consequences

- Save schema 40; fixtures at the sprint's end.
- The tool bot that buys a tractor names a hand, else the founder. The balance sweeps run at the sprint's end (spec 044 §9, AC-15).
- Differences from Preview 55: the picker's choices have a Pick or Chosen button where the preview drew a tick; the hiring board's driver rows are the board's usual rows.
