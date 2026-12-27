# 045. Water and electricity bills

- Status: Implemented (approved by the owner 2026-12-27, G1 to G5 closed one per message, ADR 0337; Preview 69 approved)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Public money (the treasury), Citizens (household budgets)
- Related ADRs: 0108 (the treasury), 0130 (utilities as built), 0273 (rejected a water charge when the plants were planned; this spec reopens it on the owner's word, 2026-12-27), 0320 (the treasury's first page), 0334 (one tower and one set of drains cover the map)
- Depends on specs: 014 (§3.5 household budgets), 021 (the treasury and its close), 023 (§3.5 the old village), 025 (§3.1 utilities), 042 (§3.5 the treatment plant)
- Amends: spec 014 §3.5 (a new budget line), spec 021 §3.2 (two new incomes), spec 042 §3.5 (the plant earns)
- Stories: US-341 (water and electricity bills, about 5 points), ad hoc before Sprint 52

## 1. Goal

The families who use the town's water and electricity pay the town for them, so a service can carry its own cost.

**Lesson:** a town has two ways to pay for a service: taxes, which everyone pays, or a bill, which its users pay.

## 2. Scope

**In:**
- An electricity bill and a water bill, once a season, from every family the service reaches (§3.1, §3.2).
- The family pays from its own income. The money goes to the town treasury. None of it is your money, and none of it comes from you (§3.3).
- The bills on the family's card, the treasury's page and the pages of the tower, the plant, the generator and the grid (§7).

**Out** (and where it goes instead):
- Bills for shops, businesses and farm pumps: they already pay for their own power (specs 013, 016), and that money leaves the town.
- Bills for drains and waste collection: taxes go on paying for them. A City topic (Phase 4B) if wanted.
- Meters, cut-offs, debts and debt collectors: a family that can't pay is let off (§3.3).

## 3. Rules and formulas

Every price is a year-0 price that follows the price index (ADR 0034). Money is `long` in 1/100 coin; a price times a strength is `Money.MulRate` (ADR 0228).

### 3.1 Who pays

| Family | Electricity | Water |
| --- | --- | --- |
| In one of your houses, paying rent | pays | pays |
| Of a hand who lives free in your house | pays: the free house covers the rent, not the bills | pays |
| In a builder's house | pays | pays |
| The old village's 30 families | pay | pay only once the treatment plant works: they live by the pond and wells |
| Your own home | **nothing** | **nothing** |
| An empty house, a hand's hut | nothing | nothing |

- **Electricity:** every family the generator or the grid reaches, from the season after it starts working.
- **Water (G1):** a working **water tower** bills only the homes it brings water to, those with no pond or well within 300 m. Homes near the pond or a well draw it free, as today. A working **treatment plant** cleans the water of every home and gives every home health (spec 042 §3.5), so it bills every home.

### 3.2 How much

| Rule | Formula | Default | Bounds |
| --- | --- | --- | --- |
| Electricity bill | `electricityBill` × index × the strength of the power at the home | 100 a season | 0 to 1,000 |
| Water bill | `waterBill` × index × the strength of the water at the home | 100 a season | 0 to 1,000 |
| Strength | what the home really gets: the Utilities service's condition × the share the building can serve (spec 025 §3.1), 0 to 1 | | |

A family pays for what it gets. When the tower works at 87% because the town has outgrown it, the bill is 87%. When a service stops, so does its bill.

**Why 100 and 100.** Read from the saved test towns, with prices taken back to year 0:
- A middle family has about 10,000 coins a season left after food, rent, clothes, health and school. Both bills together take 200, about 2% of that.
- A Township with only the grid collects about 10,000 a season from 105 families. The grid costs the town 1,500 a season, and the treasury's whole income is about 100,000. So the bill adds about a tenth.
- The largest saved Town runs the grid, tower, drains, collection post and treatment plant for about 28,000 a season. Both bills would bring it about 25,000: nearly the whole Utilities department.

These are estimates from saved towns, not a balance run (§9).

### 3.3 Paying

| Step | Behaviour |
| --- | --- |
| Setting aside | When a family makes its season's budget (spec 014 §3.5), the bill it expects is set aside **after** food, rent, clothes, health, school and household goods, and **before** leisure and saving. It can never take food or rent |
| A family with little left | It sets aside what it has, down to nothing. The rest is **let off**: no debt, no cut-off (G3) |
| The close | The town collects the smaller of what was set aside and what the service was worth that season. Anything over goes into the family's savings |
| Order | The bills reach the treasury with its other income, before debts and departments are paid, so they can pay for that same close |
| The old village | Its families pay from what they have left, then from savings, as with the house tax (spec 022 §3.1) |
| A family that moves in or out | A new family's first bill is set with its first budget; one that leaves before the close pays nothing |

### 3.4 What it changes

