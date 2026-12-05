# 0211. US-291 people indoors as built

- **Date:** 2026-12-05
- **Status:** Accepted (built from the owner's answers of 2026-12-05; the story approved by the owner 2026-12-05)
- **Spec:** 034 §3.4, §10 decision 12, AC-15; ADR 0042, 0083, 0147, 0188, 0189

## Context

Spec 034 §3.4 sends the map's people indoors at night and out of bad weather, and gives the day a rhythm. Four gaps were put to the owner one per message before code (spec 034 §3.4 and AC-15 amended in `e56d3073`): who stays out in the evening (**open shops and a festival**), where outside labourers shelter (**by the front of your home**, and the animals go into their shed, **two seen in its bays**), where the morning and evening walks go (**the nearest well or shop**), and a festival in rain (my call: the crowd goes home and comes back when it passes). Building it settled the details below.

## Decision

1. **A drawing rule only.** Who is drawn outside follows the hour and the weather the map shows; nothing is stored, no sim, save or replay change. `MapIndoors` (Sim.View) holds the rule; its hours are in `ui.json` → `indoors` (night 19:00–7:00, morning till 10:00, evening from 16:00, one house in 3 by day, heatwave 12:00–15:00, frost mornings till 8:00, animals in 20:00–6:00, up to 6 drawn sheltering), validated by `UiLoader`.
2. **The weather is the one the map shows:** the sim's, or the developer panel's *Weather look* when it is set (ADR 0083), so the dev picker checks this story. `ViewContext.WeatherShown` carries it; `GameRoot.Refresh` copies `WeatherPresenter.DevOverride` into it.
3. **Who goes in:**
   - **Night** (19:00–7:00): everyone, except the keepers and customers of a shop while it is open (stalls till 20:00, the kirana till 21:00, the restaurant till 22:00) and a festival's crowd (till 22:00).
   - **Light rain:** the family at home and pupils; work goes on (hands, labourers, the founder at work, shopkeepers and their customers).
   - **Heavy rain, a storm, the heatwave's 12:00–15:00 and a frost morning (7:00–8:00):** everyone, machines parked. Labourers from outside (not townspeople, who go to their own houses) stand by the front of your home, up to 6 drawn, at fixed spots left of the hut's door.
   - **A festival in rain or worse:** the crowd goes home and comes back when it passes.
4. **The day's rhythm:** a family at home is out by its door every morning (7:00–10:00) and evening (16:00–19:00), and one hour in 3 by day, picked by a multiplicative hash of the house and the hour stamp (no RNG, no state), so a house isn't out at the same hours every day. One out-in-the-morning-or-evening hour in 3 a grown member walks to the nearest well (the old village's wells, or your farm well) in the morning or the nearest open shop (the village grocer, or your vegetable stall or kirana) in the evening, waits 3–5 s, and walks back. Nearest by squared tile distance, ties by tile id. No pot is carried (only existing frames).
5. **Animals:** at night (20:00–6:00), in heavy rain or a storm, and in the heatwave's midday, the herd goes into its shed: one animal lies in each of the shed's two open bays, sorted above the shed's picture; others are not drawn. Light rain and frost leave them out. A herd with no shed stays where it is.
6. **The way in:** a person going in walks to their door (their house's, the hut for the founder and hands, the shelter spot for labourers) and fades out over 0.3 s; coming out, they fade in at their door and walk to their work. A shopkeeper, pupil or customer caught by the weather fades where they stand. **Reduced motion:** they walk to the door and are gone at once, no fade.

## Consequences

- Tests: `MapViewTests.Indoors` (AC-15: 21:00 and 23:00, a storm and heavy rain, light rain, the one-in-3 share over 400 houses × 6 hours at 0.28–0.39, the heatwave, a frost morning, the errands' well and shop, the animals' bays, shops at 19:30 and 20:30), with `FestivalViewTests.Crowd_AtVenue` (the crowd at 21:00, gone at 23:00 and in rain). Two mutants were run: the animals ignoring a storm failed the test at once; the family ignoring light rain survived (the noon check only bit when that hour's pick fired), so a rain check at 8:00 and 17:00 was added and the mutant now fails. Five older view tests pinned clear weather (`ViewKit2.Clear`) because they had read the sim's weather at noon, and their night expectations follow the rule.
- Editor check by scripted touch on the playtest Village town (captures `docs/art/s36-291-*.png`): a storm (two outside labourers by the home, both animals in the bays), the heatwave at 13:33, the evening walk to the grocer, 19:37 (the stalls' keepers and customers out, the houses in), 21:38 (nobody, the herd in), a clear 7:39 (families by their doors), a frost morning at 7:41 and 8:41, light rain at 8:42 (family in, work on), and a storm with reduced motion (gone at once). With motion every person walked in and faded; coming out, each faded in at the door. No new console error.
- `RenderStats` read 1,343 draw calls on the playtest Village town by day, flagged +27% against US-290's 1,059, which was a different town (the Township from that story's check); this story only removes people from the map, never adds a picture.
- Noted, not this story's: after a dev jump the time card read "Cloudy until 11:00" at 13:35, and a stall with no arrivals still draws its 3 queue customers. Both predate US-291.
