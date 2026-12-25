# 041. Elections and conduct: the vote, the council mood, losing, tenders, scandal, protests

- Status: Approved (owner, 2026-12-11; G1 to G12 closed one per message)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Governance and public finance (approval and elections, conflicts of interest), Decisions and consequences, Roadmap (Phase 4A)
- Related ADRs: 0227 (elections can be lost), 0226 §11–§13, 0004 (the mood for a win), 0146 (approval as built), 0108 (the wall), 0233 (one line of buttons)
- Depends on specs: 021 (the treasury, budget windows), 022 (taxes, policies), 026 (approval, petitions, festivals), 036 (the Town, jobs in town, the town plan), 038 (the construction firm), 039 (road paving), 040 (ceilings, borrowing, the highway), 015 (employer reputation)
- Amends: spec 021 §3.6 (a revision may need a vote), spec 022 (policy slots by mood), spec 026 (protests; approval feeds the vote), spec 038 §3.3 and spec 039 §3.1 (council work by tender)
- Stories: US-164 (elections and mood, 8, S44), US-310 (losing, 8, S44), US-167 (tenders and scandal, 5, S45), US-311 (protests and council votes, 3, S45)

## 1. Goal

From the Town, the people judge how you governed. Governing well keeps the chair and wins room to do more; governing badly, or for yourself, can hand the treasury to a rival until you win it back.

**Lesson:** public office is held on a record; favouring yourself with public money has a price; a lost office is not a lost livelihood.

## 2. Scope

**In:** the vote and the mood (§3.1, §3.2); poll day (§3.3); what a mood gives (§3.4); the rival chair, opposition and the way back (§3.5–§3.7); tenders (§3.8); the conflict score and scandal (§3.9); council votes and protests (§3.10). All from the Town.

**Out** (and where it goes instead):
- Campaigns, parties, courts and prosecutions: not in 4A.
- Town-wide strikes: US-335 (Could).
- The City's college, hospital and power plant on the rival's plan: added by 4B's specs.
- What the plan's later works cost and do: specs 042 and 043.

## 3. Rules and formulas

Approval, shares and scores are whole points, 0–100; money is `long` in 1/100 coin; every division rounds down; every random draw is the sim's seeded RNG. Every number is content and a starting value the bots measure.

### 3.1 The vote (G1, G2, US-164)

**Share = approval (spec 026) + the report card + the swing**, clamped to 0–100.

| Report card, over the last 4 closes | Points |
| --- | --- |
| *Jobs in town* (spec 036 §3.7), the average of the 4 closes, 35% or more / under 20% (ADR 0265) | +5 / −5 |
| Each of house tax, business tax and market fee **averaging** above its default over the 4 closes (the rate each close billed at) | −3 each |
| House and business tax both averaging below default and no market fee at any of the 4 closes | +3 |
| Every department paid in full at all 4 closes / any one unpaid at 2 or more | +5 / −5 |
| Each scandal this term | −8 |

- **Swing:** up to ±5, drawn once at poll day; a reload draws the same.
- Shown live on the Town sheet as **If the election were today**: the share before the swing, with **safe** (55 or more), **close** (45–54) or **behind** (under 45), and a *Why?* listing every line and what would raise it.

### 3.2 The result and the mood (G2)

| Share | Result |
| --- | --- |
| under 50 | the chair is lost (§3.5) |
| 50–54 | won, council **hostile** |
| 55–64 | won, council **neutral** |
| 65 or more | won, council **supportive** |

The mood is **neutral** until the first poll and lasts until the next.

### 3.3 Poll day (G3)

