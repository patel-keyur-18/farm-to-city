# 040. Public finance II: borrowing, the credit rating, the highway, the market fee, town bonds for you

- Status: Approved (owner, 2026-12-11; G1 to G9 closed one per message)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Governance and public finance, Money and investing, Roadmap (Phase 4A)
- Related ADRs: 0108 (the treasury and the wall), 0109 (taxes), 0116 (the link road), 0226 (the Phase 4 plan; §13 the wall opened narrowly), 0227 (elections can be lost), 0230 (the art budget)
- Depends on specs: 005 (ledger, loan schedules), 019 (statements, your wealth), 021 (the treasury), 022 (taxes), 023 (the road tier), 036 (the Town, the surplus goal), 039 (the main road's condition); 041 gives the council mood
- Amends: spec 021 §3.2 (accounts), §3.9 (your bonds' coupon), §3.10 (debt first), §3.11 (the warning counts debt); spec 022 (the market fee, the ceilings); spec 023 §3.3 (the highway tier); spec 019 (your wealth)
- Stories: US-166 (borrowing and the rating, 8, S43), US-308 (market fee and ceilings, 3, S43), US-309 (the highway, 3, S44), US-163 (town bonds for you, 3, S44)

## 1. Goal

The council can borrow to build something big, pays for it for years out of the same money that runs the services, and its good or bad record decides what the borrowing costs.

**Lesson:** borrowing moves a cost into the future; a reputation for paying is worth money; a bond looks cheap each season until its principal falls due; a tax on sales lands on the shopper.

## 2. Scope

**In:** development loans and town bonds (§3.1); the borrowing limit (§3.2); the credit rating (§3.3); paying, and failing to pay (§3.4); the highway junction (§3.5); the market fee (§3.6); town bonds you can buy (§3.7); tax ceilings by council mood (§3.8). All from the Town.

**Out** (and where it goes instead):
- How the council mood is decided, votes, the rival chair's own borrowing: spec 041.
- Borrowing for wages, upkeep or a deficit: never.
- Repaying a loan early, refinancing, bond markets and prices: not in 4A.
- Treatment plants and the embankment (works that may be borrowed for): specs 042 and 043.
- GST-like layers, shares: not in 4A (shares are 4B).

## 3. Rules and formulas

Money is `long` in 1/100 coin, indexed by `MarketRules.Indexed` where it is a content amount (a debt's principal and payments are fixed in the coins borrowed, never indexed); rates are `Fixed`; every division rounds down. A season is 4 days; a game year 4 seasons. Every number is content and a starting value the bots measure.

### 3.1 Two ways to borrow (G1, US-166)

| | Development loan | Town bond |
| --- | --- | --- |
| Lender | The district finance corporation | Investors, you among them (§3.7) |
| For | A capital work of **1,00,000** or more | A capital work of **3,00,000** or more |
| Rating needed | Any | BBB or better |
| Seasons | 4–16 | 8–24 |
| Each season | principal ÷ seasons, plus interest on what is still owed | interest on the whole sum; principal ÷ seasons set aside |
| At the end | Nothing left | The whole sum paid from what was set aside |

- When the whole cost is over the limit even over 16 seasons, the sheet offers one extra row, *Borrow up to the limit* (shortened from *Borrow what the limit allows*: it clipped at 125% text): the largest whole-coin sum that fits, over 16 seasons, the town paying the rest from its own money (ADR 0244, Preview 30).
- Borrowing is chosen **when a work is commissioned** (`CommissionWorks`): at most the work's cost to the council; the rest from the treasury's cash. There is no borrowing without a work.
- Principal ÷ seasons rounds down. Interest is `rate × amount owed`, rounded down, at each close.
- The first close charges interest and principal for the part of the season left, by time; each later close a full share; a last close takes whatever is left, so no payment is ever larger than a full share plus the rounding.
- The rate is set by the rating on the day (§3.3) and never changes for that debt.

**The district's grants wait while the town is rich (G10).** From the Town, at a close where the treasury holds more than **4 seasons of regular income** (a year's income), the district pays no grant that season, untied or tied. The paused grant still counts in the regular income, the limit, the rating and a surplus, so a rich town is not marked down for it. The town's books and the grant's *Why?* say so. The start-up grant is not affected.

### 3.2 How much (G2)

- **A season's debt cost** = for every debt, principal ÷ seasons (a bond's set-aside counts the same) plus this season's interest.
- Borrowing is refused if the debt cost, the new debt included, would be over **30%** of the **regular income**.
- **Regular income** = the average a season of the last 4 closes' grants, taxes, market fees, pitch rents, fees, land-use fees and terminal fees. Your gifts, the start-up grant and borrowed money never count.
- The card shows the room left and, when refused, by how much.

### 3.3 The credit rating (G3)

Read at each close and shown at once. Four parts, 0 to 2 points:

| Part | 0 | 1 | 2 |
| --- | --- | --- | --- |
| Own income ÷ regular income (all but grants) | under 25% | 25–40% | over 40% |
| Of the last 4 closes, in surplus with every department paid | 0–1 | 2–3 | 4 |
| Cash in hand ÷ a season's spending (departments' needs plus debt cost) | under 0.5 | 0.5–1.5 | over 1.5 |
| Debt cost ÷ regular income | over 20% | 10–20% | under 10% |

