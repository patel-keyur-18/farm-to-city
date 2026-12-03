# CLAUDE.md

## Project

Farm to City is an offline, single-player farming, township and city simulation for iOS and Android, built in Unity (C#).
- **The player** is an ageless founder who inherits 2 acres in a fictional, Indian-inspired river valley, and grows it through six eras (Homestead to City) by farming, hiring, borrowing, founding businesses and running the town.
- **The world** runs on a real-time clock like Hay Day's: work continues while the app is closed, up to 72 hours.
- **Every number** can be explained with a *Why?* breakdown, and the game teaches real business and finance concepts through play.
- **`docs/GDD.md`** is the master spec and the source of truth.
- **`docs/decisions/`** holds the ADRs, which record why the GDD says what it says.
- **Roles:** Claude writes all code and docs. The owner, Keyur, reviews specs and tests builds on devices. Keyur is a senior Java/Spring Boot developer who is new to Unity, so explain Unity concepts briefly and map them to backend equivalents.

## Session routine (ADR 0019): read this first

Every session starts with no memory. The repository is the only memory.

**At session start:**
1. Read this file.
2. Read `docs/planning/STATUS.md`: the current phase, sprint, next story, open questions and branch.
3. Read the current sprint file named in `STATUS.md` (`docs/planning/sprints.md`) and the feature file(s) for the next story (`docs/planning/features/`).
4. Read the spec(s) and ADR(s) those stories name.
5. Continue from "Next up" in `STATUS.md`. If anything in it is unclear or contradicts the repository, ask the owner before acting.

**At session end, or after each finished story:**
1. Tick the story and task checkboxes in the feature file. Update the sprint file.
2. Update `docs/planning/STATUS.md`: last done, next up, open questions, branch, anything half-done.
3. Commit and push.
4. At the end of a session or sprint, open a pull request to `main` and ask the owner to merge it. The next session clones `main`, so unmerged work is invisible to it.
5. **Every pull request gets labels and a milestone** (owner rule, 2026-10-17). Use only labels and milestones that already exist in the repository:
   - **Milestone:** the phase the sprint belongs to (`Phase 0 · Pre-production`, `Phase 1 · Homestead slice`, `Phase 2 · Hamlet & Village`, `Phase 3 · Township`, `Phase 3.5 · Ad hoc`, `Phase 4 · Town & City`, `Phase 5 · Launch`). The owner's ad hoc work between Phase 3 and Phase 4 is tracked under `Phase 3.5 · Ad hoc`.
   - **`type:` labels**, one for each kind of change in the pull request: `type:feature`, `type:spec`, `type:adr`, `type:bug`, `type:balance`.
   - **`area:` labels**, one for each area touched: `area:sim`, `area:content`, `area:tooling`, `area:ui`, `area:art`.
   - **`documentation`** when docs change.
   - Re-check the labels whenever later pushes change what the pull request contains.

## Workflow (spec-driven)

- **No game code until its feature spec is written and approved.** Specs follow `docs/specs/_TEMPLATE.md` and live in `docs/specs/NNN-name.md`.
- **Specs are written rolling-wave** (ADR 0019): all of a phase's specs are written and approved in that phase's first sprint, before its coding starts.
- **Specs fix formulas, bounds and placeholder values** (ADR 0027). The economy model tunes values in `content/`, and spec defaults are then updated without re-approval. A formula or rule change needs re-approval.
- **Every decision of lasting importance becomes an ADR** in `docs/decisions/NNNN-title.md` (context, options, decision, consequences). ADR numbers are never reused. To change a decision, write a new ADR that supersedes the old one.
- **When a spec or ADR changes the GDD,** update `docs/GDD.md` in the same commit.
- **Sprints (ADR 0025)** are 1 week long, with at most 2 specs to review and 1 device build per sprint. Hierarchy: Epic → Feature → User story → Tasks. Story points, MoSCoW priority, and the Definition of Ready and Definition of Done in ADR 0025.
- **Work on one branch per sprint** (`sprint/NN-short-name`), unless the session assigns a branch. Use small conventional commits (`docs:`, `feat:`, `test:`, `fix:`, `chore:`). One pull request per sprint, merged by the owner.
- **Stop for the owner's review at the end of each task.** For anything ambiguous, give a recommendation and ask. Push back when something doesn't make sense.
- **Independent sprint review (owner rule, 2026-11-18).** Once all of a sprint's stories are built and approved, and before the pull request, dispatch an independent agent (Opus 5.5, high effort) to review the whole sprint against its plan in `sprints.md`: nothing missed, nothing stale, nothing unachievable in the game, every story, task and acceptance criterion done with quality. Fix every finding (or flag it to the owner with evidence), rebuild, run every test project (Sim.Core.Tests, Sim.View.Tests, Game.Services.Tests), and say in the pull request what the review covered, found and fixed.
- **Every build handed to the owner comes with a test checklist** in `docs/test-checklists/`: what to try, what to expect, what to report.
- **Test in the Unity Editor before calling a story done** (owner rule, 2026-10-21). Any story that changes what the player sees or taps: recompile, play, drive it with **scripted touch** (`Game.Editor.TouchDriver`, never the mouse), capture the Game view, look at every capture, and fix what renders or responds wrongly before reporting. Dotnet tests alone are not enough. How to drive the Editor is in `docs/planning/STATUS.md` (Environment notes). **Then read the rendering statistics** (`Game.Editor.RenderStats`, US-101): at the most crowded view, `Record` a reading; growth over 10% against the last (`docs/planning/render-stats.json`) is reported with the story.
- **This file and `docs/` are the project's memory across sessions.** Keep them current.

## Engineering rules (non-negotiable)

- **`Sim.Core` is pure C#** with zero `UnityEngine` references. The compiler enforces this through the `.asmdef` setting `noEngineReferences: true` (ADR 0018).
- **Determinism:** the same seed plus the same timestamped commands always gives the same state.
  - Sim time is a `long` count of seconds, separate from wall-clock time.
  - A fixed processing order: time, then system order, then entity id.
  - No floats in sim state or rules. Use the `Fixed` fixed-point type for rates and factors.
  - Our own seeded RNG, never `System.Random`.
  - Never take an order from iterating a `Dictionary` or `HashSet`.
  - IL2CPP-safe code: no `dynamic`, no `Reflection.Emit`, no reflection-based serialisation.
- **State changes only through commands.** The simulation emits domain events. The UI only reads state.
- **Money** is `long` in 1/100 coin, never floats. **Quantities** are `long` in each good's smallest unit.
- **All balancing numbers live in data** (`content/*.json`), never hard-coded.
- **Every acceptance criterion in a spec maps to an automated test**, named in the spec.
- **The sim's language level is C# 9.0 at netstandard2.1**, matching Unity 6000.3.26f1 (ADR 0029). No file-scoped namespaces, global usings or record structs inside `sim/`.

## Repository layout

```
docs/GDD.md                 master game design spec (source of truth)
docs/specs/                 feature specs (NNN-name.md) and _TEMPLATE.md
docs/decisions/             ADRs (NNNN-title.md)
docs/test-checklists/       per-build device test checklists
docs/planning/              STATUS.md (session handoff), epics.md, features/, sprints.md
FarmToCity.sln              solution for the dotnet projects
Directory.Build.props       LangVersion 9.0, warnings as errors,
                            output to /artifacts
sim/                        Unity package com.farmtocity.sim (package.json)
                            + dotnet projects
  Sim.Core/                 pure C# simulation: .csproj (netstandard2.1)
                            + .asmdef (noEngineReferences)
  Sim.Content/              JSON loader + validation (definition classes
                            live in Sim.Core, ADR 0020)
tests/Sim.Core.Tests/       NUnit 4 tests (net10.0)
tests/Sim.View.Tests/       view-model tests (net10.0)
tests/Game.Services.Tests/  tests of the Unity-side SaveService, compiled from its source (ADR 0178)
tools/Tools.Balancer/       headless balancer on a fake clock (net10.0)
content/                    JSON definitions (balancing data)
unity/FarmToCity/           Unity project (Unity 6000.3.26f1, ADR 0029)
  Assets/Scenes/Bootstrap   the only scene; GameRoot builds everything else in C#
  Assets/Game/Presentation  Game.Presentation asmdef: composition root, UI (UI Toolkit)
  Assets/Game/Services      Game.Services asmdef: saves, platform ports, IEntitlementService
  Assets/Game/Editor        Game.Editor asmdef: copies content/*.json into the build
```

**Dependency direction:** Presentation and Services depend on Sim. The Sim never depends on Unity.

**Unity is code-first** (ADR 0017): one bootstrap scene, with everything else created by C# at runtime and UI in UI Toolkit (UXML and USS). Avoid hand-editing scene and prefab YAML.

## Build and test

The .NET 10 SDK (LTS) is required (ADR 0026). In cloud sessions the SessionStart hook (`.claude/settings.json` → `.claude/hooks/session-start.sh`) installs `dotnet-sdk-10.0` when it's missing and restores NuGet packages, so `dotnet test` works straight away. If the hook ever fails, install by hand with `apt-get install -y dotnet-sdk-10.0`.

```
dotnet build FarmToCity.sln
dotnet test
dotnet run --project tools/Tools.Balancer
```

Build output goes to `/artifacts/` (never committed). CI (GitHub Actions) runs `dotnet build` and `dotnet test` on every push. Unity builds are made by the owner on a MacBook Air M2 with Xcode 27.1, and tested on an iPhone 13 (ADR 0026).

## Key decisions (see `docs/decisions/` for full text)

| ADR | Decision |
| --- | --- |
| 0001 | Setting: Indian-inspired, fictional river valley. Seasons are Spring, Summer, Monsoon, Winter |
| 0002 | Real-time three clocks. Task clock in real time; 1 season = 4 real days; 1 year = 16 days; citizens age 1 life-year per season. No speed controls. 72 h away cap. A scheduler drives the sim |
| 0003 | The player is an ageless founder household (amended by 0010) |
| 0004 | The player never loses an election. The result sets the council mood |
| 0005 | Landscape only |
| 0006 | Free with one-time unlock (implementation deferred) |
| 0007 | Zero budget: CC0 art plus Blender sprites, personal builds only, no purchases (`IEntitlementService` is always unlocked) |
| 0008 | Rupee-scale "coins" (1/100 unit). Realism per season. Season contracts, costs paid upfront. Starting package (superseded by 0030) |
| 0009 | Moneylender and bank from day one. Bankruptcy is foreclosure, and the inherited plot is protected. The founder can do day labour |
| 0010 | The founder is the first worker: labour = Hours × Nutrition × (1 − Fatigue) × Health. Never an energy bar |
| 0011 | Literacy is separate from skilled graduates. The founder funds the first school. The first doctor is a migrant |
| 0012 | Price bounds come from regional trade. Inflation indexes the regional price |
| 0013 | Market clearing: demand curve, supply includes the trader, damped hourly adjustment, services are separate |
| 0014 | Yield formula adds Fertiliser and CropHealth, capped at 1.6× base |
| 0015 | Onboarding: a first session plus a guided first week |
| 0016 | Balance rule: archetype bots within 20% of each other; stress bots as exploit detectors |
| 0017 | Phase 1 runs from Homestead to the Hamlet unlock (hiring included). Code-first Unity. Dev time-travel panel |
| 0018 | `Sim.Core` is a netstandard2.1 library tested with `dotnet test` and consumed by Unity as a local package |
| 0019 | Rolling-wave specs (a phase's specs are written in its first sprint). The repository is the only memory: the session routine, `STATUS.md`, and a pull request merged to `main` after each session |
| 0020 | Definition classes live in `Sim.Core`. `Sim.Content` is only the JSON loader and validator |
| 0021 | Crop calendar follows Indian cropping seasons (radish all year). Fruit trees in yard and field-edge slots; apple on hills only, later |
| 0022 | Hiring from Homestead: day labourers from neighbouring villages, and a resident hand who needs a hut. Regulars can move in |
| 0023 | One town at a time (superseded by 0172 §5 and 0178: two towns). Save points are a crash-safety guard only, never an undo (stands) |
| 0024 | Phase 1 adds the hut store and spoilage, string tables and Indian number formatting, and an opt-in local play log |
| 0025 | Sprint mechanics: 1-week sprints, story points, MoSCoW, Definition of Ready and Done, a pull request per sprint |
| 0026 | Test device: iPhone 13 (half-frame-budget headroom). Mac: M2 Air with Xcode 27.1. Android untested for now. Latest LTS Unity, .NET 10 for tests and tools |
| 0027 | Audit corrections: specs 002 and 005 first, the ledger core in Sprint 1, Unity and a hello-iPhone build in Sprint 1, on-device determinism in the Phase 0 gate, the Hamlet-unlock feature, and later-phase coverage |
| 0028 | Hamlet at the end of the first week (Village 2–3 weeks, Township 4–6 weeks: superseded; the Village about 6 weeks since ADR 0110, the Township about 14 weeks since ADR 0120). Land priced at 8–15 seasons of an owner-operated acre's net income (ADR 0033). Bank loans can be secured by the land they buy. No leasing in Phase 1 |
| 0029 | Unity pinned to 6000.3.26f1 (6.3 LTS). Unity still compiles with `-langversion:9.0`, so the sim stays on C# 9. No upgrades mid-phase. `com.unity.pipeline` is an Editor-only dev tool |
| 0030 | Inherit 6 protected acres and the yard, 20,000 coins and a store of seed and grain. Hamlet gate: 6 acres harvested in a season at Care ≥ 0.9, a hand's house, a profitable season. 8 × 6 map. Unowned land keeps its fertility |
| 0031 | Phase 1 adds the kitchen garden, the mandi trip, buying inputs ahead (seasonal input prices; fertiliser price-controlled), minimum prices on offers, warm clothing and medicine |
| 0032 | The well waters 2 well acres (the rest rain-fed). The household eats from the store daily, credited as home use. Founder nutrition and day labour are time-weighted. P&L grouping; the Hamlet gate needs farm profit > 0. Inherited seed age 2.0 |
| 0033 | Land payback measured on an owner-operated acre (1,20,000 stays; hired acres net 2,000–5,000). Saplings priced with planting: banana 60, papaya 60, guava 180, mango 350 |
| 0034 | Sprint 3 review: mandi trip costs 0.5 h of labour; a glut drains hour by hour; every coin amount follows the price index (not loans or fertiliser); inputs in store are an asset (1200); ready crops and fruit spoil after 72 h; subsistence automatic only; Phase 0 gate checks and the spike defined |
| 0035 | Performance spike passed on the iPhone 13 (main thread p95 ≤ 7.6 ms, GPU ≤ 2.8 ms, about 60 fps, under 1% dropped frames); golden replays match on IL2CPP; the Phase 0 gate is passed |
| 0036 | Fonts may be SIL OFL (Noto Sans; Devanagari for Hindi dropped by 0194); the low-poly Kenney landscape style is the art base; the first notification ask comes in the first session after the long crop is sown. (0035 is reserved for the spike result) |
| 0037 | Mandi cart is a tractor-trolley (2,000 kg, 1,000 hire); shade per tree (mango, guava 0.08; banana, papaya 0.03; floor 0.80); first-season pacing accepted (the first loan before hiring) |
| 0038 | Credit loopholes closed: foreclosure also seizes stored produce, selling collateral repays the bank first, a 24-live-hour final notice for every default; moneylender 6% a season; minimum loans; first playable scope (minimal HUD and Store sheet, painted placeholder sprites, Baloo 2 headings, dev builds, Phase 0 spike deleted, Blender pipeline in Sprint 6) |
| 0039 | Sprint 5 review: hands' huts on the edge of an inherited acre (at most 2); regulars counted by time hired; back pay when renewing after a lapse; orders never undo the player's crop, one action per hand per hour; stars and words for skill; a People button and a people-only away card; four people stress bots; a Blender slice in Sprint 5, every sprite rendered by the end of Sprint 6; the hand's wage 30,000 a season (day 9,375) |
| 0040 | Device review: a 2-acre yard (tile 29) and the labour quarters (tile 37) for hands' huts (supersedes 0039 §2); an order starts at once (one action per hand per hour); people go round their fields, hoe, and go home when idle; yard props and fence |
| 0041 | Sprint 6 review: a save holds everything hashed (content by id, one write path); old saves refused and kept until the Sprint 9 playtest build, migrations after; notifications from a simulated absence, ranked, no daily cap, quiet hours, hands' work per 4 h; a gear and Settings sheet; import from a list; regulars always accept; every sprite, the ground, icons and walk cycles in Blender now |
| 0042 | Weather in 1-hour spells with per-weather persistence: calm weather lasts (sun 1–2 days), severe passes (heavy rain, storm 1–2 h); seasonal shares unchanged; the forecast as runs (Sprint 7, US-184) |
| 0043 | Sprint 7 review: run lengths per season (Monsoon sun 6 h breaks, dry-season rain 4–6 h); the forecast rolled per run; *Why?* in words on every number (a ? on rows, a coverage test); the Menu (gear gone, People shortcut, ! alerts); Money and loans, founder, good, Buy inputs, mandi panels; the full away card only when something happened; text size, reduced motion, sound, haptics; 7 Kenney CC0 sounds; 25 points |
| 0044 | Sprint 7 device review: a back button on sheets opened from another sheet; sounds only for town events (no tap or sheet sounds); a *Why?* opens only from its ?; text size 80/100/125%; loan payments priced at the press; net worth kept, with the land on its own row |
| 0045 | Sprint 8 review: a one-line nudge pill per first-session step, the tour during the garden wait; a long crop on any acre; `comeBack` asks (Yes / Not now, never at night), the card as fallback; AC-11 to AC-16; Phase 1 health checks (cautious saver, random, never stuck with credit refused, recovery after foreclosure, exact ledger, bounded prices) with thresholds measured then set realistically; Sprint 8's build feature-complete Development |
| 0046 | Sprint 8 device review: veils over the whole screen (past the safe area); the *While you were away* card only after 8 h away or at the cap (`awayCardMinHours`); the sale nudge only with something the trader would buy |
| 0047 | Sprint 9 review: the owner is the only playtester; play log adds `tz`, `fromNote` and first-session steps; migrations from the RC (`minSchema` frozen at 3, a fixture save per schema); a Development build for regression and frame time, a Release build for the playtest; the Phase 1 gate split (A: solo week; B: fresh players before Launch); Sprint 9 runs 2 weeks, 10 points |
| 0048 | Playtest findings: an every-season order sows the hand's best in-season pick (profit per season on the field's soil and moisture) when its crop is out of season, or always with "Let him choose"; a paid hand is seen tending every growing field; labourers are hired from a growing field until its harvest, which they bring in; save schema 4 |
| 0049 | Sprint 10 review: every order acts at once (`orderActionsPerHour` 6; Care limits what a hand manages); labourers hired from People till the crops growing now are in, harvesting ripe fields with no hand's order; crops drawn below people |
| 0050 | The hand sows the best crop he can pay for: his choice skips crops whose seed cash can't cover, and an order's own crop falls back to his best affordable pick; he waits only when nothing in season is affordable |
| 0051 | Compost +6 fertility a season (more than any crop takes) and the soil under a composted crop dries 20% more slowly; fertility shown to one decimal; the sow sheet shows the soil before and after each crop; chemical unchanged |
| 0052 | The map grows by era: 16 × 12 acres in Phase 2 with the 8 × 6 farm unchanged at columns 2–9, rows 3–8 (tile ids remapped by a save migration); about 60–80 acres buyable; natural terrain past the edge; the camera opens on the farm |
| 0053 | The village layout (north = river): the centre east of the farm, the commons north-west, neighbours for sale or not for sale yet; 27 road acres (district road, village lane, farm lane taking `s5`), never for sale |
| 0054 | The trader's 4 t truck from 6:00 to midnight (or till full); its price and per-crop limits set at 6:00; a total load; selling refused while away; the stall paused midnight to 6:00 |
| 0055 | Two supermarket orders at 6:00 (regional + 15–30%, by midnight, no penalty), fresh today only, the hand fills them first and counts their price; rice and potato in 15 h |
| 0056 | Buffalo and cows in a 4-animal shed: co-op milk by quality; green fodder cut and carried, straw stack, feed room; fed automatically, no deaths from hunger in Phase 2; dung to compost; lactation, vaccination, 1.5 h a day an animal |
| 0057 | Phase 2 specs (010–019) reviewed two per sprint, each a sprint before its code; the enhancements first (010 and 011 coded in Sprint 11 with a device build, 012 in Sprint 12) |
| 0058 | Sprint 11 balance: an order is 0.5–1 acre's sowing (orders 14.8% of sales); the 15-hour crops' selling gain accepted (season farm profit median 46k); the long crop is ≥ 12 h; the bots play after the first session; the truckAway page also opens on a Store visit with the truck away |
| 0059 | Sprint 11 device review (passed; frame time p95 5.37 ms): one row per supermarket order with a Delivered tag; the Store in sections with picture buttons; a hand's field order starts with the sow sheet (fertiliser choice and every figure) |
| 0060 | Spec 012 gaps: a game day is 22.8 real days for animals (182 L a buffalo); cattle from the Hamlet; berseem and sorghum cut daily, spare fodder sold standing, shortfall bought; straw stack, feed room, compost pit as places; co-op pays by fat at 6:00; automatic vaccination and vet; animals at cost, dairy loan at 0.75; nothing dies |
| 0061 | The village is the town: its places serve the player's citizens, its old families aren't counted ("Your people"); the centre redrawn on the same acres (a middle street, buildings from all sides facing their street, clusters, square, pond and temple); the dairy co-op gets a building |
| 0062 | A living valley: neighbours' acres vary by soil (scrub, fallow, mustard, sugarcane, groves), farmsteads only on not-for-sale acres and the edge; a hedge-and-wall boundary with a gate and corner stones round everything you own (no desaturation) |
| 0063 | Spec 014: your people live on your land (huts, family houses from the Hamlet at 60,000, rent 6,000); a life-year a season, only elders die, gently; Engel budgets; needs layers 40/30/20/10; families fill empty houses, a hand's family's house is part of his pay; outside work at the day-labour rate on half the days; a bounded family tree; the town's food adds to local demand; every path achievable |
| 0064 | The cattle acre: the founder inherits one barren acre beside the yard (tile 104, `home_d`), never farmed, sold or seized; the shed goes there from the Hamlet, drawn spread out like a village baada; map layouts never cramped, previewed to the owner first; save schema 8 |
| 0065 | The village's shops and public buildings stand where their fronts face the camera (main street: council hall, grocer, tea stall; side lane: dealer, chemist, dairy co-op; the temple faces the pond); the dairy co-op on acre 108 by the farm's lane |
| 0066 | Fodder stands never keep labourers hired (they're cut each morning with the animals' work; labourers come for a harvest); the People sheet in the Store's layout (picture buttons to hire, build a hut, send word; pictured rows; Hire and Send word sheets) |
| 0067 | Two family houses an acre (was 4: cramped on the map), sharing a wall at the back of the acre with open ground in front; townspeople, children and elders with walk cycles, card portraits, population and happiness icons |
| 0068 | Spec 016: each business keeps its own books (capital, drawings, equity in net worth; own wheat and milk at market price); the flour mill (Hamlet) grinds the area's grain (about 300 people, 4 a kg) and mills your wheat; the bakery and a dairy (paneer, curd, ghee) from the Village; a town hire or you run it; any owned acre; cash plus a guaranteed bank loan; research, plan, plan vs actual; overdraft, closing at 60% |
| 0069 | Spec 015: one hiring board (farm hand, miller, baker, dairyman; townspeople known, migrants as ranges); interview and a 300-coin reference check; offer at the asked wage, 10% less or 10% more; output = skill × motivation × (1 − fatigue), neutral by default; long days at 1.5×; a crafting skill; courses +10 for 6,000; four more traits; five HR events; employer reputation |
| 0070 | Marriage is patrilocal: a son's bride moves in (into a free family house if one stands empty), a daughter marries into her husband's village and is kept in the tree while a parent lives |
| 0071 | The home loan: the bank counts family houses at 0.75 of their book value; measured, the competent bot has 5 households by day 16 on it (the saver day 33); spec 018 sets the Village from these; town happiness 65–85 until businesses; the random bot isn't measured for the town |
| 0072 | The flour mill's targets kept realistic: a hired miller leaves 0–8,000 a season (more with more of your own wheat); run by you 25,000–35,000, payback 3–6 seasons; the plan shows both |
| 0073 | The mill's catchment 350 people plus your town (from US-117's bots: at 260 a hired mill lost money and running it yourself paid less than day labour): hired 5,000–10,000 a season, run by you 30,000–40,000, payback 3–4; the plan values your hours (supersedes 0072's ranges) |
| 0074 | Spec 017: a vegetable stall, a tea stall and a sweet shop from the Village, on a rented square pitch (3,000 a season) or your own acre; customers share demand by an additive score (price, quality, stars, distance, wait); stars 0–5 moving a tenth a day; the village's grocer and tea stall never close; newcomers on a gap or rich prices; the mill chooses against the chakki the same way |
| 0075 | Spec 013: the irrigation ladder (buckets, a pump on the well for 4 acres, canal channels dry in Summer, drip half subsidised on 2 acres, a borewell for 4 more, ADR 0086); an ox plough with bullocks in the shed (Hamlet) and a tractor (Village) to buy, lease or hire, a harvester hired by the acre; breakdowns 0.5% or 4% a day; whole-acre orchards at real densities with half-yield intercrops; a dry-goods granary (10 t, a fifth of the spoilage) |
| 0076 | Sprint 15 plan: 2 weeks (36 points + Next era); save schema 11 in Sprint 15 (workers, posts, reputation, crafting skill, the bakery's and dairy's settings), 12 in Sprint 16 (shops, farm); a developer-panel Next era (Development builds only); Sprint 16 re-pointed to 37 |
| 0077 | Spec 018: the Village gate is 5 households, a business with 2 profitable seasons and the school (no market stall); the school on its plot from the Hamlet (1,05,000; the district pays the teacher, 2,000 upkeep); adult classes 3,000 (14+); literate adults earn 10% more outside; ~24 Codex cards by toast; three village advisors, capped; the treasury with the Township; Phase 2 gate: the Village in 2–3 weeks |
| 0078 | Spec 019: your season report as three statements like the mill's Books, each line beside the same season last year; the hub inside Money and loans redesigned in the Store/People layout (trend, pie, debt to assets, emergency fund, passive income); a co-op savings deposit at 1.5% a season, never collateral; five milestones, no rewards; Your year after Winter; Your people on the report |
| 0079 | The bakery: the shops buy 0.01 kg of pav a person a day (about a pav every 3 days); the starting mix and the plan add the trader's rusk; the plan prices atta as it would really cost; targets hired 15,000–25,000 a season (payback 5–8), run by you 45,000–60,000 |
| 0080 | The dairy: neighbours' milk on by default (co-op price + 2); paneer 380 and the trader takes 60 kg a day; the starting mix leaves out what loses (ghee from whole milk); a day's inputs as working capital; targets hired 10,000–20,000 a season, run by you 35,000–50,000 |
| 0081 | US-112 review: a contract renews at its current wage and a worker whose skill has grown asks for a raise (US-114); every citizen's farming skill drawn at birth; the hiring board's build notes accepted |
| 0082 | Sprint 15 balance: a worker refused a raise and still underpaid leaves at the next close (any skill); sick leave and a course a day; bots answer HR as a fair employer; the bakery holds ADR 0079's targets; the dairy's hired payback 5–10 and founder-run foreclosures ≤ 10 of 16 |
| 0083 | Owner requests in Sprint 15: a tenant hired as a hand from their card (no post fee), the house part of his pay from his first renewal and once a house, never unpaid; your labourers drawn as themselves and named, everyone on the fields 7:00–19:00; Money and loans opens on *Your season* (earned, spent, profit, why cash moved, next season due; a sales record, save schema 12, later schemas +1; spec 019 amended); the weather on the map, previewed first, rain and thunder sound, no flashing, reduced motion still, a look-only dev picker |
| 0084 | The crop ladder (Sprint 15b, before Sprint 16): methi, amaranth, okra, green peas, maize and mustard, so every season has a crop for about 1, 2, 4, 6–8 and 15 hours; no formula changes; save schema 13 (later schemas +1); four supermarket orders a day; the sow sheet shows this season's crops only, in order, with a ready time and an hourly figure; a crop calendar on its own sheet; the time card says "3 days left" |
| 0085 | Dry soil dries slower: below moisture 50 drying is × m ÷ 50 (sun 0.9, heatwave 1.6 an hour), so rain-fed acres don't sit at 0 through a dry Spring or Summer; rain unchanged (stronger rain would waterlog the Monsoon); no save change |
| 0086 | The borewell (Village, 30,000): on any acre you own, it waters 4 acres you choose like the well's pump (moisture 40 all year, no buckets, can feed drip), power 250 a season an acre (amends 0075's 6 acres) |
| 0087 | Sprint 16 plan check: seed potato out of the granary; the minor canal between rows 4 and 5; one pumped source an acre; no maize at the stall; the granary is your own godown in the mandi town (off the map, 45,000), or rent warehouse space (0.30 a kg a season), and let an empty godown to a trader (80% chance, 2,400 a season, passive income); US-127 8 and US-130 6 points (sprint 43) |
| 0088 | US-128 review: acres stay (a tile is an acre, drawn 5–7× life); machines drawn at 70% and at work by day, the tractor parked on lane acre 167 at night, no cart drawn; a second cattle shed on any field you own (US-234) where the bullocks live, its stores added to the farm's; US-122 to Sprint 17 (Sprint 16 stays 43) |
| 0089 | Equipment as built: the combine harvester to Phase 3 (a harvest is a free tap); a crop keeps the Tools of the machine it was sown with; machines take your fields best first; diesel upfront at the close (unpaid, idle); leases run until given back; one of each kind; bullocks only with the plough; machines at book in 1610 and net worth, the bank at 0.70 |
| 0090 | Orchards as built: from the Hamlet; a bearing orchard shades each field beside it as one edge tree; short crops only between young rows (half yield and labour), none once bearing; a batch picked in parts (what the store and trader take today) or sold on the trees to a fruit contractor at 70% of the trader's price; one entity an acre, sold with its land at book; save schema 14 |
| 0091 | Shops as built: the tea stall takes your herd's milk first (co-op price), then neighbours' at +2; the vegetable stall sells your pav, paneer and curd as the village shops' buying, shared with the grocer; the mill's distance from the middle of your houses (the chakki 1.5 km from there), a smooth share above its fee, its catchment 375 people (was 350); pitches in `shops.json`, rent upfront; leftovers stay on the stall; four price presets; the plan reckons on a pitch |
| 0092 | Stars and quality as built: good quality at the vegetable stall and sweet shop keeps nothing overnight (leftovers cleared at 6:00), good sweets +8%, good chai 0.08 L a cup (full-cream); the mill earns stars too; a day shut is forgiven once, then scores as serving nobody; the day scored at midnight, stars a tenth of the way |
| 0093 | Sprint 16 balance: chai 12 coins, good chai's surcharge dropped (good at 10% above the reference: tea 5,000–12,000 a season hired); sweets 300 and 360 a kg; the vegetable stall buys at the mandi what your store lacks, markup 1.15; a shop on your acre gets about 5–10% of the village, shown on the place sheet; `GateTests.Shops`; the canal +3–8% an acre (rain keeps loam wet outside Summer); drip no power of its own, fertigation +15%, payback about 12 seasons; the granary pays on rice, maize and mustard (wheat is dearest at its Winter harvest) |
| 0094 | Frame time: the GPU gets its own line, p95 ≤ 11 ms (two-thirds of the frame; it runs alongside the CPU); the main thread keeps 8.3 ms; about 60 fps and under 1% over 25 ms unchanged; both p95s written down at every device check (Sprint 16: main 4.93, GPU 9.21) |
| 0095 | Sprint 17 plan check: a newcomer opens when your shop prices above the reference (50%), on a free pitch or as a cart on the lane by the square; the grocer and tea stall cut 5% of the reference when they lose a third of their share (floor 0.85) and go back; the adult class enrols up to 15 (working-age first), literate 96 h after it starts; the school, its upkeep and classes are Gifts to the village outside farm profit; Codex bursts in one toast, no back-fill; twelve advisor notes; the Village gate also checked when a household forms; Sprint 17 2 weeks, 36 points, save schema 15 |
| 0096 | Rivals as built: a newcomer keeps the village's hours, comes once its kind is open, its cart on the lane's verge by the tea stall; the grocer's and tea stall's prices in hundredths; a pitch's rent past the overdraft goes unpaid that season; the bots put out what sells; the tea stall's target measured at the usual price, standard (7,335 hired) |
| 0097 | The Village unlock as built: every household on your land; the business with the most profitable seasons (closed ones keep theirs; schema 14 from its kept reports); checked also when a hand, a family or a married son moves in; the co-op bank's cap follows the era; the progress sheet lists what each era opens from content; the Village at 4–5 weeks using credit, about 8 saving (homes first; every order reachable, never stuck) |
| 0098 | The Codex as built: 25 cards in `codex.json`, each moment exact (events after the result, or a refusal for money) with the player's numbers kept; the toast 6 s, never stays, waits for sheets and letters; a card opens in the *Why?* frame; a green book and a land deed for icons |
| 0099 | The advisors as built: twelve notes in `advisors.json` (priority order), each condition exact (the soil and dry field from the land at each close, tired at fatigue above 0.30); the report's line picked at the close, one line a sheet, a topic once in 24 h, never in the first session; kept in `GuidanceState` (schema 15); they never act |
| 0100 | Sprint 17 balance: literacy at the Village about 45% (the 50–70% target counted adults only; the village never had a school), content unchanged; the Village's pace, the shops' targets, Codex cards (median 15) and happiness (about 73) hold; good chai's *Why?* names the newcomer risk |
| 0101 | Sprint 18 plan check: everything the close takes shown (businesses' own beside); the savings deposit warned a day ahead and used only with consent, never collateral; cash flow by the other side of each entry, every row itemised, `retainSeasons` 8; one season page, three tabs; the hub's floors and the trend in today's coins; milestones dated from past reports; confirm cards as Hay Day's (tap to spend, hold to sell or end); Your land in the Menu; the Phase 2 playtest from a day-14 Hamlet town, the gate split A and B; Sprint 18 2 weeks, 36 points; Sprint 19 the playtest |
| 0102 | Sprint 18 balance: debt to assets at the Village 6–8% (target restated 2–20%), the deposit is no money loop, every bot's books sorted, a Village save 136 KB; passive income covers living on day 20–40 (kept; the rent's 10% a season yield goes to the Phase 3 balance) |
| 0103 | The godown's sheet says goods come in by themselves (a harvest counts; each good "here · in the hut"; potatoes stay home), the rented space has a status line, **Stop renting** and **Keep renting**, and a change that costs nothing asks nothing |
| 0104 | The Store shows "Mandi trip pays you about X at hh:mm" under the supermarket's line while a cart is away; Your land → For sale lists only land that is for sale (not-yet-adjacent marked) |
| 0105 | A ready field crop can be harvested in parts (the Harvest button and Collect all take what fits, the rest stands ready; `Crop.TakenGrams`, save schema 17); the Store lists what the trader still takes today of each crop sown this season |
| 0106 | Phase 2 is closed (owner, 2026-11-13): A1 and CI passed, the phone checks done; A2–A5 continue in parallel as the owner's play (findings ad hoc); the frame-time p95s and golden replays on the phone are deferred; part B open |
| 0107 | Phase 3 plan check: nine specs (021–029) in Sprints 20–26 and a 4-week playtest in Sprint 27; the Township gate (20 of your households, the clinic built like the school with a district-paid doctor and your allowance, a paved link road on your petition and share, 3 businesses each with a profitable season, literacy 60%) at 9–11 weeks with credit; the old village joins as a cohort and the map grows a ring at the unlock; the treasury lives on grants first, never pays you, never below zero; kutcha houses (rent by kind, location and yearly leases with capped rises) and pucca from the Township; rented cold-store space; hands take part-harvests; F12.7 (kiln, tuition, tempo, restaurant); the gate in parts A and B with Phase 3's exploit checks; never defer to the device what the Editor can check; every story's scope written out (§13); a mandi trip with several crops in Sprint 20 (§14); nothing Phase 3 needs left to Phase 4, every earlier spec's Phase 3 promise a story (§15); 243 points |
| 0108 | The treasury: its own ledger and statements; a start-up grant and 100 + 50 a resident (the tied part needs the clinic staffed); six departments paid in order in two passes, so a budget is a priority list; each service's condition decays halfway toward its funding; gifts are one way and nothing ever flows to you; works that raise your land are shown, not blocked; previewed as an exact artifact before UI code |
| 0109 | Taxes and policies: the owner pays a house tax (1.6% a year, 0–2.4%), never over 15% of the rent; 10% business tax on profit, the village's shops on a reference profit, unpaid carried; rates from the next season; five policies with winners and losers (meals, subsidy, grant, minimum wage, rent control; night market Could), 3 slots, a season's wait after repeal; a town left alone always works |
| 0110 | Rent as built: a kutcha house lets at 2,500 × the place (district road 1.20, lane 1.00, inner 0.85) × prices in a 4-season lease; a raise never exceeds what 30% of the family's income allows, so a raise never pushes a family out; a card in the lease's last season (default: the market rise); settled families are patient before leaving unhappy; save schema 18; the Village at about 6 weeks with credit (day 28–45), about 10 saving |
| 0111 | Hands and labourers take part-harvests: every hand's field order takes what fits each hour (one action a part), nothing sold to the trader unless the sell rule says; paid labourers stay and work their paid time when nothing fits (no early leave, no refund); an alert and the away card say what still stands; no save change |
| 0112 | The archetype bots (agri-hub, merchant, education) and ADR 0016's 20% rule measured on 200 seeds at year 8: best/worst net worth 1.13, happiness 1.07; every archetype plants the mango orchard (the best 30,000-coin use, +24%), the stress bots do not; `ArchetypeTests` |
| 0113 | Orders go to the hand you pick (a *Give an order* list on the hand's sheet, "who looks after it?" from a field when there are two or more hands); a hand's skill shown with its growth, the citizen card reads the hand's skill; Care said to be one pool, one *Why?* row for each hand |
| 0114 | The treasury as built (US-138): the Township reached by the developer panel only until spec 023 builds its gate, seven departments from the first schema 19, a pitch rent counted in the season it pays for, the first statement holds the start-up grant |
| 0115 | The budget cycle as built (US-139): the proposal is last year's actuals at today's prices, a window lasts until accepted or the next close, a card only for the first window then the bell, five variance sentences, a day's warning on the grants, the town planner as a fourth advisor |
| 0116 | The Township's spec (spec 023): the district builds the clinic for a 48,000 share, the doctor's quarters (90,000) are a rented asset and no allowance from you, a 25,000 road share, one coverage rule (reach, capacity, staff), appointments for public posts, an aggregate old village, break-even within two years |
| 0117 | Taxes as built (US-140): a rate in whole units and pending until the close, the bill follows the office and the treasury is paid what is paid, unpaid tax carried, the village's shops on a reference profit, the guard checked at load, a three-state close status |
| 0118 | Policies as built (US-141): a policy is a line in a department paid in full or paused, the lag counts from its first payment, the subsidy 125 an acre, the grant a seeded roll, the minimum wage one floor in four places, the night market left for spec 023 |
| 0119 | Spec 024 (approved by the owner, 2026-11-17): one land value from what is near an acre, builders buy one acre a season, quick or slow sale, leasing out 2.5% a season, pucca at land value 1.15 and a 30% burden, five overlays |
| 0120 | The Township as built: the gate asks 15 households (competent median day 101, saver 134), clerk 20,000, doctor 20,000 and clinic upkeep 1,500 so a Township left alone levels, safety a fourth part of security only once a watchman's post stands, wages the old village's income |
| 0121 | Land value as built (US-143): from the Township, per acre, read at the close; road, school, clinic, square, water, jobs and size (no smoke or crime yet); price, rent's place and the house tax follow it; a slow sale by `ListParcel`/`CancelSale` that locks the acre; its *Why?* in words |
| 0122 | Zoning and builders as built (US-142): zoning per parcel, residential only (commercial and pucca cut), builders buy one parcel a season when 2 families an acre were turned away, build 2 homes an acre that are not yours (no rent, no tax, not your households), permit fee 2% to the treasury |
| 0123 | Leasing land out as built (US-261): per parcel, rent 2.5% of its land value upfront at the close into its own account, the acre locked while leased, ends at a close, the soil stays as it was |
| 0124 | Sprint 22 balance and the independent review (Opus 5.5): pace day 101 / 135, a town left alone +59,000 in its second year, archetypes 1.13, policies affordable, leasing below hiring; twelve review findings fixed; flagged: land payback 6.0 seasons (target 8–15), builders carry a zero-tax town and take the serviced neighbour acres |
| 0125 | Spec 025: only the treasury commissions a utility (a one-tap top-up, an upkeep-aware budget guard); bricks, cement and timber from the Township only; the map 24 × 18 from schema 21, the ring locked until the Township, tile ids unchanged and the zoom-out capped; fuel 8,000 and one water reach (the tower's 400 m); the kiln on any owned acre; hills drawn and locked, apples in Sprint 24; calves, silage, your tractor and solar moved in from Sprint 24, the tube well dropped |
| 0126 | Sprint 23 plan: 49 points (core 42, stretch US-255 to US-257); builders leave the acres beside your land (amended by 0128); land payback read at the land value paid; the land stress bots made to act; specs 026 and 027 written in the sprint |
| 0127 | Spec 026 (town life): four festivals one a season with the venue and payer chosen, petitions (nine topics, promise or decline), approval (from 50, moves migration only), five reputation scores, crime and inequality |
| 0128 | Builders take the acres beside yours last, only when no other serviced acre is left (skipping them left a left-alone town with no growth) |
| 0129 | The brick kiln as built: one kiln hand, fuel a cost in the brick, bricks to your builds at cost then to the trader at his price less a tenth, nothing fired in the Monsoon, its smoke in the coverage overlay |
| 0130 | Utilities as built: five works (tower, drains, collection post, generator, grid) through `CommissionWorks`, one Utilities department; going without costs health, land value and Belonging |
| 0131 | Pucca upgrades as built: a build with materials and masons, the rent follows at the renewal, builders upgrade one home a close; the hut to kutcha upgrade is cut |
| 0132 | The 72 h catch-up guards fail for a reason, not the machine: four hot paths fixed (the quadratic forecast diff, allocating Fixed division, repeated Pow, per-good loops), results bit-identical |
| 0133 | Overlays as built: one hue in five steps, a tap card beside the acre, smoke hatched red, drawn as one mesh |
| 0134 | The cold store as built: space rented by the tonne like the warehouse's, potato at a tenth and fruit at a quarter of their spoilage, an honest "is it worth it?" |
| 0135 | Raising calves as built: heifer calves kept by a switch, grown on a share of the ration, carried at their worth as herd growth (not cash) |
| 0136 | Silage and a chaff cutter as built: a pit that keeps the spare cut at 15% loss, a cutter that saves a fifth of the roughage; the third shed moved to Phase 4 |
| 0137 | Your tractor for neighbours as built: 8 acres a morning at 80% of the day's hire, diesel and wear yours, farm income and never passive |
| 0138 | Solar panels as built: a 60,000 panel for each pumped source taking 80% off its power, payback 75 seasons against a pump that lasts 40, kept for the balance pass |
| 0139 | A pass that throws never loses the pass after it (a device crash: the forecast ran past the weather buffer); a town saved without a pass is mended on load |
| 0140 | The mill buys market wheat only while its unsold atta and bran stay under 2 days of what the trader takes (400 kg and 100 kg a day); purchases sized to the cent (the first exception behind 0139) |
| 0141 | Spec 027: events start at the Township, one roll a day, at most 2 waiting with free defaults, nothing major rolls while away, four mercy rules, 19 events; fire and an epidemic warned 48 h ahead; crop (0.80 threshold, 1.30 loading), property and business insurance (0.2% of book value, 90% and 80%); forward contracts 3% below the expected price |
| 0142 | Sprint 23 balance and the independent review: pace 101.5 and 135.6 held, archetypes 1.107, twelve findings fixed or flagged (the kiln's cap and era, a per-system guard, the zero-tax happiness) |
| 0143 | The four flagged items of Sprint 23's review: one brick limit for the town and a smoke health cap (0.08), the kiln a Village business (spec and GDD corrected), a guard around each system in the app (`Simulation.SystemFailed`), zero tax restated (happiness lower, services under 30%) |
| 0144 | Sprint 24 plan check: 35 points (US-264 added: the mill's atta at the local market, the code changes to spec 016), no "Pay me every day", US-247 belongs to spec 028, Previews 12–15, US-147's apple figures redone through four gaps before code |
| 0145 | US-151 as built: the town read at each close from the Township (five reputation scores, crime, inequality as income a person among earning households), what it does (the pull, the grants' bonus, Safety, land value, happiness), `crimeBase` 20, nothing applies until the first reading |
| 0146 | US-150 as built: eight topics read at each close from the households' own needs, 3 families or a fifth, done/kept/broken judged at the close, approval moves (happiness − 65) ÷ 5 at most 4 a close, ignored −2 (tuned from the bots) and only draws or turns away families |
| 0147 | US-149 as built: a festival is a day of the clock (lift 8 or 3 points, shops +30% and +10%), one a season, the treasury pays into a new Festivals account or you gift, the budget guard informs and doesn't block, planned on its own sheet from the hall's or the square's, a banner on the day; nobody works that day (only the stalls stay open) and everyone is drawn at the venue |
| 0148 | US-154 as built: one roll at 6:00, at most two cards with a named free default (24 h minor, 48 h major), away rules and four mercy rules, 18 events from a closed list of effects, a fire and an epidemic warned 48 h ahead that slide while you are away, three new accounts, amber cards, the Events sheet and a fire drawn on the map |
| 0149 | US-155 as built: crop insurance fixed at each sowing (luck covered, neglect not), property and business policies bought at the close, claims paid when the repair is paid, business buildings can now burn (a US-154 gap), four new accounts, switches on the Money page |
| 0150 | US-156 forward contracts as built: offers at the close for your two biggest staples (40% of last season's harvest, 3% under the expected price), the limit counted per delivery season, delivery by the selling you already do, a shortfall at the average price carried when unpaid (not a liability), the Store's trader section |
| 0151 | US-264 the mill's atta at the village as built: offered after the bakery and the trader, never below the truck's price, only what the village can take (a thin outlet), the mill's targets unchanged |
| 0152 | US-147 hills and apples as built: the hills open with the Township and the ring, apple orchards on hill land only (100 trees an acre, 3,000 kg in the Monsoon, 4% a day spoilage, a quarter of it in the cold store), hill acres are fields for farming and orchards only |
| 0153 | Spec 028 (business growth): invoices between businesses with half-season and season terms and a stop rule, managers (4,000 + 10% of profit, three styles), valuation 3–6× profit, selling and branches, investors, partners and buy-outs, a tuition centre, a tempo and a restaurant, benefits and night shifts, supervisors, associations, conflicts and accidents, your kirana, marketing and khata; schema 23 in Sprint 25 and 24 in Sprint 26 |
| 0154 | Sprint 24 balance and the independent review: events and disasters roll at the first live hour from 6:00 and on return from away, insurance repriced to the measured claims (about 0.1–0.3% of a crop's value), saves name events by id, a land auction's bid charged once, a left-alone town's reputation 65–80 |
| 0155 | Sprint 25 plan check: business growth in eight stories (39 points), save schema 23, ten gaps closed one per message before their code, Previews 16 to 18 before any UI code |
| 0156 | US-123 invoices as built: terms (cash, half a season, a season) between your businesses and on the village shops' morning collection, a stop rule, an Orders tab, a cash-flow bridge for why profit and cash differ |
| 0157 | US-124 managers as built: a worker record that runs the business, three styles that set what a kind has, a half-made mis-set day by stars, a tenth of the profit, a close report (amended by 0164: he works it himself) |
| 0158 | US-125 sell or expand as built: a worth from the books (3 to 6 times profit, never under what it holds), a listing that completes in 3 to 6 days or a rushed sale at 85%, tax on the gain, a branch as a second of a kind |
| 0159 | US-247 investors, partners and buy-outs as built: offers raised at the close outside the card limit, a share as a liability on the books, a sale settles outside owners first |
| 0160 | US-258 benefits and night shifts as built: four benefits paid upfront with the wage, loyalty by benefit, a night shift as a second worker on the grid offered after "behind on the plan" days |
| 0161 | US-244 the tuition centre as built: pupils from your households and the old village, fees by the day, stars that set take-up, skill gained by your children |
| 0162 | US-245 the tempo as built: a vehicle of legs rescaled to a four-day season, the cheapest ride chosen, idle legs let out to neighbours at midnight |
| 0163 | US-246 the restaurant as built: a shop of the kind meals that cooks to order, diners from the households' leisure, the town dhaba as rival, a switch for each dish, a crew wage |
| 0164 | Sprint 25 balance and the independent review: a buy-back never under what the investor put in, a manager who works the business himself (60% of a worker's wage and a tenth of the profit), a business with no closed season worth its book only, drawings stop at the cash beyond the investors' money, the new businesses' targets measured, nine review findings fixed |
| 0165 | Spec 029 (Chronicle, Almanac, citizen stories): compact chronicle entries with text made at view, 22 kinds with firsts once, record harvests, the Almanac, a story spotlight and four arcs over real events, save schema 24 in Sprint 26 |
| 0166 | Sprint 26 plan check: fourteen gaps closed one per message before their code, Previews 19 to 21, schema 24 shipped once with fixtures |
| 0167 | Sprint 26 as built: the Chronicle (22 kinds, 400 kept), the Almanac in first-year coins, four citizen arcs, the kirana with marketing and khata (Bad debt, settled at a close or sale), the supervisor with three timed cards that default after 24 h |
| 0168 | Sprint 26 balance and the review: five new exploit tests at 200 seeds and no loop, the stall story starts at the Township and waits for your shop's first profit, the supervisor 15,000 and +1.2% a star, eighteen review findings fixed or flagged |
| 0169 | US-249 the Phase 3 playtest town: the Village bot to the close after the Village unlock (`playtest-save … village`), shown to the owner before the Release build |
| 0170 | The game's time of day matches the device's: at a load or import the sim moves forward when behind (an away advance) and waits when ahead, nothing lost; the playtest tool matches the machine; the build starts from a delayed call |
| 0171 | Phase 3 is closed (owner, 2026-11-24): A1 and A7 passed, A2–A5 run in parallel as the owner's play (findings ad hoc in `docs/playtest/phase-3-findings.md`), the frame-time p95s and the phone's golden replays deferred, part B before Launch |
| 0172 | The ad hoc phase before Phase 4 (Phase 3.5): UI fixes, one business run by you, a Businesses hub, supply caps (Automatic or Manual) and a hand growing for the vegetable stall (spec 030, Sprint 28); two towns from Settings, superseding ADR 0023's one town (spec 031, Sprint 29); a graphics redesign from three samples (spec 032); in-game time travel dropped for now; save schema 25 |
| 0173 | US-266 as built: one business run by you (`AlreadyRunOne`), a card at load for an older town that runs several (time waits for the answer), no save change |
| 0174 | US-267 as built: the Businesses hub (totals, a row each with profit, cash, stars and *Needs you*, Take out back to the hub, *See*), the HUD's fourth round button with a badge, no sim or save change |
| 0175 | US-268 as built: today's supply counted at every path (from you, bought; 6:00 to 6:00), Automatic untouched, Manual caps per good (none, quarter, half, all, fixed kg; the restaurant fixed kg only), a Supply tab, save schema 25 hashed only once used |
| 0176 | US-269 as built: a hand grows for your vegetable stall (one crop-list row for each open stall, Keep in store only, the stall's preorder steers the pick, gone stall = Let him choose), no new save tag, `ForBusiness` hashed once used |
| 0177 | Sprint 28 independent review (Opus 5.5): no blocker; a stall order waits when the stall needs nothing more (owner's choice), the supply *Why?* prices and the profit rows corrected, the coverage test widened, docs and spec brought in line; two items flagged |
| 0178 | US-270 two towns as built: two slots (`Saves/`, `Saves/town2/`), Your towns in Settings, the switch loads the target first and an unreadable one leaves the open town as it is, the town's name on the time card, a summary beside each save |
| 0179 | US-272 notifications from both towns as built: the leaving town's plan kept in `notes.json`, merged by importance then time, past-due urgent and needs-you notes sent once, town names in titles, a tap opens its town, a switch drops the old town's cards |
| 0180 | US-271 the graphics direction: a realistic valley (Option B: baked shadows on buildings only, kept short, as their own sprites), default zoom 3 acres across, people 6 heads tall, a device check first, the UI restyled after the map in spec 033; spec 032 plans 55 points over Sprints 30 to 33 |
| 0181 | Sprint 29 independent review (Opus 5.5): no blocker; a delivered note is never sent twice, the town's name on every rebuilt time card, the switch changes slot, log and sim together, spec 032's shadow frame and test places corrected, the triangle growth found to be the Editor town's state not code |
| 0182 | US-283 the device check as built: stand-ins per category (Development-only *Art check*, off by default), the real shadow mechanism (day light × weather `shadow`, shadows as their own sprites, `ShadowLayer`), a 271 MB ASTC ballast, ASTC 4×4 on iOS, 8× sprites with a per-sprite `ppu`, camera 3 acres across (closest 2), AC-1 amended (anchor 0.01 units, frame 5%, people 15%); shadows cost +9.6% draw calls (removed, ADR 0183) |
| 0183 | The device check read (GPU p95 7.94 ms, main 4.43 ms, 59.3 fps, 2.03% of frames over 25 ms): the owner drops baked shadows altogether (Option A; contact ovals stay), two houses on one acre get a gap (plots ±0.24), the redesign goes on |
| 0184 | US-273 the ground, terrain, boundaries, sky and river banks as built: seamless procedural ground in 3 variants an acre picks by hash, the river as 12 frames at 10 fps (reduced motion holds frame 0), hills at 8× (4,096), tiles imported as sprites with a coarse mesh (8 triangles, not 190), render bugs fixed (coplanar black, deep furrows, corner stone size); about 153 MB of sprites on the phone, 299 MB projected at the end |
| 0185 | US-274 the crops and kitchen garden as built: a full dense canopy (about 3× the plants), folded leaf blades with colour gains for AgX, new rice, potato and radish plants, still paddy water, the plank beds with 5 × 5 plants, dense wheat; every frame within AC-1; about 193 MB of sprites; a fodder field drawn half cut from the morning's cut till noon (the owner, at review); flagged: triangles +24–40% with draw calls flat |
| 0186 | US-275 trees and orchards as built: leaf-by-leaf crowns, fruit in bunches (about half the toon art's length, 2.5–4× life size beside the tree), no shade, repeated trees drawn 92–108% by place, 25 pictures within AC-1, draw calls flat and triangles +5–14%, about 200 MB of sprites; the temple's peepal, missed in the plan check, added after its own approval |
| 0187 | Sprint 30 independent review (Opus 5.5): no blocker; 8 important and 9 minor findings, docs and weak tests fixed, the old renderer guarded; three questions with the owner (a played town reopens at its saved zoom, not 3 acres across; the sky haze is never seen; hands walk in the old art until US-276) |
| 0188 | US-276 people and portraits as built: one rebuilt body for 11 kinds (no ball joints, cloth that wraps and folds), 124 map pictures at 8× and 15 portraits (two new labourer ones), the UI shows portraits wherever it names a person (`PersonPictures`), the People button's word reads clearly, the story toast shows the scroll when its person is gone, about 209 MB of sprites |
| 0189 | US-277 animals, vehicles and machines as built: 20 realistic pictures (cattle as one fused coat, machines on treaded tyres); somebody works the plough (a ploughman drawn behind it at people's size) and the tractor (a driver in its picture; the tractor is now open), as art only; hiring or assigning them is backlog until all the art is done; about 212 MB of sprites |
| 0190 | Sprint 31 independent review (Opus 5.5): no blocker; the Owners sheet shows portraits, no machine is drawn at work on a festival's day, a tap anywhere on the ploughman opens his field, weak tests and stale docs fixed |
| 0191 | US-278 your farm as built: 39 realistic pictures and a flowing canal (12 frames; channels, the dry canal and the pours stay still), the 13 never drawn deleted, solar panels on roofs (a panel's tap opens what it lies on), the charpai and haystack redrawn and clear of the houses, the founder's house upgrades to the backlog, about 224 MB of sprites |
| 0192 | US-279 your businesses and stalls as built: 57 realistic pictures and 2 smoke pictures, the 42 never drawn deleted, smoke only while a chimney works, nothing being built looks finished, a tap on a pitch's picture opens the square, about 236 MB of sprites |
| 0193 | US-280 the village and town as built: 39 realistic pictures and 38 deleted, the old village's five houses and two wells drawn, the streets back in the centre (measured from the first map's acres), `VillagePictures` as one source for the map and the screens, the cot behind the tea stall, about 250 MB of sprites |
| 0194 | Spec 033: a warm material UI (14 rendered frames, flat inside), 77 icons as objects and medallions, fonts kept, English only (Hindi dropped), one look for every era; US-284 to US-286, 19 points in Sprints 34 and 35 |
| 0195 | Sprint 32 independent review (Opus 5.5): no blocker; 18 findings fixed, mostly stale docs, spec 033's icon budget, English-only leftovers and a size-table check in `FarmArtTests` |
| 0196 | US-281 the map's marks and markers as built: oval, ring, lit acre, kiln smoke and hatch pre-rendered at 8× (quads), a small gold arrow and enamel-disc markers about half their old size (the owner's picks from Preview 35), an oval under every animal, about 254 MB of sprites |
| 0197 | US-282 effects, signs and the weather's look as built: the fire as 8 rendered frames at 10 a second (reduced motion holds frame 0), realistic smoke and signs, a rendered rime and cloud shape, heatwave, frost and cloudy retuned; the map's markers, ring, arrow and ghost held still with reduced motion; about 262 MB of sprites |
| 0198 | The phase's Development build read: art check off and on PASS at 60 fps once the phone was cool and Low Power Mode off, frames over 25 ms 0.00%; the game counts 427 MB for all 581 pictures against 262 MB computed, left open until the phone shows memory trouble |
| 0199 | Sprint 33 independent review (Opus 5.5): no blocker; AC-2's test written (`RenderedArtTests`, a dotnet test), the art inventory brought current, a house's and a business's fires out of step, the weathers' full approved values tested, stale panel text and docs fixed |

## Current status

See `docs/planning/STATUS.md`. It is the single source of truth for where the work stands.
