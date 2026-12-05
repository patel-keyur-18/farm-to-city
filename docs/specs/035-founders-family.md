# 035. The founder's family

- Status: Approved (the owner, 2026-12-05; gaps G1 to G10 closed one per message, §10; ADR 0213)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: The founder; Citizens and workforce (Population flows); Economy (Household spending); Time and world simulation (Life clock)
- Related ADRs: 0002, 0003 (amended), 0009, 0010, 0034, 0063, 0070, 0077, 0097, 0120, 0165, 0207, 0208, 0210, 0211
- Depends on specs: 003 (founder labour, living costs), 005 (ledger), 007 (saves), 009 (Dadi's letter), 014 (citizens), 018 (school), 029 (Chronicle), 034 (names, the home's family room, people indoors)

## 1. Goal

The founder marries, and his children are born, grow up, go to school, work beside him and marry, while he and his wife stay ageless (ADR 0207 option B). The lesson: a family costs before it helps. Children are years of living costs before they add hands; family labour costs no wage but is fed from your purse; a wedding is a large, planned expense; a home's size limits a family.

## 2. Scope

**In:**
- The founder's wedding: a match offered from the Hamlet by Dadi's letter, the bride named by the player, the wedding's cost, older towns.
- The wife: ageless, works part of the day on your fields.
- Living costs that grow with the family.
- Children: born by the family's wish, within the home's room; named by the player; they age, go to the village school and become literate.
- Grown children: work on your fields or outside; their weddings (a son's bride moves in, a daughter marries away, ADR 0070); grandchildren.
- On screen: a Family section on *You and your family*, each member's card, the family tree, the family on the map, the Chronicle and the away card; save schema 28.

**Out** (and where it goes):
- Heirs or succession: none (ADR 0003, 0207). The founder and his wife never age, fall ill as citizens do, or die.
- A woman founder: backlog (ADR 0207).
- Family members as paid hands, business workers or managers: backlog (§10 G7).
- Your children at the tuition centre, college: backlog and Phase 4.
- Dowry: never (illegal in India since 1961; the game does not model it).
- Divorce, a child's or a young adult's death: never (spec 014 G7).
- New art beyond the wife's own look (§3.3): the children, grown children, sons' wives and grandchildren use the existing boy, girl, town man and woman and elders (spec 032, ADR 0188).

## 3. Rules and formulas

Money in 1/100 coin; factors `Fixed`; seeded draws on the existing streams (Births for births and matches, Citizens for names and skills).

### 3.1 Who the family is (G6)

| Rule | Behaviour |
| --- | --- |
| The founder's household | One household of kind **Founder**, living in the founder's home (the hut's building, whatever its step, spec 034 §3.3). Its members are citizens: the wife, the children, sons' wives, grandchildren. The founder himself stays outside the citizen model (ADR 0003) and is shown at its head |
| Counted | Its living members are "Your people": in the population, literacy (spec 018) and the employment rate (work on your fields is a town job) |
| Not counted | The households of the era gates (spec 018's 5, spec 023's 15: families you house); town happiness (the HUD shows it only once a town household lives on your land, ADR 0215); Engel budgets, rent and leases (spec 014 §3.5, §3.14); moving out (§3.10); the town's food basket at the market (it eats through your living costs); the hiring board, the labourer draw and the tuition centre's pupils |

### 3.2 The founder's wedding (G1, G2)

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | From the Hamlet. Dadi's letter adds a page, "A match for you", the first time the town is in the Hamlet or later with the founder unmarried, then a card: the bride's name in a text box (a suggestion from the women's names in `people.json`, a dice), **Hold the wedding · {cost}** and **Not yet** | |
| Not yet | Nothing is paid. *You and your family* keeps a **Find a match** row that opens the same card at any time, and Dadi's page and the card come again a game year later (`matchAgainSeasons` 4 closes, 16 real days), after each **Not yet**, until he marries (the owner, G1). Nothing is ever paid without a tap | 4 seasons |
| Cost | `weddingCost` × the price index, from the wallet into account **5295 Weddings** (outside farm profit, beside living costs). Too little cash: the button is locked, "Need {cost}"; no loan, no overdraft | 30,000 |
| Older towns | A town loaded at schema 28 already in the Hamlet or later gets the letter's page and the card while the match is due, until answered (ADR 0214: no seen flag) | |
| Event | `FounderMarried` (a Chronicle line, a toast) | |

**Why 30,000:** a modest rural Indian wedding costs about ₹2–3 lakh; the game's coins run about a sixth of rupees for building work (a family house 60,000 is about ₹3–5 lakh), so about 30,000–50,000. 30,000 is a large but planned expense at the Hamlet, when the first family house costs 60,000.

### 3.3 The wife (G3)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Ageless | Like the founder: no age shown, never an elder, never dies, her health that of the founder's household (the founder's nutrition) | |
| Her work (the owner, G3) | A choice on her card, **Our fields** (the default) or **Home only**, changed any day (`SetFamilyWork`). Our fields: `wifeHours` a day on your own fields, × the founder's nutrition (spec 003 §3.11), added to the founder's own-fields labour (spec 003 §3.6). Home only: no hours on the fields; nothing else changes. The founder's day-labour share is his own hours only | 4 h |
| A baby | On our fields, while her youngest child is under `nursingYears`, `nursingHours` instead | 1 life-year; 2 h |
| Her name | Named on the wedding card (§3.7); no rename | |
| Her schooling (ADR 0220) | Drawn at the wedding as a son's bride's is (spec 014's `primaryEducationShare`): she can read or not, counted in literacy either way; she can join the adult class | 0.60 |
| Fields full (ADR 0220) | When Care is met without a member, **Our fields** says so on their card's choice and their row: "Your fields have all the hands they need now, so his hours add little. Work outside pays." Words only: no rule changes | |
| Her look (the owner, G10) | A figure of her own, `wife`: the spec 032 people body in her own saree colours, rendered by `real_people.py` at 8× like every person (12 map pictures: front and back, stand, walk 0–3, work; and `portrait_wife`), within spec 032 AC-1; shown in Preview 49 before rendering | |

### 3.4 Living costs grow with the family (G4)

```
scale = 1 + adultWeight × (other adults living at home) + childWeight × (children under 18 at home)
season's living cost = DietPlanDef.costPerSeason × scale × index        (rounded down to 1/100 coin)
food allowance (eat from store) = the plan's allowance × scale
```

| Rule | Behaviour | Default |
| --- | --- | --- |
| Weights | The OECD-modified scale: the founder 1, each other adult (the wife, a grown child, a son's wife) 0.5, each child 0.3. A household shares its roof, stove and clothes, so each extra mouth costs less than the first | 0.5; 0.3 |
| When it changes | Living costs are paid at each season close for the season ahead (spec 003 §3.11), at the scale then; a wedding or birth mid-season counts from the next close. A plan changed mid-season prepays the rest of the season at the scale as it stands, and the food allowance accrues at the scale as it stands (as built, US-292) | |
| Subsistence | As today (ADR 0034): the whole family eats at nutrition 0.80; the children's and grown children's food met is 0.80 ÷ 0.90 of the basic plan, so their health follows spec 014 §3.3 | |
| *Why?* | "Basic food 18,000 × 2.1 for 5 people (you 1, your wife 0.5, 3 children 0.3 each) = 37,800 a season" | |

Examples at index 1.00: basic alone 18,000; married 27,000; with 2 children 37,800; with 3 children 43,200.

### 3.5 Children (G5)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Wanting a child | A switch on *You and your family*, **We'd like a child**, on from the wedding | |
| The chance | At each season close, with the switch on: `founderBirthChance` if the home has room (people living there, the founder counted, below the home's `familyRoom`: hut 4, khaprail 6, pucca 8, haveli 12) and at least `birthSpacingSeasons` since the last birth, with fewer than `founderMaxChildren` children. Seeded (stream Births, the wife's id, the season) | 0.35; 2 seasons; 3 |
| No room | The switch's row says "No room at home: a bigger home has room for {n}" | |
| Born | `CitizenBorn`; a naming card (§3.7) with a suggestion by the baby's gender. A birth at a close while away waits on the return's cards; unanswered, the suggestion stands | |
| Growing up | As every citizen (spec 014 §3.2–§3.3): a life-year a season, skills and traits drawn at birth, at the village school from 6 to 13 once it stands (free, spec 018), literate after `primaryYears`. Children never work | |

At about 1 child every 3 seasons, a wedding in the Hamlet (about day 6) brings a first child about day 18, who is 18 about day 90, near the Township.

### 3.6 Grown children (G7, G8)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Their work | Each adult at home (a grown son or daughter, a son's wife) has a choice on their card: **Our fields** (default) or **Work outside** | |
| Our fields | `grownHours` a day × the founder's nutrition × their health, added to your own-fields labour like the wife's. No wage: the cost is their place in your living costs | 8 h |
| Work outside | Day labour in the region at spec 014 §3.6's outside rate (`outsideDaysShare` of the day-labour wage), paid daily into your wallet as 4100 Day-labour earnings | 50% |
| A match | An unmarried grown child aged `marriageAge` (22–30) gets a match with spec 014's `marriageChance` a season (stream Births): a card, "Ravi (24) has a match from Rampur", **Hold the wedding · {cost}** or **Not yet** (asked again at the next match). Their weddings cost `weddingCost` too | 0.25 a season |
| A son's wedding | His bride (named by the draw, skills and traits as spec 014) joins the founder's household; she needs room at home: with none, **Hold** is locked, "No room at home: build a bigger home" | |
| A daughter's wedding | She moves to her husband's village (ADR 0070), kept in the family tree; the scale falls at the next close | |
| Grandchildren | A son and his wife have children by spec 014 §3.9 (her age 20–40, `birthChance`, the home's room); named by the draw | |
| Growing old | Grown children age as citizens and, as elders, may pass away gently (spec 014 §3.9); in a normal campaign (about 40 life-years) this is rare | |

### 3.7 Names (G9)

The wife and each of the founder's own children are named by the player on their card, with spec 034 §3.1's rules (2–16 letters, tidied, a suggestion and a dice), free; no rename. Sons' wives and grandchildren are named by the draw. A name typed by the player is kept on the citizen as text; others stay an index into `people.json`.

### 3.8 Every path achievable

| Situation | Rule |
| --- | --- |
| No money for a wedding | **Not yet** is always there; the match row stays; nothing is paid without a tap |
| A full home | Births stop and a son's wedding waits, each saying "No room at home" with the next home step's room; never crowding |
| Living costs grow | Subsistence still catches a short season (ADR 0034); grown children can work outside |
| Foreclosure | The home is never seized (ADR 0030); the family never leaves |
| A town that never marries | Plays as today: no family, no change |

### 3.9 Processing order

Daily pass, system Labour: the family's hours join the founder's (§3.3, §3.6); outside work paid. Season close, system Population (spec 014 §3.12), after the founder's living costs are set: the founder's household ages with the rest; its births (§3.5), matches (§3.6); then the scale for the next season's living costs (§3.4) is read at the following close. Citizens in id order.

## 4. Data

**New or changed definitions:**

| Definition | Field | Type | Default | Bounds | Notes |
| --- | --- | --- | --- | --- | --- |
| `founder.json` `family` | `unlockEra` | era id | `hamlet` | an era | when Dadi's match first comes |
| | `weddingCost` | long (1/100 coin) | 30,000 | ≥ 0 | × the price index |
| | `adultWeight`, `childWeight` | Fixed | 0.5, 0.3 | 0–1 | the living-cost scale |
| | `wifeHours`, `nursingHours`, `grownHours` | Fixed (h a day) | 4, 2, 8 | 0–12 | |
| | `nursingYears` | int | 1 | 0–5 | life-years |
| | `wifeAge` | int | 25 | 18–59 | the ageless wife's age, drawn and counted (an adult, never a child or an elder) |
| | `matchAgainSeasons` | int | 4 | 1–16 | seasons until Dadi's match comes again after Not yet |
| | `birthChance` | Fixed | 0.35 | 0–1 | a season |
| | `birthSpacingSeasons` | int | 2 | 0–8 | |
| | `maxChildren` | int | 3 | 0–8 | |
| `strings/en.json` | Dadi's page `family.match.*` | | | | not a guide chapter: shown while the match is due, answered on its card (US-292) |
| `chronicle.json` | kinds `founderWedding` (once), `familyBirth` and `familyWedding` (each one; the town's `firstChild` stays a settler's; US-295) | | | | |
| `finance.json` | account 5295 *Weddings* | | | | outside farm profit |

**New or changed state** (save schema 28; every new field hashed once used, so the goldens don't move):

| Entity | Field | Type | Notes |
| --- | --- | --- | --- |
| `FounderState` | `WifeId` | long | 0 until the wedding |
| `FounderState` | `WantChild`, `LastBirthSeason` | bool, long | |
| `FounderState` | `MatchAgainSeason` | long | the season the founder's match comes again after Not yet; 0 (due from `unlockEra`) until the first Not yet |
| `CitizensState` | `Family` | Household | the founder's household, kept apart from `Households` so the town's household rules (§3.1 Not counted) never see it; null until the wedding |
| `Citizen` | `GivenName` | string | null unless the player named them |
| `Citizen` | `Ageless` | bool | the wife |
| `Citizen` | `FamilyWork` | enum (Fields, Outside, Home) | the wife (Fields or Home) and a grown member at home (Fields or Outside) |
| `Citizen` | `Match` | long | the season a match was offered, or −1 |
| `Citizen` | `Father` | long | −1 means the founder |

## 5. Commands and events

| Command | Parameters | Validation and rejection reasons | Effect |
| --- | --- | --- | --- |
| `Marry` | bride's name | `EraLocked` (before the Hamlet), `AlreadyMarried`, `InvalidName`, `InsufficientFunds` | paid to 5295; the wife and the founder's household made; `WantChild` on |
| `NotYet` | — | `NotOffered` (no page shown), `AlreadyMarried` | `MatchAgainSeason` = this season + `matchAgainSeasons` |
| `SetWantChild` | on | `NotMarried` | the switch |
| `NameChild` | citizen, name | `InvalidArgument` (not your unnamed child; ADR 0215), `AlreadyNamed`, `InvalidName` | `GivenName` set |
| `SetFamilyWork` | citizen, work | `NotFamily`, `NotAdult`, `NotOffered` (Home for a grown child, Outside for the wife, anything for an elder: ADR 0216 §1) | from the next daily pass |
| `AnswerMatch` | citizen, yes | `NoMatch`, `NoRoom` (a son), `InsufficientFunds` | yes: paid, the wedding; no: the match lapses |

| Event | Payload | Emitted when | Consumers |
| --- | --- | --- | --- |
| `FounderMarried` | wife, cost | the wedding | Chronicle, toast |
| `MatchOffered` | citizen, village | a grown child's match | the card, the bell |
| `CitizenBorn`, `CitizenMarried` (existing) | | births and weddings in the family | Chronicle, away card, the naming card |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Hold the founder's wedding | 30,000 | +4 h a day on your fields (or Home only); living costs × 1.5 | children become possible | none |
| We'd like a child | none | living costs +0.3 a child for 18 seasons, then a grown worker (8 h a day or outside pay) | needs room at home | switch off any time (no child already born is undone) |
| A grown child's work | none | your fields' Care, or about 18,000 a season outside | | any day |
| A grown child's wedding | 30,000 | a son: another adult at home (+0.5); a daughter: one fewer (−0.5) | room at home | none |

## 7. UI

Previews before UI code: **47** the letter's page and the wedding card; **48** *You and your family* with its Family section, a child's naming card, a member's card with the work choice, and a match card; **49** the wife's look (map and portrait) before rendering.

```
You and your family
  Your name            Ravi                      [Change name]
  Your home            Khaprail · room for 6 (5 live here)
  Your family ───────────────────────────────────────────────
  (portrait) Sita, your wife     Works 4 h a day on your fields   ›
  (portrait) Arjun, 7            At the village school (year 2)    ›
  (portrait) Meera, 3            At home                           ›
  We'd like a child     On · about 1 in 3 a season        [On]
  Living costs          Basic 18,000 × 2.1 = 37,800 a season  ?
  Today ─────────────────────────────────────────────────────
  ...

+---------------------------------------------+
|   A match for you                           |
|   Dadi has found a family in Rampur.        |
|   Her name  [ Sita            ] (dice)      |
|   A wedding costs 30,000. Your living       |
|   costs rise to 27,000 a season; she will   |
|   work 4 h a day on your fields.            |
|   [ Not yet ]   [ Hold the wedding · 30,000 ]|
+---------------------------------------------+
```

A member's card is spec 014's citizen card (portrait, age, school or work, skills, traits, health, story, close family) with, for a grown member at home, **Our fields** / **Work outside**. The founder's household card draws its tree with the founder and his wife at the top. *Why?* rows: living costs (the scale), the family's hours on Care, a birth's chance, a grown child's outside pay. On the map the family lives at the founder's home by US-291's rhythm; a grown member on your fields is drawn working there 7:00–19:00 like a labourer from town (spec 014 §3.6), the wife from 7:00 for her hours (4 h, 2 h while nursing); one who works outside is away by day; a baby under 2 is carried indoors, never drawn walking, in your family and the town's (US-295). The household's tree is the first thing in the Family section, you and your wife at the top (your place opens this sheet).

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Given a Homestead town, `Marry` is refused `EraLocked`; in the Hamlet, Dadi's page and the card come once, Not yet pays nothing and brings them again 4 season closes later, and Hold pays 30,000 × index to 5295 and makes an ageless wife in a founder's household | `FamilyTests.Wedding`, `FamilyViewTests.MatchPage` |
| AC-2 | The wife on our fields adds 4 h × nutrition to the founder's own-fields labour (2 h while her youngest is under 1), on Home only none; the day-labour share takes the founder's hours only | `FamilyTests.WifeHours` |
| AC-3 | Living costs at a close are the plan's cost × the scale (1 + 0.5 an adult + 0.3 a child) × index; the food allowance follows the scale | `FamilyTests.LivingScale` |
| AC-4 | With the switch on and room, a birth comes with 0.35 a season, at least 2 seasons apart, at most 3 children; none with the switch off or no room; seeded, same seed same family | `FamilyTests.Births` |
| AC-5 | A child named on the card keeps the typed name; refused names give spec 034's reasons; unanswered, the suggestion stands | `FamilyTests.NameChild`, `FamilyViewTests.NamingCard` |
| AC-6 | A child ages a year a season, goes to the village school from 6 and is literate after 4 years; never works | `FamilyTests.GrowingUp` |
| AC-7 | A grown child on our fields adds 8 h × nutrition × health; working outside pays the outside rate into 4100 | `FamilyTests.GrownWork` |
| AC-8 | A grown child's match asks a card; a son's bride joins the household (locked with no room), a daughter marries away and stays in the tree; each wedding costs 30,000 × index only on Hold | `FamilyTests.Matches` |
| AC-9 | The family counts in the population and literacy, never in the era gates' households, town happiness, rent, leaving, the town basket, the hiring board or the labourer draw | `FamilyTests.Counting` |
| AC-10 | The wife and the founder never age or die; grown children age and may pass as elders | `FamilyTests.Ageless` |
| AC-11 | A schema 27 save loads unmarried and round-trips; its hash before the wedding equals the old hash; the goldens don't move | `MigrationTests.Schema28_Family`, `FamilyTests.OldTownHashUnchanged`, `ReplayTests.*` |
| AC-12 | *You and your family* shows the Family section, the switch, living costs with their *Why?*, each member opening their card with the work choice | `FamilyViewTests.Section`, `WhyTests.EveryNumberHasWhy` |
| AC-13 | The family is drawn at the founder's home by US-291's rhythm, and a grown member on our fields at work 7:00–19:00 | `MapViewTests.FounderFamily` |
| AC-14 | Every path of §3.8: no cost without a tap, a full home says so, a never-married town plays as before | `FamilyTests.EveryPath` |
| AC-16 | The wife's 12 map pictures and her portrait exist, are drawn within spec 032 AC-1, and the map and every sheet that names her use them | `PeopleArtTests.Wife`, `PeopleArtTests.EveryPersonPictureIsRendered`, `SpriteSizeCheck` |
| AC-15 | Editor check by scripted touch: the wedding, a birth and its name, a member's card and work choice, a match, the family on the map | test checklist `s37-founders-family.md` |

## 9. Balancing hooks

| Metric | Expected effect | Tolerance |
| --- | --- | --- |
| Village and Township pace (ADR 0097, 0120) | unchanged: the pace bots never marry | the Balance suite's pace tests pass |
| Archetype bots (ADR 0016) | marry in the Hamlet when 30,000 is spare, want children; net worth at year 8 | the 20% rule holds. Measured (ADR 0218): grown members work outside; 1.178 net worth, 1.065 happiness at 200 seeds |
| A family's worth over time | a cost for the first 18 seasons (about 5,400 a child a season at basic), then a grown worker worth more than their 9,000 | measured, reported. Measured (ADR 0218): −2 to −9% of net worth at year 8, +6 to +16% at year 16 with grown members outside |
| Exploit: a big family working outside | each grown member nets about 18,000 − 9,000 a season at basic, bounded by 3 children and their wives | no loop: the existing exploit checks pass. Measured (ADR 0218): bounded by working age, 3 children and their wives |

## 10. Open questions (gaps, closed one per message)

- **G1. When the founder marries.** **Closed (owner, 2026-12-05): A.** A match from the Hamlet through Dadi's letter and a card; **Not yet** pays nothing, the *Find a match* row opens the card any time, and the page and card come again a game year (4 seasons) after each Not yet until he marries (§3.2).
- **G2. The wedding's cost.** **Closed (owner, 2026-12-05): A.** One cost for every wedding in the family, the founder's and each grown child's: `weddingCost` 30,000 × index, paid only on **Hold the wedding**, into 5295 *Weddings* (outside farm profit); locked with too little cash, no loan or overdraft; no dowry (§3.2, §3.6).
- **G3. The wife's work.** **Closed (owner, 2026-12-05): A with a choice.** On her card, **Our fields** (default: 4 h a day, 2 h while nursing) or **Home only** (no hours); the player picks (§3.3).
- **G4. Living costs.** **Closed (owner, 2026-12-05): A.** The plan's cost × the OECD-modified scale (the founder 1, each other adult 0.5, each child 0.3) × index, set at each close; the food allowance follows the scale (§3.4).
- **G5. Births.** **Closed (owner, 2026-12-05): A.** A *We'd like a child* switch (on from the wedding), 0.35 a season, at least 2 seasons apart, at most 3 children, only within the home's family room (§3.5).
- **G6. How the family counts.** **Closed (owner, 2026-12-05): A.** In the population, literacy and the employment rate; never in the gates' households, town happiness, rent, leases, moving out, the town's food basket, the hiring board or the labourer draw (§3.1).
- **G7. Grown children's work.** **Closed (owner, 2026-12-05): A.** Two choices on their card, **Our fields** (default, 8 h × nutrition × health, no wage) or **Work outside** (the outside rate into 4100); no Home only for them; hiring family for a wage is backlog (the business-tax loophole) (§3.6).
- **G8. Grown children's weddings.** **Closed (owner, 2026-12-05): A.** A match at 0.25 a season from 22 to 30, asked by card (Hold 30,000 or Not yet); a son's bride joins your household (Hold locked with no room at home); a daughter marries into her husband's village and stays in the tree; grandchildren by spec 014's rule within the home's room, named by the draw; a joint family under one roof (§3.6).
- **G9. Names.** **Closed (owner, 2026-12-05): A.** The player names the wife (on the wedding card) and each of his own children (a card at the birth, waiting on the return if born while away; unanswered, the suggestion stands), with spec 034's rules, free, no rename; sons' wives and grandchildren by the draw (§3.7).
- **G10. Looks.** **Closed (owner, 2026-12-05): B.** The wife gets a look of her own (`wife`: 12 map pictures and a portrait in her own saree colours, Preview 49 first, +2 points); everyone else in the family uses the existing art (§2, §3.3).

## 11. Cut first

1. Grandchildren (a son's wife has none).
2. Grown children's matches (they stay unmarried at home).
3. Nursing hours (the wife works 4 h always).
4. The work choice (every grown member on your fields).
