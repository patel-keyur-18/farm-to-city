# Sprint 51: what the Editor check of the Phase 4 checklists found

Checked on 2026-12-25 in the Unity Editor by scripted touch, on the test towns in `artifacts/playtest/`. Nothing was fixed while checking (the owner's order). Each finding is ticked when it is fixed **and** seen right in the Editor again.

**Owner** marks a change to a rule or to a screen's design: asked first, one at a time.

## A. Wrong behaviour

- [x] A1 Pop-ups pile on each other: season report, away card, lease, worker, scholarship and letter cards, up to three deep, each darkening the screen more; also over a sheet the player is using, and the era banner is drawn behind the budget card (s40 2a). **Owner**
- [x] A2 A new family moves into a house built to sell, as a tenant, so it never sells (s42 3c)
- [x] A3 A machine breakdown and a flood draw fire on the building; every shutdown shares `EventEffect.ShutBusiness` (s47 10)
- [x] A4 Poll day's crowd and protesters stand on the community hall's plot, not at the council hall (s44 4c, s45 3c)
- [x] A5 Customers queue at the truck company's depot and the food plant (s43 2b, s45 4b)
- [x] A6 In opposition and on poll day a tax slider still moves, is refused without a word and keeps showing the wrong rate (s44 5d)
- [x] A7 The away card lists the rents of builders' homes as if you had not answered (s44 5g)
- [x] A8 A business's Books leave out Haulage, so the rows do not add up to the net profit; plan against actual too (s45 4d)
- [x] A9 *Your season*: "Other sales −8,263 coins", explained as sales from before the record began (s44 3c)
- [x] A10 The house tax row gives your part as the whole town's (s44 5d)
- [x] A11 Two cards in the same minute disagree on whether the town can afford a work (s46 9)
- [x] A12 Your truck carries nothing for a mill whose day needs more trips than are left (s43 2c). **Owner**: carry what fits (ADR 0316)
- [x] A13 The town's books: *Money in* is 37,637 coins more than its rows; the highway's terminal fees and the sorted waste have no row (found in the recheck)
- [x] A14 *Send on a course?* and every choice paid from a business's own cash say "Cost 0 coins" (found in the recheck)

## B. The screen does not explain itself

- [x] B1 A business shut by an event, or by a festival, says "Closed now · opens at 8:00" at 10:09
- [x] B2 After a flood nothing says what was lost (s47 10)
- [x] B3 *Town life* says Crime 100 while the police station says 20; its *Why?* lists the 80 without taking it off (s46 7). Its "27% have no town job" also needs checking against 13 of 205
- [x] B4 *File motion* says "not due yet" when the reason is the rival's share or a poll within a season (s44 5h)
- [x] B5 The hiring board: 25 job tabs in one row, up to three named *Driver* and two *Shopkeeper* (s48 11). **Owner**: a list of open jobs (ADR 0317)
- [x] B6 The hardware store's *Sold today* does not say to whom or from where (s47 4)
- [x] B7 Nothing shows hard times are still on, or for how long (s47 11)
- [x] B8 A returned scholar is not on the hiring board until you pay to send word (s48 17)
- [x] B9 A free estate plot says only "This isn't your land"; the estate's sheet does not mark the plot you tapped
- [x] B10 An event card that lapses while open leaves an empty sheet whose title leaves the ribbon
- [x] B11 *Becoming a Town* is the last row under every old page of Dadi's letter
- [x] B12 In opposition a petition's *Promise* is green and leads only to refusals (s44 5b)
- [x] B13 Setting a budget returns to the top of the treasury, the change out of view
- [x] B14 After a hire the back arrow did nothing: the offer sliding away made the game forget the page that had opened over it; the same for any sheet that hands over to another (found while building ADR 0317)

## C. Layout

- [x] C1 Codex, milestone and other toasts cover the round buttons and sheets; *Businesses* cannot be tapped (seen everywhere). **Owner**
- [x] C2 A label beside a long value is squeezed to one letter a line (conflict score's *Why?*) or broken (repeal card's "Afterw-ards")
- [x] C3 Long build cards cut the red note to one line (shop-house, bungalow)
- [x] C4 At 125% text: a hand's row on People and a worker's row on the report are wider than their box
- [x] C5 The wealth pie's legend: a nine-digit amount runs into the next colour
- [x] C6 The *For sale* sign on a house is a speck
- [x] C7 "No power" and the scandal's headline stand in the green good-news banner (s45 4c)
- [x] C8 At the farthest zoom the south edge is a third of a screen of plain green

## D. Words

- [x] D1 Rice mill's Books: "Atta and bran sold", "Cost of the  sold"
- [x] D2 "−0 coins" for haulage; "0 masons" while the firm builds; "the health of no homes (a yard has noise only)"
- [x] D3 "Not needed: the road is in good order" twice on a row
- [x] D4 Rice mill with no head miller: "nobody works here" beside "12 of 12 working"
- [x] D5 "The first day settles at 18:00" for an old mill; "Yesterday at 18:00" for today's
- [x] D6 "approval were your weakest line"
- [x] D7 Lease rises are cut, not rounded: 3.75% shows as 3%
- [x] D8 A hostile council: "Repeal one first" when two must go; the note still says three at a time
- [x] D9 "You are one of the town's investors" with no lots
- [x] D10 The town's cash flow: "Works the town built" with no minus and no row; "First year" beside a year that exists
- [x] D11 "pays back in about — seasons"
- [x] D12 "23 of 2 seasons in a row"
- [x] D13 Capitals inside sentences: "The community hall", "the Family house", "Fill the Straw", "its Water treatment plant"
- [x] D14 "nothing" alone under *Your last answers*
- [x] D15 "in the Town & City phase", shown in a Town
- [x] D16 "Sweet shop at on your acre"; "from tuition centre's cash"
- [x] D17 Missing separators: "Nobody works it Naming them buys", "150 mason-days 2,000 kg of steel too."
- [x] D18 The police station's card asks "The police station?"
- [x] D19 The hardware store's start card has no "Ready in N days"
- [x] D20 The bell lists *Urgent* lines under *Decide* and *Note* lines

## E. To ask about

- [x] E1 Dairy farm: buffaloes cost more and earn less than cows at every size, so they are never the right choice. **Owner**: 8.5 L a buffalo (ADR 0318)
- [x] E2 Collection post: "400 people · 554 in town" beside "Every household feels the town is clean": read the rule before calling it a fault

## Not faults

- Forecast hours that look past are from the test's time jumps: the forecast reads the phone's clock (ADR 0170).
- Two exceptions in the log came from a test helper that marked pages that do not exist as read.
