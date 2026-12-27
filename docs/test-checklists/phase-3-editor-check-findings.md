# The Phase 3 Editor check: what it found

Checked on 2026-12-25 in the Unity Editor by scripted touch, with the Game view at the iPhone 13's size (2532 × 1170), on five towns: a fresh Township, a mature Township (9 businesses, 79 households), the same town run short of money, a Town with 9 open businesses, and a Village. Every sheet a town could reach was also read as text, with its *Why?*s and confirm cards. Nothing was fixed while checking.

Two questions were asked of every screen: does it work as the checklist says, and can a player who has never read the spec answer *what is this, what does it cost, what do I gain, when, and what do I do next* from its words alone?

Each finding is ticked when it is fixed **and** seen right in the Editor again. **Owner** marks a change to a rule or to a screen's design: asked first, one at a time. In each section the worst come first.

## A. Wrong behaviour

Numbers and statements that are false.

- [x] A1 The treasury's *Money in* counts only grants, pitch rents and gifts. The close also counts house tax, business tax, market fees, highway fees and sorted waste, so the page shows less coming in than going out (19,755 against 26,548) and still says "Covered, 6,202 to spare". In the mature town 1,94,640 is shown and 2,46,770 expected. **Owner** (the first page's design, with B1)
- [x] A2 The *Why?* of "At the close": "Left over = 0 coins" beside "6,202 coins to spare"; its "Grants certain by the close" holds the taxes too
- [x] A3 After booking a festival the page is blank: the list keeps its old scroll, past the end of the new short page. A player must scroll to read the cost, so everyone meets it
- [x] A4 The festival's cost row: "80 coins coins for each of your 172 people" is 13,760, not the 15,544 shown. This year's prices are left out, in the *Why?* too
- [x] A5 A budget reason that is false: Health "budget 2,661, needs 39,608: Prices rose". The doctor's allowance is new; prices had little to do with it
- [x] A6 The taxes sheet, with both rates changed, shows the two changes together under each tax: House tax says −1,31,213 when the whole house tax is 23,821
- [x] A7 A works card says "The town can pay it from what it takes in" when you have already set both taxes to 0% from the next season (short by 86,000 a season on the taxes sheet)
- [x] A8 The town's books: the *Money out* total leaves out the wear and tear row under it, so in − out is not the surplus (2,44,512 − 1,26,194 is not 1,11,942). *Cash flow* calls another figure "Money in less money out"
- [x] A9 A gravel lane's card: "The council pays (30% of 70,492 coins) = 1,11,522 coins". The unbuilt lane sections, 90,375, are not named on the row or the card; "Pay in full" has the same fault
- [x] A10 A household's income *Why?* does not add up: 40,669 + 40,669 for an income of 61,003. It shows a head miller's wage for a crew member
- [x] A11 A business sold: 6,47,910 less tax 37,585 less severance 6,769, "You receive 6,10,325" (the severance is not taken off). The rival's offer card has the same fault
- [x] A12 The Almanac says "317 people, 19 households"; the Town sheet says 317 people in 79 households. It leaves out the homes builders own
- [x] A13 Plan against actual gives a reason that is not true: business tax and haulage are "Prices have moved since the plan", so are power and fees when more grain was ground; a business nobody works at says "You ran it yourself: no wage"
- [x] A14 Plan against actual uses the flour mill's words for others: the construction firm "The area brought 0.0 kg a season"; the rice and oil mill "You milled 2,11,288 kg of wheat"
- [x] A15 The stars' *Why?* of a shop shut for 37 days: "Served 100% of those who chose it, today's score 4.4 stars"
- [x] A16 The mill's *Why?* says the village does not buy its atta. It does, since Sprint 24 (ADR 0151), and the same page has a row for it
- [x] A17 A hill acre you own is titled "Sandy field", refuses a lease with "This isn't a field", and its *Family house* row says "Widen the town plan first". Nothing but crops and orchards may ever stand on a hill (ADR 0152)
- [x] A18 The school sheet in a Township says "you pay its upkeep, a gift to the village". The town pays it
- [x] A19 The health inspection: the choice taken if you wait is the fine (1,851 coins), while its *Why?* says the first choice costs nothing. It blames "low stars" on a bakery, which has none, and inspects "the kitchen" of a rice mill
- [x] A20 The grid's page explains the Utilities service as "The Safety service"
- [x] A21 "Gifts and charges from you: 42,105 coins", a land-use fee, opens a *Why?* that calls it a gift

