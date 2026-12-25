# 0314. Sprint 51 is the checks and the builds; the Town playtest runs beside Phase 4B

- Date: 2026-12-25
- Status: Accepted (owner)
- Related: ADR 0226 §15 (amended), ADR 0171 (the same choice for Phase 3)

## Decision

1. **Sprint 51** goes through every Phase 4 checklist (s40, s42 to s50) row by row in the Unity Editor by scripted touch, each a pass or a fail. Everything is checked first; then every failure is fixed properly and checked again. A change to a rule or a screen's design goes to the owner before it is made.
2. **Then the owner** makes the Development build and does the device-only rows (frame rate, memory, heat, touch, notifications, files, the golden replays on the phone). The Release build comes last (US-332.T4).
3. **The 4-week Town playtest (US-336, US-337) has no sprint number.** The owner plays beside Phase 4B; findings are ad hoc work; the Town gate is still decided at the end of the four weeks.
4. **Sprint 52 onwards is Phase 4B**, its code included. This amends ADR 0226 §15, under which 4B's code waited for the gate: a missed gate may mean some 4B work is redone.
