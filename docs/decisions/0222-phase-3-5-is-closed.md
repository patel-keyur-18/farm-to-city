# 0222. Phase 3.5 is closed

- **Date:** 2026-12-06
- **Status:** Accepted (the owner, 2026-12-06)
- **Related:** ADR 0172 (the phase's plan), 0171 (Phase 3's close, the model), 0106, 0198, 0221

## Context

ADR 0172 opened one ad hoc phase between Phase 3 and Phase 4, tracked under the GitHub milestone `Phase 3.5 · Ad hoc`. It set no exit gate: the owner reviews each sprint, and "Phase 4 starts after this phase's last pull request is merged". Sprints 28 to 37 built the phase's work and Sprint 38 read it on the iPhone 13 (ADR 0221). The owner asked whether the phase is closed.

## What the phase delivered

| Sprints | Work | ADR |
| --- | --- | --- |
| 28 | UI fixes, one business run by you, the Businesses hub, supply between businesses, a hand growing for the stall | 0172 to 0177 |
| 29 | Two towns, notifications from both | 0178 to 0181 |
| 30 to 33 | The realistic graphics redesign (spec 032): ground, crops, trees, people, animals, machines, your farm, businesses, the village, marks and effects | 0180 to 0199 |
| 34 and 35 | The UI skin, 78 icons and the pass over every screen (spec 033) | 0200 to 0205 |
| 36 | Names, the loader, the founder's home, people indoors (spec 034) | 0206 to 0212 |
| 37 | The founder's family (spec 035) | 0213 to 0220 |
| 38 | The Development build read on the phone | 0221 |

Every sprint had its independent review and its pull request, and the owner merged them. Sprint 38's pull request (#49) is the last.

## Decision

1. **Phase 3.5 is closed** when pull request #49 is merged. The milestone `Phase 3.5 · Ad hoc` is closed on GitHub by the owner.
2. **Phase 4's planning and spec writing begin only when the owner says so**; Phase 4 code waits for approved specs (ADR 0019).
3. **Open items carried, none a blocker:**
   - the phone's memory gauge (ADR 0198, deferred again by ADR 0221);
   - the F21.4 backlog (the two pop-ups drawn over each other, the empty yard sheet, the Crime overlay's stale line, the nudges' and toasts' extra pass, a disabled button's reason with one word on its own line);
   - the older unticked device rows of `s26`, `s28` and `s29`;
   - Phase 1, 2 and 3's part B (fresh players), before Launch, and Phase 3's A2 to A5 as the owner's play (ADR 0171).
4. **New findings are ad hoc tasks**, brought to the owner for approval; they do not reopen the phase.

## Consequences

- STATUS, `epics.md`, the GDD's phase table and the CLAUDE.md table carry this result. F21.1, F21.2 and F21.6 are marked Done and F21.4 Done with its backlog open.
- The next session starts from `main` with this phase closed and no sprint planned.
