# 0233. Every pop-up has one line of buttons; land matters are rows; the Land use overlay's colours

- Status: Accepted (the owner, 2026-12-11, at Preview 2)
- Date: 2026-12-11
- Deciders: Keyur Patel
- Amends: spec 008 (sheets), spec 024 §3.8 and ADR 0133 (overlays), spec 036 §7
- Stories: US-302 (the land screens), US-339 (every other pop-up)

## Context

Preview 2's field sheet carried five buttons on two lines. The owner: a second line takes too much of the pop-up.

## Decision

1. **Every pop-up has at most one line of buttons**, at 80, 100 and 125% text. Anything more is a row with its own button. `SheetLayoutCheck` reports a second line.
2. **An empty field of yours:** *Use* (Change; Widen plan beside it when outside the plan), *Lease out* (Lease) and *Family house* (Build) are rows on top; the bottom keeps farm work (Sow, Plant an orchard).
3. **Family house** shows on any field you own, bought or inherited, before the Township. From it homes go on Homes land: every bought field keeps the row, greyed with the next step ("Change its use to Homes first", "Widen the town plan first"); the inherited acres, which never change use (ADR 0232 §7), show none.
4. **Change use** is its own sheet, a row a use, with no buttons at the bottom.
5. **The Land use overlay uses a colour a kind** (farmland, in the plan, homes, shops, industry), not one hue light to dark: it shows kinds, not amounts. With six overlays the chooser has two columns.

## Consequences

US-339 (3 points, Sprint 41) applies rule 1 to every pop-up the sheet check cannot open (decision cards, the away card, the placing bars) and fixes whatever has two lines. Sprint 41 is 26 points.