- The **first poll** is the first close at least one season after the Town forms; then every **20 seasons** (5 game years). The date is always on the Town sheet.
- From 00:00 of the day before, the **code of conduct** holds until the close: no new town works (paid or gifted), no policy enacted or repealed, no tax change, no town-paid festival. Each refused button says so. Your farm and businesses carry on.
- An alert and a notification warn at its start.
- **Election day is a half-day holiday (owner, 2026-12-18, G20).** Poll day is the day the code of conduct holds, the last day of the season. Everyone who works takes the morning to vote: from 00:00 until **13:00** (work starts at 7:00, so 7:00 to 13:00 is lost) nothing is worked, then work resumes to its usual end (19:00). The stalls (the vegetable stall, the tea stall, the sweet shop) and the village grocer stay open all day, and the cattle are fed and milked, as on a festival (ADR 0147 §8). In the sim, the festival's rest hooks run for those hours (`FestivalRules.Resting`, `ClosedForFestival`): hands, hired labourers and your family on the fields take no order and pick nothing; your day labour and outside work earn half that day; every business that is not a stall makes nothing and its morning batch is not made. Wages and rents already due are not cut, ready crops wait. It does not touch the count. On the map people walk to the council hall from 7:00 and back to work after 13:00.
- At the close the **share is fixed**. The count is a card at your next visit; the result takes effect when you see it. Nothing is applied while you are away.

**As built (ADR 0250):** polls fall at the first season boundary at least one season after the Town forms; poll day is the season's last day; a policy over a hostile council's slots ends at the next close, newest first (a season to choose); a lost share names the rival who takes the chair when the count is seen (US-310, ADR 0252). **As built (ADR 0252):** the populist sets the default rates; an unseen count is applied at the next poll at the latest; a motion is never filed in the season of a poll; the events `PollAnnounced` and `MotionAvailable` were not built (the bell and the notification of the poll carry them).

### 3.4 What a mood gives (G4)

| | Hostile | Neutral | Supportive |
| --- | --- | --- | --- |
| Tax ceilings (spec 040 §3.8) | lower | today's | higher |
| Policies at once | 2 | 3 | 4 |
| Regional grant | | | **1,50,000** once a term, paid automatically on the first town work costing 1,00,000 or more, the rest carried to the next such work, lapsing at the next poll (G14) |
| Budget revision | a council vote (§3.10) | | |
| Ignored petitions | become protests (§3.10) | | |

If more policies are running than the new mood allows, you choose which to end before the next close; otherwise the newest end then.

### 3.5 The rival chair (G5, US-310)

Under 50, a named councillor takes the chair: **Harbans Lal** (tax-cutter, `portrait_elder_m`), **Mohan Reddy** (builder, `portrait_town_m`) or **Savitri Devi** (populist, `portrait_town_f`), one fixed person a style, in `elections.json` (G17). **Your weakest line picks who:** the most negative of the report-card lines and approval's shortfall below 50. Ties go in the order of the table.

| Weakest line | Rival | Taxes (house, business, fee) | Policies | Works | Festivals |
| --- | --- | --- | --- | --- | --- |
| Taxes | **Tax-cutter** | 1.2%, 7%, 0% | ends meals, subsidy and grant; adds none | cash only, keeping one season's spending | none |
| Services or jobs | **Builder** | 2.0%, 13%, 2% | keeps, adds none | as soon as cash or borrowing (spec 040) allows | none |
| Approval or scandals | **Populist** | defaults | meals, subsidy, rent control in free slots | cash only, keeping two seasons' spending | one a season, town-paid |

The rival sits with a neutral council, budgets every department at its needs, keeps public posts filled, acts only through the player's own commands and rules, and never widens the town plan or answers a petition.

**Approval and a change of chair (G12):** whenever the chair changes, by a poll or a motion, approval **resets to 50**. While a rival holds it, approval moves with happiness only; petitions neither add nor take (they still end *Done* or *Ignored*).

### 3.6 The plan and opposition (G6)

