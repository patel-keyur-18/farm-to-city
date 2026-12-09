# 0227. Elections can be lost: a rival chair for the term, everything personal kept, a way back

- Status: Accepted (owner, 2026-12-09, at the Phase 4 plan check, ADR 0226 G12)
- Date: 2026-12-09
- Deciders: Keyur Patel
- Supersedes: ADR 0004 (the player never loses office). ADR 0004's council mood stays for an election you win.
- Related: ADR 0002 (1 game year = 16 real days), 0009 (mistakes are recoverable; never stuck), 0108 (the treasury and the wall between the wallets), 0122 (zoning), 0226 (the Phase 4 plan: elections from the Town's founding, the wall opened narrowly with tenders)
- GDD sections: Governance and public finance (approval and elections), Player journey and eras, Decisions and consequences, Open decisions and risks

## Context

ADR 0004 kept the player in office whatever the result: a full loss would lock them out of public finance for about 80 real days, against "mistakes are recoverable". At the Phase 4 plan check the owner reversed it: a player who governs badly should be able to lose. Three things a loss must keep true:

- **Never stuck** (GDD, ADR 0009): a loss can't end the game or freeze it.
- **The two wallets** (ADR 0108): the founder's farm, businesses, land and money are theirs whoever runs the council.
- **The gates:** the City needs a college, a hospital and a power plant, which are council works; a loss can't block the City for good.

## Options

1. **Lose the chair for the term, keep everything personal, come back by the next election or a no-confidence motion.**
2. Lose the chair for the full 5-year term with no motion: real but harsh, about 80 days of watching.
3. A softer loss: keep the chair, a hostile council blocks the budget and taxes for the term; close to ADR 0004, and not really losing.

## Decision

Option 1.

1. **The vote.** Each election gives a vote share from approval (happiness, jobs in town, tax levels, petitions kept, scandals; ADR 0226 §13) plus a seeded swing. **Under half, you lose.** A town governed well wins almost always; a neglected or scandal-hit one can lose. Measured with the bots: a competent bot loses at most about 1 election in 10 (ADR 0226 §15 A7). The formula, the swing and the bar are content, set in spec 041.
2. **When.** The first council election about a season after the Town forms, then every 5 game years (ADR 0226 §11). Approval is shown live with "If the election were today" and its *Why?*. An election is never held, and its result never applied, while you're away: a result due then waits for your return, with a day's warning before it.
3. **A win** sets ADR 0004's council mood for the term (supportive, neutral, hostile by the vote share), unchanged.
4. **A loss: a rival chair governs.** Named, with a style: a **tax-cutter**, a **builder** or a **populist**. The rival sets the budget, taxes and policies within the same rules as you (ADR 0108, spec 022), the treasury stays solvent as a town left alone does, and the rival follows a **published council plan** that builds the City's college, hospital and power plant, more slowly than a good player would. The City is never blocked.
5. **In opposition you still play:** your farm, businesses, land and wealth; gifts to the town; petitions as a citizen; buying town bonds; funding a district share yourself; tenders for your businesses (ADR 0226 §13). You can't set the budget, taxes or policies.
6. **Coming back.** At the next election, or sooner by a **no-confidence motion** (Indian municipal law allows one after about 2 years): after 2 game years (32 real days), when the rival's approval is under a bar and yours is high, the motion carries and you take the chair at the next close.
7. **Shown everywhere.** The election card, the Chronicle and the *Why?* of each power you lost say why you lost and what would win it back. The game never preaches.

## Consequences

- Spec 041 sets the vote-share formula, the swing, the bar, the rival styles' rules, the council plan, the no-confidence bar and their tests; US-164 (elections) and US-310 (losing) build them.
- A rival-council state and its decision rules are new (ADR 0004 had avoided them); they read and write the treasury only through commands, like the player's.
- The bots measure how often each archetype loses, and a "favour myself" bot must lose more often than a fair one (ADR 0226 §15 A7).
- The GDD's *Approval and elections* and the *Open decisions* row change with this ADR; CLAUDE.md's table marks ADR 0004 superseded.
- ADR 0004's status line points here.