- **The town's books:** two new incomes, *Electricity bills* and *Water bills*. They are the town's own income, so they count toward its credit rating and toward a surplus (specs 036 and 040).
- **The budget guard:** the card that builds a tower, plant, generator or grid counts the bills it will bring as well as its upkeep.
- **Families:** leisure money and saving fall by the bill. Happiness reads only whether a family has leisure money at all, so it moves only for a family left with none. A restaurant sells a little less.
- **You:** nothing is taken from your cash, and rents don't change.
- **Opposition:** a rival chair collects the bills the same way.

## 4. Data

**Definitions** (`content/township.json`, `utilities`): `electricityBill` 100, `waterBill` 100 (coins a season, 0 to 1,000).

**State** (save schema 41):

| Entity | Field | Type | Notes |
| --- | --- | --- | --- |
| Household | `PowerBill`, `WaterBill` | long | set aside this season; hashed once used |
| Treasury ledger | accounts `ElectricityBills` (4641), `WaterBills` (4642) | long | the town's income |

An older save loads with no bill set aside. Its families set the first ones aside at the next close and pay at the one after; until then their pages say *From the next season*, and they are not counted as let off. The old village pays from its purse at the first close.

## 5. Commands and events

No command: the town bills by itself (G2).

| Event | Payload | Emitted when | Consumers |
| --- | --- | --- | --- |
| `BillsCollected` | electricity, water | at each close with a bill | the town's books (the away card's row was cut, §11) |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Build the grid, tower or plant (as today) | the build, from the town | its users' bills from the next season | families have a little less to spend and save | none, as today |

## 7. UI

Previewed to the owner as an exact page before any UI code (Preview 69). Rows on existing pages, no new page:

```
Family page, "This season's money"     Town treasury, "Money in"
  Rent          5,865 a season · paid    Business tax         36,865
  Electricity   175 coins a season       Electricity bills    17,881
  Water         Free: the pond is near   Water bills           2,279

The grid's, generator's, tower's and plant's pages
  The town pays a season    2,630 coins
  Families pay a season    17,881 coins (175 coins each)
```

*Why?*: a family's bill (the price, today's prices, the strength, what they could afford), and the town's bills (families × price, less those let off).

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | With the grid working, every family in its reach pays, your home and empty houses don't, and the treasury's cash rises by exactly what the families paid | `BillTests.Electricity` |
| AC-2 | A tower bills only the homes with no pond or well near; a working treatment plant bills every home and the old village | `BillTests.Water` |
| AC-3 | Your cash and the rents are the same with and without bills | `BillTests.NeverYours` |
| AC-4 | A family short of money pays what is left after food and rent, owes nothing after, and never misses its rent because of a bill | `BillTests.LetOff` |
| AC-5 | A service at 87% bills 87%; one that stopped bills nothing, and what was set aside goes to savings | `BillTests.Strength` |
| AC-6 | The bills pay for the same close, count as the town's own income and are in the build cards' guard | `BillTests.Treasury` |
| AC-7 | Schema 41 round-trips; a schema 40 town loads and starts paying after its next close | `MigrationTests.Bills41` |
| AC-8 | The rows on the treasury's page add up to the coin and every number has a *Why?* | `BooksAddUpTests`, `WhyTests.EveryNumberHasWhy` |
| AC-9 | The pages are right by scripted touch in the Editor, at 100% and 125% text | the story's Editor check |

## 9. Balancing hooks

One run of `balance.yml` at 200 seeds on the branch (ADR 0333: a rule and numbers change).

| Metric | Expected effect | Tolerance |
| --- | --- | --- |
| The town's income a season | up about a tenth in a Township with the grid | at most 15%; a town that builds every work can still run short |
| Pace to the Township and the Town | no change to the Township; the Town a little sooner through its surplus goal | inside today's targets (about day 125 and day 260) |
| Town happiness | no more than 1 point lower | |
| Families leaving for rent or money | no more than today | |

## 10. Open questions

| # | Question | Recommendation |
| --- | --- | --- |
| G1 | Do homes beside the pond or a well pay for water once a tower stands? | **Closed (owner, 2026-12-27): no.** With a tower only the homes it supplies pay; everyone pays once the treatment plant works |
| G2 | Who sets the price: the game, or you? | **Closed (owner, 2026-12-27): the game,** one fair price from content. Nothing to set |
| G3 | What happens when a family can't pay? | **Closed (owner, 2026-12-27): it is let off,** with no debt and no cut-off |
| G4 | Are 100 and 100 the right starting prices? | **Closed (owner, 2026-12-27): yes,** 100 coins a season for each. The balance run may ask for a change, which comes to the owner first |
| G5 | Does a hand's family living free in your house pay its own bills? | **Closed (owner, 2026-12-27): yes,** whoever lives in the home pays its bills; your cash is never used |

## 11. Cut first

1. The number of homes that pay on the tower's and grid's pages (the treasury's row stays).
2. The away card's row.
