# Phase 4B Development build: a City on the phone

> Two questions for this build: does the largest City run at 60 frames a second on the iPhone 13, and do the phase's new things read well in your hand? The phone is tested once, at the end of Phase 4B (ADR 0353). **Each sprint adds its rows here;** Sprint 54's are the first.

- **Build:** Development, Sprint 58's branch
- **Built from:** `402c2991`, 2026-12-30, with Xcode project `unity/FarmToCity/Builds/iOS`
- **Device:** iPhone 13
- **Tested by / date:** the owner, 2026-12-30: **passed** (figures below)
- **How to install:** `how-to-build-ios.md`. **Install over the old app. Don't delete it first.**

## Before you install

1. In the old app, go to Menu → Settings → **Export** and keep that copy of your town.
2. Charge the phone, turn Low Power Mode off and let it cool.
3. Switch to your **second** town (Settings → *Your towns*), then **Import** the City test town, `artifacts/playtest/FarmToCity-city-test.ftc`: a bot's town of about 2,400 people on about day 496, with big buildings, enlarged public buildings, the solar park, a mall, a textile mill, an IT firm, an export house and shares. Import it the day it is written; on a later day ask for it again (`playtest-save 1 <path> <commit> city`). Import replaces the open town; Export the second one first if it matters.

The developer panel opens by holding the time card.

## Result (the owner, 2026-12-30)

**Passed.** Measured in the owner's own town (a Township, year 16; the screenshots):

| View | Main p95 | GPU p95 | Over 25 ms | Rate | iOS will still give |
| --- | --- | --- | --- | --- | --- |
| Far zoom | 3.93 ms | 6.92 ms | 0.08% | 60.0 fps | 1,528 MB |
| Close, on the village | 7.11 ms (one frame of 27.88) | 6.82 ms | 0.33% | 60.0 fps | 1,571 MB |
| Far zoom, all 804 pictures loaded | 3.74 ms | 6.88 ms | 0.00% | 60.0 fps | 1,179 MB |

Golden replays: ALL PASS. **Not in the screenshots:** the same figures in the City test town of 2,400 people (rows 3 to 5), which ADR 0341 §13's gate asks for.

## The phone's figures

| # | What to try | What to expect | Last time (2026-12-27, a smaller town) | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your own town | It loads as it was, nothing lost | Pass | |
| 2 | Developer panel → **Golden replays** | ALL PASS | ALL PASS | |
| 3 | The 2,400-person town, farthest zoom: **Measure frame time**. Send a screenshot | Main p95 at most 8.3 ms, GPU p95 at most 11 ms, about 60 fps, under 1% over 25 ms | Main 4.07, GPU 7.09, 59.9 fps, 0.08% | |
| 4 | The same, zoomed in on the streets of houses. Send a screenshot | The same limits, "iOS will still give" at least 150 MB | 1,307 MB with every picture loaded | |
| 5 | Developer panel → jump 72 hours **away** in this town, with a watch | Back in under 2 seconds, one *While you were away* card | 1.6 ms in a small town | |
| 6 | Scroll the map quickly for 20 seconds, then open Treasury, People and the Town page | No stutter, each page opens at once | | |

## What is new

### Sprint 54

| # | What to try | What to expect | Result |
| --- | --- | --- | --- |
| 7 | Look at the streets of big buildings at the farthest and the usual zoom | One building of four storeys an acre, not crowded; the acre behind can still be tapped | |
| 8 | Tap an acre of yours with two pucca houses → the big building's page | What it costs, what is used again, the rent of each floor; nothing in it needs a second reading | |
| 9 | Treasury → *This season* → the row that says buildings are nearly full, or too small (or a public building → *Enlarge*) | How full it is comes first; the picture on the map grows after the work | |
| 10 | Tap the solar park, left of the grid station | Its power, what you save, what the town gets; you see where it starts and ends | |
| 11 | A kirana's settings → its hours | *light …* or *no light* on each choice, before you choose | |
| 12 | Settings → text size 125%, then rows 8 to 11 again | Nothing cut off or overlapping. Set it back to 100% | |

