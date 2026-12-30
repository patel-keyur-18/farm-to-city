# 0377. Phase 4 is closed, both halves; its playtests run at the owner's pace

- **Date:** 2026-12-30
- **Status:** Accepted (the owner, 2026-12-30), in force when pull request #80 is merged
- **Amends:** ADR 0226 §15 (4A's exit gate, part A) and ADR 0341 §13 (4B's exit gate)
- **Related:** ADR 0171 and 0222 (Phases 3 and 3.5, the model), 0094, 0314, 0340, 0374, 0375

## Context

ADR 0341 §13 set 4B's gate: the owner's four-week playtest beside Phase 5, 2,500 people at 60 fps on the iPhone 13 with 72 hours away in under 2 seconds, the City on about day 400, and ADR 0016's 20% rule with no money loop on 1,000 towns. Sprints 52 to 58 built everything planned. The owner asked to close the phase once the last pull request is merged, and to play at their own pace.

4A (the Town) still had its own four weeks of play and gate decision open (US-336, US-337), beside 4B since ADR 0314. The owner closed it the same way (2026-12-30).

## 4A, the Town gate (ADR 0226 §15, part A)

| Item | Result | Evidence |
| --- | --- | --- |
| A1 the bots' pace | **Pass** | The Town on day 254 in the middle, in five groups of 200 towns; the target is about day 260 (ADR 0269, 0374) |
| A2 the Town and its first election, A3 a reason to return, A5 the owner's explanations | **Open, at the owner's pace** | `docs/test-checklists/s50-town-playtest.md`; the City playtest starts from a finished Town, so becoming a Town and the first election are seen only in the owner's own town or the Town playtest town |
| A4 no blocker | **None reported** | The owner's play since 2026-12-25; what was found is fixed (ADRs 0320 to 0339, 0365) |
| A6 the phone | **Pass** | ADR 0319, 0340 and the figures below |
| A7 no exploits | **Pass** | ADR 0313, and 1,000 towns (ADR 0374) |

## 4B, the City gate (ADR 0341 §13)

| Item | Result | Evidence |
| --- | --- | --- |
| The City on about day 400, never stuck | **Pass** | 1,500 people on day 389 to 392 in the middle, in five groups of 200 towns (ADR 0374) |
| ADR 0016's 20% rule, no money loop | **Pass** | 1,000 towns: the ways to play 1.075 to 1.088, the older rule 1.195 of 1.20 (ADR 0374) |
| The phone: 60 fps, memory, golden replays | **Pass in the owner's Township** | Main p95 at most 7.11 ms, GPU 6.92 ms, 1,179 MB to spare with all 804 pictures loaded (2026-12-30) |
| The phone in a City of 2,400 to 2,500 people, and 72 hours away there | **Deferred** | The owner: when their own town gets there. In the Editor and on the Mac the City runs, and 72 hours away at 5,000 people takes 0.2 s (`SpeedTests`, ADR 0343) |
| The four-week playtest (US-360) | **Open, at the owner's pace** | `docs/test-checklists/s58-city-playtest.md` |

## Decision

1. **Phase 4 is closed, 4A and 4B,** when pull request #80 is merged. This is the gate decision of US-337 and US-361.
2. **Both playtests (US-336, US-360) have no end date and hold nothing back.** What they find is an ad hoc fix, or a rule change brought to the owner. Part B, fresh players, stays open before Launch, with Phases 1 to 3's.
3. **The large City's phone figures wait** until the owner's town gets there. The Release build has no developer panel, so the measurement needs a Development build then; a failure is a Phase 4 fix, whatever has been added since.
4. **Phase 5's planning begins only on the owner's word.**

## Risk accepted

If the large City runs slowly on the phone, it is found later, with more built on top.
