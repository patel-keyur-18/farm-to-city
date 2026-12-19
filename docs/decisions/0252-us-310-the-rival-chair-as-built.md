# 0252. US-310 the rival chair, opposition and the way back as built

- Status: Accepted
- Date: 2026-12-19
- Deciders: the owner (Preview 34); Claude
- Related: spec 041 §3.5 to §3.7, AC-6 to AC-8; ADRs 0251, 0250, 0227

## What was built

1. **Who takes the chair.** `RivalRules.Choose` reads your card in three categories, taxes (house, business and fee points), services and jobs (jobs and departments) and approval (its shortfall under the winning bar, plus scandals); the most negative wins, a tie in that order. The rivals are `content/elections.json` `rivals` (`RivalChairDef`): the tax-cutter Harbans Lal, the builder Mohan Reddy, the populist Savitri Devi, each with their rates, the policies they end and add, whether they borrow, the reserve they keep in hand and whether they hold festivals.
2. **Opposition.** `PoliticsState` gains `Rival`, `OutSince`, `Shares`, `Motion` and `LastStart`; `PollRecord` gains `Chair`, `Rival`, `RivalShare`, `Reputation` (schema 35). The chair changes only when you press *See the count* (`ElectionRules.SetChair`: neutral council, grant lapsed, approval back to 50, shares and motion cleared). `ElectionRules.Guard` returns `NotTheChair` for every chair command; the reason names the holder (`ViewContext.Reject`). Petitions move no approval in opposition.
3. **What the rival does.** `RivalRules.AtClose`, at every close, away or not: the budget at each department's needs, their rates and policies through the same rules as yours, public posts filled, at most one plan item a game year from the treasury's cash above their reserve (the builder may borrow while the debt cost stays under half the limit, a bond before a loan), a festival for the populist. `RivalActed` is the away row; a rate applies from the next close.
4. **The council plan.** `plan` in `elections.json`: the watchman's post, then the highway junction. `PayPlanShare` gives the work's cost to the treasury and starts it at once (tried on a copy first); it does not use the rival's start for the year.
5. **The way back.** At a poll under a rival your share is 100 minus their share (the same card read at each close) plus half your employer reputation above 50, plus the swing. A motion (`FileMotion`) needs 8 seasons in opposition, the rival's share under 45 at 2 closes in a row and an employer reputation of 55; it carries at the next close (`MotionCarried`). Winning either way gives a neutral council (a poll's mood by its share) and 50 approval.
6. **Screens (Preview 34, approved).** The lost count; the Town life section in opposition (the chair, the motion, the way-back share); the council hall's section (rival, rates, budget, the plan with *Pay the share*, *File motion*); a banner on the taxes, policies, treasury, utility and junction sheets; the junction's ways to pay (town money greyed, *Pay the council's share yourself*); the two cards; the chair's and the motion's *Why?*; the bell (a motion you can file, a poll tomorrow); the away rows; the won-back count; the Chronicle's lost and won-back lines (a poll or a motion); the Codex card *In opposition*. The Town life approval note and its *Why?* no longer say approval changes no vote (stale since US-164).
7. **Balance (200 seeds are too slow here; 60 seeds measured).** The stand-in competent bot (`GateTests.Elections`) has no Town gate jobs engine, so its *Jobs in town* line is 12 to 18% and reads −5: 17 of 56 polls were lost raw (median share 52). With the gate's jobs line (+5) none was lost. The assertion is on the gate-adjusted reading (at most 15%); the real Town bot is Sprint 46. `RivalTests.AlwaysLosing` shows all three rivals build the plan in 16 seasons with the treasury never below zero.

## Added at the sprint's independent review (Opus 5.5)

- **An unseen count is applied at the next poll at the latest** (`ElectionRules.AtClose` calls `See` first): ignoring the bell can no longer dodge a loss. Test `RivalTests.UnseenCountApplied`.
- **The populist sets the default rates** (1.6%, 10%, 0), as spec 041 §3.5 says; before she kept whatever you had.
- **No motion in the season of a poll** (`NoMotionInPollSeason`); a poll lost to the rival who already holds the chair reads "stays lost" in the Chronicle; the Codex card *A mandate* no longer fires on a lost poll; the away row names the fee; the bell leaves out petitions and the planner's line in opposition; the `GateTests.Elections` default is 60 seeds with a `Polled` flag.
- **Flagged to the owner:** on a small town's income (`AlwaysLosingOnItsOwnIncome`) the tax-cutter and the builder build the watchman's post, but the populist (meals, subsidy, rent control, two seasons in hand) never does: her cash stays under her reserve. *Pay the share* is the way through, so nothing is blocked, but "the rival builds the plan" is only true for two of three. Options: a smaller populist reserve, or her plan items ignoring it. The 200-seed money-loop sweep and the scripted lots buyer promised in spec 040 AC-14 and ADR 0247 are not built; they move to Sprint 46 with the Town bot. The spec 041 §5 events `PollAnnounced` and `MotionAvailable` were not built (the bell carries them).

## Not built, left to later

Scandals feed `Scandals` once US-167 lands (Sprint 45); the tender and the favour-myself bot are Sprint 45 (AC-9, AC-13). The advisor's planner line still says "raise the budget" in opposition.

## Checks

`RivalTests` (18), `RivalViewTests` (13), `GateTests.Elections`, Codex and Chronicle tests widened; Sim.View 640, Game.Services 9, a wide Sim.Core subset 1,172 (one failure by design: the schema 35 fixtures wait for the sprint's end). The Editor by scripted touch on the owner's town with a forced lost poll: the count, the Town life tab, the hall, both cards, the junction's ways to pay, the bell, the motion filed and carried at the close, the Chronicle; `SheetLayoutCheck` 114 sheets, 0 problems; `RenderStats` recorded (first reading of this framing, no growth to compare). Captures `docs/art/s44-310-*.png`.
