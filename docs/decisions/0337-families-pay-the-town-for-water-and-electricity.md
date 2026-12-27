# 0337. Families pay the town for water and electricity

- Date: 2026-12-27
- Status: Accepted (owner; five questions closed one per message). Amends ADR 0273, which had rejected a water charge
- Related: spec 045, ADR 0130, ADR 0334

## Context

The treasury runs the water tower, the treatment plant, the generator and the grid, and gets nothing back from the homes that use them. Taxes and grants paid for them, part of it the player's own house tax. The owner asked for bills paid by the people in the houses, never by the player, into the town treasury.

## Decision

1. **Who pays for water (G1):** with a water tower only the homes it supplies; homes by the pond or a well draw it free. Once a treatment plant works, every home, because it cleans everyone's water.
2. **The price (G2, G4):** set by the game, 100 coins a season for each, following prices and the strength of the service. Nothing for the player to set.
3. **A family that can't pay (G3)** is let off, with no debt and no cut-off. The bill comes after food and rent, so it takes neither.
4. **A hand's family living free in your house (G5)** pays its own bills. The player's home, empty houses and huts pay nothing.

Rejected: billing every home from the tower on (most would pay for nothing new), a price the player chooses (one more setting for a small sum), debts (rules for the poorest families' small sums), 150 and 250 coins (the services would earn the town a profit), and the player paying for a hand's family.

## Consequences

- Measured on saved towns: both bills take about 2% of what a middle family has left; a Township with the grid earns about a tenth more; the largest Town's users pay for most of its utilities.
- Two new town incomes and a household's two set-aside bills: save schema 41.
- A rule and numbers change, so `balance.yml` runs at 200 seeds on the branch (ADR 0333). A price change comes to the owner first.
