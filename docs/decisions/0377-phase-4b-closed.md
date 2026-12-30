# 0377. Phase 4B is closed; the City playtest runs at the owner's pace

- **Date:** 2026-12-30
- **Status:** Accepted (the owner, 2026-12-30), in force when pull request #80 is merged
- **Amends:** ADR 0341 §13 (4B's exit gate)
- **Related:** ADR 0171 and 0222 (Phases 3 and 3.5, the model), 0094, 0314, 0340, 0374, 0375

## Context

ADR 0341 §13 set 4B's gate: the owner's four-week playtest beside Phase 5, 2,500 people at 60 fps on the iPhone 13 with 72 hours away in under 2 seconds, the City on about day 400, and ADR 0016's 20% rule with no money loop on 1,000 towns. Sprints 52 to 58 built everything planned. The owner asked to close the phase once the last pull request is merged, and to play at their own pace.

## The gate

| Item | Result | Evidence |
| --- | --- | --- |
| The City on about day 400, never stuck | **Pass** | 1,500 people on day 389 to 392 in the middle, in five groups of 200 towns (ADR 0374) |
| ADR 0016's 20% rule, no money loop | **Pass** | 1,000 towns: the ways to play 1.075 to 1.088, the older rule 1.195 of 1.20 (ADR 0374) |
| The phone: 60 fps, memory, golden replays | **Pass in the owner's Township** | Main p95 at most 7.11 ms, GPU 6.92 ms, 1,179 MB to spare with all 804 pictures loaded (2026-12-30) |
| The phone in a City of 2,400 to 2,500 people, and 72 hours away there | **Deferred** | The owner: when their own town gets there. In the Editor and on the Mac the City runs, and 72 hours away at 5,000 people takes 0.2 s (`SpeedTests`, ADR 0343) |
| The four-week playtest (US-360) | **Open, at the owner's pace** | `docs/test-checklists/s58-city-playtest.md` |

## Decision

1. **Phase 4B is closed** when pull request #80 is merged.
2. **The City playtest has no end date and holds nothing back.** What it finds is an ad hoc fix, or a rule change brought to the owner. US-361 tunes from it when it is done.
3. **The large City's phone figures wait** until the owner's town gets there. The Release build has no developer panel, so the measurement needs a Development build then; a failure is a Phase 4B fix, whatever has been added since.
4. **Phase 5's planning begins only on the owner's word.**

## Risk accepted

If the large City runs slowly on the phone, it is found later, with more built on top.