- **The council plan**, published at the council hall: police and fire station, highway junction, treatment plant, river embankment (later specs' works are skipped until built into the game). The rival starts the next item **at most once a game year**.
- **You still** run your farm, businesses and land (changing your own land's use, paying its fee); give to the town; **pay the council's share of the next plan item yourself**, so it starts at once; buy town bonds; bid in tenders.
- **You can't** set the budget, taxes or policies, commission or borrow, widen the town plan, or appoint public staff. Those buttons stay, greyed, saying who holds the chair.

### 3.7 The way back (G7, G11)

**At the next poll** the town judges the rival:

`your share = 100 − the rival's share before swing + (your employer reputation above 50) ÷ 2 + swing`

A reputation of 50 or below adds nothing and takes nothing. 50 or more and you hold the chair again, with the mood of §3.2 by your share. Otherwise the rival (chosen again by §3.5 from their own weakest line) stays.

**No-confidence**, any time after **8 seasons** out: when the rival's share (without swing) was **under 45 at 2 closes in a row** and your **employer reputation is 55 or more**, *File motion* appears. It carries; you take the chair at the next close, with a neutral council until the next poll.

### 3.8 Tenders (G8, G26 to G29, US-167)

| Rule | Behaviour |
| --- | --- |
| What | Building work the council pays for that is built with masons or the gang: the watchman's post, playground, hall, water tower, drains, collection post and road paving. Never work the district builds, the grid, the generator, the lanes' own works or the junction (no masons) |
| When | The work is commissioned by the chair and your construction firm has the mason-days left in its season's pool |
| The estimate | The council's price today: the masons' 1,000 a mason-day, or the gang's 1,500 when no mason is free (spec 038 §3.2), indexed |
| Your bid | **85%, 90% or 95%** of the estimate, or *Don't bid* (masons or the gang as today) |
| Others | Two outside contractors bid secretly, each **85% to 115%** of the estimate in 5% steps |
| Award | You win only when strictly below both outsiders and below the estimate; otherwise the work is built as today at the estimate (an outsider's win only means you lost) |
| Materials | Bought at the trader's price whoever builds, never from your businesses |
| Roads | Tendered the same way; the firm is paid the whole paving price, the council's and the district's parts |
| Money | The firm is paid your bid price for the mason part, from the treasury (and the district's part for a shared road), at the commission; its mason-days leave the pool then |
| Disclosure | A win reads **Related party: your construction firm** on the card, the town's books (*Works to your firm (tender)*) and your firm's (*Council contract*) |

### 3.9 The conflict score and scandal (G9)

| Your decision as chair | Score |
| --- | --- |
| A town work where your share of the benefit is 50% or more / 25–50% (only works that raise land value carry a share, G28) | +30 / +15 |
| Widening the town plan onto your own land | +20 |
| A tender your firm wins | +10 |

- **Your share (G28):** the tower, drains, lanes and paved roads: your acres' land-value gain ÷ all acres' gain (spec 021 §3.7), read on a copy with the work standing; the highway junction: your gain a season ÷ (your gain + terminal fees). The hall, playground, watchman's post and collection post serve people, not land: no share, adds 0.
- The score is 0–100; every card shows what it will add. Nothing you do in opposition adds to it.
- **At each close**, above 40, the chance of a scandal is **(score − 40)%**, then the score **fades 5**.
- **A scandal:** a newspaper story; approval −8; −8 on this term's report card; the score halves. If it was above **70**, a district inquiry also holds the next close's district grant, paid in full at the close after (G30).
- Rolled at your first live moment after a close, once however many closes you missed. The game states what happened and never lectures.

### 3.10 Votes and protests (G10, US-311, hostile council only)

- **Revision vote (G31):** at the Monsoon revision the changes are staged (the budget doesn't move) and put to the council once with *Put to the council*. They pass with a chance **equal to your approval as a percent**, shown before you ask, the draw made when you press. A pass applies them all; a failure drops them; the window closes either way. *Accept* with changes waiting is refused; with none it needs no vote.
- **Protest (G32, G33):** a petition that would end *Ignored* stays open as a protest for at most **4 more closes**; every household's happiness is **−3** while any protest runs (once, not per protest). A promise, your decline or the need being met ends it; if nothing does it ends *Ignored* (−2). Up to 6 adults of the households that share the need stand at the council hall in daylight (a tap opens their household).

## 4. Data

`content/elections.json` (content without it has no elections):

| Field | Default |
| --- | --- |
| `firstAfterSeasons`, `everySeasons` | 1; 20 |
| `swing`, `winAt`, `neutralAt`, `supportiveAt` | 5; 50; 55; 65 |
| `card` (jobs bounds and points, tax points, service points, scandal points) | §3.1 |
| `moods` (policy slots, regional grant) | 2/3/4; 1,50,000 |
| `rivals` (name, style, rates, policies, reserve seasons, festivals) | §3.5 |
| `plan` (work ids), `planEverySeasons` | §3.6; 4 |
| `motion` (after, under, closes, reputation) | 8; 45; 2; 55 |
| `returnReputationDivisor` | 2 |
| `tender` (your bids as % of the estimate, outside range and step) | §3.8 |
| `conflict` (points, fade, threshold, halve, inquiry, approval) | §3.9 |
| `protest` (happiness, closes) | 3; 4 |

**State** (save schema 35, hashed once the Town exists; one migration and fixture; Sprint 45's conflict score, scandals, held grant and protests come with schema 36): the rates each of the last 4 closes billed at and each close's *Jobs in town* (G13, G16), next poll, the fixed share and swing awaiting a count, mood, who holds the chair and since when, the rival's last two shares, conflict score, scandals this term, regional grant left, a held grant, open protests, whether this window's revision was voted on.

## 5. Commands and events

| Command | Rejected when | Effect |
| --- | --- | --- |
| `SeeCount` | no count waits | applies the result |
| `FileMotion` | the bar of §3.7 not met | you take the chair at the next close |
| `PutRevision` | no hostile council, no revision window, already asked | vote on the changes |
| `CommissionWorks` (extended) | adds: code of conduct, not the chair | tender when you bid |

While the rival holds the chair, `SetBudget`, `AcceptBudget`, `SetTaxRate`, policies, borrowing, plan widening and public appointments are refused (`NotTheChair`); during the code of conduct the list of §3.3 is refused (`CodeOfConduct`).

**Events:** `PollAnnounced`, `ConductStarted`, `VoteCounted`, `ChairChanged`, `MoodSet`, `MotionAvailable`, `TenderDecided`, `Scandal`, `CouncilVoted`, `ProtestStarted`, `ProtestEnded`. Consumers: cards, the Chronicle, notifications, the play log.

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Raise a tax before a poll | none | −3 on the card | more services | next season |
| Commission a work that favours you | the work | conflict score; scandal risk | your gain | none |
| Bid low in a tender | thin margin | likely win, +10 | related party | none |
| Pay a plan item's share in opposition | your cash | the work starts at once | | none |
| File the motion | none | the chair at the next close | | none |

## 7. UI

Previewed as an artifact exactly like the game before any UI code. One line of bottom buttons; choices are rows (ADR 0233).

```
+ Town ------------------------------------------ X +
| If the election were today     58 · safe      [?] |
| Next poll                      end of Winter      |
| Council                        Neutral        [?] |
| Conflict of interest           15 · no risk   [?] |
+---------------------------------------------------+
```

- **The count card:** the share, each line, the result and what it gives or takes.
- **Council hall in opposition:** the rival, their style and plan with *Pay the share*; *File motion* when it is due.
- **Greyed chair buttons** name the holder.
- **Works and widening cards** show your share and the score added; the tender is rows of your bids.
- **Chronicle:** polls won and lost, the chair regained, a scandal. **Codex:** *A mandate*, *In opposition*, *Conflict of interest*, *Tenders*.
- **Map:** a protest is people standing at the council hall (existing pictures); on poll day, from 7:00 to 13:00, people gather there to vote.

- Every number has a *Why?*.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The share is approval + each card line + a swing within ±5; the same seed and commands give the same share | `ElectionTests.Card`, `ElectionTests.Swing` |
| AC-2 | The bands give lost, hostile, neutral, supportive at 49, 50, 55, 65 | `ElectionTests.Bands` |
| AC-3 | Polls fall at the first close a season after the Town, then every 20; the share is fixed at the close; nothing applies until the count is seen | `ElectionTests.Dates`, `ElectionTests.Away` |
| AC-4 | Under the code of conduct each listed command is refused and nothing else | `ElectionTests.Conduct` |
| AC-5 | Each mood gives its slots, ceilings and grant; extra policies end; the grant pays only a capital work and lapses | `ElectionTests.MoodGives` |
| AC-6 | The weakest line picks the rival; each rival sets its taxes, policies, budget, works and festivals within the rules; the treasury never goes below zero | `RivalTests.Chosen`, `RivalTests.Governs`, `RivalTests.AlwaysLosing` |
| AC-7 | In opposition chair commands are refused; paying a share starts the item; the rival starts at most one item a game year | `RivalTests.Powers`, `RivalTests.Plan`, `RivalTests.PayTheShare` |
| AC-8 | Approval is 50 at each change of chair and petitions don't move it under a rival; the return formula and the motion's bar give back the chair exactly when met | `RivalTests.ApprovalUnderRival`, `RivalTests.ReturnPoll`, `RivalTests.Motion` |
| AC-9 | A tender: you win only strictly below both outsiders and the estimate (a tie goes to the council), the council never pays above the estimate, materials from the trader, a win disclosed in both books, a card's preview doesn't reveal the outcome; *Don't bid* is today | `TenderTests.Award` |
| AC-10 | The score adds, fades and caps; the scandal chance is (score − 40)%; its effects and the inquiry; never while away | `ConflictScoreTests`, `ConflictTests.Scandal` |
| AC-11 | A hostile revision passes at the approval percent; a protest lowers happiness until answered or 4 closes | `CouncilTests.Vote`, `CouncilTests.Protest` |
| AC-12 | An old save loads with no poll set until its Town; a mid-term town saves, loads and replays to the same hash | `MigrationTests`, `ElectionTests.SaveRoundTrip` |
| AC-13 | On 200 seeds: a competent bot loses at most about 1 poll in 10; a favour-myself bot loses at least as often (ADR 0313; "more often" before) and is at most 20% richer than a fair one; a bot that always loses still sees every plan work built; no money loop through tenders | `GateTests.Elections`, `GateTests.FavourMyself` (Balance; 60 seeds in the regular run, 200 with `FTC_ELECTION_SEEDS=200`; the stand-in favouring bot stays under the scandal bar, so "loses more" waits for the Town bot, ADR 0261) |
| AC-14 | Every number has a *Why?*; every sheet and card is clean at 80, 100 and 125% text | `WhyTests`, `SheetLayoutCheck` |
| AC-15 | On poll day nothing is worked before 13:00 except at the stalls (hands, labourers, your day labour, every other business) and work resumes at 13:00; wages and rents are not cut; a 72 h absence over poll day gives the same state | `ElectionTests.VotingMorning`, `PollTests.Away` |

## 9. Balancing hooks

| Metric | Expected |
| --- | --- |
| A town left alone | approval about 43–51 (ADR 0146), card +10 or so: mostly a narrow win |
| A competent town | 55 or more: safe |
| A neglected town (unpaid services, high taxes) | under 45: lost |
| Each rival's share | between 45 and 60 on average, so a good name wins the chair back |

## 10. Gaps closed (owner, one per message, 2026-12-11)

| Gap | Decision |
| --- | --- |
| G1 The vote | A: approval plus a report card on the last 4 closes |
| G2 Luck and bands | A: ±5; lose under 50; hostile, neutral from 55, supportive from 65 |
| G3 Poll day | A: a close, a day's code of conduct, share fixed then, counted when seen |
| G4 What a mood gives | A: 2, 3, 4 policies; a supportive council's 1,50,000 grant for works |
| G5 Rivals | A: your weakest line picks tax-cutter, builder or populist |
| G6 Opposition | A: a published plan, one item a year; all private life and a share you may pay |
| G7 No-confidence | A: after 8 seasons, rival under 45 twice and employer reputation 55 |
| G8 Tenders | A: sealed bids, lowest wins, disclosed |
| G9 Conflict and scandal | A: points, fade 5, chance above 40 |
| G10 Votes and protests | A: vote chance = approval; protests −3 happiness |
| G11 Winning back | A: 100 − the rival's share, plus half your reputation above 50 |
| G12 The rival's approval (from the sprint review) | A: 50 at every change of chair; under a rival it moves with happiness only |
| G13 *Jobs in town* (2026-12-17, Sprint 44 plan check) | A: built now exactly as spec 036 §3.7 defines it, as one function; `JobsInTownTests.Counts` (spec 036 AC-14) moves from Sprint 46 to US-164, and US-104 uses it for the gate |
| G14 The regional grant (2026-12-17) | A: automatic, on the first town work costing 1,00,000 or more (the loan's minimum), before cash and borrowing; a card line *Regional grant*; a remainder carries to the next such work; borrowing is of the cost after the grant, eligibility looks at the whole cost; lapses at the next poll; district money into the treasury, never to you |
| G15 Balancing the vote with no Town bot yet (2026-12-17) | A: measure now with a stand-in competent bot (the Township bot forced to the Town era, with the rice mill and construction firm, answering petitions as promised) on 200 seeds, tune content if the loss rate is far over 1 in 10, and repeat with a real bot in Sprint 46. Measured first: 8 passive bot Townships, approval median 39 (17 to 83), jobs about 2%, 6 of 8 would lose |
| G16 What a tax *above its default* means (2026-12-17) | A: the average of the rates the last 4 closes billed at, kept as a small history in the save |
| G17 Who the rival is (2026-12-17) | A: one fixed name and existing portrait a style (§3.5) |
| G18 The card's window at the first poll (2026-12-18, US-164 plan check) | A: the closes since the Town, up to 4, for *Jobs in town* and the tax rates (the departments line reads the treasury's own reports); the card and its *Why?* say "since the Town, 1 close" |
| G20 Election day (2026-12-18, owner's enhancement) | A: a half-day holiday: everyone who works votes until 13:00, the stalls stay open (and a hotel, ADR 0286), then work resumes; the festival's rest hooks reused |
| G21 The council plan today (2026-12-19, US-310 plan check) | A: a list of work ids in `elections.json` (the watchman's post, the highway junction), built ones skipped, later specs append; the rival starts one a game year from cash |
| G22 Paying the share | A: it starts the item at once and does not use the rival's start for the year |
| G23 The builder's borrowing | A: only while the debt cost after the loan stays at or under half the limit, a bond before a loan; the others never borrow |
| G24 When the rival acts | A: at every close, away or not; a tax it sets applies from the close after; the away card lists what it did; the chair changes only when you see the count |
| G25 What opposition refuses | A: the chair's powers and *Answer a petition*; allowed: gifts, bonds, the plan's share, a road petition, the clinic and quarters, a festival you pay for, your own land |
| G26 The tender's ceiling (2026-12-19, US-167 plan check) | A: the council never pays above its own price today (the estimate); no bid under it and the work is built as today |
| G27 The bid menu | A: yours 85/90/95% of the estimate, the outsiders 85–115% in 5% steps; strictly below both and the estimate to win |
| G28 Your share | A: only works that raise land value (tower, drains, lanes, paved roads, the junction); the rest add 0 |
| G29 Roads | A: tendered like any building work; the firm is paid the council's and the district's parts, disclosed |
| G30 The inquiry | A: the next close's grant is held and paid in full at the close after |
| G31 The revision vote (2026-12-19, US-311 plan check) | A: changes staged, one vote at the approval chance, window closed either way |
| G32 Who feels a protest | A: every household −3 while any protest runs, not stacked; the approval cost only if it ends Ignored |
| G33 Who stands at the hall | A: up to 6 adults of the households with the need, in daylight, a tap opens their household |
| G19 Where the election rows live (2026-12-18) | A: a section at the top of the treasury's *Town life* tab, beside approval (not the Town people sheet; the §7 mock's "Town" is that tab) |

**Choices made while writing, for your review:**
- Approval's shortfall below 50 counts as a line when choosing the rival.
- The rival never answers petitions and never widens the town plan.
- A plan item needs only its cost in cash (ADR 0253); the tax-cutter keeps one season's spending in hand before a festival, the populist two.
- Nothing you do in opposition adds to the conflict score.
- *Don't bid* leaves a work to masons or the gang, as today.

## 11. Cut first

1. Council votes and protests (US-311).
2. The Codex cards.
3. The populist's festivals.

## 12. Art budget (ADR 0226 §8, ADR 0230)

No new pictures: rivals use existing portraits, a protest uses existing people.
