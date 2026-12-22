# 0263. US-313 the secondary school as built

- Status: Accepted (owner approved the plan check and Preview 39, 2026-12-21)
- Date: 2026-12-21
- Deciders: the owner; Claude
- Related: spec 036 §3.6, §10 (G8 to G13), ADR 0262 (the plan check), 0116 (the clinic's pattern), 0077 and 0095 (the primary school), 0230 (the art budget)

## What is built

- **Sim.** `SecondarySchoolRules` and `SecondaryState` (`TownshipState.Secondary`), `SecondaryDef` in `town.json` (`secondary`), the cohort's `teenShare` 0.05, the treasury work `secondary_school` (96,000, 40% of the district's 2,40,000) and the Education line `secondary` (4,000 a season, `LineRequires.Secondary`). The council's share is paid by `CommissionWorks` from the treasury or by `GiftSecondarySchool` from you; the district builds it in 96 h and posts at least 2 teachers. Pupils are citizens aged 14 to 17 who can read, nearest first then by id up to the places (120 less the old village's 7); a year counts at a close when the school was open the whole season and Education is funded; after 4 years `Citizen.Education` is 3 (*Secondary*). Outside pay gains 20% on top of the literate pay (`SchoolRules.WithPremium`); land value +6% within 3,000 m (`LandValueRules`, part `secondary`).
- **Save schema 37** starts: `TownshipState.Secondary` and `Citizen.SecondaryYears`, both hashed only once used; the fixtures are written at the sprint's end.
- **Screens (Preview 39).** The spare plot's sheet in three states (the plan and two ways to pay; being built; open with teachers, pupils, old village, finishing, graduates, upkeep, reach, pay, land value and a row for each pupil), the commission card with the budget guard, the gift card, the *Why?* on every number (source `secondary`; a pupil's row is 1000 + the citizen's id), the citizen's *Schooling* line, the away lines, the treasury's Education line, and the land value's *Why?* row.
- **Map.** Three Blender pictures at 8×: `place_secondary_plot`, `village_secondary_building_e`, `village_secondary_e` (a two-storey block with the flag, the name board and a shade tree), drawn on the spare plot by `MapPresenter.RefreshClinic` from `MapVm.SecondaryStage`. Section H of the art inventory is 48. Computed about 7.3 MB of the 10 MB spec 036 budget.

## Found in the Editor (scripted touch, the owner's town forced to the Town era)

- The sheet's actions sit at the end of the scrolling content, as every plot sheet's do; scrolling shows the pay and land value rows above them.
- The first graduates: a school that opens part-way through a season does not count that season (the primary school's rule), so a teenager who is 14 when it opens turns 18 before the course ends; the first graduates are children who turn 14 after it opens, about 5 seasons later. Shown as "too old to finish" on the pupil's row (the owner chose to keep the primary school's rule, 2026-12-21).
- `SheetLayoutCheck` at 80 and 100% is clean (112 sheets); at 125% one finding, `Tile:290` (a lane section: 3 buttons in a row), a sheet this story does not touch.
- Render statistics: all 936 draw calls (was 1,035 at the first reading: view differs), village 319, farm 167; no metric grew over 10%.
- The generator's plot is 100 m from the school; its smoke band covers the school fully until the grid replaces the generator (the Pollution layer was not built in the owner's town, so not drawn).

## Carry-ins from Sprint 45 (ADR 0262), done

- **Milk order** (`BusinessRules.MilkOrder`, `PlantTests.MilkOrder`): your tea stalls, then your dairies, then the plant.
- **A losing plant line** shows a warning in words on its row (`plant.losing`); your own crop still goes in as you set it.
- **Emission source ids** are checked at load (`ContentTests.EmissionSourcesExist`).

## The Codex card (added at the owner's word, 2026-12-21)

*Secondary school* (`secondarySchool`, group Public, the 36th card), found when the first pupil finishes the course: its years and what a day's outside pay gains from Secondary (`CodexViews`, `SecondaryViewTests.CodexCard`). Not driven separately in the Editor: the Codex sheet is generic and `CodexSheet.Card` is tested.
