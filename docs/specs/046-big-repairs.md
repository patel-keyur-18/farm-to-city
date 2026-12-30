# 046. Big repairs for the town's buildings

- Status: Implemented (approved by the owner 2026-12-27, R1 to R3 closed one per message, ADR 0338; Preview 70 approved)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Public money (the treasury), Buildings (condition)
- Related ADRs: 0108 (the treasury), 0238 (roads: upkeep, renewal, wear), 0275 (a tower or drains standing by), 0337 (water and electricity bills, built together with this)
- Depends on specs: 018 and 023 (the school, the clinic, civic buildings), 021 (the treasury and its close), 025 (utilities), 039 (§3.2 a road's renewal, the pattern this follows), 042 and 043 (the Town's plants and stations), 045
- Stories: US-342 (big repairs, about 5 points), ad hoc before Sprint 52, in the same branch, save schema and balance run as US-341

## 1. Goal

A public building is not paid for once: every few years the town must repair it, and a town that puts it off gets less from it.

**Lesson:** a budget that covers only this season's costs is not balanced; the big bills are known years ahead and can be saved for.

## 2. Scope

**In:**
- A big repair every 5 game years for each building the treasury keeps up (§3.1, §3.2).
- The town pays it by itself at the close (§3.3). Unpaid, the building wears (§3.4) until it is repaired (§3.5).
- Buildings that already stand in older towns (§3.6).

**Out** (and why):
- Roads: they have their own renewal every 2 game years (spec 039).
- The highway junction: the district's.
- Your own buildings and businesses (spec 016 has their repairs) and the families' houses.
- New pictures of worn buildings: no new art until the picture memory is mended (ADR 0319).

## 3. Rules and formulas

Prices are year-0 prices that follow the price index. Money is `long`; a price times a share is `Money.MulRate`.

### 3.1 The clock and the cost (R1)

| Rule | Formula or behaviour | Default | Bounds |
| --- | --- | --- | --- |
| Due | `repairSeasons` after the season it opened or was last repaired | 20 seasons: 5 game years, 80 real days | 4 to 80 |
| Cost | `repairShare` × what the building costs the town today | 0.10 | 0 to 0.50 |
| Clock stopped | while a building does no work: a tower or drains standing by for a plant, a generator the grid replaced, the watchman's posts once the police station is open (its outposts, ADR 0380). No repair falls due; the clock goes on when it works again | | |

*Why 5 years and 10%:* the same money overall as 20% every 10 years, but a hall built around day 130 has its first repair around day 210, not day 290, and the bill is half as big when it lands.

### 3.2 The buildings

| Building | Department | One repair | Worn, it gives less of |
| --- | --- | --- | --- |
| Village school | Education | 10,500 | places for pupils (the eldest keep theirs; the others miss that school year) |
| Clinic | Health | 4,800 | care (as a crowded clinic) |
| Watchman's posts, all repaired at once (ADR 0380) | Safety | 3,000 a post | safety, crime kept down |
| Community hall | Safety | 8,000 | Belonging |
| Playground | Safety | 2,000 | play |
| Water tower | Utilities | 15,000 | clean water, its bill |
| Drains | Utilities | 12,000 | health kept |
| Diesel generator | Utilities | 9,000 | power, its bill |
| Grid connection | Utilities | 24,000 | power, its bill |
| Collection post | Utilities | 6,000 | waste taken away |
| Recycling yard | Utilities | 12,000 | Belonging, its earnings |
| Water treatment plant | Utilities | 30,000 | clean water and health, its bill |
| Sewage plant | Utilities | 24,000 | drainage |
| Secondary school | Education | 9,600 | places for pupils |
| Police station | Safety | 16,000 | crime kept down |
| Fire station | Safety | 12,000 | damage saved |
| Embankment | Utilities | 20,000 | flood losses saved |
| Solar park (spec 049) | Utilities | 40,000 | cheaper electricity, power made, environment |
| College (spec 049) | Education | 32,000 | places for students |
| Hospital (spec 049) | Health | 36,000 | room for patients |

The last nine were built with the district: the repair is 10% of the town's share.

**What it comes to.** A Township with the school, clinic, grid, hall and playground pays 49,300 every 5 years, about 2,500 a season of an income of about 100,000. A Town with every building pays about 1,79,000 every 5 years, about 9,000 a season; a City, with the solar park, the college and the hospital too, about 2,87,000, about 14,300 a season. The water and electricity bills of spec 045 bring about 10,000 and 25,000.

### 3.3 The town pays by itself (R3)

- A due repair is paid at that close **after every department and the town's debts**, from what is left, the longest overdue first. It has an account of its own, *Big repairs*, and no department's budget changes, so a repair never takes money from a service and an unpaid one never lowers one.
- It is paid whole or not at all.
- **A season ahead** it is in the bell, with whether the town will have the money; the treasury's page lists the next three at all times. It is in no season figure, because it comes once in 5 years.
- A paid repair takes 24 hours. The building goes on working through it.
- A rival chair pays repairs the same way.

