# 0215. US-293 children as built

- **Date:** 2026-12-05
- **Status:** Proposed (awaiting the owner's approval of US-293)
- **Spec:** 035 §3.5 to §3.7, AC-4 to AC-6; ADR 0213, 0214

## Context

Spec 035 §3.5 has the founder and his wife wish for children (a switch, on from the wedding), births at the season close within the home's room, a naming card, and children who grow up through the village school. Preview 48 (https://claude.ai/artifact/3iivMBTHWfCbt6SdHLTSkY) was approved. Building it, a few details needed a choice.

## Decision

1. **Births come after the town's at the close** (`FamilyRules.Births` from `PopulationRules.Close`), one roll a close from the `Births` stream keyed by the wife's id and the season, the child's sex and drawn name from the same keys as a townsperson's. The child is a citizen in `CitizensState.Family`, its father `Citizen.FounderId`, its mother the wife. `FounderState.LastBirthSeason` is the close's season, so another birth can come `birthSpacingSeasons` (2) closes later.
2. **The chance is `birthChance` (0.35) or nothing**: married, the wish on, room at home (`AtHome` = the founder and his household's members, below the home step's `familyRoom`: hut 4, khaprail 6, pucca 8, haveli 12), the spacing passed and fewer than `maxChildren` (3). `FamilyRules.BirthChance` is the one place every screen reads it from.
3. **The naming card** is the naming card (`NameCardVm.Child`): "A son is born" or "A daughter is born", the drawn name in the box, the die rolling names of the child's sex, spec 034's rules, one button and no cancel. It opens from `MaybeOpenLetter` ahead of the guide's pages: after a close in play, after the away card, and at load while a child is unnamed (no "seen" flag; `GivenName` null on the founder's own child is the flag). An unanswered card leaves the drawn name, as AC-5 says.
4. **Named children** keep the drawn `Name` (the seed's) and show `GivenName` wherever a citizen is named, as the wife does. The Chronicle's first-child, first-settler and literate lines read `GivenName` too.
5. **The family's health** follows spec 014 §3.3 like a town household's, from the food plan: `FamilyRules.FoodMet` is the plan's nutrition over the basic plan's, at most 1 (the bare minimum 0.89), set at each close before births.
6. **The away card** says "You and Sita have a son" (or a daughter) for a birth in your family, not "born to Sita's family".
7. **Children grow up as townspeople do**: a life-year a season, pupils from 6 while the school is open (the school counts every citizen), literate after `primaryYears`, never on the hiring board, the labourer draw or outside work (`WorksOutside` excludes the family since US-292).
8. **The Family section's rows** (§7, Preview 48): each member with their portrait, name and age (the wife "your wife") and what they do (hours on your fields, the school year, at home), *See* opening their card; the wish switch with its state (on with "about 1 in 3", waiting for the spacing, all children born, or no room with the next home's room) and a *Why?* (`family.child`: the chance and each condition); the living costs (plan × scale for n people = total, with the `diet` *Why?*). A plan that costs nothing (the bare minimum) reads "Bare minimum: nothing to pay, for 4 people" instead of "0 × 1.8 = 0".
9. **Found in the Editor check (a US-292 consequence):** a founder whose family is the only people on his land showed the people pill with happiness 0 (town happiness counts town households only). The HUD now shows the happiness figure only once a town household lives there (`HudVm.HasHappiness`).

## Consequences

- No new save fields beyond schema 28 (US-292): `WantChild`, `LastBirthSeason` and `GivenName` were added then. Commands `SetWantChild` (`NotMarried` before the wedding) and `NameChild` (`InvalidArgument` for someone not the founder's child, `AlreadyNamed`, `InvalidName`), each in `CommandCodec`.
- Tests: `FamilyTests.Births` (AC-4: spacing, the hut's room, the switch, the cap, same seed same family), `NameChild` (AC-5), `GrowingUp` (AC-6); `FamilyViewTests.NamingCard` (AC-5 on screen, the section's rows, the wish's *Why?*, the away line, the bare-minimum row), `MatchPage` (the HUD with the family alone). Each AC test was broken once to see it fail.
- Editor check by scripted touch on the owner's Hamlet town (married to Bimla): the section and the switch off and on, the wish's *Why?* (35%, 2 of 4, 0 of at most 3, Ready), a day away across the close with the birth chance set to 1 for the session only, the away card's "You and Bimla have a son", the naming card (the die, "Use 2–16 letters", "Arjun" named), the guide's page after it, two more closes to a second son left unanswered, his card again at load, kept as drawn ("Kishore"), and "No room at home: 4 of 4 live here. A khaprail house has room for 6". Captures `docs/art/s37-293-*.png`. Saves restored and identical.
- Left to US-294 (its member card, Preview 48 picture 4): a member's card still says "Lives in: Hut 2 · Bimla's family" and doesn't list the founder among the family.
