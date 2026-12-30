# 051. The mall and the IT firm

- Status: Approved (the owner, 2026-12-28)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: the City's businesses, City building (letting), Education (what a degree is for)
- Related ADRs: 0341 (§7 the four City businesses), 0289 and 0290 (let shops), 0298 (graduates in your businesses), 0347 (evening light), 0352 (the solar park)
- Depends on specs: 037 (the let shop, leases), 017 (shops and their score), 038 (crews), 049 (the `city` era, the college)
- Stories: US-354 (the mall, 8, S56), US-355 (the IT firm, 5, S57)

## 1. Goal

You own a mall and live from its tenants' rent, and your firm gives the college's graduates a reason to stay.

**Lessons:** a landlord of many earns from the crowd the tenants draw together, and an empty unit costs money every day; skilled work pays well, and depends on people more than on machines.

## 2. Scope

**In:** the mall, its units, tenants and leases; the IT firm, its graduates and clients.

**Out:** a second mall or IT firm; a shop of your own inside the mall; naming tenants as people of the town; your own children at a desk (their posts are spec 049 §3.5's); the export house (spec 052).

## 3. Rules and formulas

Every number is content and a first figure at normal prices; the 200-seed run sets them. Money is indexed by the price index; every division rounds down.

### 3.1 The mall: the building (G2, US-354)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Opens | From the City, on the town's plot of two acres by the highway and nowhere else, with the town's water and the grid; one mall (ADR 0363) | era `city` |
| The land | Rented from the town: at each close from the mall's own cash to the treasury, for the hours it was open; the plot goes back when the mall closes | 6,000 a season |
| Price | 12 units on the ground floor | 10,00,000, 96 hours |
| Second floor | 8 more units, any time later; the ground floor stays open during the work | 6,00,000, 72 hours |
| Its books | Its own, as a business's: rents in; guards and cleaning, light, repairs and tax out; you draw what is left. Nobody has to run it: it never counts as the one business you run, and needs no manager | guards and cleaning 1,000 a unit a season, empty or not; repairs 2% |
| Hours | 10:00 to 21:00, so an hour of evening light a day (spec 049 §3.10) | `eveningLight` 100 |
| Jobs | Each let unit gives town jobs (spec 036 §3.7) | 3 |
| No power | With the grid stopped, or the solar park closed (spec 049 §3.4), the mall is dark: its shops sell nothing in those hours | |

### 3.2 Tenants (G1, US-354)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Trades | **Supermarket** (4 units, ground floor), **food court** (2 units), and shops of 1 unit: clothes, shoes, phones, toys and books, household goods, salon | |
| Who asks | At each close shopkeepers ask while units stand empty: up to 3 names on one list, not a card a unit. Each shows the trade, the units it needs, the rent expected, the crowd it brings, and what your own shops would lose (§3.4). The day the mall opens the list has 8 | seeded |
| You choose | *Let to them*, or wait. Names stay until the next close | |
| The second floor opens | With nobody left on the list, others ask that day | |
| Nobody asks | when a trade's expected 12% is under its smallest rent (a mall too big for its town). The page says so | |
| Moving in | 24 hours, then the lease begins | |
| Lease | 4 seasons. In its last season one card: renew at the new minimum, or let them go (default when unanswered: renew) | 4 |
| Away | No tenant comes or leaves while you are away. What the season's end was to change (a shop you let go, one that can't carry its rent, other names) waits, and happens when you next open the game (G9). A shop that traded on meanwhile pays for those hours. A lease nobody answered renews at the close | |

### 3.3 The crowd and the rent (G3, US-354)

```
money   = for every household: clothing the tailor doesn't stitch × 0.4  +  leisure money × 0.2;  plus 100 for each night a hotel guest stays
crowd   = 1 + 0.33 (a supermarket) + 0.15 (a food court);  × 1.3 in a festival season
weight  = the trade's weight × 1, 0.7, 0.4, 0.2 for the first, second, third and later shops of one trade
sales   = money × crowd × weight ÷ max(all weights, 12)
rent    = the more of  the minimum  and  12% of sales
```