| Points | Rating | Loan, a season | Bond, a season |
| --- | --- | --- | --- |
| 7–8 | AA, strong | 2.0% | 1.8% |
| 5–6 | A, good | 2.5% | 2.3% |
| 3–4 | BBB, fair | 3.0% | 2.8% |
| 0–2 | BB, weak | 4.0% | no bond |

A boundary value takes the middle column. The *Why?* lists each part, its figure, its points and what would raise it.

**A surplus** (here and in spec 036's gate): a close where regular income is more than the departments' spending plus interest, loan principal and the bond set-aside.

### 3.4 Paying, and failing to (G4)

Order at the close (spec 021 §3.10 becomes):
1. Income. A **district advance** still owed is taken from the grants first.
2. Depreciation.
3. **Debt:** interest, loan principal, the bond set-aside, then any bond due.
4. Departments, spec 021's two passes.

- **Saved for the bond** is held apart from cash and cannot be spent; the treasury's sheet shows "75,000 of 6,00,000".
- If cash can't cover step 3, the **district pays the rest** and records an advance (no interest). The rating is **BB for 4 closes**, and nothing new is borrowed until the advance is repaid.
- Cash is never below zero. There is no game over.
- The day-ahead warning (spec 021 §3.11) counts the debt payments.

### 3.5 The highway junction (G5, US-309)

| Rule | Behaviour | Default |
| --- | --- | --- |
| What | The link road meets the highway as a junction with a service lane | |
| Offered | At the council hall from the Town, while the main road is paved | |
| Cost | The district builds it; the council pays 30%, by `CommissionWorks`, cash or borrowed, or your gift in its place (G14) | 12,00,000; share **3,60,000** |
| Build | | 8 days |
| Effect on trade | The trader's transport cost a kg goes from the `road` tier to `highway` (`region.json`): 1.00 → **0.50**, still × the main road's condition (spec 039 §3.3: 0.50, 0.56, 0.63, 0.70) | |
| Effect on the town | **Truck terminal fees** to the treasury each close | 12,000 a season |
| Shown | The card: "This also earns you about +n a season" (the kilos you sold to the trader last season × 0.50, indexed), counted by spec 041's conflict score. Every trader price's *Why?* names the junction. Your season page's road line (spec 023) includes it | |

### 3.6 The market fee (G6, US-308)

A fee on goods sold, as Indian market committees charge (towns levy no sales tax since GST).

| Rule | Behaviour | Default |
| --- | --- | --- |
| Rate | On *Taxes and policies*, from the next season, as spec 022 §3.4 | **0%**, 0–2% (§3.8's ceilings) |
| Base | Sales to households at your vegetable stall, tea stall, sweet shop and restaurant. **Daily staples are free**: your kirana and the village grocer's groceries pay nothing. Never sales to the trader, the mill or between businesses | |
| Who pays | The shopper: the price is your price × (1 + rate), and its *Why?* says so. Buyers answer it by each kind of shop's own price response (spec 017 §3.2), as to any dearer price; it is no part of your stars or of which shop they pick | 2% fee: about 1% fewer vegetables, 1.6% fewer cups, 2.4% fewer sweets |
| Your books | The fee is never your sales and never your cash: it is counted beside each shop and reaches the town at its close, or when the shop is closed or sold, so it can't be short. The office collects its share, as of every tax | |
| The village's shops | They keep no books: each pays rate × its reference sales a season (as spec 022's reference profit): the grocer's vegetables, the village tea stall, each newcomer's cart | grocer 1,80,000; tea stall 90,000; newcomer 70,000, indexed |
| Treasury | *Market fees* income, one row a payer; own income in the rating | |

### 3.7 Town bonds for you (G7, US-163)

| Rule | Behaviour | Default |
| --- | --- | --- |
| When | During a bond's **first season** (G9): on the issue row, where a *Your lots* choice (None, 2 lots, 4 lots, Most) is carried by `CommissionWorks` so one tap issues and buys (G16), or later from its row on the *Debt* tab, whoever issued it. Interest counts from the day you buy | |
| Lots | Whole lots, from your cash | **10,000** a lot |
| Most | A share of that issue | **25%** |
| Pays | Interest at the bond's rate each close; the principal at the end | |
| Sell early | Any time, whole lots, to other investors, at a share of face value, **plus the coupon earned since the last close** (G15). The treasury's cash does not change | **95%** |
| Yours | An asset on *Your wealth*; the interest is passive income (spec 019 §3.4). Never collateral | |
| The wall | The coupon and principal on your own lots are the only money the treasury ever pays you (amends spec 021 §3.9); a disclosed tender pays your construction firm for work done (spec 041 §3.8). Not in the conflict score. Allowed in opposition | |

### 3.8 Tax ceilings (G8, US-308)

| Highest rate | Hostile | Neutral | Supportive |
| --- | --- | --- | --- |
| House tax, a year | 2.0% | 2.4% | 3.0% |
| Business tax | 15% | 20% | 25% |
| Market fee | 1.5% | 2% | 2.5% |

- The mood's row bounds the slider (it replaces the single `max` of spec 022 and §3.6's 0–2%).
- **Neutral** until the first election (spec 041), which is today's bounds. US-308 builds the table; US-164 supplies the mood.
- A rate above a new ceiling is lowered to it from the next season, with a message that says why.
- Spec 022's guard (house tax never over 15% of the rent) is unchanged.

