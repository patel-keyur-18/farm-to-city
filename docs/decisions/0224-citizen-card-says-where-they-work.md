# 0224. A citizen hired into your business says where they work

- **Date:** 2026-12-06
- **Status:** Accepted (the owner's bug report, 2026-12-06; the owner reviews the captures)
- **Spec:** 016 §3.6 (a town hire), 015 (workers), 028 §3.2 (managers), 014 (the citizen card)

## Context

A townsperson hired into one of your businesses, as its worker or its manager, has the town job `CitizenJob.Business` with `Citizen.Employer` set. Their card said **At home** under *Work* (and the same under the subtitle), while your farm hand correctly read "Your hand". The *Why?* beside *Work* said "Elders stay at home."

## Root cause

`TownWords.Job` (the one place the card, the household list, the town list and the *Why?* title take their text from) had branches for the hand, the retired, outside work and children, and the last line returned "At home" for everyone else. `CitizenJob.Business` was never handled, although the sim sets it (`HiringRules`, `ManagerRules`) and `HouseholdRules.WorksOutside` already excludes it. `WhyView.CitizenWork` had the same gap and fell through to the child or elder line.

## Decision

1. `TownWords.Job` returns `TownWords.Employment` for a `Business` job: **"Works at your flour mill"**, or **"Runs your bakery"** for the business's manager (a `Worker` with a manager record). If the business has since closed it says "Works at your business". The business's name is the type's own, as the hiring board and the household income *Why?* name it.
2. The *Work* *Why?* for such a person shows **"Wage from your business, a season"** with the worker's actual wage, and a line saying it is a town job at one of your businesses, not day labour.
3. New strings: `town.job.business`, `town.job.manager`, `town.job.aBusiness`, `why.citizenJob.business`, `why.citizenJob.wage`.
4. No sim, content-number or save change.

## Checks

- `BusinessViewTests.CitizenCard_SaysWhereTheyWork` (a worker: the job text, the card's *Work* line, the *Why?* has no "Elders" and shows the wage; let go, no longer "Works at your flour mill") and `CitizenCard_ManagerRunsTheBusiness` (a townsperson hired as manager reads "Runs your bakery"). With the fix removed both fail with "At home", the owner's bug.
- Editor, on the playtest Village town (a worker at the flour mill): the card's subtitle and *Work* line read "Works at your flour mill", and the *?* opens the *Why?* with the wage (`docs/art/fix-worker-card.png`, `fix-worker-why.png`).

## Consequences

- The household list and the town list use the same text, so a hired person reads the same everywhere.
- A manager who is a migrant (not a townsperson) has no citizen card, as before.
