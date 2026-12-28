# 049. The City's gate

- Status: Approved (the owner, 2026-12-28; C1 to C3 closed one per message, C4 and C5 from the sprint's review and C6 from the owner, closed the same day)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Player journey and eras (6. City), City building (civic services, utilities), Citizens and workforce (education, health), The founder's family
- Related ADRs: 0341 (§1 the gate, §5 the district builds for a share, §12 your children at college, the solar park), 0342 (at most about 2,500 people), 0226 (the two halves), 0262, 0270 and 0273 (district-built schools, stations and plants), 0296 (scholarships), 0266 to 0269 (the Town gate), 0340 (art), 0338 (big repairs)
- Depends on specs: 021 (treasury), 023 (clinic, coverage), 025 and 042 (power), 035 (your children), 036 (secondary school, Town gate), 040 (borrowing, bonds, tenders), 041 (the rival's plan), 043 (scholarships, private clinic), 047 (growth, enlarging)
- Stories: US-350 (the solar park, 5, S54), US-362 (electricity after 20:00, 3, S54), US-348 (the college, 8, S55), US-349 (the hospital, 5, S55), US-351 (your children at college, 3, S55, Should), US-338 (the City unlock, 5, S55)

## 1. Goal

The Town becomes a City when it can teach, heal and power its own people.

**Lesson:** a big town pays years ahead for things that only pay back later: a doctor takes four seasons to train, a power plant pays back only once there are businesses to use it, and all of it has to be saved for while the town goes on growing.

## 2. Scope

**In:**
- Three buildings the district builds for a share from the town: the college (§3.2), the hospital (§3.3) and the solar park (§3.4), and what each does.
- Your own children at the college (§3.5).
- The City gate, its progress page and the unlock (§3.6, §3.7).
- Electricity for whatever is open after 20:00 (§3.10).
- The three on the rival chair's plan (§3.8).

**Out** (and where it goes):
- The textile mill, mall, IT firm and export house: specs 050 to 052. This spec only opens the `city` era they wait for.
- Shares, the City's title and traffic: spec 053.
- Graduates who leave for want of work, a university, student hostels, hospital fees, wind power: not planned.

## 3. Rules and formulas

Money is `long` in 1/100 coin at year-0 prices and follows the price index; rates are `Fixed`; every division rounds down. Every number is content, a starting value the bots measure.

### 3.1 The three buildings: one rule

| Rule | Behaviour | Default |
| --- | --- | --- |
| From | The Town, in any order, one or all at a time | |
| Who builds | The district, for its own money; the town pays a **40% share**. No bricks or masons of the town's day | `share` 0.40 |
| Who pays the share | The treasury (`CommissionWorks`, its budget guard), your gift on the same card, a loan, a bond (your lots are bought from its page once it is issued, ADR 0354), the regional grant on works of 1,00,000 or more; as for the secondary school and the police station | |
| Time | 96 h | `buildHours` |
| Staff | The district's, paid by the district, there from the day it opens | |
| Upkeep | The town's, each season, in its department; paid in the usual order. Under 50% of its department's condition it closes until paid | |
| Big repair | 10% of the town's share every 5 game years (spec 046) | |
| Where | Seven acres of scrub beside the highway, never for sale: no field is taken and no older town has anything there. **Fixed by Preview 79** (ADR 0064) | below |
| Reach | The whole map (ADR 0334) | |

| Building | Costs the district | The town's share | Upkeep a season | Plot |
| --- | --- | --- | --- | --- |
| College | 8,00,000 | **3,20,000** | 5,000 (Education) | two acres, (21, 19) and (22, 19) |
| Hospital | 9,00,000 | **3,60,000** | 7,000 (Health) | two acres, (24, 19) and (25, 19) |
| Solar park | 10,00,000 | **4,00,000** | 4,000 (Utilities) | three acres, (12, 19) to (14, 19), beside the grid station (five at first; the owner, Preview 79: both its ends must be seen at once) |

**Why these prices.** Measured 2026-12-27 in three fast-growing test towns (US-344's rules, a mayor who goes on developing):

| Day | Residents | The treasury holds | Prices against year 0 |
| --- | --- | --- | --- |
| 300 | 655 to 801 | 17 to 20 lakh | 2.1 to 2.2 times |
| 360 | 1,061 to 1,281 | 24 to 29 lakh | 2.4 to 2.6 times |
| 400 | 1,401 to 1,622 | 35 to 42 lakh | 2.7 to 2.9 times |

The three shares are 10,80,000 at year-0 prices: about **29 lakh on day 400**. The enlargements a town of 1,500 needs (spec 047 §3.5) are about 9.5 lakh more. Together that is what such a town has saved by then, with nothing borrowed or given. ADR 0341's first guess of 30 lakh for the three was in that day's money too.

### 3.2 The college (US-348)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Who may enter | Young people of any family in the town, builders' tenants too, who hold *Secondary* and are 18 to 21, with no job of yours. The old village has no individual people, so none from it | |
| Who goes | By themselves, free, at each close: the best marks first (crafting skill), then by id, while there is a place. Not one whose family could not pay its food and rent without their pay | |
| Places | 60, and at most **15 enter a close**, so about 15 finish a season from the first year on | 60, 15 |
| Study | **4 seasons** (4 life-years). They live at home, count as residents, and earn nothing meanwhile. Nobody marries while studying; afterwards as anyone, so some of the town's women graduates marry away (ADR 0070) | 4 |
| Subject | Teacher, engineer or doctor, drawn when they enter: 2 in 5, 2 in 5, 1 in 5 | 40/40/20 |
| Finishing | *Graduate* (education level 4) in their subject; crafting skill at least 50 | |
| Pay outside | A graduate earns **50%** more than somebody who can only read (*Secondary*: 20%) | 0.50 |
| In your businesses | A graduate asks for work on the hiring board like anyone, with the trade on the row: a **teacher** for your tuition centre, an **engineer** for your construction firm, a **doctor** for your private clinic. Each does what a scholarship's does today (spec 043 §3.7): +2 a season for each child, +10% mason-days, +10 points of visits. Any graduate may work in the IT firm (spec 051) | |
| What a post pays (C5) | Teacher: you pay the tutor's 20,000 and the **district adds 10,000**, so the family has 30,000, as for a scholarship's teacher (ADR 0298); whoever the graduate is, your own child too. Engineer: 40% over the foreman's wage, as a scholarship's. Doctor: the usual 48,000 | 30,000; 0.40 |
| The scholarships | **The college takes over (C1).** From its opening no new scholarship is offered; an offer still waiting is withdrawn with a line that says why. A student you already pay for finishes as promised, comes back bonded, and gets the post as today. No new nurses: the hospital more than covers them. A graduate is nobody's: they may leave you like any worker | |
| The household | A student or graduate at home meets its *Education* need in full | |
| Land value | +0.06 within 3,000 m, beside the secondary school's | 0.06 |
| Shown | The college's page (Preview 80): students by subject, finishing at the next close, places, who can start, graduates in the town and where they work, who asks you for a job; each with a *Why?*. A Codex card *A college of its own* | |

*Does it pay a family?* Four seasons without pay, then 30 points more than *Secondary* would earn, for up to 38 seasons: paid back after about 16. It is worth it, and slow.

### 3.3 The hospital (US-349)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Beside the clinic | The clinic stays open with its doctor. Their places add up: the clinic 400 (800 enlarged) and the hospital **1,700**: 2,500 in all, about the largest City (births can take it a little past; the care then thins slowly, never a cliff) | 1,700 |
| Needs | Clean water that reaches it and the grid; without them it can't be ordered | |
| Better care | With the hospital open, each of the clinic's four effects (spec 023 §3.2) is stronger for everyone covered: | |

| Effect | Clinic alone | With the hospital |
| --- | --- | --- |
| Sick days | half as many | 35% as many |
| Health lost when food is short | half | 35% |
| Health regained a season | 1.5 times | 1.75 times |
| Elders' chance of death a season | three quarters | 60% |

| Rule | Behaviour | Default |
| --- | --- | --- |
| Epidemic | It lasts **4 days** (6 without) and a covered home is sick 35% as often (half with the clinic alone) | 4, 0.35 |
| No doctor in the clinic | The hospital covers alone, within its own places | |
| Your private clinic | Fewer people come over because the public side is full; about half the town still prefers a paid visit. Its plan and page say so before the hospital opens | |
| Shown | The hospital's page: people covered, sick days avoided, elders who stayed well, epidemics shortened; the reach overlay | |

### 3.4 The solar park (US-350)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Needs | The grid connection (spec 025): the park feeds the grid | |
| Cheaper power (C2, C4) | Electricity costs **30%** less from the day it opens, for everything of yours that uses it: the flour mill, the rice and oil mill, the food plant, the pumps and the borewell, and the City's four businesses. Diesel, coal and cooking fuel stay as they are, though the books keep them in the same account; a business that uses none (a shop closed by 20:00) saves nothing, and the park's page says so. A pump with its own solar panel (80% off) pays 30% less of what is left | `powerCut` 0.30 |
| The City's businesses | The textile mill, mall, IT firm and export house run on it (specs 050 to 052): while it is closed for want of upkeep they are idle, as the food plant is when the grid stops | |
| Spare power (C2) | The park makes power worth **1,00,000** a season at the full price. At each close what your businesses (evening light included) and pumps did not use is sold: **20%** of its worth comes into the treasury as its own line. Nobody using any: 20,000; half used: 10,000; all used: nothing. The cheaper price stays however much is used | `makes` 1,00,000, `sellShare` 0.20 |
| Homes and late hours (C6) | The homes' electricity bill (spec 045: 100 a season) and the evening bill (§3.10) are 30% less too: 70 a home. The town then takes in less from bills: at 1,500 people about 15,000 less a season, against up to 20,000 for the spare power; the park's page shows both | |
| Smoke | None (the diesel generator already goes when the grid comes, spec 025) | |
| Reputation | Environment +5 while it works | 5 |
| Shown | The park's page: power made, used and sold this season, what it saved each of your businesses, what it brought the town; the treasury's line *Spare solar power* (Preview 79, ADR 0352); each with a *Why?* | |

### 3.5 Your children at college (US-351)

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | The college is open and a child or grandchild of yours is 18 to 25, at home, married or not, not studying already | |
| Who chooses | You: *Send to college* on the member's card, with the subject | |
| School before | Your children go to the village and the secondary school like any child of the town (they do today); one without *Secondary* can't enter, and the card says so | |
| Fee | **6,000 a season** for 4 seasons, from your wallet at each close (living costs, outside farm profit). A seat is kept for them, beyond the 60. Unpaid, they come home with nothing finished | 6,000 |
| Meanwhile | They live at home, give no hours to your fields, earn nothing outside, and no match is offered | |
| After | A graduate, with *Graduate* on their card: 50% more outside, or a post in your business | |
| A post in your business (C3) | Teacher: the tuition centre's tutor; engineer: the construction firm's foreman; doctor: the private clinic's doctor. You choose it on their card or from the business; whoever holds the post is let go by the usual rules. They do what any graduate of the trade does (§3.2) | |
| Pay (C3) | **The usual wage for the post**, from the business's cash at each close, like any worker's; it comes into your own wallet as *Family wages*. So the business's books, profit and worth stay true. Its cash, then its overdraft; if neither covers it, it owes them nothing and they stay, unpaid for that season. A season is paid ahead, so when they leave the post early the days not worked go back to the business, and your wallet must hold them (ADR 0359, 0360) | teacher 20,000 and the district's 10,000, engineer 50,400, doctor 48,000 |
| Family | They never ask for a raise, get no offers from elsewhere and never give notice; no sick note, advance or severance either (ADR 0359). They stop at 60 as everyone does, when you give them other work, when the business closes, or when a daughter marries away: her match card says what post she would leave (*Not yet* keeps her) | |
| Who | Your children and grandchildren; not a wife or a son's wife | |

### 3.6 The City gate (US-338)

| Goal | Gate |
| --- | --- |
| Population | **1,500** residents, counted as the Town's (ADR 0266) |
| The college | Built and open |
| The hospital | Built and open |
| The solar park | Built and working |

- **Checked** every hour while the Town waits for it; a goal once met stays met; unlocks once: `EraUnlocked(city)`.
- **Progress:** *Becoming a City* (Menu → Letter), the *Becoming a Town* sheet with these rows, each with what it has and what it needs, a button to the building's page, and a last line with the quickest order (the solar park and hospital can stand long before 1,500 people).
- **Target:** a median of about **day 400** (370 to 430) for a mayor who goes on developing. A miss comes to the owner with its numbers.

### 3.7 The City unlock (US-338)

At `EraUnlocked(city)`: the celebration lists what opens, read from content (`unlockEra: "city"`): the four City businesses as each is built into the game. Dadi's letter chapter `city`; a Codex card *A City*; a Chronicle line. The Town page and Settings → *Your towns* say City. Nothing is torn down, and no tax, rent, grant or price changes. Growth goes on by itself to about 2,500 (spec 047).

### 3.8 A rival chair

The three join the end of his published plan: the solar park, the hospital, the college; one a game year from the treasury's cash, or at once if you pay the share yourself (spec 041 §3.6). While the town has no clean water or no grid, the water tower and the grid connection stand in his plan just before them, by the same rule (ADR 0358). So a lost election never blocks the City.

### 3.9 Processing order

At each close, after the secondary school's finishers: the college's finishers, those who come home unpaid, then the new intake. Hourly: the builds' timers, the gate.

### 3.10 Electricity after 20:00 (US-362)

Every home the town's power reaches pays for its electricity already (spec 045). From this story a business pays for its light too.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Who | Each business of yours for every hour it is open after **20:00** (to 6:00): the kirana (to 21:00), the restaurant (to 22:00), any shop you keep open late, a night shift, and the hotel, whose lights burn all night for its guests | |
| How much | **50** an hour; **100** for a large place (the restaurant, the hotel). Times the price index and the strength of the power there, as a home's bill | `eveningLight` 0, 50 or 100 a type |
| Not twice | A business that pays for its power by the kilo (the mills, the food plant) pays no evening bill | 0 |
| Where | Only where the town's power reaches (the generator, then the grid). Elsewhere it burns oil lamps, as today, and pays nothing | |
| Paid | At the season's close, from the business's cash by its usual rules; in its books as *Electricity after 20:00*, a line and an account of its own. It goes to the town, on the line of the homes' electricity bills | |
| Closed | Nothing for an hour it was shut: a festival, a strike, no worker, a fire's repair | |
| The old village's shops | Not counted: their books are not kept | |
| Shown | The hours row of the business (*Open until 21:00 · light about 200 a season*), before you choose longer hours; the business's books; the town's books; each with a *Why?* | |

Examples, year-0 prices, a season of 4 days: a kirana 200, a restaurant 800, a hotel 4,000 (10 hours a night), a shop closed by 20:00 nothing. Against profits of 5,000 to 60,000 a season it is small; the bots check that the targets of the restaurant, kirana and hotel still hold.

## 4. Data

| Definition | Field | Type | Default | Bounds |
| --- | --- | --- | --- | --- |
| `town.json` `college` | `places`, `intake`, `years`, `ageMin`, `ageMax`, `familyFee`, `familyAgeMax`, `outsideBoost`, `trainedSkill`, `subjects`, `landValue`, `landReach` | int, int, int, int, int, long, int, rate, int, 3 shares, rate, metres | §3.2, §3.5 | places 1 to 1,000; intake 1 to 1,000; years 1 to 8; shares sum to 100 |
| `town.json` `hospital` | `places`, `minCondition`, `sickCut`, `lossCut`, `gainBoost`, `deathCut`, `epidemicDays`, `epidemicFactor` | int, rates | §3.3 | cuts 0 to 0.9 |
| `town.json` `solarPark` | `powerCut`, `makes`, `sellShare`, `environment` | rate, long, rate, int | §3.4 | cut 0 to 0.8; share 0 to 1 |
| `town.json` `cityGate` | `population` | int | 1,500 | 50 to 5,000 |
| `businesses.json` | `eveningLight` | long, coins an hour | §3.10 | 0 to 1,000 |
| `treasury.json` `works`, `lines` | `college`, `hospital`, `solar_park` and their upkeep | | §3.1 | |
| `map.json` | seven acres' terrain and three places | | §3.1 | |

**State** (save schema 43 for the solar park in Sprint 54, 44 for the rest in Sprint 55): each building's `DistrictBuildState`; the power used since the last close, and each business's light not yet paid; a citizen's seasons at the college and subject; your child's fee; the City gate's goals. Hashed once used.

## 5. Commands and events

| Command | Rejected when | Effect |
| --- | --- | --- |
| `CommissionWorks` (as today) | today's reasons; before the Town; the park without the grid | the district starts building |
| `SendToCollege` (child, subject) | not yours; no *Secondary*; too young or old; no college; studying; not enough money | the first season's fee; a student |
| `LeaveCollege` (child) | not studying | home, nothing finished |
| `GiveFamilyPost` (child, business) | not a graduate of its trade; the business not open or not yours; already in a post | the holder is let go; your child starts |

| Event | Shown |
| --- | --- |
| `CollegeOpened`, `HospitalOpened`, `SolarParkOpened` | a message, the away card, the Chronicle |
| `Graduated` (a child of yours) | a message, the away card, the Chronicle; the town's own on the college's page only |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| A building's share | 3 to 4 lakh at year-0 prices | the City; graduates after 4 seasons; health at once | upkeep and repairs for good | none |
| Stay open after 20:00 | 50 or 100 an hour for light | more customers in the evening | the worker's day | change the hours at any time |
| Which first | the others wait | the park helps your power bills and the town's income, the hospital the town's health, the college is slowest to pay back | approval | none |
| Send your child | 24,000 and four seasons of their work | a professional of your own | fewer hands on your fields | bring them home, nothing kept |
| Give your child the post | the worker there is let go (severance) | the wage comes home; the trade's benefit | their outside pay ends | give them other work at any time |

## 7. UI

Previews before any UI code: the map with the three plots and buildings at both zooms; the solar park's page and the business's hours row (Sprint 54); the college's, the hospital's and the child's card, *Becoming a City* and the celebration (Sprint 55). The buildings' pages are the secondary school's and the police station's page with their own rows.

```
Becoming a City
  Population      1,212 of 1,500              [ See ]
  The college     open                          ✓
  The hospital    the town's share 9,72,000   [ See ]
  The solar park  building, 41 h left
  Quickest: the hospital now, homes alongside.
```

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Each building: share, gift, loan, bond, lots, grant and tender as for the police station; opens after 96 h; upkeep, condition and big repair; refused before the Town | The park: `SolarParkTests.Build`, `SolarParkTests.PaidAsAWork`, `SolarParkTests.Worn`; the college: `CollegeTests.Build`; the hospital: `HospitalTests.Build` |
| AC-2 | Intake by marks within the places, only who may, and never a family that couldn't live without the pay; 4 seasons; a graduate's pay, skill and trade | `CollegeTests.Intake`, `CollegeTests.SavingsDrawnOnce`, `CollegeTests.Finish`, `CollegeTests.Subjects_TwoInFive_TwoInFive_OneInFive`, `CollegeTests.Unfunded_And_Worn`; the screens in `CollegeViewTests` |
| AC-3 | A graduate hired as teacher, engineer or doctor does what a scholarship's does | `CollegeTests.Trades` |
| AC-4 | Once the college opens no scholarship is offered and a waiting offer is gone; a paid student finishes, returns bonded and takes the post | `CollegeTests.Scholarships` |
| AC-5 | The hospital's and the clinic's places add up; the five effects as §3.3; alone when the clinic has no doctor | `HospitalTests.Cover`, `HospitalTests.Epidemic` |
| AC-6 | The private clinic's plan names the hospital, and its visits fall by the overflow only | `HospitalTests.PrivateClinic`, `HospitalViewTests.ThePrivateClinicsPlan` |
| AC-7 | Electricity costs 30% less in the mills, the plant and the pumps, and diesel, coal and fuel not a coin less; the spare is sold by the formula, nothing once all is used; nothing while the park is closed | `SolarParkTests.Cut`, `SolarParkTests.Spare`, `SolarViewTests` |
| AC-12 | A business open after 20:00 with power pays by the hour, once, to the town, and nothing when shut, unpowered or paying by the kilo; 30% less with the park, homes too; the hours row says it before you choose | `EveningLightTests`, `SolarViewTests.TheHoursRow_SaysItsLight` |
| AC-8 | Your child: the fee, the seat, no hours meanwhile, home unpaid; the post, the wage from the business into your wallet to the coin, net worth unchanged by it; a daughter's match names the post | `FamilyCollegeTests`, `FamilyCollegeViewTests` |
| AC-9 | The gate's four goals latch, in any order; the unlock once; never blocked by a lost election | `CityGateGoalTests`, `RivalTests.City`, `CityViewTests`; the day in `CityGateTests.CityGrowth` |
| AC-10 | Older saves take the new plots' ground; round trips | `SolarParkTests.SavedAndCloned`, `MigrationTests` (`schema43` fixtures), `MigrationTests.City44` |
| AC-11 | Every number has a *Why?*; books add up; every page fits at 80, 100 and 125% | `WhyTests`, `BooksAddUpTests`, `SheetLayoutCheck` |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| The City, `CityBot` with the three buildings and spec 047's steps, 200 seeds | median about day 400 | 370 to 430 |
| The treasury | never below zero, every department paid at the City | |
| Students | 40 to 60 at day 400; no family pushed into want | |
| The kirana, restaurant and hotel with the evening bill | inside their targets | |
| Working adults lost to study | under 8% of the town's | |
| The private clinic after the hospital | still above zero at the usual fee in a town of 1,500 | |
| Your child's four seasons and post | no money loop: the wage moves from the business to your wallet and makes nothing; four seasons' fees (24,000) and lost outside pay (23,760 a season with *Secondary*), about 1,19,000, are paid back in about 5 seasons by a doctor or an engineer and about 19 by a teacher | |

## 10. Questions for the owner

| # | Question | Decision |
| --- | --- | --- |
| C1 | When the college opens, do your scholarships stay? | **Closed (the owner, 2026-12-28): A.** The college takes over; no new scholarships (§3.2) |
| C2 | What does the solar park do, when the grid already lights every home? | **Closed (the owner, 2026-12-28): both.** Cheaper power for every business, and the spare power sold for the town (§3.4) |
| C3 | What can your graduate child do in your business, and for what pay? | **Closed (the owner, 2026-12-28): B.** The post at the usual wage, which comes home to you (§3.5) |
| C4 | Only the flour mill, the rice and oil mill, the food plant and the pumps pay for electricity today (the review). Who gains from the cheaper power? | **Closed (the owner, 2026-12-28): A.** Those that use electricity, and the page says so (§3.4) |
| C5 | A teacher's post pays 20,000 a season, less than the 29,700 a graduate earns outside (the review). What does a graduate teacher earn? | **Closed (the owner, 2026-12-28): A.** The district adds 10,000 for every graduate teacher (§3.2) |
| C6 | The owner, 2026-12-28: homes, shops and whatever is open after 20:00 use electricity too. Homes pay a bill already (spec 045). What does a business open after 20:00 pay? | **Closed (the owner, 2026-12-28): A.** By the hour, to the town; its own story in Sprint 54 (§3.10) |

## 11. Cut first

1. Your children at college (US-351, a Should).
2. The hospital's epidemic rule.
