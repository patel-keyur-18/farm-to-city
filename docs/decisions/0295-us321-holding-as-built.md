# 0295. US-321 as built: the holding

- Date: 2026-12-23
- Status: Proposed (waits for the owner's approval of US-321)
- Deciders: Claude (as built); the owner (Preview 53)
- Related: spec 043 §3.6, ADR 0294 (plan check)

## Decision

- `HoldingRules` and `Holding` (on `BusinessesState`): the general manager, paid from your cash; each business's `HoldingSince`, last figures and `HoldingReported`. Schema 39, hashed once used.
- Commands `HireGeneralManager`, `DismissGeneralManager`, `JoinHolding`, `LeaveHolding`, `SetHoldingTarget`; the board's post at place −4.
- At each close: what each bought from outside since it joined comes back (ledger lines in `HoldingRules.Bought`), then his share, then each business against the target. The new wage after the loans.
- Screens: the board's tab and offer, their section and each business's row on *Businesses*, the report, the card and set-by rows on a business, the next-close line, the card that lets them go.

Differences from Preview 53:

- The group's button reads *Remove*, not *Take out*: the cash button above it already says *Take out*.
- The lower offer says they may hold out for their figure; "work less gladly" was wrong, as they have no mood.
- The pronoun is *they*: an applicant may be a woman.

Also fixed: the stall's evening note could read "+0.0 kg" (US-325).

## Checked

`HoldingTests` (AC-9: `Span`, `Pay`, `Report`), `HoldingViewTests`. Editor by scripted touch: the board tab, applicant *Why?*, offer and card, hiring, *Businesses* with and without them, adding, the three *Why?*s, changing the target, a shop's card and settings, the next-close line, the report and its *Why?*s, letting them go by holding. `SheetLayoutCheck` clean at 80, 100 and 125%. Render reading: no metric grew over 10%.

Not done: the exploit and target checks (`GateTests.Services`, 200 seeds) run in the sprint's balance pass.