## 4. Data

**Definitions:**

| File | Field | Default |
| --- | --- | --- |
| `treasury.json` `borrowing` | `loanMinWork`, `bondMinWork` | 1,00,000; 3,00,000 |
| | `grantWaitSeasons` (G10) | 4 |
| | `loanSeasons`, `bondSeasons` | 4–16; 8–24 |
| | `burdenLimit` | 0.30 |
| | `grades` (points, loan rate, bond rate) | §3.3 |
| | `partBounds` (the four pairs) | §3.3 |
| | `advanceBbCloses` | 4 |
| | `bondLot`, `bondYourShare`, `bondEarlySale` | 10,000; 0.25; 0.95 |
| `treasury.json` `taxes` | `market` (era, rate), `ceilings` (by mood) | town, 0; §3.8 |
| | `ceilings` (by mood) | §3.8 |
| `treasury.json` `works` | `highway_junction` (cost, life) | 3,60,000; 100 seasons |
| `township.json` | `highway` (days, terminalFee) | 8; 12,000 |
| `shops.json` | `referenceSales` | grocer 1,80,000; village_tea 90,000; newcomer 70,000 |

**State** (the next free save schema, hashed once used; one migration and fixture):

| Entity | Field | Notes |
| --- | --- | --- |
| `TreasuryState` | `Debts` | id, kind, work, borrowed, owed, rate, seasons, seasons paid, taken at, your lots |
| | `BondReserve`, `DistrictAdvance`, `BbCloses` | |
| | market fee rate and its pending change | beside spec 022's |
| Ledgers | Treasury: development loans, town bonds, district advance (liabilities), bond reserve (asset), interest, market fees, terminal fees. Yours: town bonds (asset), bond interest (income) | new `Account` entries |

## 5. Commands and events

| Command | Parameters | Rejected when | Effect |
| --- | --- | --- | --- |
| `CommissionWorks` (extended) | work, gift, borrow (kind, amount, seasons), your lots | before the Town; work too small; rating too low; over the limit; an advance owed; lots over 25% or over your cash | borrows, pays the work |
| `BuyTownBond` | bond, lots | past its first season; over 25% of the issue; over your cash | your cash into lots |
| `SellTownBond` | bond, lots | not yours | 95% of face to your cash |
| `SetTaxRate` (extended) | market fee | over the mood's ceiling | from the next season |

**Events:** `TownBorrowed`, `TownDebtPaid`, `DistrictAdvanced`, `TownBondRedeemed`, `RatingChanged`, `BondInterestPaid` (yours), `HighwayOpened`.

The borrow card shows this close's charge (the part of the season left) and a full season's; the *Debt* tab shows the charge due this season (ADR 0242).

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Borrow by loan | Nothing now | A payment each season until done | Less for departments; the rating's burden part | None |
| Borrow by bond | Nothing now | Interest and set-aside each season | As a loan; needs BBB | None |
| Build the junction | 4,80,000, paid or borrowed | Better prices for every seller; fees to the town | Your gain is shown | None |
| Set a market fee | Nothing | Prices up, sales down, town income up | Your shops sell fewer units | Next season |
| Buy a town bond | Your cash | Interest each season | Money tied up | Sell at 95% |

