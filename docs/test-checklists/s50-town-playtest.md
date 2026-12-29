# Sprint 50 build: the Town playtest (Release build) from a saved Township

- **Build:** a **Release build** (no developer panel), made again 2026-12-27 from commit `4d36dd20` with every picture compressed (US-340, ADR 0340; the first was 2026-12-25, `61d103ee`); the Xcode project is in `unity/FarmToCity/Builds/iOS`, made after the Development build's checks (`s50-phase-4a-dev-build.md`) and after you have seen the playtest town. The 4-week playtest (US-336) is judged on this.
- **Newer Release build (2026-12-29):** from `d3e314d3` (Sprints 53 to 56 and ADR 0365), 0 errors, asked for by the owner to go on playing their own town; not yet run on the phone. The build before it is kept as `Builds/iOS-release-2026-12-27c`.
- **Device:** iPhone 13, iOS version: ____
- **Tested by / dates:** ____ to ____
- **How to install:** the build is made, so open `Unity-iPhone.xcodeproj` in Xcode and press Run (`how-to-build-ios.md`). To build it again: *Development Build* **unticked**, and move the old `Builds/iOS` away first (the macOS 27 crash).
- **The playtest town:** `artifacts/playtest/FarmToCity-town-seed3.ftc`, a Township at game day 228: 76 households in your houses, 456 residents, the secondary school open, the treasury in surplus, no foreclosure. **One goal is left for the Town: 35 jobs held by your people (it has 27).** It is stamped with the hour it was written, so **ask Claude to write it again on the day you import it**.
- **What to expect:** open a business or two that employ townspeople, become a Town, and face the first election one season (4 days) later.

## Before you start: keep your own town safe

1. In the app, Menu → Settings → **Export town**. Keep that copy.
2. Install the Release build over the old app. **Don't delete the app first.**
3. AirDrop the playtest file to the phone and save it in Files → On My iPhone → Farm to City.
4. Menu → Settings → **Your towns** → switch to your **second** town, then **Import a town** → the playtest file. **Play log: On.**
5. At the end: Settings → **Export play log**.

## The smoke list (Release build, ADR 0047)

| # | What to try | Expected result | Device only | Pass / Fail | Notes |
| --- | --- | --- | --- | --- | --- |
| S1 | Launch; hold the time card for 3 seconds | No developer panel | Device only | Pass | The owner, reported 2026-12-29 |
| S2 | Import the playtest file | A Township near day 228; the clock reads the phone's time within a minute | Device only | Pass | The owner, reported 2026-12-29 |
| S3 | Settings → **Export town**, then Import it back | The same town | Device only | Pass | The owner, reported 2026-12-29 |
| S4 | Settings → **Play log** | On; "n entries" counts up as you play | Device only | Pass | The owner, reported 2026-12-29 |
| S5 | Close the app and come back | The same town; the away card only after 8 hours or more | Device only | Pass | The owner, reported 2026-12-29 |
| S6 | Pan and zoom the whole town | Smooth, no heat or memory warnings | Device only | Pass | The owner, reported 2026-12-29 |
| S7 | Tap targets on the cards, the toasts and the Promise sheet | Easy to hit with a thumb | Device only | Pass | The owner, reported 2026-12-29 |

## The playtest

Play as you would: a few short sessions a day. Aim to become a Town and see your first election.

**A diary line a day** ("didn't open" is a line too):

| Day | Opened? | Why (or why not) | What did you do? | Anything confusing or wrong? |
| --- | --- | --- | --- | --- |
| 1 | | | | |
| 2 | | | | |
| 3 | | | | |

**Three things to write in your own words, from the screens alone** (ADR 0226 §15 A5):

1. Why approval moved between two seasons, and how the election went: ____
2. What a town bond costs the services: ____
3. What pollution does to land value: ____

## What counts as a blocker

A crash or freeze; a lost, refused or unreadable save; a wrong money amount; a statement that doesn't add up; a cash movement you weren't shown; a notification in quiet hours or with wrong text; a number with no *Why?*; a road's condition not shown; a tender not disclosed; an election result not explained; a bond's payment not seen; a town that stops growing. Mark it **BLOCKER** and say what you did.
