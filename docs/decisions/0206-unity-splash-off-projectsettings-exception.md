# 0206. Unity's splash off: one approved ProjectSettings commit

- **Date:** 2026-12-04
- **Status:** Accepted (the owner, 2026-12-04, gap 6 of spec 034)
- **Spec:** 034 §3.2

## Context

The game opens on Unity's "Made with Unity" splash. The owner wants a custom loading screen in its place (spec 034, US-289). The splash is set in `unity/FarmToCity/ProjectSettings/ProjectSettings.asset` (`m_ShowUnitySplashScreen: 1`, `m_ShowUnitySplashLogo: 1`); since Unity 6 every plan may turn it off. The iOS launch screen (the still picture iOS shows before Unity starts, blank today) is set in the same file.

The owner's standing rule is to never commit ProjectSettings changes (the Editor rewrites the file with machine-local values, such as the Apple team ID).

Options:

- **A. One approved exception:** change only the splash keys and the iOS launch-screen keys, commit them once, and guard them with a test.
- **B. Set it in the build script:** `IosBuildStep` sets `PlayerSettings.SplashScreen.show = false` before each build. Unity writes that back to ProjectSettings.asset, so every build dirties the working tree and a failed build leaves it changed.

## Decision

**A.** One commit changes only the splash keys (`m_ShowUnitySplashScreen: 0`, `m_ShowUnitySplashLogo: 0`) and the iOS launch-screen keys (an image: `loader_launch`, the loader panorama's first frame). Nothing else in the file is committed: the commit is built from `main`'s version of the file with only those lines changed, never from the Editor's working copy.

`LoaderTests.SplashOff` (a dotnet test) reads ProjectSettings.asset and fails if the splash comes back on or the launch image is missing.

## Consequences

The "never commit ProjectSettings" rule stands for every other change. The boot is the iOS launch image, then our loader (spec 034 §3.2), then the game, with the same picture at both steps so there is no flash.