| Rule | Behaviour | Default |
| --- | --- | --- |
| Supermarket and food court | They live on food money, not on this pot: a fixed low rent, and the crowd | 16,000 and 12,000 a season |
| The minimum | Set when the lease begins: 90% of 12% of the sales then expected | 0.90 |
| Paid | At the close, for the season just gone, into the mall's cash; when the mall is closed or sold before it, for the days so far | |
| Part of a season | A shop sells, and a big tenant brings its crowd, for the part of the season it is open | |
| In trouble | Rent over 16% of sales for two seasons running: the card warns, and the tenant leaves when the lease ends. A lease's last season no longer decides it: "it stays" is a promise | 0.16 |
| Growing too early | With more than 12 shops' weight the same money is spread thinner, so a second floor pays only once the town has grown (about 2,300 people) | |

Example, 1,500 people: twelve small shops pay about 9,000 each, 1,08,000. A supermarket (16,000) and eight small shops at about 12,500 pay 1,16,000.

### 3.4 Your own shops (G4, US-354)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Supermarket | A rival to your kirana, your vegetable stall and the grocer: a plain share of their customers while the mall is open, wherever it stands (in spec 017's score it took 1% to 37%, by the acre); the rest choose among the others as before | 15%, 10:00 to 21:00: about 13 in 100 of a day's |
| Food court | The same, from your restaurant and tea stall, the dhaba and the village tea stall | 15% |
| Every other trade | Takes nothing from the town's shops: that money leaves the town today | |
| Shown | On the offer before you choose, in coins from your shop's last season ("Your kirana would lose about 1,200 a season"), and afterwards in that shop's *Customers* page | |

### 3.5 The IT firm (G5, G6, US-355)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Opens | From the City, on the town's two acres between the college and the hospital and nowhere else, with the town's water and the grid; one firm (G10). No smoke, noise or haulage | era `city` |
| The land | Rented from the town, as the mall's: at each close from the firm's cash to the treasury, for the hours it was open | 6,000 a season |
| Hours | 9:00 to 18:00: no evening light. A festival's day costs it nothing, its clients are elsewhere | |
| Sizes | 10, 20 or 40 desks, enlarged where it stands, 72 hours; it works on meanwhile | 8,00,000, 14,00,000, 26,00,000 |
| Run by | You (your one business), a hired head, or a manager. Their output scales the firm's income as a crew's head does (spec 038 §3.1) | 48,000 |
| Your town's graduates | Any subject. No other crew of yours takes one while the firm has a desk for them. At 6:00 a graduate aged 18 to 59 with no post of yours or the town's takes an empty desk, nearest home first; it counts as a town job. Each person is paid for their own days: who takes the desk of one who left is paid for the days left | 45,000 a season |
| *Bring people from other cities* | A switch, on when the firm opens. They fill the desks left empty and are not residents. A graduate of the town who wants work takes the desk of one of them at the next close | 56,000 |
| Switch off | An empty desk earns nothing and costs nothing | |
| Pay | In advance at the close, as a crew's | |
| Steady work | Every desk set to it earns | 60,000 a desk |
| Projects | Every desk set to them earns, unless a client walks away: one roll a season for all of them. They then earn nothing that season, their pay already spent | 80,000; 0.20, in a recession 0.40 |
| The roll | In the first hour of the season that you are there, or when you return; never while you are away (a season is longer than the 72 hours a town runs without you) | |
| Changing the desks | Any time, from the next close; the page shows what a usual and a bad season would bring before you change it | starts at all steady |
| Paid | At each close, for the season just gone | |
| Idle | With the grid stopped, or the solar park closed (spec 049 §3.4), its desks earn nothing for those hours | |
| Power | Computers and cooling, 30% less with the solar park | 1,000 a desk a season |
| Repairs | A season, of its building and equipment, as every business | 2% |

Example, 20 desks of your own graduates, 9,00,000 in pay: all steady 12,00,000 every season; all projects 16,00,000 or nothing; half and half 14,00,000 or 6,00,000.

## 4. Data

| Definition | Field | Bounds |
| --- | --- | --- |
| `businesses.json` `mall` | price, hours, units and floor; trades (units, weight, smallest rent, crowd, rival kinds); the shares and limits of §3.2 and §3.3 | shares 0 to 1; weights > 0; every rival kind exists |
| `businesses.json` `it_firm` | era, needs, buildings, light; the firm's sizes, pay and the two kinds of work | chance 0 to 1 |
| `map.json` | the mall's plot (`mall_plot`, two acres) and the IT firm's (`it_plot`, two acres between the college's and the hospital's) | |

