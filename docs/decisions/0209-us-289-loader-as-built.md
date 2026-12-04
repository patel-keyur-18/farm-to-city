# 0209. US-289 the loader as built

- **Date:** 2026-12-04
- **Status:** Accepted (the owner's approval of US-289, 2026-12-04)
- **Spec:** 034 §3.2, AC-7 to AC-9; ADR 0206, 0207

## Context

Spec 034 §3.2 replaces "Made with Unity" with the game's own loader: a farm-to-city panorama, a bullock cart on the road that is the progress, one smoke wisp, the step and a Codex tip; the boot split over frames; the away catch-up in 6 h slices as one away period; the same loader for switching towns and loading a backup. Preview 45 (https://claude.ai/artifact/7XVS2oyrWn25cAu3vYpe6w) was approved. Building it settled the details below.

## Decision

1. **The pictures** are rendered by `tools/blender/real_loader.py` from the game's own models into `Assets/Resources/Art/Loader`: `loader_panorama` (2,560 × 1,184, a JPEG since it has no transparency), `loader_cart` and `loader_smoke` (PNGs). They are imported like the other renders, with the panorama allowed to 4,096 px so it keeps its full width. `tools/blender/loader_launch.py` adds the title in Baloo 2 to make `Assets/Art/Launch/loader_launch.jpg`, the iOS launch image. It is outside `Resources`, so it is not packed twice.
2. **ProjectSettings** changes in five keys only (ADR 0206): `m_ShowUnitySplashScreen: 0`, `m_ShowUnitySplashLogo: 0`, `iOSLaunchScreenType: 1` (image and background, relative), `iOSLaunchScreenLandscape` set to `loader_launch`, and `iOSLaunchScreenBackgroundColor` set to the sky's blue. `LoaderTests.SplashOff` guards them.
3. **The catch-up in slices is `AwayCatchUp`** (Sim.Core): `Begin` takes the Sync's away delta and cap, `Step` advances at most a slice, and `Finish` ends the away period as one `Sync` would. That means one `AwayAdvanceCompleted`, the same away report, `LastWallUtc` set to now and the command log's `Sync` at the time it began. `Simulation.AdvanceAway` and the slices share `StepAway` and `EndAway`. The state, the events and the log equal one call's (`AwayTests.SlicesEqualOne`, Township and new-farm towns, 100 h in 6 h slices). Nothing else may touch the sim between `Begin` and `Finish`, so the game's `Update` waits while the loader runs. If the app goes to the background part way through, the rest is finished at once before the save.
4. **`awaySliceHours`** (6, 1–24) is in `saves.json`. **`loader`** in `ui.json` holds `minSeconds` 1.0, `fadeSeconds` 0.3 and `tipSeconds` 4.
5. **The boot:** `Awake` reads the strings, `ui.json`, `saves.json`, which town opens and its name (from its `summary.json`), and shows the loader. A `Start` coroutine then runs, one frame per step: (1) content, (2) the save read, (3) the catch-up, one slice a frame, (4) the scene built. After that come the town's cards, the events from behind the loader (the away card) and any clock toast, then (5) at least 1 s on screen and the 0.3 s fade. The clock's alignment (ADR 0170) runs quietly before the catch-up, in the same order as before, and its toast waits for the scene.
6. **The bar** (`LoaderBar`, Sim.View) gives content 10%, the save 10%, the catch-up 60% by game seconds done and the scene 20% (80% when nothing is caught up). It never goes back, not even when a later report of an earlier step comes in, and it is 1 at the fade. The cart glides to the bar and is kept on screen where the panorama is cropped.
7. **The words:** "Opening {town}…", "Catching up {hours} hours…", "Building the valley…". Under 2 hours the catch-up reads in minutes, rounded up ("Catching up 2 minutes…"), so it never shows "0 hours". The tips are the first sentence of each Codex card (28), starting at a random one each time.
8. **Held catch-ups:** a town that must choose which business it runs (ADR 0173), or that is not named yet (ADR 0208 §8), is not caught up behind the loader. Its catch-up runs after the answer, as before, because the answer counts with the away hours and the name comes first. A clock that is ahead (ADR 0170) also waits as before.
9. **Reused:** switching towns, starting the second town and importing a backup open behind the loader (`WithLoader`). It replaces spec 031's veil, and the veil's three colours leave the skin. The loader has colours of its own: `loaderInk`, `loaderTag`, `loaderStep` and `loaderSky`, with their contrast pairs checked.
10. **Layout:** the loader is its own UIDocument on a root object (a document under the game's would join the game's panel). It is laid out in screen pixels: the panorama covers the screen, cropped and never stretched, and the words are sized by the screen's height as Preview 45 has them. The tip's tag is a box that grows with its wrapped lines. With reduced motion the smoke holds still, the tips change without a fade, and the cart still moves.
11. **A 72 h return** catches up 48 h: anything over the 72 h cap drops whole days (ADR 0002, `AwayCap`), so 72 h plus a few seconds becomes 48 h. The away card reads "Away 2 d · The farm paused after 72 hours."

## Consequences

- No save change. The sim's results are bit-identical: the slices equal one call, and `AdvanceAway` is only split into `StepAway` and `EndAway`.
- Tests: `AwayTests.SlicesEqualOne` and `CatchUpOnlyWhenAway`; `LoaderViewTests.Progress` (AC-9) and `Tips`; `LoaderTests.SplashOff` (AC-7); the loader's line in `NamingViewTests.NameEverywhere` (AC-6). Each was broken once to see it fail. Two mutants lived at first (the bar going back within a step, and the log entry's time), so the tests were strengthened until both fail.
- Editor check by scripted touch, captures `docs/art/s36-289-*.png`:
  - a cold start (paused at the first frame, then stepped);
  - a 72 h return: 8 slices over 8 frames, then the away card;
  - the second town opened behind the loader, then its naming card;
  - a switch back, with reduced motion: the smoke holds at 0.85, with no move or scale;
  - a switch with motion on: the wisp is seen over the hut.
- No exceptions in the console. Saves were restored and are identical. The second town and its `notes.json` made by the check were moved out to the scratchpad, not deleted.
- The map is unchanged, so `RenderStats` was not read.