## B. The screen does not explain itself

### The town's money

- [x] B1 The treasury never says "earns X a season, costs Y, so Z is left". The taxes sheet has exactly that line. On a phone the treasury opens with no money row in view: a banner, two lines, three picture buttons and the tabs fill the page, and the same block repeats above *Budget* and *Town life*. **Owner**
- [x] B2 "At the close: From the balance: lasts about 2 seasons" does not say the town loses 1,29,000 a season
- [x] B3 The town planner talks about the office being 1,360 over its budget while Health is 36,947 over, and about 390 coins while the town is short by 1,29,754
- [x] B4 "Health · service 85%" though it is paid in full. That it stays at 85% until the drains are built is said only inside the drains' own page
- [x] B5 "Short by 1,14,483": its *Why?* opens on seven departments; the cash, the income and the shortfall are below the fold
- [x] B6 The minimum wage's row says 3,703 a season; enacting it raises the bill by 27,772, most of it the clerk's

### Festivals

- [x] B7 A planned festival says only its name, place and "Tomorrow". Nothing says it runs from 0:00 to 24:00, that nobody works, what stays open, what it gives or what it cost. **Owner** (the festival page)
- [x] B8 Planning one: the cost, the hours and what it does are below the fold; the green button has no price
- [x] B9 The confirm card leaves out the festival's name, its hours, that nobody works and what you gain
- [x] B10 Nothing tells a player that festivals exist: no Menu entry, no letter, no bell line, and *When you're a Township* does not list them. They are found by tapping the banyan tree or the hall
- [x] B11 The bell's "Seed Fair is tomorrow" is the last of 12 lines, with no hours and no effect
- [x] B12 On the day: a green pill that does nothing when tapped. The People page shows the hands as if they were working
- [x] B13 The day after: happiness drops back from 84 to 81 and nothing says the fair ended or what it did
- [x] B14 Away over a festival: the away card says nothing about it, and there is no phone notification for one
- [x] B15 "Rain Night" is a whole day from 0:00. **Owner** (its name or its hours)

### Businesses

- [x] B16 No business says on its first page what it earned or lost, today or this season; only what it made and its cash. The rice mill alone has "Left before wages". **Owner**
- [x] B17 Every business shows a loss for the first half of each season (flour mill −12,190, then +4,671 at the close), because the whole wage is paid on day one. Nothing says so
- [x] B18 A shop that sold out does not say so. The tea stall is capped at 32.8 L of milk a day, sells out and earns 394 a season; the plan for one says 58,144. Nothing says "raise Milk a day"
- [x] B19 Marketing offers "+0.038", "+0.076", "+0.150"; the card says "Adds to your score +0.038". Nobody can tell what that buys
- [x] B20 A shop's settings open on *Manager* and *Worth*; hours, price and quality are below. *Change* shows only the next value, never the choices. **Owner**
- [x] B21 *Orders*: each buyer has a button "Half-season". It is the time they have to pay; nothing says so, and a tap changes it at once
- [x] B22 Confirm cards do not name what they are about: "Let this worker go?", "Start this business?", "Offer this manager the job?", "Buy this machine?", "Pay for it?". The manager's card also leaves out his wage from the next season and his tenth of the profit
- [x] B23 "Give it" on a benefit takes the whole cost at once (11,431 coins for a crew of 12) with no card and no total on the button
- [x] B24 A business put up for sale says so only on its *Sell* page, not on its own page or in the hub
- [x] B25 "Sold in a day at 85%: 1,27,181 coins" and "90% to 105% of its worth: 1,27,181 to 1,33,540": the least price is a floor, and nothing says why the percentages do not fit
- [x] B26 A mill with no head miller paid its crew 93,899 and stood shut; the page says only "6 of 6 waiting"
- [x] B27 A manager hired on the last day is marked "Missed" against a whole season's target. **Owner**: judged from the first full season
- [x] B28 Hiring a manager from the bakery's page opens with the tea stall already chosen
- [x] B29 The night shift's card gives the wage and the hours, not what the shift adds
- [x] B30 The list of businesses to start shows your own with their cash, not their profit

