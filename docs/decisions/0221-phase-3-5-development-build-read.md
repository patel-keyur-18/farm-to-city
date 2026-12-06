# 0221. The Phase 3.5 Development build read; the memory gauge deferred again

- **Date:** 2026-12-06
- **Status:** Accepted (the owner's report, 2026-12-06)
- **Spec:** none (a build sprint, no new feature); ADR 0171 §3, ADR 0198, ADR 0094

## Context

Sprint 38 is the Phase 3.5 Development build for the iPhone 13. It carries everything since the last device read (ADR 0198): the UI skin and icons (Sprint 34), the pass over every screen (Sprint 35), names, the loader, the founder's home and people indoors (Sprint 36), and the founder's family (Sprint 37, save schema 28). The plan check (2026-12-06) proposed two stories (US-296 build and one checklist, US-297 the phone's read). The owner built and installed it himself before the checklist was written, and reported the results below.

## What the owner reported (2026-12-06)

| Item | Result |
| --- | --- |
| Build and install over the old app | Done by the owner; "everything looks fine" so far |
| Frame check (ADR 0094: main p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% over 25 ms) | Under the limits. The figures were not given and are not recorded here |
| Golden replays and every "Device only" row of `s34` to `s37` | Checked, all fine |
| Rows seen only by script in the Editor (confirm card, disaster card, weather, Overlays, town veil) | Fine as listed in the plan check; nothing reported |
| Xcode's Memory gauge (ADR 0198's open question) | **Deferred** |
| The two-pop-ups bug (F21.4 backlog) | Left out |

The build's commit was not given. The repository's `main` was at `d22d0d0a` (Sprint 37's merge) when Sprint 38 started.

## Decision

1. **Sprint 38 is closed on the owner's report.** No new checklist is written; the four checklists (`s34-ui-frames`, `s35-ui-pass`, `s36-names-home-loader`, `s37-founders-family`) carry their "Device only" results.
2. **The memory question stays open** (ADR 0198 unchanged). Computed sprite memory is now 270.7 MB for 602 pictures (it was 262 MB for 581), plus the UI's icons; 320 MB is a target. It is read when the phone shows memory trouble (a warning, iOS closing the app, stutter as a town grows) or before more art is added.
3. **The older unticked device rows** (`s26`, `s28`, `s29`: tap targets, the 72 h away advance, switching towns, the save pause, the clock match) stay the owner's to tick; none was reported failing.
4. **The two-pop-ups bug stays in F21.4's backlog.**
5. **No pull request.** The owner asked for none for this sprint; the docs are committed on `sprint/38-dev-build` and not pushed to `main`.

## Consequences

- ADR 0171 §3's deferral is met: both frame-time p95s and the phone's golden replays are read on the Phase 3.5 build.
- Findings from the owner's continuing play are ad hoc tasks, as before.
