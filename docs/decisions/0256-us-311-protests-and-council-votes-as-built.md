# 0256. US-311 protests and council votes as built

- Status: Accepted (waits for the owner's review of the story)
- Date: 2026-12-19
- Deciders: the owner (Preview 36); Claude
- Related: spec 041 §3.10, AC-11; ADRs 0255, 0227, 0004, 0108

## What was built

1. **The revision vote (`CouncilRules`).** Under a hostile council (`Mood` Hostile, you in the chair) the Monsoon window's `SetBudget` stages the change (`PoliticsState.Staged`, −1 for none) instead of writing it; setting a department back to its amount in force clears its entry. `PutRevision` puts every staged change to one vote that passes with a chance equal to the live approval (0 to 100, one draw on `RngStream.Votes`, keyed by the sim second); a pass applies all, a failure drops all, and the window closes either way (`CouncilVoted`). `AcceptBudget` with changes waiting is refused (`VoteNeeded`); if the council has turned friendly meanwhile, the changes stand. A Spring (set) window is never voted on; a window left unvoted clears its staged changes at the next close. `PutRevision` is a chair command (refused in opposition) and a copy made by `Preview` draws nothing.
2. **Protests (`PetitionRules`).** A petition that would end *Ignored* while the council is hostile stays open as a protest (`TownPetition.Protest`, `ProtestClose`) for at most 4 more closes (`protest.closes`); a promise, a decline (→ Declined), the need being met (→ Done) or the council turning friendly ends it; otherwise it ends *Ignored* (−2). While any protest runs every household's happiness is −3 (`protest.happiness`), once however many (`HappinessRules`, `CouncilRules.Loss`).
3. **Save schema 36.** `Staged` in `PoliticsState`'s conflict block and the petition's two fields, each hashed only once used (`ConflictDefault` includes `!HasStaged`).
4. **Screens (Preview 36).** The Budget strip says the chance ("55 in 100 pass"), offers *Accept* with nothing waiting and *Put to the council* with changes waiting; a department row says *Wanted … waits for the vote*; the change sheet starts at what you wanted and says it waits (or that this sets it back); the vote's confirm card (each change in force → wanted, approval, chance, one sentence, one line of buttons); a toast with the result and its chance; the *Why?* `councilChance`; the Town life petition row in a warning tone with the closes left, its *Why?* line, the town and household happiness *Why?* rows; an Urgent bell line for a protest; away rows for a protest that began or ended while away; up to 6 adults (one a household) of the households with the need stand before the council hall 7:00 to 19:00 (not in rain, not in the day's worst heat, not on a festival's or poll day), drawn as the festival's crowd is (`MapView.ProtestCrowd`).

## Differences from Preview 36

- The petition row has no *Protest* badge: a badge takes the place of the *Promise* button (found in the Editor), so the protest is the row's red note alone; Promise and Decline stay.
- The *Why?* of the chance is on the strip's **?** (not a separate row); the map crowd is one adult a household, up to 6 households, hands and stall keepers at their posts excluded.
- `ProtestStarted` and `ProtestEnded` are away-card events (the bell's line comes from the petition itself); `CouncilVoted` is a toast only (a vote is only ever your own action).

## Checks

`CouncilTests` (8), `CouncilViewTests` (6); Sim.Core subsets and Sim.View 658, Game.Services 9 pass (the full Sim.Core run is at the sprint's end). The Editor by scripted touch on the owner's town taken to the Town with a hostile council (saves restored and diffed identical): the strip with nothing and with a change waiting, the slider's note, the row, the vote card, a failed vote's and a passed vote's toast, the petition row with Promise and Decline, the decline card, the protest's *Why?*, the bell line, a protester standing at the hall plot; `SheetLayoutCheck` 115 sheets, 0 problems; render statistics recorded (all 1,182 draw calls, village 348, farm 189: no growth). Captures `docs/art/s45-311-*.png`.

## Flagged

- A tap on a protester at the hall was not confirmed in the Editor (the scripted tap landed on a neighbouring farm; the person is the same `citizen:` picture the festival crowd uses, whose tap opens the household).
- Protest and vote chances need the stand-in bot's measured approval at the sprint's end (balance pass): approval is already the election's first line, so a hostile council costs nothing the player does not already earn.