### People, homes and land

- [x] B31 A petition does not lead to its answer: no button to the plot, no price. The clinic's promise page does not even say a clinic would answer it
- [x] B32 Orders, the bell and lists say "Field 13"; the field's page is titled "Sandy field" and the map has no numbers, so you cannot find it
- [x] B33 "A lease is ending", *Answer*, opens the top of the family's page; the choices are about ten rows down. After you choose +5%, +10% is still the green one
- [x] B34 Two families can both be "Manoj's family": the bell asks the same thing twice with no house number
- [x] B35 A couple of 67 and 65 with no income and a third of the food they need: "a better wage or a job here helps". They cannot work, and nothing else is offered
- [x] B36 Land value is shown as "×1.24" on a field, a parcel, *Your land* and the overlay. It does not say what the acre is worth
- [x] B37 The overlay's card says "Crime at acre 86": an acre number means nothing, and "87" is not called good or bad
- [x] B38 A hill parcel for sale does not say it is a hill, nor what may grow there
- [x] B39 The clinic, before it stands, lists what it would do as "—"; once it stands, "This season it saved: 0, 0, 0"
- [x] B40 The council hall has a "Paved link road" and a "Main road" that look like one road, and an "Estate road · 0 acres · paving 0 coins"
- [x] B41 Building materials: "Waiting for bricks", with no day

### Events and the year's cards

- [x] B42 A fire: "the family house" when you own 17; no way to see which
- [x] B43 A land auction does not show which acres
- [x] B44 "Find a second supplier · No extra cost now" beside a button "Find one · 1,130 coins". For a grain mill this paid choice is the one taken if you wait, by rule, and nothing says why
- [x] B45 *Your year* says net worth went up 2,25,538; the Almanac, the next card, says it went down 1,85,329. The Almanac counts in the first year's coins and says so only in its *Why?*. **Owner**
- [x] B46 *Your year*: "The farm's profit this year 1,13,703" above "Best season: Spring, profit 3,51,254": two kinds of profit under one word
- [x] B47 The away card gives a line to every supermarket order you did not fill, then "And 4 more" hides the rest
- [x] B48 "Kamala is ill" does not say who she is or where she works
- [x] B49 A solar panel costs 1,11,090 and saves 1,111 a season, 100 seasons for a pump that lasts 40; the card does not say it never pays back
- [x] B50 *When you're a Township* leaves out most of what arrives: festivals, petitions, events, insurance, managers, investors, town works, builders and hills
- [x] B51 Two screens give two figures for town happiness (74 in Livability, 81 elsewhere): one is as read at the last close, and does not say so

## C. Layout

