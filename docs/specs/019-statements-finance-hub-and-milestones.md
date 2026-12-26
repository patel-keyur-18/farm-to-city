# 019. Your statements, the finance hub and wealth milestones

- Status: Approved (2026-10-27, ADR 0078; G1–G8 closed with the owner, §10). Amended 2026-10-29 (ADR 0083, G9–G14): Money and loans opens on *This season*; **re-approved by the owner 2026-10-30**. Amended 2026-11-11 by the Sprint 18 plan check (ADR 0101, G15–G21 in §10): every amount due, the deposit only with consent, the cash flow groups, itemised statements, the hub's floors and today's coins, milestones from past reports
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Assets and wealth (net worth, the personal finance screen, wealth milestones, asset classes); Learning layer (reports every player can read)
- Related ADRs: 0083 (*Your season*, built in Sprint 15), 0008 (rupee-scale coins), 0009 (credit from day one), 0032 (P&L grouping, home use), 0034 (inputs in store are an asset; the price index), 0038 (foreclosure), 0044 (net worth kept, land on its own row), 0068 (each business's own books), 0076 (schemas by sprint), 0077 (the Village; the Codex)
- Depends on specs: 005 (the ledger, credit, the season report), 008 (sheets and *Why?*), 016 (business books, net worth's businesses), 018 (the Codex, advisors)

## 1. Goal

The player reads their own money the way a business reads its books, profit and loss, cash flow and a balance sheet each season, and sees on one screen how their wealth is built, how much of it is borrowed, how long it would last in a bad season, and how much of it earns without their own work.

**Lesson:** profit is not cash; net worth is what you own minus what you owe; an emergency fund buys time; leverage cuts both ways; passive income is what frees you to build.

## 2. Scope

**In:**
- The founder's three statements each season: profit and loss (spec 005's season report, kept), a cash flow statement, a balance sheet; past seasons kept.
- **Your season** (§3.9, ADR 0083; built in Sprint 15, US-221): Money and loans opens on what you earned and spent this season, line by line, why your cash moved differently from your profit, and what's already due next season.
- The finance hub on Money and loans' *Your wealth* tab: net worth's trend, what your wealth is made of, debt to assets, the emergency fund, the passive income ratio, each with its *Why?*.
- Wealth milestones.
- A savings deposit at the co-op bank (G4).

**Out** (and where it goes instead):
- Town bonds, shares and investments: Town era (Phase 4, F18.1).
- Leasing land out, rental property beyond family houses: Phase 3 (zoning, rentals).
- The town report and the treasury's budget-versus-actual: Phase 3 (F15.1).
- Scenarios, grades and difficulty: Phase 5.

## 3. Rules and formulas

Money is `long` 1/100 coin; ratios are `Fixed`, shown as whole percents or one decimal (§3.3); every coin amount is in today's coins (ADR 0034).

### 3.1 Your statements (§10 G1, G2)

At each season close the founder's ledger (spec 005) is reported as three statements, laid out as a business's Books (spec 016 §7), so a player who has read the mill's books reads their own the same way.

| Statement | Lines | Source |
| --- | --- | --- |
| Profit and loss | As spec 005's season report now (money from harvests, what farming cost, did the farm make money, other money, the family's living, interest, losses, what's left) | Unchanged |
| Cash flow | **Your work** (every income and expense, gifts to the village and interest paid and earned included; inputs into the store, wages and living paid ahead, the supermarket's payment), **What you bought, sold or saved** (land, buildings, machines, trees and orchards, animals, cash put into or taken back from businesses, the savings deposit on its own row), **Borrowing** (loans taken, principal repaid, foreclosure payments); opening and closing cash (ADR 0101 §3) | Each cash posting by the other side of its entry; a sale's whole price where the thing was bought |
| Balance sheet | **What you own** (cash, deposit, produce and inputs in store, land at market, buildings and machines at book, animals, businesses at equity, owed to you, each valued as net worth values it); **What you owe** (each loan); **Net worth** | `NetWorthSnapshot` (ADR 0044), at the close |

- Interest is under *Your work* (a cost of running the farm), principal under *Borrowing*.
- Past seasons: every report is kept (as since spec 005); the screens show the last 8 (2 game years), each opening its three statements (ADR 0101 §4).
- **Nothing moves without the player seeing it** (owner, ADR 0101 §4): a row is a kind of movement; its *Why?* lists every movement behind it (day, what, from or to whom, amount); the ledger keeps 8 seasons of entries; there is never an *Other* row; the close's own movements are on its report and the away card. The close's payments belong to the new season, so each statement's opening and closing cash are *Your season*'s.
- **Against last year (G2).** The founder's season report shows each line beside **the same season last year** ("Winter: 46,200 · last Winter 31,900"), with a *Why?* naming the biggest change; before a year has passed it says "First Winter". A farm's seasons differ too much to compare with the season before; a written plan stays with businesses (spec 016).

### 3.2 The finance hub (§10 G3)

Money and loans becomes the hub (G3: no new screen, reached from the cash pill as now) and is redesigned in the Store and People layout (§7). It has two tabs (G9): **This season** (§3.9), where it opens, and **Your wealth**, which holds the hub:

| Row | Formula | Shown as |
| --- | --- | --- |
| Net worth's trend | Net worth at each of the last 8 closes and now, **restated in today's coins** by the price index at each close (recomputed from the town's seed, ADR 0101 §6) | A small line chart; its *Why?* names the biggest change each season, in today's coins and as counted then |
| What your wealth is made of | Each asset class's share of what you own | A pie (as the household budget's), legend with amounts |
| Debt to assets | What you owe ÷ what you own | Percent; under 30% "comfortable", 30–60% "stretched", over 60% "risky" (rural lending norms) |
| Emergency fund | (cash + deposit) ÷ everything the next close takes from your cash (§3.9's *Next season, already due*), living never under the basic plan (ADR 0101 §1, §6) | Seasons, one decimal ("1.4 seasons"); under 1 in amber |
| Passive income | Passive income a season ÷ the family's living a season at the plan you're on, never under the basic plan (§3.4) | Percent, never under 0%; 100% is "passive income covers your living" |

Each row has a *Why?*; the accountant advisor (spec 018) may add one line. The accountant's debt note fires at the risky band (60%), reading the same number from `finance.json` (ADR 0101 §6).

### 3.3 Rounding

Percents are whole, rounded down; seasons to one decimal, rounded down (an emergency fund never looks bigger than it is).

### 3.4 Passive income (§10 G5)

Income that comes without the founder's own labour in a season (G5): rent received from family houses and from your godown in the mandi town (spec 013 §3.4, owner 2026-11-03), interest on the deposit, and the season's net profit of each business with a hired worker at the close (not ones you run), a loss counting against it (ADR 0101 §6). The farm, even with hands, isn't counted (you still decide and sow). The family's living is the plan you're on, never under the basic plan: a family eating from the store has no cash living cost, and the ratio would have no meaning.

### 3.5 A savings deposit (§10 G4)

The co-op bank takes deposits, as real rural co-op banks do (G4): **Put in** / **Take out** any amount, any time, from Money and loans; interest 1.5% a season (about 6% a year, a rural savings rate) added to the deposit at each close, so it compounds; it counts in the emergency fund and passive income, never as collateral (it's yours to take). Inflation (2–6% a year) is shown beside it, so the player sees cash in hand lose value and the deposit roughly keep it.

Account **1020 Bank deposit**; its interest goes to **4400 Interest on savings** (*Other money*, not farm profit). **When cash runs short at the close** (ADR 0101 §2, owner):
- At 00:00 of a season's last day, if the close would come up short, an alert (and, while away, a notification held to the end of quiet hours) says what's short and what would go unpaid, with **Pay from my savings**, **Sell from the store**, **People** (let a hand go) and **Borrow**. Something done that day that makes it short again raises it again.
- Nothing leaves the deposit without consent: a yes covers that close; the savings sheet's standing choice *If cash runs short at the close* is **Ask me** (default) or **Always pay from my savings**. With consent the shortfall comes from the deposit in the close's order and the report and away card say so; without it the close runs as before and the deposit is untouched.
- Never collateral (lenders' room ignores it) and never seized at a foreclosure.

### 3.6 Wealth milestones (§10 G6)

The GDD's five (G6), each once: a toast and a line in Money and loans' *Milestones* (with its season); never a reward, so they never steer play:

| Milestone | When |
| --- | --- |
| First lakh saved | Cash + deposit − what you owe reach 1,00,000 at a close (borrowed cash isn't savings) |
| Twice what you inherited | Net worth reaches twice the inherited estate **in today's coins** (the net worth of a fresh game from the town's seed and content, stored once; ADR 0101 §7) |
| First rent | The first rent received |
| Debt-free | Your own last loan closes by being repaid, after having had one (a foreclosure's write-off doesn't count; businesses' loans are on their books) |
| Passive income covers your living | The passive income ratio ≥ 100% at a close |

*First lakh saved* stays 1,00,000 as counted: the lakh is its name. Several at once share one toast. An older town's first close after the update records each milestone its kept reports show was reached, with the season it happened, in one toast ("4 milestones from your past seasons"); what the reports can't show waits for its moment (ADR 0101 §7).

### 3.7 Other GDD reports (§10 G7, G8)

- **The year-end review (G7).** A short sheet after each Winter close (after the season page, before Dadi's letters and the Codex toast; ADR 0101 §5), *Your year*: the year's farm profit against last year's, net worth's change, the best and worst season, the biggest cost line; its "what to try next" is the accountant's one line. Best decision and costliest mistake (GDD) need a decision record: Phase 3 with the Chronicle.
- **The workforce report (G8).** The season report gets a *Your people* section: wages paid against the market wage, who left and why, each worker's output in words and stars, employer reputation's change, each with a *Why?*; the full workforce report with supervisors in Phase 3.

### 3.8 Processing order

At each season close, after spec 005's settlement and spec 016's businesses: the deposit's interest, the statements' snapshot, net worth kept for the trend, milestones checked, then the sales record turns over (§3.9: this season's becomes last season's). The hub is a view: it reads state and never changes it.

### 3.9 Your season (§10 G9–G14, ADR 0083)

Money and loans opens on the **This season** tab, a switch at its top: **This season** | **Last season** (only *This season* before the first close). Every line has its *Why?*; a line shows only when it isn't zero.

| Block | Lines | Source |
| --- | --- | --- |
| **Earned** | Each good sold, by name (its *Why?* says where: "trader 22,000 · mandi 16,200 · market 3,400"); supermarket orders; milk to the co-op; calves and animals sold; rent from families; your businesses' drawings; your day labour; interest on the deposit (from Sprint 18) | The sales record (by good and where sold) for goods; the ledger's income accounts for the rest |
| **Spent** | Seed and planting; fertiliser and sprays; each hand's wage by name; day labourers; feed; the vet; the family's living; health; rent you pay; interest; selling costs (commission, transport); wear on buildings and machines | The ledger's expense accounts as costs are used up (G10); a hand's wage by the `hand:` reference of its accrual |
| **Profit this season** | Earned − spent: the season report's *what's left*, so it matches the report at the close; its *Why?* names the farm's own profit (the Hamlet gate's) inside it | |
| **Why your cash moved differently** | Paid ahead (wages and living for the rest of the season, inputs into the store); wear (a cost, no cash); paid back on loans ("paying back what you borrowed, not a cost"); borrowed; bought and still yours, one row each: buildings, animals, trees, land, machines, put into your businesses ("You still own it: it's in *Your wealth*, not a cost"); sold. Cash at the season's start + profit + these = cash now | The ledger's cash postings to prepaid, asset and loan accounts (G10, G14) |
| **Next season, already due** (this season only) | **Everything the close takes from your cash, in its order** (ADR 0101 §1): each loan's payment as interest and principal; the family's living; each hand's renewal by name (the wage less the house, spec 014 §3.6); the warehouse's rent; water (power, the canal's fee, drip's upkeep); the school's upkeep; each machine's lease, diesel and upkeep; all at the prices the close will charge, the season's rise in prices included (known from the seed; as built after the Sprint 18 review: they were at today's prices, so a shortfall under about 1.5% went unwarned). Then "Cash now covers it", or in amber "Short by 8,400: Ravi's renewal would lapse. Sell from the store, or borrow on *Your wealth*", opening the Store | What the close would take if nothing changed (G12). Seed and feed are bought as you go and aren't counted. Each business's own charges (its worker's wage, loan payment, pitch's rent) are listed below the total with whether its cash covers them, outside your total: the business pays them. Only cash counts as cover; when the deposit could cover the gap it says so, with **Pay from my savings** (§3.5) |

*Last season* shows the same blocks, finished, without *next season due*, and ends with **See the season report** (spec 005's report until US-137 makes it *Your books*). The same season a year earlier stays with *Your books* (G2).

**The sales record** (G11): this season's and last season's sales value by good and by where sold (trader, mandi, market, orders, your businesses), written where each sale is posted; at each close this season's becomes last season's.

## 4. Data

- `content/finance.json`: the debt-to-assets bands, the emergency fund's amber line, the trend's length (8), reports kept (8), the deposit's rate (G4).
- `content/finance.json` `ledger.milestones`: the thresholds (the lakh 1,00,000, net worth's multiple 2, passive income's 100%). Optional: content without it checks no milestone (the frozen golden content). Moved here from `ui.json` (US-136): the sim checks them at the close and can't read the view's file; the names and sentences are in the string table (`milestone.*`).

**New state, Sprint 15** (save schema 12, ADR 0083): the sales record (§3.9), on `FinanceState`.

**As built, US-137 (2026-11-11).** A cash flow row is the cash moved against one account in one direction (a land row for land bought, another for land sold); a sale's whole price sits against the asset sold, its gain, loss and depreciation folded in. A season is its ledger entries by id (`FirstEntry` to `EndEntry`), not their period, so what the market paid in the boundary hour counts in the season whose cash it was. Rows, *Your people* (pay against what they'd ask, skill, how the close left them, reputation before and after) and the deposit in net worth are saved but not hashed. The `YearReviewed` event is dropped (nothing consumes it); *Your year* opens after the Winter season page and from its *Your year* row.

**As built, US-135 (2026-11-11).** The composition is drawn with the household budget's pie (one renderer; the owner's preview showed a bar). The glance is three rows and two picture buttons (*Borrow*, *Your books*); *Savings deposit* joins with US-236. The trend's last point is now; passive income is read from the last closed season (rent received 4200, hired-run businesses' net profit, interest from US-236), and the bands (30% and 60%) are in `finance.json` with defaults when absent. The accountant's debt note reads the same risky band.

**As built, US-236 (2026-11-11).** The commands are `DepositSavings` and `WithdrawSavings` (`Withdraw` was already the market's), `SetSavingsCover`, `CoverFromSavings` and `TakeBackSavingsCover`. Interest (`finance.json` `savingsInterest` 0.015, `savingsMinimum` 100; both optional) is posted Dr 1020 / Cr 4400 in the closing season after the loans' interest and before the report is built, so it is in that season's other money, its net worth and its *Why your cash moved* (*Put into your savings, with its interest*, no cash). With a yes (this close's, `ConsentFor`, or the standing choice) `SavingsRules.Cover` runs first in the close's settlement: it moves from 1020 to cash what the close's charges need beyond cash, never more than the deposit holds, read with `CloseDues.Next(sim, atClose: true)` (the new season has begun and loans are accrued to the boundary, so the amount is exactly what the close takes: in the Editor, cash ended at 0 to the coin and the deposit fell by the cover). The yes is spent at every close. `CloseShortAhead` is raised by the hourly pass from 00:00 of the last day when the close is short even after the savings that will cover it, once, and again if short after being covered; the notification kind `CloseShort` names no money. The alert is the old *living costs* alert widened: *Short at the close by X: {first thing that would stop}*, with the four levers as picture buttons under it in the Alerts sheet (*Pay from my savings*, *Sell from the store*, *People*, *Borrow*); after a yes it is a note with *Take it back*; with the standing choice and enough savings there is none; if the savings can't cover it all it says what they will pay and what is still short. *Next season, already due* gains a *Your savings* row with the same lever. The away card names *Interest on savings* and *Your savings paid the close*; the cash flow's group 2 has *Put into your savings* / *Taken out of your savings*. The deposit is read by `Hub` (emergency fund, passive income's interest) and never by the lenders or a foreclosure. State: `FinanceState.Savings` (standing choice, the yes, whether the warning was given), saved in schema 16 and hashed only once a choice is made (the goldens are unchanged); a piggy-bank icon (`icon_savings`, Blender) for the button and the sheet. Tests `DepositTests` (`PutAndTake`, `Interest`, `Consent`, `Standing`, `Warning`, `Notification`, `NoMoneyLoop`, `TakenOnlyForWhatIsOverdue`, `SavedAndHashed`), `SavingsViewTests`.

**As built, US-136 (2026-11-11).** `MilestoneRules.Check` runs at the end of each close (after the books and the settlement, so the loans' state is the new one) and records each of the five once in `FinanceState.Milestones` (id, season; the event `MilestoneReached(id, period, past)`). Report-based conditions are read from every kept report, oldest first, so an older town's first close after the update records what its reports show with their real seasons (`Past`; its toast says "N milestones from your past seasons"): *First lakh saved* (cash + deposit − loans and their interest ≥ `milestones.savings`), *Twice what you inherited* (net worth ≥ `netWorthTimes` × the inheritance in the coins of that close: `Inherited(sim, period)`, the stored value × the price index then ÷ the start index) and *First rent* (rent received in that season). *Debt-free* is read live (none of your own loans open, the last you took repaid; a write-off or a business's loan never counts) and from the reports as owing at one and nothing at the next; at an older town's first close it is not read live (what happened before its kept reports is unknown), so it fires at the next close. *Passive income covers your living* is live only (living is today's plan). The inheritance's value is the net worth of a fresh game of the town's seed and content (`Simulation.NewGame`), found at the first close and kept (`MilestonesState.InheritedWorth`; the Why? and the sheet use it before that). Saved in schema 16 and hashed only once there is something to hash (content without `milestones` never has, so the goldens are unchanged). *Your wealth* ends with *Milestones · n of 5*: reached ones first with their season and a *Why?*, the rest dimmed with where you stand (`LineVm.Dim`); a toast above the bottom buttons (the Codex toast's place and manner: 6 s, waits for sheets, letters and the Codex toast; one to three name themselves, more say how many) opens Your wealth. Tests `MilestoneTests` (`Once`, `BorrowedIsNotSaved`, `TwiceInherited`, `FirstRent`, `DebtFree`, `FromReports`), `MilestoneViewTests` (`Section`, `Reached`, `Toast`).

**New state, Sprint 18** (save schema 16; ADR 0083 and ADR 0084 each shifted the schemas by one; ADR 0101 §4): no new lists. Each season's report gains its cash flow rows by group, its *Your people* rows (wages against the market wage, who left and why, output, reputation then and its change) and the deposit as a line of net worth; the deposit's balance is ledger account 1020 and its interest account 4400; milestones reached (id, season); the inheritance's value; the standing choice *If cash runs short at the close* and a consent for this close. `finance.json`'s `retainSeasons` goes from 4 to 8.

## 5. Commands and events

| Command | Parameters | Validation | Effect |
| --- | --- | --- | --- |
| `DepositSavings` | amount | `InsufficientFunds`, `BelowSavingsMinimum` (100 coins) | Cash → 1020 |
| `WithdrawSavings` | amount | `InsufficientDeposit`, `BelowSavingsMinimum` | 1020 → cash |
| `SetSavingsCover` | ask or always | — | The standing choice (§3.5) |
| `CoverFromSavings` | — | `NothingShort` | Consent for this close: its shortfall from 1020, in the close's order (§3.5) |
| `TakeBackSavingsCover` | — | — | Takes that consent back before the close (as built, US-236) |

| Event | Payload | Consumers |
| --- | --- | --- |
| `InterestEarned` | amount | Away card, statements |
| `MilestoneReached` | id | Toast, play log, the hub |
| `YearReviewed` | year | The *Your year* sheet (G7) |
| `CloseShortAhead` | short, first unpaid | The alert and the notification a day before the close (§3.5) |
| `CoveredFromSavings` | amount | The season report, the away card |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Put cash in the deposit | Cash out of hand | 1.5% a season | Counts as emergency fund; not collateral | Take it out any time |
| Borrow to buy an asset | Debt to assets up | Faster growth if it earns more than the interest | Emergency fund thinner | Repay |

## 7. UI

Money and loans in the Store and People layout (G3): a glance row, picture buttons, then pictured sections. Every number has a *Why?*.

```
Money and loans                     [ This season ]  [ Your wealth ]
| [This season] [Last season]   Spring, year 2 · day 3    Cash 41,224 [?] |
| Earned                                                    62,480 [?] |
|   🌾 Wheat                                                  38,200 [?] |
|   🥛 Milk to the co-op                                      14,880 [?] |
|   🏠 Rent from 2 families                                    9,400 [?] |
| Spent                                                     47,915 [?] |
|   🌱 Seed and planting                                       6,300 [?] |
|   👤 Ravi's wage                                            22,500 [?] |
|   🍲 Your family's living                                  12,000 [?] |
|   …                                                                   |
| Profit this season                                        14,565 [?] |
| Why your cash moved differently                                       |
|   Paid ahead (wages, living, inputs)                       −9,000 [?] |
|   🏠 Buildings bought: still yours                         −60,000 [?] |
|   Paid back on loans: not a cost                           −8,000 [?] |
|   Cash: 1,03,659 at the start → 41,224 now                         [?] |
| Next season, already due                                  41,430 [?] |
|   👤 Ravi's renewal 24,000 · 🏦 Bank: interest 1,430, principal 4,000 |
|   🍲 Your family's living 12,000                                       |
|   Cash now covers it ✓                                                 |

The Your wealth tab (US-135, Sprint 18):
| Cash 41,224 [?]                    Net worth 14,05,491 [?]          |
| [🏦 Borrow        ] [💰 Savings deposit ] [📒 Your books        ]   |
|   up to 35,600      20,000 · 1.5% a season  Summer, year 2          |
| Your wealth                                                          |
|  ╱╲_╱‾ net worth, last 8 seasons [?]                                 |
|  (pie) land 89% · buildings 4% · animals 3% · cash 2% … [?]          |
|  Debt to assets   12% · comfortable [?]                              |
|  Emergency fund   1.4 seasons [?]                                    |
|  Passive income   18% of your living [?]                             |
| Your loans                                                           |
|  🏦 Cooperative bank · owes 56,000 · 1,430 due at the season's end [Repay] |
|  🏭 Cooperative bank, for the flour mill · owes 64,000      [Open]   |
| Milestones                                                           |
|  ⭐ First rent · Spring, year 2                                      |

Borrow: a sheet of lenders (pictured rows, each with its limit, rate and Borrow).
Savings deposit: balance, interest this season, inflation beside it; Put in / Take out amounts. *As built after the Sprint 18 review (owner, 2026-11-13):* each is a coin slider (the main way, steps of 1,000) and an amount box that takes any whole number when tapped (the number pad opens only then; nothing is focused when the sheet opens); 1,000 to 1,00,000 a move, never more than you hold (`finance.json`: `savingsMinimum` 1,000, refused by the sim below it; `savingsMaxPerMove`, `savingsStep`); *Put in* starts at the cash the next close won't need, marked in amber, with a line on what's left in cash against what the close takes; under 1,000 in savings, *Take out all*. *Always pay from my savings* asks on card B.
Your books: the last 8 closed seasons (season, profit, cash at the end, net worth), each opening
  the season page (ADR 0101 §5): Profit and loss | Cash flow | Balance sheet, each line beside the
  same season last year. No "this season so far": that is Your season; now is Your wealth.
```

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | At each close the founder's cash flow statement reconciles: opening + every group = closing, equal to the ledger's cash | `StatementTests.CashFlow_Reconciles` |
| AC-2 | The balance sheet's own minus owe equals net worth (ADR 0044) at the close | `StatementTests.BalanceSheet` |
| AC-3 | The last 8 seasons are kept and each opens its three statements | `MoneyViewTests.PastSeasons` |
| AC-4 | A season's lines compare with the same season last year | `MoneyViewTests.LastYear` |
| AC-5 | Debt to assets, the emergency fund and passive income follow §3.2 and §3.4, rounded down, each with its *Why?* | `HubTests.Ratios` |
| AC-6 | Deposit and withdraw move cash and 1020; interest at the close; never collateral | `DepositTests.Interest` |
| AC-7 | Each milestone fires once, by its condition, saved and replayed | `MilestoneTests.Once` |
| AC-8 | After each Winter close, *Your year* compares with last year | `MoneyViewTests.YearReview` |
| AC-9 | A schema-15 save loads into 16 with no deposit; its past seasons open with their profit and loss and balance sheet at once, the trend from their net worth, the cash flow rows and *Your people* from the next close (ADR 0101 §4) | `MigrationTests.Schema15_Statements` |
| AC-10 | The season report's *Your people* section lists wages against the market, who left and why, output and reputation's change | `MoneyViewTests.YourPeople` |
| AC-11 | Money and loans opens on *This season*; *Your wealth* holds net worth, land, businesses, owed, loans and borrowing | `MoneyViewTests.OpensOnSeason` |
| AC-12 | Earned − spent equals the season report's *what's left* at the close; cash at the start + profit + every *why your cash moved* line = cash now, to the coin; bought assets and loan principal are never under *Spent* | `MoneyViewTests.Season_Reconciles` |
| AC-13 | Each good sold has its own line, summing the sales record, with where it sold in its *Why?*; orders have their own line | `MoneyViewTests.Season_ByGood` |
| AC-14 | *Next season, already due* equals everything the next close takes from your cash when nothing else changes (loans, living, hands' renewals less the house, the warehouse's rent, water, the school, machines; ADR 0101 §1); businesses' own charges are listed outside the total; the cover line warns when cash is short | `MoneyViewTests.NextSeasonDue` |
| AC-15 | *Last season* shows the finished season's figures (equal to its report) without *next season due*; before the first close only *This season* shows | `MoneyViewTests.LastSeason` |
| AC-16 | A schema-11 save loads into 12 with an empty sales record that fills from the next sale, and round-trips | `MigrationTests.Schema11_Sales` |
| AC-17 | Nothing leaves the deposit without consent: with *Ask me* and no yes, a short close leaves 1020 untouched; with a yes or *Always*, the shortfall comes from it in the close's order and the report says so | `DepositTests.Consent` |
| AC-18 | When the close would come up short, `CloseShortAhead` is raised at 00:00 of the season's last day and again if it becomes short later that day; the notification never falls in quiet hours | `DepositTests.Warning` |
| AC-19 | Every cash movement of every season of every bot run falls in one cash flow row; the rows add to the closing cash to the coin; each row's *Why?* lists its movements | `StatementTests.NothingUnsorted` |
| AC-20 | Passive income and the emergency fund use living never under the basic plan; a business's loss counts against passive income; the ratio never shows under 0% | `HubTests.Floors` |
| AC-21 | The trend restates past net worth in today's coins with the index recomputed from the seed, equal to the index the town had at each close | `HubTests.TrendTodaysCoins` |
| AC-22 | An older town's milestones are recorded from its kept reports with their real seasons, in one toast; *Debt-free* never fires on a write-off | `MilestoneTests.FromReports` |

## 9. Balancing hooks

| Metric | Expected | Tolerance |
| --- | --- | --- |
| Competent bot's debt to assets at the Village | 2–20% (measured 6–8%; was guessed 15–40%, ADR 0102 §1) | Under 60% |
| Cautious saver's emergency fund at day 30 | 1–3 seasons (measured 1.0–1.9) | |
| Passive income at the Village | **Measured 130–190% of living (rent from five houses and a hired mill), not 5–30%; kept (owner, 2026-11-11), the rent's realism goes to the Phase 3 balance (ADR 0102 §3)** | 100% was meant as a late-game milestone; *Passive income covers your living* lands on day 20–40 |
| The deposit | Earns less than a family house's rent (10% a season) and than the cheapest loan (2.5%) | No money loop: borrowing to deposit loses (net worth 94–98.5% of the competent bot's after 12 seasons, ADR 0102 §2) |
| Every bot's books | Nothing unsorted: every cash movement in a row of a group (`FinanceGateTests.NothingUnsorted_EveryBot`) | |
| Save size with 8 seasons of entries | A Village town after 24 seasons under 200 KB (measured 136 KB, `FinanceGateTests.SaveSize_VillageTown`) | |

## 10. Open questions

- **G1. Your statements.** **Closed (owner, 2026-10-27):** the season report becomes three statements laid out as the mill's Books: profit and loss as now, cash flow in three groups (your work, what you bought or sold, borrowing), a balance sheet (what you own, what you owe, net worth); the last 8 seasons kept (§3.1).
- **G2. Plan versus actual for the farm.** **Closed (owner, 2026-10-27):** each line of the season report beside the same season a year earlier, with a *Why?* naming the biggest change; "First Winter" until a year has passed; a written plan stays with businesses (§3.1).
- **G3. Where the hub lives.** **Closed (owner, 2026-10-27):** the hub is Money and loans, reached from the cash pill as now, and the sheet is redesigned in the Store and People layout: a glance row, picture buttons (Borrow, Savings deposit, Your books), pictured sections for your wealth, your loans and milestones (§3.2, §7).
- **G4. A savings deposit.** **Closed (owner, 2026-10-27):** a savings deposit at the co-op bank: put in or take out any amount any time, 1.5% a season (about 6% a year) added to the deposit at each close (so it compounds), counted in the emergency fund and passive income, never collateral; inflation shown beside it; no money loop (borrowing costs 2.5–3% a season) (§3.5).
- **G5. What counts as passive income.** **Closed (owner, 2026-10-27):** rent from family houses, interest on the deposit, and the profit of businesses run by a hired worker (not those you run); the farm isn't counted, even with hands (§3.4).
- **G6. Milestones.** **Closed (owner, 2026-10-27):** the GDD's five (first lakh saved, net worth twice the inheritance, first rent, debt-free after a loan, passive income covering living), each once: a toast and a line in Money and loans' Milestones with its season; no rewards, so they never steer play (§3.6).
- **G7. The year-end review.** **Closed (owner, 2026-10-27):** after each Winter close a short *Your year* sheet: the year's farm profit against last year's, net worth's change, the best and worst season, the biggest cost line, and the accountant's one line on what to try next; best decision and costliest mistake with the Chronicle in Phase 3 (§3.7).
- **G8. The workforce report.** **Closed (owner, 2026-10-27):** a *Your people* section on the season report: wages paid against the market wage, who left and why, each worker's output in words and stars, employer reputation's change, each with a *Why?*; the full workforce report with supervisors in Phase 3 (§3.7).

- **G9. Where *your season* sits** (US-221, owner, 2026-10-29, ADR 0083). **Closed:** Money and loans has two tabs and opens on *This season*; *Your wealth* holds net worth, land, businesses, owed, loans and borrowing, and becomes the hub in Sprint 18 (§3.2, §3.9).
- **G10. What profit means there.** **Closed:** earned and spent as the books count them (a cost when used up); profit equals the report's *what's left*, the farm's profit in its *Why?*; *why your cash moved differently* reconciles to cash now (§3.9).
- **G11. Each crop by name.** **Closed:** a sales record in state, by good and by where sold, this season and last (save schema 12; golden replays 003 and 004 re-pinned once after showing only the record changed); orders their own line; the later schemas shift by one (§3.9, §4).
- **G12. Next season, already due.** **Closed:** each hand's renewal by name, loan payments as interest and principal, the family's living and rent you pay, at today's prices, with the cover line; no business worker, no seed or feed (§3.9).
- **G13. Which seasons.** **Closed:** a *This season* | *Last season* switch; last season ends with the season report; the same season last year stays with *Your books* (§3.9).
- **G14. Things you bought.** **Closed:** rows per kind under *why your cash moved differently*, never under *spent*, with loan principal beside them (§3.9).
- **Clarity (owner, 2026-10-30: "everything makes sense and achievable by an average player"):** the cover line names its levers (sell from the store, borrow) and opens the Store.
- **US-221 build notes (2026-10-30, for the owner's review):**
  - **Names on screen.** The tabs read **Your season** | **Your wealth**, and the switch under them **This season** | **Last season**: two buttons both saying "This season" on one screen read as a mistake. The switch is slimmer than the tabs so it reads as part of the tab above; both change the sheet in place.
  - **Where each season's entries start.** State keeps the ledger's first entry of this season and of the last (`FinanceState.SeasonStartEntry`, `LastSeasonStartEntry`, schema 12). A sale at the exact boundary hour is counted in the season the report closes, as the books already did; filtering the entries by period would have counted it twice.
  - **The sales record** (`FinanceState.Sales`, `SoldTo`: trader, mandi, market, orders, your businesses, neighbours for green fodder sold standing, the lender for produce seized at a foreclosure) is written at every place a crop or fruit sale is posted. Home use isn't in it: it has its own line, *Your family ate from the store*, from the home-use total the report already keeps. Each good's *Why?* lists where it sold; the mandi sentence ("before its commission") shows only when it sold there.
  - **A migrated town's first season** shows **Other sales** for what it sold before the record began (its *Why?* says so), so the block still adds up to the books. It's gone from the next season.
  - **Spent follows the books**: wages and living are counted once a day, so early in a season *Spent* is small and *Paid ahead* is large, and they swap as the days go. That's the lesson the screen teaches.
  - **Next season, already due:** a bullet loan's row says "interest" until its last close, then "interest and principal". *Rent you pay* has no source yet (nothing posts to 5300 until spec 017's pitch in Sprint 16), so it never shows. The due total's *Why?* lists the supermarket's payment coming at 6:00 but doesn't count it, because it may come after the close.
  - **Found in the end-of-sprint Editor pass (2026-10-30):** a migrated town's *Last season* showed "Land bought: still yours −85,932" and "Other changes +85,932", from the cattle acre the schema 8 migration put on the books (land against opening equity, no cash). An entry that moves neither cash nor profit can't explain a gap between them, so it's left out (`SeasonBook.MovesCashOrProfit`; asserted in `MoneyViewTests.Season_Reconciles`, which fails without the fix).
  - **Golden replays 003, 004 and 005** were shown to hold with the record and the season-start entries left out of the hash, then re-pinned once with them in (005 too: the season-start entries are in every game's hash). The old Money and loans line *This season so far* (farm only) is gone: *Your season* replaces it.

- **Sprint 18 plan check (2026-11-11, ADR 0101; each closed with the owner one per message):**
  - **G15. Every amount due.** *Next season, already due* lists everything the close takes (it missed Sprints 16–17's charges); businesses' own charges below, outside the total (§3.9). US-235.
  - **G16. The deposit when cash runs short.** A warning a day before the close with its levers; nothing taken without consent (a yes, or the standing *Always*); never collateral, and taken by a lender only for what is overdue when a loan's final notice runs out (ADR 0331); interest to 4400 (§3.5). US-236.
  - **G17. The cash flow groups.** By the other side of each entry; group 2 *What you bought, sold or saved* (§3.1).
  - **G18. What's kept.** No new lists; every report kept, 8 shown; itemised rows, `retainSeasons` 8, no *Other* row (owner: "nothing should flow without the player's knowledge") (§3.1, §4).
  - **G19. Where they're seen.** One season page with three tabs; *Your books* lists 8 closed seasons, no "this season so far" (§7).
  - **G20. The hub's numbers.** The debt note at 60%; living's floor; a business's loss; the emergency fund on §3.9's list; the trend in today's coins (§3.2, §3.4).
  - **G21. Milestones.** Today's coins for the inheritance; dated from past reports; debt-free by repaying (§3.6).
  - The note above that *rent you pay* has no source is out of date: the warehouse's rent (spec 013, Sprint 16) is one, and §3.9 lists it.

## 11. Cut first

1. The year-end review.
2. The net worth trend chart (keep the number).
3. Milestones beyond the first lakh and debt-free.