### Sprint 55

| # | What to try | What to expect | Result |
| --- | --- | --- | --- |
| 13 | Look along the highway at the usual and the farthest zoom | The solar park, the college and the hospital stand apart, each with its start and end in sight; people and carts pass smoothly | |
| 14 | Tap the hospital, then the college | Who is cared for, and who studies, reads in one look; *Show 20 more* scrolls smoothly | |
| 15 | Menu → Letter → *Your City* (or *Becoming a City* in a younger town) | Each row leads to the place where you act on it | |
| 16 | A grown child's card → *The college* → a subject | The whole card can be read before you pay | |
| 17 | Settings → text size 125%, then rows 14 to 16 again | Nothing cut off or overlapping. Set it back to 100% | |

### Sprint 56

| # | What to try | What to expect | Result |
| --- | --- | --- | --- |
| 18 | Look at the textile mill and the mall at the usual and the farthest zoom | Both stand inside their walls; the mall's two gates and its shops read clearly | |
| 19 | Tap the mall → *See who asks* → a supermarket → *Let to them* | The whole card can be read before you choose: the rent, and what your own shops would lose | |
| 20 | Tap one of its shops → the *?* of its rent | You can follow the rent from the families' money to your 12% | |
| 21 | Settings → text size 125%, then rows 19 and 20 again | Nothing cut off or overlapping. Set it back to 100% | |

### Sprint 57

| # | What to try | What to expect | Result |
| --- | --- | --- | --- |
| 22 | Look at the IT firm between the college and the hospital, at the usual and the farthest zoom | A green campus inside its wall; both gates and the drive between them are clear | |
| 23 | Tap it → choose how many desks do projects | You can tell at a glance what a usual season and a bad one would leave | |
| 24 | Settings → text size 125%, then row 23 again | Nothing cut off or overlapping. Set it back to 100% | |
| 25 | Look at the export house by the highway, west of the solar park, at the usual and the farthest zoom | The hall, the lorries in its yard and the open gate are clear at a glance | |
| 26 | Tap it → its contracts → the *?* of one | You can tell what is on time, and follow the price down to what is left a metre or a kilo | |
| 27 | When a city writes: See the offer → read down to the risk → Sign | You know what you promise, what the house would earn and what a tenth missing costs before you sign | |
| 28 | Close the app for a day with a contract running, then open it | What has left this season shows on the house's page; a phone note comes if a contract falls behind | |
| 29 | Overlays → Traffic, at the usual and the farthest zoom | Clear, busy and jammed roads tell apart at a glance, also in daylight; a tap on a road says who fills it | |
| 30 | Look at an avenue and at a crossing of two paved roads, close and far | Two lanes with a planted strip and lamps; the crossing is paved, never a square of dirt | |
| 31 | Money and loans → Your wealth → Shares → a company → Buy | You can tell the safe from the risky at a glance, and know what you pay and what may come of it before you buy | |
| 32 | Hold *Hold to sell* on a few shares; then look again the next morning after 6:00 | The hold feels right; the prices have moved, and the line shows the days | |
| 33 | People → Town → the first line → See | You can tell at a glance how near each title is and what each would give; the five crests tell apart | |
| 34 | When a Winter ends with a goal reached (or two: choose one) | The banner comes over the town and reads well; one tap chooses, and the Town page's first line says the title and until when | |
| 35 | A business you own → Sell → read down to the buttons → List it (don't hold) | You know before you sell that you can't open that kind again for a year, on the page and on the card, also at 125% | |
| 36 | Your dairy → Supply → the *?* of *Milk a day*, then Settings → *Curd a day* (the City test town) | You can tell at a glance why it takes less milk than the mix asks for, and what would make more | |
| 37 | Follow the main road, the lanes and the highway from end to end, at the usual and the farthest zoom | No break anywhere: every road runs into the next | |

**What to report:** the screenshots of rows 3 and 4, the seconds of row 5, and anything that looked wrong, crowded or unclear.
