# 047. Growing to a City

- Status: Approved (the owner, 2026-12-27; G1 and G2 closed one per message). §3.3 and §3.4 rewritten for one big building an acre (G4 to G8, ADR 0349) and approved 2026-12-28
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Player journey and eras, City building (building upgrades, civic buildings, coverage and capacity), Performance budget
- Related ADRs: 0341 (the City half: §2 growth, §6 four storeys, §12 enlarging), 0342 (at most about 2,500 people), 0349 (one big building an acre), 0122 and 0128 (builders), 0129 (materials), 0131 and 0235 (pucca, the tax per flat), 0132 (the last speed work), 0145 (pull), 0230 and 0340 (art and memory), 0334 and 0335 (one building for every family), 0337 and 0338 (bills, big repairs)
- Depends on specs: 014 (families), 024 (zoning, builders), 025 (materials, utilities), 036 (the Town), 037 (flats), 042 and 043 (plants, stations), 046 (big repairs)
- Stories: US-343 (every person real, at speed, 5, S53), US-344 (growth, 5, S53), US-345 (the big building, 8, S54), US-346 (public buildings enlarged, 8, S54)

## 1. Goal

A Town keeps growing until it is a City of about 2,500 people with most of its fields still there, and the mayor can always see what would make it grow faster.

**Lesson:** a town grows as fast as its scarcest thing: people who want to come, bricks, land with a road and water, or room in the clinic. Building upward saves the fields.

## 2. Scope

**In:**
- From the Town, families and building materials that follow the town's size (§3.1).
- One line on the Town page that says what holds growth back now (§3.2).
- The big building: one building of four storeys and 16 flats on an acre (§3.3), by you and by the builders (§3.4).
- Public buildings enlarged where they stand (§3.5).
- The simulation fast enough for every person to be real (§3.6).

**Out** (and where it goes):
- The college, the hospital, the solar park and the City unlock: spec 049.
- New jobs for all these people: specs 050 to 052.
- Traffic: spec 053.
- A new map ring, villages past the edge, group statistics instead of people: dropped (ADRs 0341, 0342).

## 3. Rules and formulas

Money is `long` in 1/100 coin and follows the price index; rates are `Fixed`; every division rounds down. Every number is content, a starting value the bots measure.

### 3.1 Families and materials follow the town (US-344)

| Rule | Formula or behaviour | Default | Bounds |
| --- | --- | --- | --- |
| The growth factor | `G = 1 + (residents − growth.from) ÷ growth.span`, never under 1 or over `growth.max`. Residents as the Town gate counts them (ADR 0266). Read once a day at 6:00, so it never changes within a day | from 350, span 350, max 5 | from 0 to 5,000; span 50 to 5,000; max 1 to 10 |
| When | From the Town unlock. Before it `G` is 1, so every earlier era keeps its pace | | |
| Families | The wait for the next family (18 ± 6 h, shortened or lengthened by pull) is divided by `G`; so is the wait of a family that finds no home. A hand's own offer of a house keeps its 18 h, but from the Town it holds only that house: families go on coming to any other empty home (today an open offer stops every arrival) | | |
| The town fills up | From `growth.slowFrom` residents the wait is also multiplied by `(limit − slowFrom) ÷ (limit − residents)`, for families that come and for those that find no home; at `growth.limit` none come from outside, and the count of waiting families is cleared: builders build for no one. Births, marriages and a hand's own family go on. Nobody is sent away | 2,000; 2,500 | up to 20,000 |
| Materials | Each good's limit a day (bricks, cement, timber, steel) is multiplied by `G`. Your kiln's bricks come on top, unchanged | 2,000 · 30 · 30 · 600 kg | |
| Families waiting | The count of families that found no home is kept up to `floor(zoning.turnedAwayMax × G)`: 16 today, 80 at `G` 5. Without it the builders would never see enough families to use their works | 16 | |
| Builders' works a close | At most `floor(zoning.worksPerClose × G)` works (kutcha to flats, or a big building), and only as many as the waiting families fill: one for every 3 (flats) or 8 (a big building), rounded up. New plots stay one a close | 2 | 1 to 10 |
| Price | Unchanged: more comes, at the same price | | |

