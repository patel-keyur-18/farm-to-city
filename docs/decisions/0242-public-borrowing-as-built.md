# 0242. US-166 the town borrows, as built

- Status: Proposed (waits for the owner's review of US-166)
- Date: 2026-12-16
- Deciders: the owner (spec 040 G10, Preview 28); Claude (as built)
- Related: spec 040 (§3.1 to §3.4, §7, §9, AC-1 to AC-7, AC-13, AC-15), ADRs 0108, 0226, 0228

## Context

Spec 040 gives the town loans and bonds from the Town. Measuring a new Town showed its treasury piling up money it never needs, which would make borrowing pointless (G10).

## Decisions

- **Grants wait while the town is rich (G10):** while the treasury holds more than 4 seasons of regular income, the district pays no grant. The held grant still counts in regular income, the limit, the rating and the surplus.
- **What can be borrowed for today:** the utilities costing 1,00,000 or more (water tower, drains, grid connection). The junction (US-309) and later works use the same rows.
- **Loan and bond** are rows on the work's own sheet, each greyed with its reason: over the limit, too small for a bond, a rating too low, or the district still owed.
- **The first close** charges only the part of the season left, so the borrow card shows two figures: *At this close* and *A full season about*; the *Debt* tab shows this season's real charge.
- **The books:** *What the town has* shows loans, bonds and the district's advance as amounts owed, so the fund balance is what it has less what it owes. *Cash flow* gets *Borrowing and repaying*, and money borrowed is not counted as the town's earnings.
- **A held grant** reads *Held back* on *This season*, with the reason above it.

## Consequences

A young town with a small income can borrow little: at 40,000 a season the water tower is over the limit on every term. Gifts and borrowed money never raise the limit. Save schema 34 (unshipped).
