# Release build after Phase 4: managers, the estate, watchman's posts, traffic, supervisors

- **Build:** a **Release build** (no developer panel), made 2026-12-31 from `72dc0252` (PR #81). The Xcode project is in `unity/FarmToCity/Builds/iOS`; the last one is kept as `Builds/iOS-release-2026-12-30`.
- **Device:** iPhone 13, iOS version: ____
- **How to install:** open `Unity-iPhone.xcodeproj` in Xcode and press Run (`how-to-build-ios.md`). Install over the old app; don't delete it first.
- **Before you install:** in the app, Menu → Settings → **Export town**, for each of your towns, and keep the copies. This build writes a newer kind of save (48): a town opened in it can't go back to the last build.
- **Which town:** rows 1 to 8 need any town from the Village; rows 9 to 14 need a Town or a City (the playtest town `FarmToCity-citysoon.ftc` becomes one).

| # | What to try | Expected result | Pass / Fail | Notes |
| --- | --- | --- | --- | --- |
| 1 | Launch; hold the time card for 3 seconds | Your town as you left it; no developer panel | | |
| 2 | Watch a road for a minute, then zoom out and in | Vehicles keep left, follow each other and take turns at a crossing; none slides through another or stands for good | | |
| 3 | Pan and zoom quickly over the busiest part; play for 10 minutes | Smooth; the phone doesn't get hot. **Tell me about any stutter: this is what I couldn't measure here** | | |
| 4 | Look at night (after 22:00) and in heavy rain | Only a few vehicles | | |
| 5 | The trader's truck and the van at their stop, from 6:00 | They wait on the grass beside the road; a tap opens the Store and Orders | | |
| 6 | Settings → Reduced motion on | Every vehicle stands still | | |
| 7 | A business with a manager, after 6:00 | Its report says what they changed today; nothing is made at a loss | | |
| 8 | People → hiring board → Supervisor (3 hands or more) | "Covers up to 15 hands"; *Does it pay?* follows your number of hands | | |
| 9 | The watchman's page (from the Township) → *Choose a place* | The map lights the places beside roads and turns the homes it would reach blue | | |
| 10 | The Industrial estate's page (from the Town) | What can open there, and the six plots | | |
| 11 | Change use on a field of yours (from the Town) | Industry is not offered, and the page says why | | |
| 12 | Your bus on its road (with a bus company) | It drives up and down, and turns round at the end | | |
| 13 | The mall, IT firm or export house while open (City) | Vehicles turn in above the drive, park and leave; none when it is closed | | |
| 14 | A busy or jammed road's page (City, police station open) → *Post them* | From 6:00 the next morning it takes a quarter more people, and a constable stands at the crossing by day | | |

## Blockers

A crash or freeze; a lost or refused town; a wrong amount of money; a vehicle stuck for minutes; a stutter you can feel.