| Residents | `G` | A family about every | Bricks a day | Houses raised a close, at most |
| --- | --- | --- | --- | --- |
| 350 | 1.0 | 19 h | 2,000 | 2 |
| 500 | 1.4 | 14 h | 2,860 | 2 |
| 1,000 | 2.9 | 8 h | 5,710 | 5 |
| 1,500 | 4.3 | 6 h | 8,570 | 8 |
| 1,750 to 2,000 | 5.0 | 5 h | 10,000 | 10 |
| 2,250 | 5.0 | 9 h | 10,000 | 10 |
| 2,500 and more | 5.0 | none come | 10,000 | 10 |

The hours are at a pull of 100 and count the clock: a family comes on a full hour, and the next wait starts an hour later.

*Measured (ADR 0341, 2 test towns with a very active mayor, two houses raised a close):* 1,500 people on days 393 and 415, with these arrival hours and the count of 16.

### 3.2 What holds growth back (US-344)

One line, the first on the Town page, from the Township (Preview 73). The first that is true:

| Order | True when | The line | Its button |
| --- | --- | --- | --- |
| 1 | a home stands empty | **3 homes stand empty** · "The next family comes in about 6 hours." With pull under 100, in amber, it says why first: "Fewer families come: approval is 38." or "…: the town's name is poor (45).", whichever pulls down more | none; with pull under 100, See (Town life) |
| 2 | families wait, homes are being built, and a build waits for a good | **14 families are waiting** · "9 homes are being built. The next cement comes at 6:00." | See (Building materials) |
| 3 | families wait and homes are being built | **14 families are waiting** · "9 homes are being built." | See (Building materials) |
| 4 | families wait, and no house can be raised and no plot in the plan has a road and water | **14 families are waiting** · in amber: "No free plot in the town plan has a road and water." | See (the Land use overlay) |
| 5 | families wait and builders will act at the close (enough of them wait for a raise or a plot) | **14 families are waiting** · "Builders start new homes at the season's end." | none |
| 6 | families wait, too few for the next plot | **2 families are waiting** · "Builders start when 6 are. You can build a house yourself." | none |
| 7 | nobody waits and no home is empty | **Every family has a home** · "The next families are on their way." From 2,000 residents: "The town is nearly as big as the valley can feed: fewer families come." | none |

At 2,500 residents states 1 and 7 say "The town is as big as the valley can feed: nobody new comes from outside."

Its *Why?* lists all four parts with their numbers today: how often families come (and why), the day's materials and any used up, homes being built, free plots with a road and water, and how many more in the plan lack one.

### 3.3 The big building (US-345)

One building of four storeys and 16 flats on an acre, in place of its two houses (the owner, 2026-12-28, ADR 0349: two tall houses on an acre crowded the map).

| Rule | Behaviour | Default |
| --- | --- | --- |
| Where | Any acre of yours where a new pucca house may stand (spec 037 §3.4): with two houses, with one, or empty. One big building fills the acre. Not on the labour quarters | |
| A shop-house | Not offered on an acre with a shop-house: "A shop stands here." It stays two storeys; turned back into flats first (spec 037 §3.3), its acre qualifies | `ShopStands` |
| From | The Town | |
| Needs | Land value ≥ `puccaMinLandValue` (1.15); clean water, drains and electricity that reach it and work; not beside industry (spec 036 §3.4); no other work under way on the acre | |
| Cost | The whole building: 34,800 bricks, 360 bags of cement, 68 m³ of timber, 1,400 kg of steel and 290 mason-days. **Less**, for each pucca house on the acre, the 10,400 bricks, 90 bags, 28 m³, 200 kg and 75 mason-days it was built with, used again. **Plus** 50 mason-days for each house taken down. A kutcha house gives nothing back. Your kiln, hardware store and construction firm count as for any build | `construction.kinds` `big_building`; `bigBuilding.clearMasonDays` 50 |
| Time | 96 h once the materials are in, by the masons' rule of every build (fewer with your masons or your firm; 144 h with the district's gang when no mason is free) | 96 |
| The families there | **Move out when the work really starts** (its materials are in) and come back when it is done, by spec 037 §3.3 as for every upgrade: to empty homes of yours, paying the lower of the two rents; else to relatives in the old village, that rent lost for the hours away. Belonging −0.10 that season. They still count as residents | `moveOutBelonging` |
| The flats | Four a floor: ground 1 to 4, first 1 to 4, second 1 to 4, third 1 to 4, each its own family, lease and rent (spec 037 §3.1). The families who come back take the lowest-numbered flats, elders and babies the ground floor first, on their old lease and never at a higher rent for it. A family that had a whole house to itself pays its flat's rent from then on if that is lower (ADR 0235) | |
| Rent | `flatBaseRent` × place × prices × the floor: ground 1.00, first 1.08, second 1.00, third 0.95 ("hot under the roof, three flights of stairs"). A two-storey house of flats uses the first two, as today | `floorRent` |
| Who takes which | Elders and babies take the ground, then the first floor, first; no family is refused over a floor | |
| House tax | Each flat is one bill of 60,000 × land value, as in a house of flats (ADR 0235), within the 15% cap | |
| Fire and flood | A fire is one fire for the building (spec 027). A flood reaches the ground floor's four flats only | |
| Value and insurance | The cost joins the book value of the houses it replaces; the bank and the insurer count it | |
| Going back | None: a big building stays one (`StoreysStay`) | |
| Lost land | If the acre is seized or sold while the work is under way, the build stops like any other: what was paid is lost | |

