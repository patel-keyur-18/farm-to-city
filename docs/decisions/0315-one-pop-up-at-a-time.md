# 0315. Pop-ups open one at a time

- Date: 2026-12-25
- Status: Accepted (owner)
- Related: ADR 0043, ADR 0046 (the away card)

## Context

Everything a season's close, an absence or an era change had to say opened at once: the season report, the away card, leases, workers' cards, scholarships and letters lay up to three deep, each darkening the screen a little more, and could land over a sheet the player was using. The Township's banner was hidden behind the first budget card. The Sprint 51 Editor check found it on every busy close (finding A1).

## Options

- **A. One at a time**, in a set order, never over a sheet the player has open (recommended).
- B. Keep them as they are and only darken the screen once.

## Decision

Option A.

1. A pop-up opens only when nothing else is open: no sheet, no card, no letter, no era banner.
2. The order is: what an answer led to, the *While you were away* card, the season report, cards and sheets that need an answer, and last Dadi's letters.
3. Nothing is lost: what waits is asked again when its turn comes, and is skipped only when it no longer stands (its time ran out and its default applied, or it was answered elsewhere). Only the newest report and away card wait.
4. A town switch empties the queue with the town it belonged to.
5. No pop-up looks different. A close with nothing else waiting behaves as before.

## Consequences

- `PopUpQueue` (`Sim.View`) keeps the order; `GameRoot.PopUps.cs` asks it four times a second. New pop-ups are queued there and never opened directly.
- Tested by `OnePopUpTests`, and in the Editor on a close with 27 pop-ups waiting.
- No save or rule change.
