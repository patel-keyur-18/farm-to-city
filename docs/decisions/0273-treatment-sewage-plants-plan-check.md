# ADR 0273: US-315 plan check: the district runs the treatment and sewage plants, built without the old step

Date: 2026-12-22. Status: accepted (owner, one question per message). Amends spec 042 §3.5.

## Context

Six bot towns measured after both stations are built: in a typical season the treasury is between 32,000 short and 92,000 over, mostly near zero. The spec's two
plants with town-paid operators cost 47,000 a season (42,000 more than the tower and drains they stop). Building is not the problem: the towns hold 8 lakh or
more. None of the six towns had built the water tower or the drains, because the pond and wells already give water.

## Decisions

1. **The district's water department runs both plants and pays the operators**, like the police (ADR 0270). The town pays the whole build and the upkeep
   (treatment 3,00,000 and 5,000 a season; sewage 2,40,000 and 4,000 a season): about 4,000 a season more than the tower and drains.
2. **The plants can be built directly.** A water tower or drains that already stand stay as a backup and count again when a plant is not working; with none, there
   is no backup.

Rejected: a water charge on households (a new mechanic), keeping the spec (only rich towns could run them), and requiring the old step first.

## Consequences

- No operator lines in the budget; the plants' `not working` is the grid missing (treatment) or the Utilities condition under the floor.
- The river (spec 042 §3.6) is unchanged: a town with no drains and no sewage plant is murky from the Town.
