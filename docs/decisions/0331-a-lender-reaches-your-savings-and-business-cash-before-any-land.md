# 0331. A lender reaches your savings and your businesses' cash before any land

- Date: 2026-12-26
- Status: Accepted (owner, option A)
- Related: ADR 0330 (amended), ADR 0101 §2 (amended: the deposit can now be taken, in this one case), spec 005 §3.9, spec 019 §3.5
- Found by: the independent review of the Phase 3 Editor check

## Context

ADR 0330 takes what is overdue from the founder's cash before anything is seized. Only the cash in hand was reached. A founder with 10 lakh and a 3 lakh loan overdue could put it all into the mill on the inherited land an hour before the notice ran out and take it back after: nothing was lost and the loan was written off. The savings deposit hid money the same way.

## Options

- **A. All your money goes before any land** (recommended).
- B. Leave it: savings and business cash stay out of reach.

## Decision

Option A. When a final notice runs out and the founder's cash is less than what is overdue, the lender takes the rest from the savings deposit, then from the cash the founder could draw from their businesses, in id order, and only then seizes anything. It takes only what is overdue.

- What a founder could draw leaves out investors' and partners' money (ADR 0164). A business whose own loan is in default keeps its cash for that loan.
- The deposit is otherwise as ADR 0101 has it: never collateral, and used at a close only with consent.
- The bell's final notice says how much would come from savings and businesses, and the message after says how much did.

## Consequences

- The loophole is closed: money is reached wherever it is parked.
- An honest founder short of cash loses savings, not a field.
- A business emptied this way may be unable to pay its next wage.
- No save change. `OverdueTaken` carries what was moved.
- Tested by `DepositTests.TakenOnlyForWhatIsOverdue`, `BusinessTests.Guarantee_BeforeForeclosure` and `Phase3FindingsTests.F5_FinalNotice`.
