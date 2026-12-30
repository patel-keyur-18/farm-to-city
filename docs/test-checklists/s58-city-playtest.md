# Sprint 58 build: the City playtest (Release build) from a saved Town

- **Build:** a **Release build** (no developer panel), made 2026-12-30; the game's code is `402c2991`, the code of the Development build you checked. The Xcode project is in `unity/FarmToCity/Builds/iOS`; the Development build is kept as `Builds/iOS-dev-2026-12-30`.
- **Device:** iPhone 13, iOS version: ____
- **Tested by / dates:** ____ to ____ (four weeks, ADR 0341 §13)
- **How to install:** open `Unity-iPhone.xcodeproj` in Xcode and press Run (`how-to-build-ios.md`). Install over the old app; don't delete it first.
- **The playtest town:** `artifacts/playtest/FarmToCity-citysoon.ftc`, a Town on game day 372: 1,364 of the 1,500 people a City needs, the college, the hospital and the solar park done, nine businesses with their workers, 5,71,05,834 coins, no loan. **People are the one goal left**, and families come by themselves: the City is about two weeks away. Import it the day it was written (2026-12-30); on a later day ask for it again (`playtest-save 1 <path> <commit> citysoon`).

## Before you start: keep your own town safe

1. In the app, Menu → Settings → **Export town**. Keep that copy.
2. Install the Release build over the old app. **Don't delete the app first.**
3. AirDrop the playtest file to the phone and save it in Files → On My iPhone → Farm to City.
4. Menu → Settings → **Your towns** → switch to your **second** town, then **Import a town** → the playtest file. It replaces the test City. **Play log: On.**
5. At the end: Settings → **Export play log**.

## The smoke list (Release build, ADR 0047)

| # | What to try | Expected result | Pass / Fail | Notes |
| --- | --- | --- | --- | --- |
| S1 | Launch; hold the time card for 3 seconds | No developer panel | | |
| S2 | Import the playtest file | A Town near day 372; the clock reads the phone's time within a minute | | |
| S3 | Settings → **Export town**, then Import it back | The same town | | |
| S4 | Settings → **Play log** | On; "n entries" counts up as you play | | |
| S5 | Close the app and come back | The same town; the away card only after 8 hours or more | | |
| S6 | Pan and zoom the whole town | Smooth, no heat or memory warnings | | |

## The playtest

Play as you would: a few short sessions a day, for four weeks. Aim to become a City, open what it brings (a textile mill, a mall, an IT firm, an export house, shares), and see a whole game year (16 days) of contracts and one title.

**A diary line a day** ("didn't open" is a line too):

| Day | Opened? | Why (or why not) | What did you do? | Anything confusing or wrong? |
| --- | --- | --- | --- | --- |
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |

**Things to write in your own words, from the screens alone:**

1. What a contract earns you, and what it costs to miss a tenth of it: ____
2. Why the mall's shops pay what they pay: ____
3. How you would get next year's title: ____
4. Whether Thalibhar Foods and Bijli Valley Power feel dull beside the other shares (ADR 0375): ____

## What counts as a blocker

A crash or freeze; a lost, refused or unreadable save; a wrong money amount; a statement or card that doesn't add up; a cash movement you weren't shown; a notification in quiet hours or with wrong text; a number with no *Why?*; a road that breaks off.
