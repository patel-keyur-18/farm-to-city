# 044. Who works the plough and the tractor

- Status: Approved (owner, 2026-12-13; G1 to G8 closed one per message; amended at the plan check, G9 and G10, 2026-12-24, ADR 0299)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Farming (the equipment ladder), People (hands and hiring)
- Related ADRs: 0075 (spec 013), 0088 (machines on the map), 0089 (equipment as built), 0137 (your tractor for neighbours), 0163 (one hire and one wage for a crew), 0189 (the plough's ploughman and the tractor's driver as art only), 0190 (a tap on the ploughman opens his field), 0226 (§ the plough and tractor; the owner's scope), 0230 (the art budget)
- Depends on specs: 003 (§3.7 accrual points, the Care pool), 006 (hands, hours, Care), 013 (§3.2 the equipment ladder), 015 (the hiring board, workers, letting go), 032 (§3.9 the machines' pictures), 039 (a driver's wage, 27,000)
- Amends: spec 013 §3.2 (a machine needs an operator) and §7; spec 015 §3.1 (two roles); spec 006 §3.2 (the hours a hand or the founder gives to a machine); spec 032 §3.9 (the picture follows the rule)
- Stories: US-326 (who works the plough and the tractor, 5 points, S49)

## 1. Goal

A machine is someone's day: buying a plough or a tractor means choosing who works it, and the time it takes is time off the fields.

**Lesson:** a machine saves labour but needs labour; the saving is the difference, and a big machine on many acres pays for a driver while a small one often does not.

## 2. Scope

**In:**
- Every plough and tractor you own, bought or leased, needs one **operator** (§3.1).
- Who can be the operator: a hired Ploughman or Driver, one of your farm hands, or you (§3.2, §3.4, §3.5).
- The hours a machine takes from its operator (§3.3).
- Buying or leasing: the "Who works it?" rows (§3.6).
- The operator leaves or cannot be paid: the machine goes idle with a note (§3.7).
- Older towns' machines: one season's grace (§3.8).
- What the map and the Equipment sheet show (§3.9).

**Out** (and where it goes instead):
- A machine hired for a day: it comes with its driver as today ("2,000 a day with a driver"); nothing changes.
- The tempo (spec 028 §3.7, ADR 0162): its legs and its rider are unchanged.
- Tractors and drivers of the tractor-hire business and the trucks and buses: their own crew (specs 039 and 043), not this operator.
- Driving schools, an operator's skill changing a machine's effect, a pair of operators, shifts: not in 4A.
- A combine harvester: not in the game (ADR 0089).

## 3. Rules and formulas

Every coin amount is a year-0 price that follows the price index (ADR 0034). Quantities are integers or `Fixed`; no floats (ADR 0018).

### 3.1 A machine needs an operator (G1)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Needs | The ox plough and the tractor are `needsOperator`. Leased machines need one too | content flag |
| Running | `EquipmentRules.Running` (spec 013, ADR 0089) gains a fifth test: **an operator is named** and works (see §3.7). A machine that is not running covers no field: its acres go back to hand tools (labour cut 0, Tools 1.00), a crop already sown keeps its Tools factor (ADR 0089) | |
| Idle machine | Costs what it cost before it stood idle except **diesel** (paid only for fields a machine works, ADR 0089): its lease or its depreciation, and maintenance when on. It is told in the machine's *Why?* ("Idle: nobody works it. The lease still costs 30,000.") | |
| One each | A machine has at most **one** operator and a person works at most **one** machine | |

### 3.2 Who can be the operator (G2)

| Operator | How | Cost |
| --- | --- | --- |
| **A hired Ploughman or Driver** | Two new roles on the hiring board (spec 015 §3.1): Ploughman for the ox plough and Driver for the tractor. Post a job from the machine's card or People → Hire; the same interview, reference check, offer and negotiation as any role. The post names the machine; the person hired takes it | wage **27,000** a season at skill 50, as spec 039's driver |
| **One of your farm hands** | **Give it to him** from the machine's card. The hand must be under contract, not lapsed | no extra wage; his hours (§3.3) |
| **You** | **Drive it yourself** (§3.4) | no wage; your hours |

- **A hired operator is a business-style worker, not a resident hand** (G5): no hut and no family house. A townsperson of yours aged 18–59 takes the job (not a hand, a worker or manager elsewhere, a council or district post, a pupil, an elder, or your family) and it counts as a **town job** (spec 036 §3.7); otherwise a worker commutes from a neighbouring village and is not a citizen. Their card says "Works your tractor".
- **Pay** is paid upfront at each close with the other wages, in one line **Operators** on the P&L's wages, a townsperson's household receives it. A renewal follows ADR 0081 and spec 015 §3.3: a worker whose skill has grown asks more.
- **A hand given a machine keeps his own wage and his own contract.** Taking it from him, or letting him go, is the card's **Change**; no notice period.
- **Skill changes only the wage** (the market wage by skill, spec 015 §3.1), never the machine's effect, a good driver and a poor one do the same work.

### 3.3 What a machine takes from its operator's day (G3)

For each day, the machine **works** the fields it covers that have a growing crop (spec 013 §3.2, ADR 0089), in the order machines take them (the well acres first, then by id), plus, for the tractor, the neighbours' acres it works (ADR 0137), after your own.

```
operatorHours(machine) = acresWorkedToday × operatorHoursPerAcre
availableHours(operator) = the operator's HandHours (hand, spec 006 §3.2), or the founder's field hours, or a hired operator's 8 × (0.70 + 0.50 × skill ÷ 100)
```

| Machine | `operatorHoursPerAcre` | On its full acres, wheat (4 h an acre a day) |
| --- | --- | --- |
| Ox plough | **0.4** | 6 acres: takes 2.4 h, saves 6 × 4 × 15% = **3.6 h**, net **+1.2 h** and Tools 1.03 |
| Tractor | **0.25** | 20 acres: takes 5.0 h, saves 20 × 4 × 35% = **28 h**, net **+23 h** and Tools 1.06; with the neighbours' 8 acres a morning (ADR 0137) it takes 7.0 h |

- **A hand or you:** the hours the machine takes come **out of** his or your field hours (the Care pool, spec 006 §3.2); the rest still tend the fields. The machine's hours are taken **first**.
- **A hired Ploughman or Driver:** works only the machine; the rest of his paid day does nothing for the fields.
- **The cap:** a machine works acres only while `operatorHours ≤ availableHours`. If the operator has fewer hours than the fields need, the machine works its first fields in order until they run out and says "works 17 of 20 acres: Ramu has no more hours". The fields it does not work get hand tools that day.
- **Accrual points** (spec 003 §3.7): the machine's hours change when the fields it works change (a sowing, a harvest, a field cleared, an operator named or removed). Each is an accrual point so no hours are gained or lost in between.
- **Neighbours' acres** (ADR 0137) count in `acresWorkedToday` after yours, at the same rate. **The tractor's operator drives for neighbours** (G9): the old "needs a hired hand who can drive it" test goes for the tractor (the tempo keeps it). Neighbours get as many whole acres as the operator's hours left after your fields allow, up to 8, and the fee, diesel and extra wear follow the acres done. Nothing else of ADR 0137 changes.
- The values `operatorHoursPerAcre` are balancing data in `content/farming.json` (ADR 0027); the economy model may tune them without re-approval, the rule above may not.

### 3.4 You can drive (G4)

- The machine's card gets **Drive it yourself**. Your hours come from `FounderFieldHours` (spec 006 §3.2): fatigue, nutrition and health count (ADR 0010), so a tired founder gives fewer hours and the machine may work fewer acres.
- You can work **one** machine at a time; naming yourself to a second takes you off the first (the card says so before it asks).
- Day labour (spec 003 §3.7) and outside work take only the hours that are left after the machine's.
- If the field hours run short, Care's *Why?* names it: "You drive the plough: 2.4 h".

### 3.5 Pay and housing (G5)

Set in §3.2. A hired operator needs no housing. His contract, renewal, raise, letting go and reputation follow spec 015 §3.3, §3.8 and §3.9. **Unpaid at a close, he leaves at that close** (G10): the machine is idle at once and no wage is owed. A raise refused and still underpaid, he leaves at the next close (ADR 0082).

### 3.6 Buying and leasing: "Who works it?" (G6)

- **Buying is always allowed.** The purchase card (buy or lease) shows **Who works it?** as rows: **Drive it yourself**; each of your hands under contract with the hours he would have left ("Ramu · 5.2 h left"); **Hire a {Driver, Ploughman}** (opens the board with the post ready, the machine named); **Decide later**. The bottom line has one button, **Buy** (or **Lease**).
- **Decide later** leaves the machine idle (§3.1): its card says "Nobody works it" in the warning colour, and the bell holds the note until someone is named.
- The board's post, if you choose Hire, is opened with the purchase; a hired person's start takes the machine from that day.
- You can name or change the operator later from the machine's card, or from People for a hand.
- Selling the machine, or its bullocks being sold (the plough's pair, ADR 0089), frees the operator without further cost.
- A machine **hired for a day** comes with its driver as today; nothing is asked and it needs no operator.

### 3.7 The operator goes (G6)

An operator stops working a machine when he dies, retires, moves away, is let go, his contract lapses (a hand's, spec 006), a hired operator is unpaid at a close, or you change him. Then:

- The machine is **idle at once** (§3.1), unless you named the next person in the same action (Change).
- The bell gets "Nobody works your tractor" (an alert that stays until it is answered), the away card lists it ("While you were away: your tractor stood idle from Tuesday"), and the Chronicle does not (not a first or a record).
- Nothing else is taken from you; no refund, no penalty, no event roll.
- The next close's diesel is paid only for the fields it worked (ADR 0089).

### 3.8 Older towns: one season's grace (G7)

- When a save from before this story is loaded (the new state absent), **each machine with no operator gets a grace** until the end of the season that is running; it keeps working with its card saying "Name who works it before the close" and a bell note.
- At that season's close, with nobody named, the machine goes idle (§3.1). Naming an operator ends the grace at once.
- A machine bought after this story has **no grace**: it is idle at once if "Decide later" was chosen (§3.6).
- The grace is saved (§4), hashed only once used; the golden replays of towns without a plough or tractor are unchanged.

### 3.9 The map and the sheet (G8)

- **At work:** a machine with an operator, not broken, its diesel and lease paid, is drawn at work from 7:00 to 19:00 as now (ADR 0088): the plough team with its ploughman picture (`person_hand_m`, ADR 0189, at people's size), the tractor with its driver in the picture. The man is the same generic picture whoever the operator is.
- **Idle:** a machine with no operator, or a machine that is broken or unpaid, is **parked**: the tractor and its trolley on the farm lane's acre 167 even by day (the plain tractor picture with nobody, which exists), the bullocks in their shed. **No new picture is made** (the sprite budget, ADR 0230).
- **A tap on the ploughman** opens his field, as now (ADR 0190). A tap on a parked machine opens its sheet.
- **Menu → Equipment** (the sheet of spec 013 §7) gets one row of the operator under each machine: "Worked by Ramu (a hand) · takes 2.4 h a day · saves 3.6 h", or "Nobody works it" in the warning colour. Every number has a *Why?* ("Plough: saves 3.6 h, takes 2.4 h of Ramu's day"). A **Change** button opens the "Who works it?" rows of §3.6.
- A hired operator's own card (People) shows "Works your tractor", his wage, and what the tractor saves.
- One line of bottom buttons in every pop-up; the rows carry the choices (ADR 0233).

### 3.10 Processing order

Unchanged from spec 013 §3.5, with these additions: at 6:00 posts are filled and a hired operator's contract checked (spec 015 §3.10); the day's operator hours are computed when the fields it works are set (the first hourly pass of the day, and at each accrual point); the machine's `Running` is read after them; at the close the **Operators** wage is paid with the others, then the grace is checked (§3.8), then diesel.

## 4. Data

**New or changed definitions** (static content in `content/*.json`):

| Definition | Field | Type | Default | Bounds | Notes |
| --- | --- | --- | --- | --- | --- |
| `farming.json` machines[] | `needsOperator` | bool | plough true, tractor true, tempo false | | |
| | `operatorHoursPerAcre` | Fixed | plough 0.4, tractor 0.25 | 0–2 | |
| | `operatorRole` | string | `ploughman`, `driver` | | |
| `hiring.json` roles | `ploughman`, `driver` | role | wage 27,000 at skill 50, skill used Farming, no housing, 8 h | | |
| strings | the new roles, the rows, the card, the bell note | | | | |

**New or changed state** (the next free save schema at the time of the story; one migration and fixture; hashed only once used, so a town without a plough or tractor hashes exactly as before):

| Entity | Field | Type | Notes |
| --- | --- | --- | --- |
| `Machine` | `OperatorKind` (none, founder, hand, worker) | byte | |
| `Machine` | `OperatorId` | long | the hand's or worker's id |
| `Machine` | `GraceUntilSeason` | int | 0 when none (§3.8) |
| `Machine` | `OperatorHoursToday`, `OperatorAcresToday` | Fixed, int | the day's hours and acres worked, for the *Why?* |
| A worker | the workplace is a machine | | a `CitizenJob` of a new kind **Machine** with the machine id, like Business (the plan check decides how a commuter worker is kept, §10) |

## 5. Commands and events

**Commands:**

| Command | Parameters | Validation and rejection reasons | Effect |
| --- | --- | --- | --- |
| `SetMachineOperator` | machine id, kind, id | `NoSuchMachine`, `NotYourHand`, `HandLapsed`, `AlreadyWorksAMachine` (confirmed on the card, which takes him off the first), `Broke` for a lease the founder can't pay (as `LeaseMachine`) | names the operator; an accrual point |
| `ClearMachineOperator` | machine id | `NoSuchMachine`, `NoOperator` | the machine goes idle; a hired operator is let go as spec 015 §3.9 |
| `PostJob` (extended) | role `ploughman` or `driver`, machine id, wage | the board's reasons (spec 015), `NoSuchMachine`, `AlreadyHasOperator` | a post for the machine |
| `BuyMachine`, `LeaseMachine` (extended) | + the operator choice (none, founder, hand id) | as today, `NotYourHand` | the machine is bought and named in one action |

**Domain events:**

| Event | Payload | Emitted when | Consumers |
| --- | --- | --- | --- |
| `MachineOperatorSet` | machine, kind, id | an operator is named | the sheet, the chronicle (no), the play log |
| `MachineIdle` | machine, reason (none named, left, died, retired, lapsed, unpaid, grace ended, sold animals) | the machine stops working for want of an operator | the bell, the away card |
| `MachineGraceStarted` | machine, until season | an older town is loaded (§3.8) | the bell |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects on other systems | Reversibility |
| --- | --- | --- | --- | --- |
| Drive it yourself | your hours (2.4 h plough, 5 h tractor on full acres) | the machine saves its hours; Care may fall if you were short | day labour and outside work lose the hours | change any day |
| Give it to a hand | his hours | as above | his field work falls by the same | change any day |
| Hire a Ploughman or Driver | the post fee (200), then 27,000 a season | a driver is cheap against 28 h a day; a ploughman is not worth it on 6 acres | a town job | let go; no notice |
| Decide later | nothing | an idle machine saves nothing and a lease still costs | bell note | name anyone any day |

## 7. UI

Previewed as artifacts that look exactly like the game before any UI code (the next free Preview numbers; Previews 26 and 27 are spec 039's): the purchase card with the **Who works it?** rows (buy and lease; with no hand, with one hand), the Equipment sheet with each machine's operator row (working, idle, hours capped, a hand's hours, a hired driver), the hiring board's Ploughman and Driver posts, the bell note and the away card line, the older-town grace note, and the map (the tractor working, the same parked idle).

Sheets keep one line of bottom buttons (ADR 0233); the choices are rows. Text at 80, 100 and 125% (`SheetLayoutCheck`). *Why?* on every number (the hours taken, the hours saved, the idle cost, the wage, the cap).

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | A plough or tractor with no operator is not running: it covers nothing, no diesel is charged, a crop sown under it keeps its Tools | `OperatorTests.IdleWithoutOperator`, `DieselOnlyWhenWorking` |
| AC-2 | A machine takes `acresWorkedToday × operatorHoursPerAcre` from its operator (plough 6 acres: 2.4 h; tractor 20 acres: 5.0 h; the neighbours' 8 acres 2.0 h) and the rest still tend the fields | `OperatorTests.Hours`, `NeighboursCount` |
| AC-3 | The founder can drive; his hours fall by the machine's; fatigue shortens what he gives | `OperatorTests.FounderDrives`, `FounderFatigue` |
| AC-4 | A hand given a machine keeps his wage; his Care hours fall by the machine's | `OperatorTests.HandGivenMachine` |
| AC-5 | A hired Ploughman or Driver is hired from the board at 27,000, needs no housing, counts as a town job (a townsperson) or commutes (a migrant), and gives the machine his hours, not the fields' | `OperatorTests.HiredOperator`, `NoHousing`, `TownJob` |
| AC-6 | One person works one machine; naming the same person twice is refused or confirmed as a move | `OperatorTests.OneEach` |
| AC-7 | When the operator has fewer hours than the fields need, the machine works its first fields in order and the rest get hand tools | `OperatorTests.Cap` |
| AC-8 | Buying or leasing with an operator names him in one action; "Decide later" leaves the machine idle with a bell note | `OperatorTests.BuyWithOperator`, `DecideLater` |
| AC-9 | An operator who dies, retires, lapses, is let go, is unpaid or changed makes the machine idle at once with a bell note and an away line; nothing else is taken | `OperatorTests.Leaves`, `Unpaid`, `AwayLine` |
| AC-10 | An older town's machine with no operator gets a grace to the end of the season running, keeps working, goes idle at that close, and naming ends it; a town with no plough or tractor loads and hashes unchanged | `OperatorTests.Grace`, `GraceEnds`, `SaveFixture` |
| AC-11 | A machine hired for the day, and the tempo, need no operator and act as today | `OperatorTests.DayHireUnchanged`, `TempoUnchanged` |
| AC-12 | An idle or broken machine is drawn parked, one at work is drawn working; no new picture; a tap on the ploughman opens his field | `EquipmentViewTests.MapIdle`, `MapWorking` |
| AC-13 | The Equipment sheet shows each machine's operator row, the hours and the saving, with a *Why?* on each; **Change** opens the rows; one line of buttons; text at 80, 100, 125% | `EquipmentViewTests.OperatorRow`, `ChangeRows`, `SheetLayoutCheck` |
| AC-14 | Every town can reach a working plough: a town with the founder alone can buy it, drive it and net hours | `OperatorTests.FounderAlone` |
| AC-15 | The archetype bots assign operators (the saver drives; the others give it to a hand or hire a Driver) and ADR 0016's 20% rule holds on 200 seeds; no money or hours loop | `ArchetypeTests` (extended), `OperatorTests.NoLoop` |
| AC-16 | The golden replays are unchanged except for a town with a plough or tractor (re-pinned once, said in the commit) | the golden replay tests |

## 9. Balancing hooks

| Metric | Expected effect | Tolerance |
| --- | --- | --- |
| The plough's net hours on its full acres (3.6 saved, 2.4 taken) | +1.2 h a day and Tools 1.03 | the rates tuned in `content/` so the plough still pays back at a hand's hours; if it does not, lower `operatorHoursPerAcre` before changing the rule |
| The tractor's net hours | about +23 h a day on 20 wheat acres | a driver at 27,000 a season repaid within a season of the saving |
| A hired Ploughman on 6 acres | loses money (3.6 h saved is about 14,000 against 27,000); the card says so | intended, not tuned away |
| ADR 0137 (your tractor for neighbours) | the neighbours' acres now take 2 h of the driver's day | re-measured in the balance pass; its payback stays as spec 013 and ADR 0137 set |
| ADR 0016's rule on 200 seeds | within 20% | held |
| Care (hours short) | no more than a point lower with a hand or you driving | measured |

## 10. Open questions

None for the owner (G1 to G8 closed). Left to the story's plan check, each a build detail inside the rules above:

- How a **commuting** operator who is not a citizen is kept (a worker record with the machine as the place, as the crew's neighbours' workers in spec 038 §3.1).
- Whether `OperatorAcresToday` is recomputed hourly or only at accrual points (the rule is the same).
- Which of `PostJob`'s roles the board's Hire rows show before a machine exists (none: a post needs its machine).

### Decisions (owner, 2026-12-13; one gap a message)

| Gap | Decision |
| --- | --- |
| G1 Does a machine need a person | **A:** yes, one operator, a real person; without one it stands idle |
| G2 Who may work it | **A:** a hired Ploughman or Driver, one of your hands, or you |
| G3 How much of the day | **A:** in proportion to the acres it works today (plough 0.4 h, tractor 0.25 h an acre); a hand's rest of the day still tends fields; a hired operator works only the machine |
| G4 May you drive | **A:** yes; your hours, with fatigue |
| G5 Pay and housing | **A:** 27,000 a season, no housing, a town job; skill changes the wage only |
| G6 Buying with nobody named | **A:** always allowed; "Who works it?" rows; "Decide later" leaves it idle with a bell note; the same note when the operator goes |
| G7 Older towns | **A:** one season's grace, then idle |
| G8 Map and sheet | **A:** a working machine drawn at work, an idle one parked, no new picture; the operator on the sheet |
| G9 Who drives for neighbours (2026-12-24) | **A:** the tractor's operator, after your own fields; the old "needs a hand" rule goes |
| G10 A hired operator you cannot pay (2026-12-24) | **A:** he leaves at that close and the machine stops at once |

## 11. Cut first

If this spec runs over, drop these first, in order:

1. The away card's idle line (the bell keeps its note).
2. The hired Ploughman role (the plough then needs a hand or you; the Driver stays).
3. The grace for older towns (the machine goes idle at load with the card explaining).
4. The neighbours' acres counting in the operator's hours (§3.3; ADR 0137 as built).
