# 0262. US-313 plan check: the secondary school

- Status: Accepted
- Date: 2026-12-21
- Deciders: the owner (option A each, one question per message); Claude
- Related: spec 036 §3.6, §8 (AC-12, AC-13), ADRs 0226, 0116 (the clinic's pattern), 0077 and 0095 (the primary school), 0122 (builders' homes), 0232

## Gaps closed (spec 036 §10, G8 to G13)

1. **G8 What a secondary graduate earns.** Spec 018's literate premium (+10%) stays; *Secondary* adds `secondary.outsideBoost` 20% **on top of the literate pay**: a day's outside pay of 4,500 becomes 4,950 as a literate adult and 5,940 with *Secondary* (32% over unlettered). One extra step in `SchoolRules.WithPremium`; the *Why?* reads "Literate +10%, Secondary +20% on top".
2. **G9 Pupils too old to finish.** The primary school's rule: a teenager the course cannot finish before 18 still attends free and the sheet says "too old to finish"; only those who can finish 4 seasons before 18 get *Secondary*. Nothing special in the code (`SecondarySchoolRules.SeasonsToFinish` returns −1 as `SchoolRules.SeasonsToFinish` does).
3. **G10 Who "finished primary".** Anyone who can read (`Citizen.Literate`, so `Education` 1 or 2): an adult-class graduate aged 14 to 17 enrols too. A class costs 3,000 and teaches 15, so it is no money loop.
4. **G11 The plot.** The map's existing `spare_plot` (24, 11), tile 308, "kept free for a later public building", beside the utilities' column. No tile, parcel or save migration changes. It uses up the last spare plot: police and the fire station (US-314) raise their own plot gap. The school's tap card is the watchman's pattern (commission with the treasury's share, or *Gift*). **Checked in the Editor:** the generator's smoke and noise on the plot (the Pollution layer); a poor reading is reported to the owner.
5. **G12 The Education need.** Not changed. A household with someone under 18 and the primary school in reach already has "school met" (`HappinessRules`); the secondary school adds pay, land value, places and scholarships, not happiness. The Township's pace and the 65–85 happiness band are not disturbed. Spec 036 §3.6's "Education need met for its teenagers" is therefore already true and gets no code.
6. **G13 The old village's teenagers.** A count: `cohort.teenShare` 0.05 (7 of 150) take places and count toward teachers, and no certificate is recorded for them; the sheet says "7 from the old village".

## Set in the story without a question

- **Entry:** commissioned by tapping the plot; the treasury's share 96,000 (40% of 2,40,000, indexed at the press) by `CommissionWorks` kind `secondarySchool`, or your gift of the same (`GiftSecondarySchool`, Gifts to the village, outside farm profit). The district builds it in 96 h.
- **Teachers:** the district's, one per 30 pupils, at least 2 from the day it opens (primary's minimum is 1).
- **Upkeep:** a new Education line of 4,000 a season. A school year counts only while the Education condition serves (the primary school's rule, `TreasuryRules.EducationServes`).
- **Reach and capacity:** 3,000 m, 120 pupils, nearest first then by id, the clinic's rule including a bus road (`BusRules.Near`).
- **Pupils:** citizens aged 14–17 of your households, the founder's family and builders' tenants. Builders' families are real citizens (their homes carry `Builders`; `SchoolRules.Literacy` already reads them), so **spec 043 G14's "builders' homes hold no individual people" is wrong for citizens** and is flagged for Sprint 48's scholarship plan check.
- **Level:** `Citizen.Education` 3 is *Secondary*; `Literate` stays `Education > 0`. A citizen gains `SecondaryYears`.
- **Schema:** the new fields are written and hashed only once used (schema 37, fixtures at the sprint's end).
- **Teenagers do not work:** everyone under 18 is a child (`adultFrom` 18), so enrolling takes no income and no labour from a household.

## Carry-ins from Sprint 45 (ADR 0261), decided with the owner first (A each)

1. **The device build:** none this sprint. `sprints.md` says "Device build: No"; the checklist's device rows wait for the Phase 4A build.
2. **Milk order:** your herd's milk goes tea stall, then dairy, then the plant, by kind and not by founding date (spec 042 G7 stands; `PlantTests.MilkOrder`).
3. **Your own crop in the plant:** unchanged (the setting is the choice, no margin check); a line whose margin is below zero shows a warning in words.
4. **Emission source ids:** the loader fails a source that is neither `generator` nor a business type id (`ContentTests.EmissionSourcesExist`).
5. **Share rows clone the town on every sheet build:** measured at the Phase 4A device build, not changed now.
6. **The real Town bot** comes with US-104 (its own plan check); the money-loop sweeps and a harsher favour-myself bot rerun with it.
