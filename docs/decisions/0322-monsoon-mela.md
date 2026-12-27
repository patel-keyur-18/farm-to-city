# 0322. The Monsoon festival is called Monsoon Mela

- Date: 2026-12-26
- Status: Accepted (owner)
- Related: ADR 0127 §1 (amended), ADR 0321, spec 026 §3.1
- Found by: the Phase 3 Editor check, B15

## Context

"Rain Night" runs the whole day, from 0:00 to 24:00, like the other three festivals. The name promises an evening, and the hands and mills have been resting since midnight.

## Options

- **A. Rename it *Monsoon Mela*** (recommended): same hours, cost and happiness.
- B. Keep the name and hold it from 18:00 to 24:00. It would cost 6 hours of work, not 24, for the same happiness, so it would need its own price or lift and a new balance run.

## Decision

Option A. Only the words change; the content id stays `rain_night`, and lines already in a town's Chronicle read the new name.
