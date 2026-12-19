# 0255. US-311 plan check: protests and council votes

- Status: Accepted
- Date: 2026-12-19
- Deciders: the owner (option A each, one gap per message); Claude
- Related: spec 041 §3.10, §10 (G31 to G33), ADR 0004 (the hostile council), 0250, 0253

## Decisions

1. **G31 The revision vote.** Under a hostile council (and you in the chair), the Monsoon revision's changes are *staged*: the budget doesn't move. *Put to the council* (`PutRevision`) asks once, with a chance equal to your approval as a percent (shown before you ask, the draw made when you press). A pass applies every staged change; a failure drops them; either way the window closes, so there is no second try that year. *Accept* with changes waiting is refused with its reason (put them to a vote or set them back); *Accept* with none needs no vote. The Spring window and the opening are never voted on. A mood that turns friendly while changes wait lets *Accept* apply them.
2. **G32 Protests.** Under a hostile council a petition that would end *Ignored* (2 closes unanswered) stays open as a protest for up to 4 more closes; the approval cost comes only if it ends *Ignored* then (−2 as today). A promise, your decline or the need being met ends it as today; a council that turns neutral ends it *Ignored* at the next close. **Every household −3 happiness while any protest runs, once however many (not per protest).**
3. **G33 On the map.** A protest draws up to 6 adults from the households that share the need, in id order, standing at the council hall in daylight (7:00 to 19:00, not in rain); a tap opens their household. Presentation only (nobody's work stops); the existing people pictures, no new art.

## Set in the story without a question

- Votes and protests are content: `elections.json` `protest` (`happiness` 3, `closes` 4); the vote's chance is the live approval.
- A rival chair's budget is the rival's, so nothing is staged in opposition.
- Save schema 36 gains a petition's protest flag and close and the staged budget; each is hashed only once used.
- Cards: the vote's card names the chance, then its result; a protest starts a bell line and a Town life row, both with a *Why?*.
