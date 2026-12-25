# Sprint 47 build: the hardware store, the private clinic, floods, the hotel and tourism, the dairy farm

> No Development build this sprint (next is Sprint 48). The device checks wait for that build. This list is for the Editor now and the device later; rows marked *Device only* need the phone.

- **Build:** the Sprint 47 code, from branch `sprint/47-hardware-clinic-floods-hotel-dairy` or `main` once merged
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 38. Nothing is lost.

## What this build changes

- **The hardware store (US-316).** From the Town, on a commercial plot. It sells to the town's and the villages' builders; your kiln's leftover bricks go on its shelves.
- **The private clinic (US-317).** A hired doctor on a commercial plot. Three fees. It takes some of the public clinic's queue.
- **River floods and recession (US-318).** A warned flood takes stock, savings or a crop on the low ground; the embankment softens it. A recession lowers what you sell for a while.
- **The dairy farm (US-320).** A field, 8, 16 or 24 cows or buffaloes, fed from the market. Milk goes to your own businesses first, then the co-op.
- **The hotel and tourism (US-319).** 8, 16 or 24 rooms for highway travellers on a paved main road. Tourism promotion brings 60% more. Travellers eat and drink in town. A newcomer's food cart now cooks at most 30 meals an hour.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost | | PASS (Editor, 2026-12-25) |
| 2 | Menu → Businesses (at the Town) | Start a hardware store, dairy farm, private clinic and hotel are listed | | PASS (Editor, 2026-12-25) |
| 3 | Hardware store: research, plan, start | Who buys, what a season earns; the card shows cash after; each ? in words | | PASS (Editor, 2026-12-25) |
| 4 | Hardware store open: today and settings | What sold, to whom, from your kiln or bought; three price levels | | PASS after a fix (Editor, 2026-12-25) |
| 5 | Private clinic: research, start, hire the doctor | Three fees with visits a season; the card says *Ready in 2 days* | | PASS (Editor, 2026-12-25) |
| 6 | Private clinic open | Patients, fees at closing, stars, and whether the public clinic's queue is eased | | PASS (Editor, 2026-12-25) |
| 7 | Dairy farm: start 1 shed of cows on a field, hire the herdsman | Card: sheds, animals, working money, *Ready in 2 days. The cows come with it.* | | PASS (Editor, 2026-12-25) |
| 8 | Dairy farm next morning | Milk, where it went, dung sold, feed bought; *Add a shed* offers cows or buffaloes | | PASS (Editor, 2026-12-25) |
| 9 | Town hall: the embankment | The town's share and what it protects; the flood plain on the Coverage overlay | | PASS (Editor, 2026-12-25) |
| 10 | A flood warning (developer panel) | An amber card with a countdown and *Prepare*; the low ground is named; after it, the losses | | PASS after a fix (Editor, 2026-12-25) |
| 11 | A recession | A card that says how long; what you sell falls, costs stay | | PASS (Editor, 2026-12-25) |
| 12 | Hotel with the main road unpaved | *No travellers* warning, no size rows | | PASS (Editor, 2026-12-25) |
| 13 | Pave the road; hotel: research, plan, start, hire the hotelier | Travellers about 912 a day; card says *Ready in 3 days* | | PASS (Editor, 2026-12-25) |
| 14 | Hotel after checkout (12:00) | *Open · checkout at 12:00*; nights sold, takings, stars | | PASS (Editor, 2026-12-25) |
| 15 | Hotel → Settings: choose another rate | The chosen row loses its button; it applies from the next checkout | | PASS (Editor, 2026-12-25) |
| 16 | Hotel → *Add rooms*, twice | 16 then 24 rooms, bigger buildings on the map | | PASS (Editor, 2026-12-25) |
| 17 | Town hall → Policies → Tourism promotion: *Enact*, then *Repeal* | The card shows cost and dates; while held, *What it brings* and *What it costs* | | PASS after a fix (Editor, 2026-12-25) |
| 18 | A restaurant and tea stall with the hotel's road paved | Both serve more; a newcomer food cart may open and takes at most 30 meals an hour | | PASS (Editor, 2026-12-25) |
| 19 | Away for a day with these open | The away card and the books agree; nothing is lost | | PASS (Editor, 2026-12-25) |
| 19b | A festival day or a poll morning with your hotel open | The hotel still sells its nights; your mill and shops rest | | PASS (Editor, 2026-12-25) |
| 20 | Text size 125% in Settings, then the new sheets | Nothing cut off | *Device only* | **PASS** (the owner, 2026-12-25; ADR 0319) |
| 21 | The new map pictures, zoomed out over the whole town | Smooth, about 60 fps | *Device only* | **PASS** (the owner, 2026-12-25; ADR 0319). Farthest zoom: main p95 4.62 ms, GPU p95 7.50 ms, 60.0 fps, 0.00% over 25 ms. Default view: passed, figures not given |

## Known

- With only one business in town, every breakdown falls on it: one breakdown day can take most of an 8-room hotel's season.
- A hotel's plan shows less than a settled one earns: it starts at 2½ stars.

## Report

For anything wrong: the row number, what you saw, and a screenshot.
