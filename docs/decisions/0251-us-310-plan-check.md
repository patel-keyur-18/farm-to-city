# 0251. US-310 plan check: the rival chair, opposition and the way back

- Status: Accepted
- Date: 2026-12-19
- Deciders: the owner (option A each, one gap per message); Claude
- Related: spec 041 §3.5 to §3.7, §5, §7, ADRs 0227, 0249, 0250

## Decisions

1. **The council plan today (G21):** a list of work ids in `elections.json`: the watchman's post, then the highway junction. Built ones are skipped; later specs add ids without a rule change. The rival starts at most one item a game year, from the treasury's own cash.
2. **Paying the share (G22):** your payment starts the item at once and does not use the rival's start for the year. The yearly limit counts only items the rival starts with the treasury's money.
3. **The builder's borrowing (G23):** only while the town's debt cost after the loan stays at or under half the limit; a bond before a loan. The tax-cutter and the populist never borrow.
4. **When the rival acts (G24):** at every close, away or not, like any treasury close. A tax it sets applies from the close after, so there is always a season to see it; the away card lists what the council did. The chair itself changes only when you press *See the count*.
5. **What opposition refuses (G25):** `NotTheChair` for the budget (set, accept), taxes (set, undo), policies (enact, repeal), `CommissionWorks` (borrowing and gifts with it), road paving and repair from the treasury, widening or narrowing the town plan, public appointments, a festival paid by the treasury, and *Answer a petition*. Allowed: gifts to the town, town bonds, the plan's share you pay yourself, a road petition, the clinic and the doctor's quarters (your own money, the district builds), a festival you pay for, and everything on your own land.
6. **Set in the story without a question:** the rival's share before the swing is the same report card (approval, jobs, taxes against the defaults, departments, scandals) read at each close of its term, with approval moving with happiness only; the no-confidence bar reads that card at each close; US-310 builds the Codex card *In opposition*, and the Chronicle lines *The chair is lost* and *The chair is won back*.

Preview 34 shows the screens; the owner approves it before any UI code.