## 7. UI

Previewed as an artifact exactly like the game before any UI code. One line of bottom buttons; choices are rows (ADR 0233).

```
+ Build the highway junction ---------------------- X +
| Council's share            3,60,000          [?]    |
| This also earns you        about +18,000 a season ? |
| Pay from town money        cash 2,10,000    [short] |
| Development loan, 16 s     31,500: over the limit   |
| Town bond, 24 s            23,280 a season     [Choose] |
+-----------------------------------------------------+
```

- **Town treasury** gains a third tab, *Debt*: the rating with its *Why?*, room left to borrow, a row a debt (owed, this season's payment, seasons left), *Saved for the bond*, a district advance when there is one.
- **The town's books:** *What the town has* gains the reserve and what is owed; *Cash flow* gains **Borrowing and repaying**.
- **Taxes and policies:** the market fee's slider; each slider shows its ceiling and why.
- **Your wealth:** *Town bonds*, with interest, end date and *Sell*.
- **Map:** the junction, in the realistic style.
- **Codex:** three cards: *Borrowing to build* (first borrowing), *A credit rating* (first change), *Getting your money back early* (first early sale). The town planner gains one note: debt cost over 20% of income.
- Every number has a *Why?*.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | A work under 1,00,000 can't be borrowed for; a bond needs 3,00,000 and BBB; nothing before the Town; never without a work | `BorrowingTests.Eligible` |
| AC-2 | 6,00,000 borrowed at a season's start for 8 seasons at 2.5%: a loan pays 75,000 + interest on what is owed (67,500 in all); a bond pays 15,000 and sets aside 75,000, repaying the whole at the 8th close | `BorrowingTests.LoanAndBond` |
| AC-3 | The first close charges the part of the season left | `BorrowingTests.FirstClose` |
| AC-4 | Borrowing that takes the debt cost over 30% of the regular income is refused; gifts and borrowed money don't raise the room | `BorrowingTests.Limit` |
| AC-5 | The rating's four parts and boundaries give the points, grade and rates of §3.3; a debt's rate never changes | `RatingTests.Parts`, `RatingTests.RateFixed` |
| AC-6 | Debt is paid before departments; the reserve can't be spent; a surplus counts after debt | `TownDebtTests.Order`, `TownGateTests.Surplus` |
| AC-7 | Short of cash for debt: the district advances, cash stays at 0 or more, BB for 4 closes, no borrowing until the grants repay it | `TownDebtTests.Advance` |
| AC-8 | The junction sets the transport cost to 0.50 × the main road's condition and pays terminal fees; refused unless the main road is paved | `HighwayTests.Junction` |
| AC-9 | A market fee raises the shopper's price, cuts units by the shop's price response, is never your sales, and reaches the treasury at the close; the village's shops pay on reference sales; at 0% nothing changes | `MarketFeeTests.Collects`, `MarketFeeTests.ZeroIsToday` |
| AC-10 | Your lots: whole, at most 25%, only in the bond's first season, a rival's issue included; interest from the day bought and principal reach you; an early sale pays 95% and leaves the treasury unchanged | `YourBondTests.BuyHoldSell` |
| AC-11 | The ceilings follow the mood; a rate above one is lowered from the next season | `MarketFeeTests.Ceilings`, `ElectionTests.MoodGives` |
| AC-12 | The treasury pays you nothing but your own lots' coupon and principal, and your firm nothing but a disclosed tender's price, on every bot's run | `TreasuryTests.NeverPaysYou`, `YourBondTests.NeverPaysYou` |
| AC-13 | An old save loads with no debt and a 0% fee; a town with debts saves, loads and replays to the same hash | `MigrationTests`, `BorrowingTests.SaveRoundTrip` |
| AC-14 | On 200 seeds: no money loop (buy and sell a bond, borrow and gift, zero-time pairs); the junction by bond is affordable for the competent town; a town that never borrows is unchanged | `GateTests.Elections` (the vote, 60 seeds); the 200-seed money-loop sweeps and the scripted lots buyer are built (Sprint 45, ADR 0261: `GateTests.LotsBuyer`, `TenderLoop`); a "borrow and gift" pair is the town's own act and pays you nothing, so it is covered by `TreasuryTests.NeverPaysYou`; the real Town bot repeats them in Sprint 46 (ADR 0252) |
| AC-15 | Every number has a *Why?*; every sheet and card is clean at 80, 100 and 125% text | `WhyTests`, `SheetLayoutCheck` |

## 9. Balancing hooks

| Metric | Expected |
| --- | --- |
| Regular income of a new Town | about 1,20,000 a season (an estimate; measured first, and the junction's cost, the fee and the limit set again if far off) |
| The junction by a 24-season bond at A | about 23,000 a season (15,000 + 2.3% of 3,60,000), about a quarter of the regular income, inside the 30% limit (at 40% it was 31,040, over the limit for every bot-played Town measured) |
| Terminal fees | cover about half of that |
| Market fee at 2% | visible but smaller than house and business tax together |
| A competent town's rating | A or AA |

## 10. Gaps closed (owner, one per message, 2026-12-11)

| Gap | Decision |
| --- | --- |
| G1 How the town borrows | A: both a development loan and a town bond |
| G2 What for, how much | A: capital works of 1,00,000 or more; debt cost at most 30% of regular income |
| G3 The rating | A: four parts from the town's books, grades AA to BB |
| G4 Can't pay | A: debt first, automatic set-aside, the district advances and takes it back from grants |
| G5 The highway | A: a junction for 12,00,000, the council 40% (amended to 30% by G14); transport 0.50 a kg; terminal fees |
| G6 Sales tax | A: called and shaped as a market fee, 0–4% (the range lowered by G11) |
| G7 Bonds for you | A: lots of 10,000, at most 25%, sell early at 95% |
| G8 Ceilings | A: neutral is today's bounds; hostile lower, supportive higher |
| G9 Buying in opposition (from the sprint review) | A: lots stay open for the bond's first season on the *Debt* tab, yours or the rival's |
| G15 The coupon when you sell (2026-12-18, Sprint 44 plan check) | A: the sale pays 95% of face plus the coupon earned since the last close (a lot keeps the date its coupon last paid) |
| G16 Where you pick lots at issue (2026-12-18) | A: a *Your lots* choice on the issue row; `CommissionWorks` carries `Lots`; the issue card shows them; a bond you cannot afford the lots of is refused before anything happens |
| G17 Do the bots buy lots (2026-12-18) | A: the archetype bots never buy (ADR 0016's 1.178 stands); a scripted buyer in `GateTests` covers buying, holding, selling early and maturity; AC-12 is checked on every bot's run and on that buyer's. A lot's net-worth value is its face; coupons are passive income; lots are never collateral or seized |
| G10 A treasury that never needs to borrow (2026-12-16, Sprint 43 plan check) | A: grants wait while the town holds more than a year's income (a bot-played town had piled up about 16 lakh at year-zero prices, more than every work in the game together) |
| G11 How high the market fee can go (2026-12-16, US-308 plan check) | A: 0–2% (ceilings: hostile 1.5%, neutral 2%, supportive 2.5%). Measured in a bot-played town, 4% raised about 52,000 a season on 13,00,000 of shopping, more than house and business tax together (about 32,000), against §9 |
| G12 How much fewer is sold (2026-12-16) | A: the game's existing price response per kind of shop, not a flat share; `demandElasticity` is dropped |
| G13 Daily staples (2026-12-16) | A: free of the fee for everyone (kirana and the grocer's groceries); a 2% fee then raises about 26,000 a season in a grown town, under house and business tax together |
| G14 The junction by bond (2026-12-17, Sprint 44 plan check) | A: the council's share is 30% (3,60,000, was 4,80,000). Measured on 6 bot-played Townships, regular income was 89,000–98,000 a season in year-zero coins (the spec assumed 1,20,000), so the 30% limit was 27,000–29,000 and a bond at 40% cost 31,040 a season: over the limit in every seed. At 30% it costs 23,280 and fits. The work is still over the bond's 3,00,000 minimum |

**Sprint 43 plan check (2026-12-16):** measured regular income about 97,000 a season at year-zero prices (grants about 77,000 of it), close to §9's 1,20,000, so the junction's cost, the fee and the limit stand. Loans in Sprint 43 are for the water tower, drains or the grid (the only works of 1,00,000 or more until US-309's junction in Sprint 44).

**Choices made while writing, for your review:**
- A bond needs a work of 3,00,000 or more ("big works only" given a number). Today only the junction is that big.
- The first close charges interest and principal by the part of the season left, so borrowing the minute before a close gains nothing.
- The junction needs a paved main road, and your gift can stand in for the council's share, as for the school.
- No early repayment of a loan.

## 11. Cut first

1. The three Codex cards and the planner's note.
2. Your early sale (hold to the end).
3. The village shops' market fee.

## 12. Art budget (ADR 0226 §8, ADR 0230)

| Picture | Facings | About |
| --- | --- | --- |
| Highway junction and service lane (2 link acres) | 1 each | 0.8 MB |
