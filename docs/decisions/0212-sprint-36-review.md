# 0212. Sprint 36 independent review

- **Date:** 2026-12-05
- **Status:** Accepted
- **Spec:** 034; ADR 0206 to 0211

## Context

After the owner approved all four stories (US-288 to US-291), an independent agent (Opus 5.5, high effort) reviewed the whole sprint against its plan in `sprints.md`, F21.5, spec 034 and ADRs 0206 to 0211, read-only. It found no blocker: two important findings, eight minor ones and stale docs. Every finding was checked against the code before it was fixed.

## Decision

1. **Extra garden beds stayed on the map after a town switch, New game or import (important).** The map presenter lives across towns and only ever added beds, so a pucca's beds 3 and 4 stayed drawn over a hut's town, and a tap on one threw (`FieldSheets.ForBed` with no bed). Beds that leave the map are now removed like tree slots, the tulsi steps back to its place when 2 or fewer remain, and a bed sheet for a bed that is gone closes (as a household's does). Checked in the Editor: four beds drawn and the tulsi aside, then two and the tulsi back, and the missing bed's sheet closed with no console error.
2. **The rest *Why?* misread (important, clarity).** The home's rest figure scales what a rest day recovers (0.80 turns −30% into −24%); the rows said it was the share of tiredness taken away. Now: "Rest: a rest day recovers this share of a full rest", and in the Tiredness *Why?* "Your {home}: rest recovers this share of the figures below".
3. **A festival's day in light rain** drew the founder and the hands at the fields (the crowd went home, they didn't). Nobody works on a festival's day, so they are now at home too, except the founder at a stall he runs (`FestivalViewTests.Crowd_AtVenue`).
4. **The Livability *Why?*** read the home's points live, so between a step finishing and the next reading its rows didn't add up to the score shown. It now shows the home's points as they were at the reading (the score less its parts), with the step that gave them (`HomeViewTests.LivabilityRow`).
5. **The second town's suggested name** could be the other town's (one in 30), opening the card refusing its own suggestion. The suggestion now skips it (`NamingViewTests.TownNameDiffers`).
6. **"A name is 2–16 letters"** in the rejection text no longer states the limits, which live in `naming.json`; the card already shows them.
7. **Tests strengthened:** `HomeTests.Haveli` now checks the haveli's hours count from when its materials are in (96 h, or 144 h for a hired gang) instead of a figure set from itself; `HomeTests.Protected` runs a real foreclosure (the bought acre seized, the khaprail and its step kept). The three new view tests each failed on their mutant.
8. **Docs brought current:** spec 034's status names ADRs 0208 to 0211; §3.1's letter ("My dear {name}"), suggestions (a hash of the seed) and the rename's confirm (its Pay button); §9's pace hook (the pace bots never build the home, so the measured pace is unchanged; the archetypes build only with 1,50,000 spare); ADR 0207 marked as amended by 0210 and 0211; the GDD's map rhythm beside the sim's schedule; STATUS's branch row; stale test names in `NamingViewTests`' comments.
9. **Left as they are, with reasons:** AC-1's "time waits" and "the card before the letter" live in `GameRoot` (Unity) and are covered by the Editor check, not a dotnet test; AC-5's `NamingTests.OldTownHashUnchanged` is weak alone, but the pinned hash in `MigrationTests.Schema25_LoadsUnnamed`, named beside it in the AC, is the real check.

## Answered by the owner

- **The house tax flattens above the khaprail; the owner kept the cap (2026-12-05).** The tax on your home is capped at 15% of the base rent (ADR 0109): 375 a season at index 1.00. The hut pays 160 and the khaprail 340, but the pucca (900 before the cap) and the haveli (2,300) both pay 375, and with a land value above about 1.10 the khaprail is capped too. "Taxed by its step" holds only below the cap. The owner chose to keep it (a heavy tax would only punish an optional upgrade); the GDD, spec 034 §3.3 and ADR 0210 §7 now say so. No code change.

## Consequences

- Tests after the fixes: in the Sprint 36 checklist's Tests table.
- The CLAUDE.md table gains this ADR's row.