**State:** the mall in save schema 45 (Sprint 56): its floors; each tenant's trade, name, units, lease, minimum, sales of the last two seasons; the names asking. The IT firm in schema 46 (Sprint 57): desks on projects now and from the next close, outsiders, the switch, whether this season was rolled and how it fell. Each hashed once used.

**Processing order,** at the close: the households' budgets, the mall's sales and rents, leases ending, names asking; the IT firm's income, new graduates to desks, its pay.

## 5. Commands and events

| Command | Rejected when | Effect |
| --- | --- | --- |
| `FoundBusiness` with `mall` or `it_firm`; `EnlargeBusiness` | before the City; no ready plot; one already; a second floor before the first; short of cash | built, or the next floor or size |
| `LetUnit(name)` | the name has gone; too few units, or none on the ground floor for a supermarket | moves in after 24 hours |
| `AnswerLease(tenant, renew)` | not in its last season | renewed or ended |
| `SetDesks(projects)`, `SetOutsiders(on)` | not an IT firm of yours; more than its desks | from the next close |

| Event | Consumers |
| --- | --- |
| `TenantMovedIn`, `TenantLeft`, `LeaseEnding` | a message, the bell, the away card |
| `ClientLeft` | a card with what the season will bring, the bell, the away card (never a phone note: it is not rolled while the app is closed) |
| `CrewChanged` | the citizen's card says where they work |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Build the mall | 10,00,000 | about 74,000 a season when full at 1,500 people; the plan page, after wear, says about 19 seasons | 36 jobs; your shops may lose customers | sell or close it |
| Let to a supermarket | four units at a low rent | a third more crowd for the others | your kirana and stall lose about 15% | when its lease ends |
| Leave a unit empty | its rent | a better name may ask | guards and cleaning go on | any close |
| The second floor | 6,00,000 | 8 more rents once the town can fill them | | none |
| Build the IT firm | 8,00,000 to 26,00,000 and a season's pay | 6 to 11 seasons with your own graduates, the largest firm soonest | graduates stay in town | sell or close it |
| Desks on projects | none | more on average, nothing in a bad season | the cash you hold back | next close |

## 7. UI

Previewed before any UI code, as artifacts drawn in the game: the mall on the map with one floor and two, its page with units and the names asking, a tenant's card and *Why?*; the IT firm at three sizes, its page and the desks row. One line of buttons a page. Every number has a *Why?*.

```
The mall · 11 of 12 let
  Rent this season      about 1,08,000
  Empty units           1 · Radha Shoes would pay 9,000 · [ See who asks ]
  Kapoor Clothes        9,400 · 12% of its sales
  Big Basket (4 units)  16,000 · brings a third more visitors

IT firm · 20 desks
  8 of your graduates · 12 from other cities
  Projects   [ None ] [ 5 ] [ 10 ] [ 15 ] [ All ]
  A usual season 14,00,000 · a bad one 6,00,000
```

Shop names are made up, never a real brand.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | The mall is refused before the City, without the town's water or the grid, and a second time; it stands on the town's plot whatever acre is asked for, and pays its rent | `MallTests.Ready`, `PlotRent` |
| AC-2 | Names ask by the rules, the first day's list has 8, letting takes 24 hours, a supermarket needs 4 ground-floor units | `MallTests.Letting` |
| AC-3 | Sales follow §3.3: money from the households, the crowd, a second shop of a trade 0.7 of the first; no unit earns from money a family doesn't have | `MallTests.Sales` |
| AC-4 | Rent is the more of the two; the minimum is set at the lease; two seasons over 16% and the tenant leaves at its end, warned; a late supermarket counts for its hours; closing or selling pays the days so far | `MallTests.Rent`, `Trouble`, `KeptIsKept`, `LateSupermarket`, `RentsBeforeItGoes` |
| AC-5 | A supermarket and a food court take customers from the shops named and no other trade does; the offer's figure is what the shop then loses, within a tenth | `MallTests.Rivals` |
| AC-6 | A second floor at 1,500 people leaves units empty; at 2,300 it fills; the ground floor pays meanwhile | `MallTests.SecondFloor` |
| AC-7 | No tenant changes while you are away; on return the held leases end and others ask, also for a player who sleeps through every close | `MallTests.Away` |
| AC-8 | Graduates take desks by themselves, outsiders the rest by the switch, a graduate displaces one at the close | `ItFirmTests.Desks` |
| AC-9 | Steady desks earn every season; projects earn or don't by one seeded roll, never while away; 0.40 in a recession | `ItFirmTests.Work`, `Roll` |
| AC-10 | The firm idle and the mall dark with the grid or the solar park stopped | `ItFirmTests.NoPower`, `MallTests.NoPower` |
| AC-11 | Save, load and clone; older saves load without them | `MigrationTests.City45`, `City46` |
| AC-12 | Every page at 80, 100 and 125%, every number with a *Why?* | `MallViewTests`, `ItFirmViewTests`, `SheetLayoutCheck` |
| AC-13 | On 200 seeds: the paybacks of §9; no money loop (letting and ending, the switch, the desks flipped); the 20% rule | `GateTests.MallTargets`, `ItFirmTargets`, `MallTests.NoLoop` |

