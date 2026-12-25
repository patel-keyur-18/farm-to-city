# Sprint 50 Development build: the open device checks of Sprints 42 to 49

> One build and one list for every *Device only* row left open in `s42` to `s49`. Their other rows were checked in the Editor and are not repeated. The Release build for the playtest comes later (US-332), with its own checks.

- **Build:** Development, with Sprint 51's fixes, from `main`
- **Built from:** `da870b14` (2026-12-25)
- **Device:** iPhone 13
- **Tested by / date:** the owner, 2026-12-25
- **How to install:** `how-to-build-ios.md`, with *Development Build* ticked. **Quit Xcode and delete `unity/FarmToCity/Builds/iOS` first** (an old project is there).

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 40. Nothing is lost.

## The test town

The frame and memory checks need a built-up Town. `FarmToCity-s50-devcheck.ftc` (in `artifacts/playtest/` on the Mac) is one the balance bot played: it is only for these checks, not the playtest town.

1. AirDrop it to the phone and save it in Files → On My iPhone → Farm to City.
2. In the game, Settings → **Your towns** → switch to your **second** town first. Import replaces the open town; if your second town matters, Export it.
3. Settings → **Import** → pick the file.

The developer panel opens by holding the time card.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your own town | It loads as it was, nothing lost, no errors | Device only | **PASS** (the owner, 2026-12-25; ADR 0319) |
| 2 | Developer panel → **Golden replays** | ALL PASS | Device only | **PASS** (2026-12-25, ADR 0319): ALL PASS (001, 003, 004, 005) |
| 3 | Test town, art check off: **Measure frame time** at the default view | Main p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% over 25 ms. Write both p95s | Device only | **PASS** by the owner; figures not given |
| 4 | The same at the **farthest zoom** | The same limits. Write both p95s | Device only | **PASS**: main p95 **4.62 ms**, GPU p95 **7.50 ms**, 60.0 fps, 0.00% over 25 ms, 982 MB left |
| 5 | **Art check ON**, quit and reopen, farthest zoom, **Measure frame time** | The memory line says "iOS will still give N MB". Write N; under 150 MB means no more art. Turn art check off after | Device only | Frame time **PASS** (main p95 4.72 ms, GPU p95 7.53 ms). Memory: **56 MB** left, under the guard of 150 MB: no new art until the memory work is done (ADR 0319) |
| 6 | Text size 125% in Settings, then Town, Businesses, the council hall's sheets and the Town's newer places | Nothing cut off or overlapping | Device only | **PASS** (the owner, 2026-12-25; ADR 0319) |
| 7 | Play 10 minutes in the test town: pan and zoom everywhere, open sheets | Smooth, no heat or memory warnings, pictures and worn road tiles look right | Device only | **PASS** (the owner, 2026-12-25; ADR 0319) |

**What to report:** both p95s at both zooms, the memory figure, anything iOS closed or warned about, any row that failed.
