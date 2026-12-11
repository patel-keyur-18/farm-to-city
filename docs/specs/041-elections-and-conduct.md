# 041. Elections and conduct: the vote, the council mood, losing, tenders, scandal, protests

- Status: Draft (gaps being closed with the owner, one per message)
- Author: Claude
- Reviewer: Keyur Patel
- Stories: US-164 (elections and mood, 8, S44), US-310 (losing, 8, S44), US-167 (tenders and scandal, 5, S45), US-311 (protests and council votes, 3, S45)
- Related ADRs: 0227 (elections can be lost), 0226 §11–§13, 0004 (the mood for a win), 0146 (approval)
- Depends on specs: 026 (approval, petitions), 021, 022, 040

The rules are written once the gaps below are closed.

## Gaps (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 What the vote is made of (2026-12-11) | A: approval plus a report card on the last 4 closes: jobs in town at 85% or more +5, under 70% −5; each tax above its default −3, every tax below default +3; every department paid all year +5, one unpaid twice or more −5; each scandal in the term −8. Under 50 (after the swing) you lose |
| G2 The swing and the mood bands (2026-12-11) | A: a seeded swing of up to ±5, drawn on election day. Under 50 lose; 50 to under 55 hostile; 55 to under 65 neutral; 65 or more supportive. So 55 or more can't lose and under 45 can't win; the screen says safe, close or behind |
| G3 The election day and its warning (2026-12-11) | A: poll day is a close, shown a season ahead. The day before it is under a code of conduct: no new town works, policies, tax changes or town-paid festivals. The score is fixed at poll day; the count is a card at your next visit and takes effect then |
| G4 What each mood gives for the term (2026-12-11) | A: policies at once 2 hostile, 3 neutral, 4 supportive; a supportive council also gets a **regional grant** of 1,50,000 once a term, only for a capital work, lapsing at the next poll. Over the new limit you choose which policies end, else the newest |
| G5 The rival chair's styles (2026-12-11) | A: your weakest line picks the rival, who follows your rules. Taxes → **Tax-cutter** (house 1.2%, business 7%, no market fee; no new policies, ends costly ones; builds only from spare cash). Services or jobs → **Builder** (house 2.0%, business 13%, fee 2%; builds the next work as soon as it can, borrowing within the limit). Approval or scandals → **Populist** (default taxes; popular policies in every slot, a festival each season; works last) |
| G6 The council plan and your powers in opposition (2026-12-11) | A: a published plan (police and fire, the highway junction, the treatment plant, the embankment; the City's works join in 4B); the rival starts the next item at most once a game year, when affordable. You keep your farm, businesses and land, give to the town, may pay the town's share of the next item so it starts at once, buy town bonds and bid in tenders. Chair-only buttons stay visible, greyed, naming who holds the chair |
| G7 The no-confidence motion (2026-12-11) | A: after 8 seasons out, with the rival's score under 45 at 2 closes in a row **and** your employer reputation at 55 or more, *File motion* appears; it carries, you take the chair at the next close, and the council is neutral until the next poll |
| G8 Tenders (2026-12-11) | A: council building work only (works and road paving). When your firm can take it you choose a price a mason-day (900, 1,100, 1,300); two outside contractors bid secretly between 1,000 and 1,500; the lowest wins; materials at today's price whoever wins. A win is shown as **Related party** on the card and the town's books. Allowed in opposition |
| G9 The conflict score and scandal (2026-12-11) | A: +30 for a town work where your share of the benefit is 50% or more, +15 for 25–50%, +20 for widening the plan onto your land, +10 for a tender you win; fades 5 a season. At each close above 40, a scandal chance of (score − 40)%, rolled before the fade: a newspaper story, approval −8 and −8 on this term's vote, the score halves; above 70 also a district inquiry, the next grant a season late. Never lands while you are away; every card shows what it adds |
| G10 Protests and council votes (2026-12-11) | A: under a hostile council a budget revision passes with a chance equal to your approval as a percent, shown before you ask; an ignored petition becomes a protest at the council hall, town happiness −3 while it lasts (at most 4 closes), ended by a promise or the need being met |
| G11 Winning back at the next poll (found while writing) | open |