## 9. Balancing hooks

| Metric | Expected | Lever |
| --- | --- | --- |
| The mall full, a season, after its costs | 80,000 before wear and tax, within a third: the price back in 12 to 14 seasons. The plan page counts wear too (about 53,000, 19 seasons at 1,500 people) and gets quicker as the town grows | the shares of clothing and leisure money |
| The best mix against twelve small shops | 5% to 20% more | the supermarket's crowd |
| The IT firm, 20 desks on steady work, after its head, power and repairs | before the plot's rent and wear: 60,000 to 1,50,000 with 12 outsiders, 1,90,000 to 2,90,000 with none (a usual head does 3 to 6% better than the plan) | steady pay a desk |
| Projects against steady work, over many seasons | 5% to 10% more | the chance |
| The town's graduates at a desk | a third to two thirds | pay |

**Pictures** (within the 80 computed MB of the four City businesses, ADR 0341): the mall with one floor, two, and being built; the IT firm at three sizes and being built; icons for the trades: about 30 MB.

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 What you decide in the mall (2026-12-28) | A: who gets each empty unit, from two or three offers that each show the rent and the visitors they bring; a supermarket pays little for its room and draws the crowd; too many of one trade share the same customers; nothing changes while you are away |
| G2 The mall's size and price (2026-12-28) | A: 12 units on two acres for about 10,00,000; a second floor of 8 units later for about 6,00,000, the ground floor open meanwhile; one mall |
| G3 How a tenant's rent is set (2026-12-28) | A: a minimum rent or 12% of the shop's sales, whichever is more, in a 4-season lease; a tenant whose rent is over 16% of its sales for two seasons running leaves when the lease ends, with a season's warning |
| G4 Whose customers the mall takes (2026-12-28) | A: families' shopping that leaves the town today, and customers of a shop that sells the same things (a supermarket: your kirana, your vegetable stall and the grocer; a food court: your restaurant and tea stall); the offer's card says what your own shops would lose a season |
| G5 Who works in the IT firm (2026-12-28) | A: 10, 20 or 40 desks; the town's graduates take them by themselves at 45,000 a season; a switch brings graduates from other cities to the empty desks at 56,000, and a graduate of the town who wants work takes such a desk |
| G6 What the IT firm sells, and what can go wrong (2026-12-28) | A: you set how many desks do steady work (60,000 a desk) and how many do projects (80,000, with a 1 in 5 chance a season that a client walks away and they earn nothing; 2 in 5 in a recession); never rolled while you are away; no offers to answer |
| G7 Where the mall stands (2026-12-29, Preview 86) | The town's own plot of two acres by the highway, as the college and the hospital have, walled, with a gate in and a gate out |
| G8 How its plot is paid for (2026-12-29) | A: rented from the town, 6,000 a season, as an estate plot |
| G9 A season that ends while you sleep (2026-12-29, Sprint 56's review) | A: what waits for you happens when you next open the game. Before, a player who sleeps at midnight kept every shop and saw the same names for ever, and *Let them go* was lost |
| G10 Where the IT firm stands (2026-12-29, Preview 87) | Two acres of its own between the college and the hospital, whose plot moves an acre east; rented from the town, 6,000 a season; a green campus with a way in and a way out that nothing blocks |

**Open:** none.