At year-0 prices, place 1.00 and every flat let:

| The acre has | Cost | New flats | More rent a season | Of the cost |
| --- | --- | --- | --- | --- |
| two houses of flats | **4,98,400** | 8 | 21,450 | 4.3% |
| one house of flats | **6,88,200** | 12 | 32,890 | 4.8% |
| no house | **8,78,000** | 16 | 44,330 | 5.0% |

For comparison, a new acre (about 1,20,000) with two new houses of flats: about 6,00,000 for 8 flats and 22,880 a season, 3.8%, and a field fewer.

### 3.4 Builders

At each close, while families wait: (1) raise kutcha homes to four flats (+3 homes each), (2) put one big building in place of the two houses of flats on an acre of theirs (+8), (3) buy one plot. (1) and (2) share the works of §3.1. Each needs what yours needs, and a family that can bear the rent; their tenants move out and back by the same rule. Builders' houses draw materials after yours and the town's, as today.

**Room:** a big building holds 16 families on an acre. With every lane built, 124 acres in the plan touch a road: about 1,980 homes. The largest City needs about 780: 98 acres of two-storey flats, 49 of big buildings, of the map's 330 farm acres. So most fields stay, and builders raise what stands before they take a plot.

### 3.5 Public buildings enlarged (US-346)

| Rule | Behaviour | Default |
| --- | --- | --- |
| What | A step makes the building serve more people on its own plot. Steps in order, one at a time | |
| From | The Town; the clinic from the Township | |
| Price | `enlargeShare` × the building's price today × (places added ÷ places it was built with) | 0.70 |
| How | Each step is a **work of the treasury**, started with `CommissionWorks` like the building itself. So all that works for a work works here: the town's cash, your gift on the same card, a loan or a bond and your lots, the regional grant on a large work, a tender, the budget guard | |
| Police and secondary school | Their price is the **town's share** (40% of the building), as when they were built. The district still pays their staff | |
| A rival chair | Takes the next step of a building that is over 100% full, after his plan's own works, by the same rules as those | |
| Materials and time | Bricks, cement, timber and steel in the same proportion as its first build, from the day's supply; 96 h. The clinic, the secondary school and the police station are the district's own builds: no materials from the town's day, as when they were built | 96 |
| Meanwhile | The building goes on serving as many as before | |
| Upkeep | Grows with the price: upkeep × (price with its steps ÷ price without) | |
| Big repairs | 10% of the price with its steps (spec 046) | |
| When it shows | The building's page always shows how full it is ("712 people, room for 600") and the next step. From 90% full it is counted in a row on the treasury's first page, which opens the page *Too small for the town*, the fullest first (Preview 77) | 0.90 |

Prices to the nearest hundred, at year-0 prices; the game rounds each down to the hundredth of a coin.

