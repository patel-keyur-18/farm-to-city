# 0205. Sprint 35 independent review

- **Date:** 2026-12-04
- **Status:** Accepted (finding 1's fix approved by the owner at Preview 43, 2026-12-04)
- **Sprint:** 35 (US-286 the pass over every screen, ADR 0203; US-287 dropped, ADR 0204)

## Context

The owner's rule (2026-11-18): once a sprint's stories are built and approved, an independent agent reviews the whole sprint against its plan before the pull request. The agent ran on Opus 5.5 at high effort and was read only. Its plan was `sprints.md` and spec 033. It checked for anything missed, stale or out of scope, and that every acceptance criterion has a test that would catch broken code. It built the solution and ran `Sim.View.Tests` (528), `Sim.Core.Tests` without Balance and Perf (975) and `Game.Services.Tests` (9); all passed.

## Findings

There was no blocker. The review raised 2 important findings and 8 minor ones.

### Important (both fixed)

| # | Finding | Fix |
| --- | --- | --- |
| 1 | **The overlay key still covered round buttons.** Text size scales the whole panel, and the HUD sits inside the safe area. On the iPhone 13 the HUD is 1,883 units wide at Normal text and 1,506 at Large. At Normal, Businesses starts at 1,195, while the key runs from 425 to 1,231 (covered by 36 units). At Large the key covers Businesses, Orders and part of People. ADR 0203's "the iPhone 13 is wider" left out the safe area. AC-17's test checked only the Editor's 100% width. | **B (the owner, Preview 43, https://claude.ai/artifact/8PWGXvcmAtgXBVWavDy6cb):** while an overlay is up, People, Orders and Businesses step aside (`HudPresenter.ShowRoundButtons`). Menu and the green Close button stay, and the key keeps its place. Every way an overlay ends goes through `EndOverlay`, so the buttons always come back. `OverlayLookTests.KeyClearsTheRoundButtons` now reads the HUD's offsets from `HudPresenter` and checks the iPhone 13's safe width and a 16:9 width at 80, 100 and 125%. It was broken twice (the step-aside removed; the key moved to 1,100) and caught both. Editor check by scripted touch at 100% and 125%: the buttons step aside, come back on Close, and come back when a sheet ends the overlay (`docs/art/s35-review-key-100.png`, `-key-125.png`, `-closed-125.png`). |
| 2 | **The event card and the town veil had never been looked at.** Sprint 34 recoloured both, but the checklist called them "unchanged". | Captured in the Editor. A Price boom event rolled on day 2 in the Township (`s35-review-event-card.png`). The town veil was put up by script over it (`s35-review-town-veil.png`); its text reads at about 6:1 on the darkened sheet. No amber disaster rolled; its colours are in the skin's contrast test. The checklist rows were corrected. |

### Minor (all fixed)

3. STATUS's sprint row said 8 points; it now says 5.
4. The E21 total in `epics.md` was 109; it is now 106 (F21.4 at 77).
5. Spec 033 §3.7 gap 6 said "from just right of the bell"; it now says "just past Collect all", as built.
6. Three tests would pass on broken code. Each was strengthened, then broken once and caught:
   - `PlateOnlyForMapPictures` repeated the rule it tested. It now checks sprites the lists really ask for, each one in the manifest.
   - `LockedTileKeepsItsReason` now checks the exact call, the exact colour of the title and of the reason, and the fade's value.
   - `ChooserTextIsReadable` now checks that the name and the subtitle are in `ink`.
7. The two items cut under spec 033 §11 (the nudges' and toasts' extra pass, and a disabled button's reason that leaves one word on a line) were added to F21.4's backlog. The sprint goal now says the guide's pass was cut.
8. Spec 033 §3.8 sent the neighbour named Kamla to a backlog entry that didn't exist. It now says the name stays (ADR 0204).
9. The Sprint 35 heading in `sprints.md` still named Dadi; it now says she was dropped.
10. `SheetLayoutCheck` suggested saving captures under `Assets/Temp`, which Unity imports. It now suggests `Temp/sheets`, and `.gitignore` ignores `Assets/Temp`.

## Known limit

On a 4:3 iPad at Large text (1,330 units) the key would still touch Menu. That hardware is untested (ADR 0026). This is flagged, not fixed.

## Consequences

An overlay's key covers no HUD button on the iPhone 13 at any text size. ADR 0203's claim about the iPhone's width is corrected here. No rule, content or save changed, so the golden replays do not move.
