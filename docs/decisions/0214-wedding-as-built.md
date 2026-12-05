# 0214. US-292 the wedding and the wife as built

- **Date:** 2026-12-05
- **Status:** Proposed (accepted with the owner's approval of US-292)
- **Spec:** 035 §3.1 to §3.4, AC-1 to AC-3, AC-9 to AC-11; ADR 0213

## Context

Spec 035 §3.2 has Dadi offer the founder a match from the Hamlet, a wedding the player pays for, an ageless wife who works part of the day on his fields, and living costs that grow with the family. Preview 47 (https://claude.ai/artifact/8KSW5Q7PbLhAfjYemZvMnw) was approved. Building it, a few details came out differently from the spec's tables or needed a choice.

## Decision

1. **The founder's household lives in `CitizensState.Family`, outside `Households`.** Every town rule that loops the households (the era gates, town happiness, Engel budgets, rent and leases, moving out, the basket at the market, births and marriages of the town) skips it without a change, which is what §3.1 *Not counted* asks. Its members are in `Citizens`, so the population, literacy and the school count them. `CitizensState.Household(id)` also finds the family, and `InFamily(c)` tells a member. Spec 035 §4's `Household.Founder` flag became this field.
2. **Excluded by hand where a rule reads citizens, not households:** `HouseholdRules.WorksOutside` (so the hiring board and the labourer draw never see the family). **Counted by hand:** `HouseholdRules.EmploymentRate` adds the family, and work on your fields is a town job there.
3. **Dadi's page is not a guide chapter.** It shows while `FamilyRules.MatchDue` (unmarried, in `unlockEra` or later, the season ≥ `MatchAgainSeason`), after the guide's own pages and never in the first session; its card answers it either way (Hold the wedding or Not yet), so no "seen" flag is stored. An older town loaded in the Hamlet or later sees it once this way (`MatchAgainSeason` is 0 until the first Not yet). The page's footer reads "Dadi's letter · answer her on the next card" instead of the preview's "read it again from the Menu", which it can't be.
4. **The match's village** is drawn from the seed and `MatchAgainSeason`, so the page, the card and the wedding agree; after a Not yet the next match comes from another village.
5. **Not yet** is sent only while the match is due. From *Find a match* (between offers) the card's Not yet just closes it.
6. **The wedding card is the naming card** (`NameCardVm.Match`): one box, the die rolling women's names, "Pay {cost}" or a locked "Need {cost}" (no loan, no overdraft), and a hint with the living cost now and after. The letter rounds the cost to the nearest thousand after "about"; the card shows it exact.
7. **The wife** gets the next citizen id, a drawn family name and the player's `GivenName` (shown first wherever a citizen is named), drawn farming and crafting skills and traits, a story line *Married*, age `wifeAge` (25) for ever, never an elder and never dies. `FounderState.WantChild` turns on at the wedding (§3.5).
8. **The scale is read live:** living costs paid at each close and on a plan change, the food allowance as it accrues (also the herd's milk the household eats), the money hub's living per season, and the food plan rows and their *Why?* (which now shows "For you alone" and "Your family of n × 1.5"). With no family the scale is 100 and every figure is as before.
9. **Her hours** are added to Care's supply (`PeopleRules.CareSupply`) beside the founder's field hours, so the day-labour share still takes only his.
10. **Content:** `founder.json` `family` adds `unlockEra` (`hamlet`) and `wifeAge` (25) to spec 035 §4's table, and names the birth fields `birthChance` and `maxChildren`.

## Consequences

- Save schema 28 (`FounderState`'s four fields, `Citizen`'s four, `CitizensState.Family`), each hashed once used; fixture `schema28-family.ftc`. A schema 27 town loads unmarried with the match due.
- Account 5295 *Weddings* (Household group, outside farm profit, since schema 28); rejections `AlreadyMarried`, `NotMarried`; event `FounderMarried` (a toast now, a Chronicle kind in US-295).
- Tests: `FamilyTests` (Wedding, Counting, Ageless, OldTownHashUnchanged against the schema-27 fixture's pinned hash, WifeHours, LivingScale), `MigrationTests.Schema28_Family`, `FamilyViewTests` (MatchPage, NoMatchBeforeHamlet); each AC test was broken once to see it fail (the first OldTownHashUnchanged compared two towns under the same code and passed broken, so it was rewritten).
- Editor check by scripted touch on the owner's Hamlet town: the naming card, the away card, then Dadi's page; Not yet (cash unchanged, the match 4 seasons on); *Find a match*, the die, Hold the wedding (31,221.87 paid, Care +3.6 h); the wife's row, the toast, the food plans at × 1.5 and their *Why?*; the card at 125% locked "Need"; `SheetLayoutCheck` 76 sheets, 0 problems; captures `docs/art/s37-292-*.png`; saves restored and identical.