- [x] C1 Toasts cover what you are reading: an event card's first sentence, the season report's tabs, the hiring board's first row
- [x] C2 The Businesses hub on a phone shows no business when it opens; each takes four or five rows. **Owner**
- [x] C3 Overlay colours are washed out: "3 of 4" on the map looks like the key's "2 of 4", and the wash hides the houses. **Owner**: the colour lies under the houses
- [x] C4 A row with a note and no value puts its *?* under the line and can lose the note (the festival's)
- [x] C5 "Refuse" (mood and output down) is the green button on the association card
- [x] C6 "Missed" is a green tag on the manager's report
- [x] C7 Two houses being built on an acre give two identical *Materials today* buttons
- [x] C8 At 125% text a manager's report line is cut, and the festival and policy cards hide their total and warning below the fold. The grid's page cuts a line at 100% too. On a ripe field at 100%, *Store what fits, sell the rest* is wider than its button (found 2026-12-26)
- [x] C9 The potato's supply page shows a patch of grass; the *Events* page has no picture and its ribbon sits off the margin
- [x] C10 The era's banner covers the toast that tells of the district's start-up grant

## D. Words

- [x] D1 Stale: "festivals come later" and "Doctors and a clinic come later" on people's cards; "The Township will need 60%" and "the district, until the Township" inside a Township; the temple "gathers here on festival days" (the two festival ones are done)
- [x] D2 Our own names on screen: "Works: grid_connection", "Fee from betterment", "Fee from landUse", "the town's content"
- [x] D3 "District grant, untied" and "tied" mean nothing to a player; "the reference price" is "the usual price" elsewhere
- [x] D4 Raw figures: "motivation +0.03", "tiredness −0.10", "Your route = 200%"
- [x] D5 Plurals and doubles: "1 masons", "1 businesses", "1 families", "1 workers", "4 season(s)", "1 day(s)", "1 more orders", "4.52 /kg a kg", "−0 coins", "staples reacts", "below the usual price, below its usual"
- [x] D6 *Why?* headlines that are empty or repeat themselves: "Water = Water", "Clean water = ", "The chance of a quarrel = 2+", "The night shift = 0 / 8", "What it cost = Viral rush"
- [x] D7 Balances called "Cash, this season so far"; "The premium is 0.0% of that a season"
- [x] D8 The construction firm's profit counts "Cost of the wheat sold", its stars "its fee against the chakki's"
- [x] D9 Dates in the town's *Why?*s are "Day 4", "Day 1", with no season; the clerk's wage is split in two lines
- [x] D10 The tempo's *Why?* lists a plough's figures ("Work saved 0%"), not what it carries
- [x] D11 "he" and "they" for one person in a sentence; Kamala is "he"
- [x] D12 "Your town's name" is the heading for reputation
- [x] D13 Capitals inside sentences: "your Bakery", "your Kirana", "What the Drains costs"
- [x] D14 "5 families" on a petition, "all 6 of these families" on its promise page
- [x] D15 "Families waiting for a home: 16 of 8"; "Work in town: your hands" leaves out the shops' workers
- [x] D16 "a fixed price for your paddy, potato"; "mustard and 1 more seed"; "it fills again at its hour"; packed milk in kg and in L; "Past your capital: the rest is income to you"
- [x] D17 "Fire damage −12,824 coins" in your last answers, when insurance left you 1,282 to pay

## E. To ask about

- [x] E1 Small events come on about 9 days in 10 (spec 027), so a card waits almost every real day, on top of leases, raises, illness and offers. One season's close in the mature town brought 11 cards. **Owner: kept (2026-12-26)**; measured, 27 small events in 32 real days

## F. Found on 2026-12-26, looking at the rows not seen before

- [x] F1 A kirana with more than 8 households on khata cannot open its *Books*: the page throws, and the tap does nothing (the line "Showing 8 of 79" had no label to draw). Fixed; every sheet's rows are now read for it (`WhyTests.EveryScreenReadsRight`)
- [x] F2 A business's books list a supplier's bill twice, once as itself and again under *Owed: overdraft and loans* (52,037 and 52,037, with no loan). An investor's money was counted as a loan too. Each now has its own row and the rows add up to its worth (`F2_BalanceSheetAddsUp`)
- [x] F3 A wedding's card: "There is a wedding in Lakshmi." Now "Lakshmi is holding a wedding."
- [x] F4 The bell: "Cattle feed for 0 days more". Now "Cattle feed runs out today"
- [x] F5 Foreclosure takes everything, however small the debt and however rich the founder. The construction firm owed 75,250 coins and missed two payments; the founder held 35 lakh in cash. When the notice ran out the bank took 7 pieces of bought land, a family house and all 10 businesses, and 53 people left. Spec 005 §3.9 says it stops once the debt is covered; its AC-25 says it takes every parcel. **Owner: your cash first, then only as much as the debt (ADR 0330).** Seen again: 51,182 taken from the cash, all 9 businesses and 6 parcels kept; with no cash and 3 lakh owed, one parcel sold
- [x] F6 Nothing told the player that a foreclosure had happened, or what it took. The bell's final notice now says how long is left, what is overdue and what goes first; a toast says what left your cash; a card says what was sold

**The independent review** (2026-12-26; no blocker, 5 important, 11 minor) reopened and corrected some of these: B3 (the treasury's shortfall counts its debts; its page also lists what comes once from builders and the district), B18 (empty shelves want more kg a day, not longer hours), B19 (a day's customers, not an hour's: 25.5 kg said, 26.1 kg measured), B20 (a business nobody works at is never green), B34 (two families on one acre, or in one house), D14, D16 (packed milk by the litre in the kirana), F5 (a business's overdue loan can be paid from its row) and F6 (the card names the businesses closed).

## The checklist rows

**Failed** (each is a finding above): s21 row 7 (A18, words only: the town does pay); s23 rows 17 and 20 (A16, D6), and check 5 of the crash-fix list (A16); s24 rows 17 (A17) and 21 (A19); s25 row 24 (A11, A13, A14, D6); s26 row 25 (D6). Text at 125%: s23 row 23, s25 row 25 and s28 row 24 pass but for C8.

**Passed by touch or read on screen** (s20 to s28):

| List | Rows |
| --- | --- |
| s20 | 1 to 5, 7, 10, 12, 17, 18, 20 |
| s21 | 1 to 6, 10, 11, 13 to 19, 21 to 26, 29, 30, 32 |
| s22 | 1 to 4, 6 to 11, 13 to 16 |
| s23 | 1 to 9, 11 to 16, 23 |
| s24 | 1 to 9, 11 to 13, 15, 16, 18, 22 |
| s25 | 1, 2, 4 to 13, 15 to 23, 25 |
| s26 | 1 to 6, 11 to 14, 17, 19 to 22, 26 |
| s26 playtest smoke | S5, S6, S7 |
| s28 | 1, 3 to 5, 7 to 13, 15 to 19, 21b, 23, 24 |

**Not seen on 2026-12-25; looked at on 2026-12-26.** Seen right on screen: s20 rows 9, 11, 19; s21 rows 12, 20, 27, 28, 31; s22 row 5; s24 rows 19, 20; s25 rows 3, 14b; s26 rows 15, 16, 18, 24; s28 rows 2, 6, 14, 20, 22 (some states were set by hand: an invoice made overdue, an allowance made unpaid, two businesses run by you).

Held by tests, not by eye (run on 2026-12-26, all passed): s20 rows 6, 8, 21 (`RentTests`, `PartHarvestTests`, `HandOrdersViewTests`); s22 row 12 (`ZoningTests`; its captures are from Sprint 22) and row 17 (`TaxGateTests`, in the balance set); s23 row 10 (`FlatsTests`, `FlatViewTests`: the pucca card is ADR 0226's since Sprint 40) and rows 18, 19 (`MillCashTests`, `PassResilienceTests`); s24 row 14, the settlement (`ForwardContractTests`; the running contract was seen); s25 rows 14, 26, 27 (`InvestorTests`, `MigrationTests`; the greyed *Buy back* was seen); s26 rows 7 to 10, 23, 27, 28 (`StoryTests`, `WorkplaceTests`, `MigrationTests`); s28 row 21 (`SupplyTests`).

**Rows whose rule a later ADR changed**, judged by the newer rule and corrected in their lists: s21 24 and 30 (seven policies; the council's mood sets the places), s22 11 (*Change use*), s24's petitions (nine topics), s25 5 and s26 18 (the hiring board is a list). The render-statistics rows (s21 9, s22 19) were not repeated: nothing drawn has changed.

**The layout sweep** (`SheetLayoutCheck`, phone size): 166 sheets, one problem at 100% and three at 125% (C8).

## Only the phone can check

- s20 row 16: the number pad on the mandi's kg box and the savings box.
- s24 row 10 and s25 row 33: away for a few hours; the away card lists the defaults taken and no disaster struck.
- Easy to tap with a thumb: s23 row 22, s24 row 23, s25 rows 28, 34, s26 row 29 and S10, s28 row 25.
- Smooth to pan and zoom: s23 row 21, s24 row 24, s25 rows 29, 35, 36, s26 row 30 and S9, s28 row 26.
- s26 row 31: the story toast on the small screen. s26 row 32: the game's clock against the phone's.
- s26 playtest S1 to S4 and S8: the Release build's own smoke list.
- Already read on the phone and closed (ADR 0319): frame time (s20 13, s21 8, s22 18, s23 24, s24 25, s25 30, s28 27), golden replays (s20 14, s23 25, s24 26, s25 31, s28 28) and the 72 h away cap (s20 15, s23 26, s24 27, s25 32, s28 29).

## Not faults

- The rice mill's overdraft of 15,96,100 beside the flour mill's 35,600: half a season's costs, by rule.
- A paused weather line after a jump in time: the forecast reads the phone's clock (ADR 0170).
- Day labour paid on returning from a festival day: it was the day before's.
