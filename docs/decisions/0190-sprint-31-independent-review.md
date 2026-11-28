# 0190. Sprint 31 independent review

- **Date:** 2026-11-28
- **Status:** Accepted (the standing rule of 2026-11-18: every sprint is reviewed before its pull request)
- **Reviewed:** `ae918af0..9fde107b` against the plan, spec 032 and ADRs 0172 to 0189, by an independent read-only agent (Opus 5.5, high effort). It read the code, the docs, the tests and a sample of captures and renders; it didn't build, run tests or drive the Editor.

## Result

No blocker. 1 important finding and 8 minor ones (the eighth a note). Each was checked against the code before it was acted on.

| # | Finding | What was done |
| --- | --- | --- |
| I-1 | The Owners sheet names people but asked for a picture `person`, which doesn't exist: its header was blank and its rows showed the sack. AC-18's test couldn't see the bare name. (Older than this sprint; the sprint's claim missed it.) | Fixed. You: the founder's portrait. An investor: a town man's or, for Lakshmi Iyer, a town woman's. A partner: the portrait of the head their household is named after. An empty place: the deed. The test now scans for the bare name (`PeopleArtTests`, `OwnerViewTests.Owners_Show_Portraits`) |
| M-1 | On a festival's day the plough and tractor were still drawn at work, now with a man, though nobody works that day (ADR 0147) | Fixed: no machine is drawn at work in festival hours; the tractor stays parked and the bullocks rest (spec 032 §3.9, AC-21; `EquipmentViewTests.Map`) |
| M-2 | AC-17's test couldn't tell a new portrait from an old one | Fixed: each portrait must state its own `ppu` |
| M-3 | Stale rows in `STATUS.md` | Fixed |
| M-4 | Stale counts in `docs/art/inventory.md` | Sections D, E and H brought up to date; the other counts are labelled as US-271's |
| M-5 | Spec 032 contradicted itself in places (portraits "no size change", "no sheet changes", the manifest's density, AC order) | Fixed |
| M-6 | ADR 0188's list of old art was out of date | A pointer to ADR 0189 added |
| M-7 | (Marked uncertain) a tap high on the ploughman might open the acre behind his field | **Confirmed in the Editor** (from 0.19 units above his feet the tap picked acre 70, not his field, 86), and fixed: a tap anywhere on him is his field's (`MapPresenter.PickVehicle`). Trees and beds in front still take the tap first |
| M-8 | Notes: the UI's cattle icons are still the old art; `render-stats.json` line 2 isn't strict JSON | Not changed. The icons are spec 033's (UI restyle). The file's fault is older than this sprint and nothing reads it as JSON in the game or the tests |

## Checked in the Editor (scripted touch, a copy of the Village bot town)

A tap on the ploughman's head opens "Radish, growing" (`docs/art/s31-review-ploughman-tap.png`). With a festival's day switched on by the Editor, no machine or ploughman is drawn (`s31-review-festival.png`). The Owners sheet, with the Township unlocked and an investor and a partner added by the Editor, and opened by the Editor, shows portraits (`s31-review-owners.png`). `SheetLayoutCheck`: 86 sheets, 0 problems. The console's only errors were four time-outs of the Editor's command line. Saves restored identical.

## Not covered

The review and these fixes saw nothing on the phone: no frame time, memory or heat reading. The tap fix is in Unity code, which the dotnet tests don't reach; the Editor check above is its proof.