### 3.4 Not paid: it wears (R2)

- At each close that leaves a due repair unpaid the building drops one step: **100%**, then **Worn, 75%**, then **Worn out, 50%**. Never lower, and it never closes.
- The step multiplies what the building gives (the last column of §3.2), on top of its department's service and how crowded it is. Evening hours for shops stay while there is power.
- It is not the department's service: a worn building never trips the floor under which a utility stops.
- **While you are away nothing wears.** A missed step waits and lands once you are back, at most one a building, and one that has been paid by then is dropped (spec 039's *held*).

### 3.5 Repair now (R2)

From the building's page, from the season before it is due: the repair's price, from the town's money or as your gift. 24 hours, then full strength and a new clock. A gift is a gift to the village, outside your farm profit.

### 3.6 Older towns

A building that stands when the town is first opened with this rule counts its age from the season it was built. Those already due, or due within two seasons, take turns: the oldest two seasons from now, the next a season later, and so on. So no two of them fall due together, and none without two seasons' notice.

## 4. Data

**Definitions** (`content/treasury.json`): `repairs`: `seasons` 20, `share` 0.10, `hours` 24, `worn` 0.75, `wornOut` 0.50, and the buildings with their department.

**State** (save schema 41, with spec 045's): for each building the season its repair is due, its step, a held step, and the repair's job. Hashed once a repair clock runs.

## 5. Commands and events

| Command | Parameters | Rejected when | Effect |
| --- | --- | --- | --- |
| `RepairBuilding` | building, payer (town or you) | not built; not due within a season; a repair is under way; not enough money; the town's money while a rival holds the chair | pays; 24 h; full strength, a new clock |

| Event | Emitted when | Shown |
| --- | --- | --- |
| `RepairPaid` | the close paid one, or you did | the away card |
| `RepairMissed` | the building dropped a step | a short message, the bell, the away card |
| `RepairDone` | the 24 hours are over | the building's page |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Keep money for repairs | less for other works now | nothing wears | a town that saves can meet the surplus goal | any season |
| Let one wait | nothing | the building gives 75%, then 50% | approval falls with happiness; a petition may follow a service that no longer reaches people well | repair now, at any time |
| Pay it yourself | your cash | full strength in a day | a gift, never paid back | none |

## 7. UI

Rows on pages that exist, no new page (Preview 70). The two buttons are the page's bottom line; on a page that has its own buttons they stand on the *Big repair* row, so there is still one line.

```
The community hall's page                 Town treasury, "Money out"
  Condition     100%                        Big repairs next season    14,000
  Big repair    14,000 coins, in 6 seasons    The community hall

Worn                                      The bell, a season ahead
  Condition     Worn: gives 75%             The community hall needs a big repair at the
  [ Repair now · 14,000 coins ]             Summer close: 14,000 coins from the town. See
```

*Why?*: the condition (what it does to the building), the repair (the share, the building's price today, when it is due and why).

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Each building of §3.2 falls due 20 seasons after it opens or was repaired, at 10% of its price today | `RepairTests.Due_Cost` |
| AC-2 | A due repair is paid whole at the close after every department, from the town's money only, in its own account | `RepairTests.Paid` |
| AC-3 | Unpaid, a building drops to 75%, then 50%, never lower and never closed, and gives (and bills) that much less | `RepairTests.Wears` |
| AC-4 | Nothing drops while away; one held step lands on return, or none if it was paid | `RepairTests.Away` |
| AC-5 | Repair now restores it in 24 h from the town's money or your gift, and is refused as §5 says | `RepairTests.Now` |
| AC-6 | A building standing by or stood down has no repair due until it works again | `RepairTests.StandingBy` |
| AC-7 | An older town's due buildings take turns, a season apart, with two seasons' notice; schema 41 round-trips | `MigrationTests.Repairs41` |
| AC-8 | Every number has a *Why?*; the treasury's rows still add up | `WhyTests.EveryNumberHasWhy`, `BooksAddUpTests` |
| AC-9 | The pages are right by scripted touch in the Editor, at 100% and 125% text | the story's Editor check |

## 9. Balancing hooks

The same run as spec 045: `balance.yml` at 200 seeds on the branch.

| Metric | Expected effect | Tolerance |
| --- | --- | --- |
| Repairs paid at their first close, a town that plays normally | 9 in 10 or more | a town left alone may let some wear, and never falls below 50% |
| Bills less repairs, a season | about zero or a little above | the town's money no easier than before |
| Pace to the Township and the Town | about day 125 and day 260 | today's targets |

## 10. Decisions

| # | Question | Decision (owner, 2026-12-27) |
| --- | --- | --- |
| R1 | How often, and how much? | Every 5 game years, 10% of what the town paid |
| R2 | What if it isn't paid? | It wears out slowly, to 75% and then 50%, and never closes |
| R3 | Who orders it? | The town pays by itself; you step in only when it is short |

## 11. Cut first

1. Paying a repair as your own gift.
2. The away card's row for a paid repair.