| Building | Serves today | Step 1 | Step 2 |
| --- | --- | --- | --- |
| Clinic (people) | 400 | 800 · 33,600 | the hospital (spec 049) |
| Community hall (people) | 600 | 1,500 · 84,000 | 2,500 · 93,300 |
| Playground (children) | 150 | 400 · 23,300 | 750 · 32,700 |
| Police station (people) | 800 | 1,500 · 98,000 | 2,500 · 1,40,000 |
| Recycling yard (people) | 1,000 | 1,500 · 42,000 | 2,500 · 84,000 |
| Secondary school (pupils) | 120 | 240 · 67,200 | |
| Water treatment (people) | 1,500 | 2,500 · 1,40,000 | |
| Sewage plant (people) | 1,500 | 2,500 · 1,12,000 | |

To reach 1,500 people a town needs every step 1 except the two plants': about 3,48,000. To serve 2,500 it needs all of them: about 9.5 lakh.

**Not enlarged, and why:** the village school (it already gains a teacher for every 30 pupils), the fire station (it has no limit of people), the grid (no limit), the water tower, drains, generator and watchman's post (the plants, the grid and the police take over from them).

### 3.6 Every person real, at speed (US-343)

- **No rule changes.** The golden replays and every bot result stay the same to the coin, before and after.
- **Budgets on the iPhone 13 at 2,500 people** (the speed guard on the Mac and CI holds the 2 s at 5,000, twice the largest City): 72 hours away caught up in under 2 s; main thread p95 ≤ 8.3 ms; a save written without a frame over 25 ms.
- **Built 2026-12-27:** 72 hours away at 5,000 people from 5.2 s to about 0.2 s on the Mac (F17.1). **Measured before** (one test town, the Mac, the bot's play included): 2.8 ms a game hour at 1,270 people, 7.4 at 1,906, 17.7 at 2,538. Cost grows with about the square of the people; 5,000 would take about 70 ms an hour, 5 s for 72 hours.
- The cause is found by profiling first; the fix keeps a running total or an index where each person or family now walks the whole town. No page may take over 0.1 s to open at 2,500 people; two did (F17.1, US-343.T5).
- The fixture: a 5,000-person test town made by a test builder, not by 600 days of play.

## 4. Data

| Definition | Field | Type | Default | Bounds | Notes |
| --- | --- | --- | --- | --- | --- |
| `town.json` | `growth.from`, `growth.span`, `growth.max`, `growth.slowFrom`, `growth.limit` | int, int, rate, int, int | 350, 350, 5, 2,000, 2,500 | §3.1 | |
| works and `construction.kinds` | one work for each step, `<work>_2` and `_3` | made at load from `enlarge` | §3.5 | | neither the price nor the materials are written |
| `township.json` `zoning` | `worksPerClose`, `turnedAwayMax` | int | 2, 16 | 1 to 10, 1 to 100 | both times `G`; the first replaces `homes.buildersUpgradesPerClose`; `parcelsPerSeason` goes (it never did anything above 1) |
| `township.json` `construction.kinds` | `big_building` | kind | §3.3 | | the whole building; what stands on the acre is taken off |
| `town.json` `homes` | `bigBuilding.clearMasonDays` | int | 50 | 0 to 200 | for each house taken down |
| `town.json` `homes` | `floorRent` | 4 rates | 1.00, 1.08, 1.00, 0.95 | 0.5 to 1.5 | replaces `firstFloorPremium` |
| `town.json` `enlarge` | `share`, `hours`, `suggestAt`, `buildings[].steps` | rate, int, rate, ints | 0.70, 96, 0.90, §3.5 | | |

**State:** the residents read at 6:00, from which `G` is worked out (save schema 42, with spec 048); a building's fourth layout (the big building) and its flats 1 to 16, each public building's step and the district's work under way (save schema 43). Hashed once used.

## 5. Commands and events

| Command | Parameters | Rejected when | Effect |
| --- | --- | --- | --- |
| `PutUpBigBuilding` | tile, financing | not yours; no house may stand there; a shop-house stands there (`ShopStands`); already a big building; works under way; a house there held for sale; the acre listed or leased; before the Town; land value, water, drains, power or industry (each its own reason); not enough money | the build starts |
| `CommissionWorks` (as today) | a step's work id, and its gift, loan, bond, lots or tender | today's reasons, and: the building not built (`BuildFirst`); the step before it not done (`StepBefore`); one under way (`BeingEnlarged`) | the build starts |

| Event | Emitted when | Shown |
| --- | --- | --- |
| `BigBuildingDone` | the build is done | a message, the away card; the Chronicle for the town's first |
| `BuildingEnlarged` | the step is done | a message, the away card |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Put up a big building | 5 to 8.8 lakh, 96 h; the rent of families with relatives | 8 to 16 more rents and families | the families there move out and are a little less happy that season; more people for the clinic and the hall; no field used | none |
| Build on a new acre | 2,40,000 a house | 4 rents | a field fewer | none |
| Enlarge a public building | the town's money or yours | happiness and approval stop falling as the town outgrows it | upkeep and repairs grow | none |
| Wait | nothing | the building is crowded: each family gets less of it | approval falls slowly | enlarge at any time |

## 7. UI

Preview 72 (on the map: one big building, the owner's pick, against two tall houses), Preview 73 (the Town page's line, done) and Preview 76 (the acre's page and the build card). Each before any UI code.

```
Town page                                      A house acre (two houses of flats)
  People        1,012                            House 1   4 families            rent 11,440
  14 families are waiting. 9 homes are           House 2   4 families            rent 11,440
  being built; the next cement comes at 6:00.    One big building in their place: 16 flats
                               [ See ]           [ Put up · 4,98,400 ]

The community hall                             The card, before you pay
  People        712, room for 600: crowded       8 more flats, about 21,450 a season more.
  Next size     1,500 people · 84,000 coins      The 8 families move out for 96 hours: 3 to your
  [ Enlarge ]                                    empty homes, 5 to relatives. You lose about
                                                 14,300 of rent. They come back when it is done.
```

*Why?*: the growth line's four parts; each floor's rent; what crowding takes away; the step's price.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | `G` follows §3.1 at 350, 500, 1,000, 1,750 and 2,500 residents, families slow from 2,000 and stop at 2,500 (and come again when the town shrinks), is 1 before the Town and is read once a day | `GrowthTests.Factor`, `GrowthTests.FromTheTown_OnceADay`, `GrowthTests.FillsUp` |
| AC-2 | Families come, and materials arrive, `G` times as fast; pull still counts; earlier eras are unchanged to the coin | `GrowthTests.FamiliesAndMaterials`, the golden replays |
| AC-3 | The growth line shows the first true state of §3.2, for each of the seven, with its button and *Why?* | `GrowthLineTests` (`HomesEmpty`, `Building_AndWhatItWaitsFor`, `NoPlot_SeasonEnd_TooFew`, `Housed_AndNearlyFull`, `Why`) |
| AC-4 | The big building: its three prices (two houses, one, none; a kutcha house gives nothing back), its time, 16 flats with their rents by floor and bills; refused for each reason of §5 | `BigBuildingTests.Prices`, `BigBuildingTests.SixteenFlats`, `BigBuildingTests.Refused` |
| AC-5 | Refused on an acre with a shop-house, with its reason; offered once it is flats again | `BigBuildingTests.ShopHouse` |
| AC-6 | Builders raise, put up big buildings, then buy, within the works a close; the waiting count grows with `G` so that 10 works can be reached at 1,750 people | `BigBuildingTests.BuildersOrder`; the ten works in `GrowthTests` |
| AC-7 | Each step of §3.5 changes the places, price, upkeep and repair as said; the building serves throughout | `EnlargeTests.Steps`, `EnlargeTests.EveryBuildingServesMore`, `EnlargeTests.Prices`, `EnlargeTests.BudgetFollows`, `EnlargeTests.DistrictBuilds`; the screens in `EnlargeViewTests` |
| AC-8 | A step is refused as §5 says; a gift, a loan, a tender and the regional grant work as for any work (every step is under the 3,00,000 a bond needs); a rival takes a step of an overfull building | `EnlargeTests.Refused`, `EnlargeTests.PaidAsAWork`, `EnlargeTests.Rival` |
| AC-14 | A big building: sixteen tax bills, one fire, a flood on the four ground-floor flats only, no change of layout, no second building on its acre; a seizure during the works ends them | `BigBuildingTests.TaxFireFlood`, `BigBuildingTests.Seized` |
| AC-15 | The families there move out when the materials are in, to your empty homes first, else to relatives with the rent lost by the hour, still count as residents, and come back on their old lease at no higher rent; an open offer to a hand holds only its own house | `BigBuildingTests.MoveOutAndBack`, `GrowthTests.OfferHoldsOne` |
| AC-9 | A 5,000-person town advances 72 h in under 2 s in the speed guard, and the results equal the old code's | `SpeedTests.FiveThousand`, the golden replays |
| AC-10 | Schema 41 saves load: step 0, no reading until 6:00; round trip | `MigrationTests.Growth42`, `MigrationTests.Schema41_ReadsAtSix` |
| AC-11 | Every number has a *Why?*; the books add up | `WhyTests.EveryNumberHasWhy`, `BooksAddUpTests` |
| AC-12 | A tall house is tapped where it is drawn and doesn't hide a tap on the house behind; every new page fits at 80, 100 and 125% | `MapTapTests.TallPictureOpensBuilding`, `SheetLayoutCheck` |

**Checked by hand as well** (no automated test can): every new screen in the Editor by scripted touch; §3.6's budgets on the phone at 2,500 people, at Phase 4B's device build, Sprint 58 (ADR 0353).

## 9. Balancing hooks

`balance.yml` at 200 seeds on the branch (rules and numbers change). A new `CityBot`: the Town bot that goes on developing (tower, lanes, plan, big buildings, enlargements).

| Metric | Expected effect | Tolerance |
| --- | --- | --- |
| 1,500 residents, `CityBot` (`CityGateTests.CityGrowth`) | median about day 400 (388 on 4 seeds with big buildings) | 370 to 430 |
| The Township and the Town | unchanged (about 125 and 260) | today's bands |
| A town whose mayor builds no water works and no lane after the Town | grows to about 460 people, then stops with families waiting: every plot with a road and water has a house, and the growth line says so (measured; the first draft guessed 500) | 420 to 600 |
| The big building as an investment | no better than the best shop, better than the savings deposit | no money loop |
| Farmland | houses on about 17% of the farm acres at the largest, `CityBot` with drains (4 seeds: 16 to 17%, about 45 acres of big buildings; 200 seeds at the sprint's end); about 30% where a town has no drains, so no big building may go up | median under 22%, at most 33% |
| Happiness | does not fall under 60 at 1,500 people when every step 1 is built | |

## 10. Questions closed with the owner

| # | Question | Decision |
| --- | --- | --- |
| G1 | What do the upper floors cost and earn? | **Closed (the owner, 2026-12-27): A.** About 2 lakh for 4 flats, the top floor 5% cheaper to rent (§3.3) |
| G2 | How do public buildings grow: small steps or one big one? | **Closed (the owner, 2026-12-27): A.** In steps, paid as the town grows (§3.5): up to three as decided, at most two since the City is at most 2,500 (ADR 0342) |
| G3 | How big does the City grow? | **Closed (the owner, 2026-12-27):** about 2,500 people, so that most fields stay (ADR 0342) |
| G4 | Two tall houses on an acre, or one big building? | **Closed (the owner, 2026-12-28): one big building** of 16 flats (the owner's idea; Preview 72). It replaces G1's two more floors on each house |
| G5 | What happens to the families during the work? | **Closed (the owner, 2026-12-28): A.** They move out and come back, as in every upgrade |
| G6 | What does it cost? | **Closed (the owner, 2026-12-28): B.** About 5 lakh from two houses: the two more floors' price and about 1 lakh to take the houses down |
| G7 | On which acres? | **Closed (the owner, 2026-12-28): B.** Any acre where a house may stand: about 5, 6.9 or 8.8 lakh by what stands there |
| G8 | An acre with a shop-house? | **Closed (the owner, 2026-12-28): A.** It stays two storeys |

After the independent review (2026-12-27) these were made exact without changing a decision: the count of waiting families, the arrival hours, an offer to a hand, and enlarging as a work of the treasury.

## 11. Cut first

1. Step 2 of the playground and the recycling yard.
2. The growth line's See buttons.
