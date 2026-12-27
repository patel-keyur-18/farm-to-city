# Sprint 52 Development build: the memory reading (US-340)

> One question for this build: with every picture really compressed, how much memory will iOS still give the game? The answer sets how much new art Phase 4B may add.

- **Build:** Development, branch `sprint/52-picture-compression-and-4b-plan`
- **Built from:** `7f0a18a4` (2026-12-27; the same change is `32fe5d14` after the rebase on `main`); texture file 349 MB, 1,360 MB before
- **Device:** iPhone 13
- **Tested by / date:** the owner, 2026-12-27: "everything looks good". **All rows pass**
- **How to install:** `how-to-build-ios.md`. **Install over the old app. Don't delete it first.**

## Before you install

1. In the old app, go to Menu → Settings → **Export** and keep that copy of your town.
2. Charge the phone, turn Low Power Mode off and let it cool (a warm phone or Low Power Mode spoils the frame times).
3. Switch to your **second** town (Settings → *Your towns*), then **Import** `FarmToCity-s50-devcheck.ftc`, the same test town as last time, so the figures compare. Import replaces the open town; Export the second one first if it matters.

The developer panel opens by holding the time card.

## Checks

| # | What to try | What to expect | Last time (2026-12-25) | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your own town | It loads as it was, nothing lost | Pass | Pass (his report) |
| 2 | Developer panel → **Golden replays** | ALL PASS | ALL PASS | ALL PASS; a 72 h away advance 1.6 ms |
| 3 | Test town, art check **off**, farthest zoom: **Measure frame time** | Main p95 at most 8.3 ms, GPU p95 at most 11 ms, about 60 fps, under 1% over 25 ms. Send a screenshot | Main 4.62, GPU 7.50, 982 MB left | Pass: main 4.07, GPU 7.09, 59.9 fps, 0.08% over 25 ms, **1,532 MB left** |
| 4 | Art check **ON**, quit the app and open it again, farthest zoom: **Measure frame time** | The same limits, and "iOS will still give" **at least 150 MB**. Send a screenshot. Turn the art check off after | Main 4.72, GPU 7.53, **56 MB left** | Pass: main 3.95, GPU 7.05, 60.0 fps, 0.17% over 25 ms, **1,307 MB left** |
| 5 | Zoom in as close as you can and look at: ripe wheat, a woman's saree border, faces, smoke, a contact shadow under a person or cow | Sharp and clean: no small square blocks, no dirty edges, no colour bands | | Pass (his report) |
| 6 | Look at the icons and portraits: the Store, People, the Menu | As before | | Pass (his report) |
| 7 | Quit and reopen: watch the loading picture (the valley, the cart, the smoke) | As before | | Pass (his report) |

**What to report:** the two screenshots (rows 3 and 4), and anything in rows 5 to 7 that looks worse than in the Release build.
