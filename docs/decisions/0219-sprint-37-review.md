# 0219. Sprint 37 independent review

- **Date:** 2026-12-05
- **Status:** Proposed (awaiting the owner's review of the sprint)
- **Spec:** 035; ADR 0213 to 0218

## Context

CLAUDE.md asks for an independent review of each sprint before its pull request. The reviewer was an Opus 5.5 agent at high effort. It read the sprint's diff against `main`, the plan, F21.6, spec 035, ADR 0213 to 0218 and the test checklist. It ran `dotnet build` and the family tests.

It found no blocker. There were four important findings, five minor ones and a hygiene note.

## Decision

Each finding fixed has a test that fails when the fix is undone. I checked them by breaking the code once.

1. **Named children appeared under their drawn name** in the Chronicle's stories, the Almanac's spotlight and the town news (births, weddings, deaths, new readers).
   - **Fix:** a citizen named by the player now shows their given name everywhere the town's words name them.
   - **How:** `TownWords.Name(ctx, citizenId, drawn)` for events, `TownWords.Name(ctx, c)` for a citizen. `TownNews.Married` takes the citizen's id.
   - **Test:** `FamilyViewTests.NamingCard`.
2. **AC-12's test never ran on a married town**, and the family's *Why?* rows broke the rule of words, never a factor.
   - **New married town:** `Situations.Married` (wife, a grown son working outside and his wife, a daughter on the fields, a child), now part of `WhyTests.EveryNumberHasWhy`.
   - **Reworded in words:**
     - The fields' food and health rows read "10% less" (`WhyView.Effect`).
     - The family's living-cost row reads "50% more", with the label "each other adult adds half of yours, each child 30%".
     - The child's footnote reads "adds 30%". `why.times` is gone.
   - **New *Why?* keys:**
     - The member rows now have one each: `familyFields`, `familyOutside` or `citizen.school`.
     - The member card's "Lives in" row opens the home's *Why?*.
3. **Care's *Why?* left out the family's hours.**
   - **Fix:** one "{name} gives" row for each member on the fields.
   - **How:** `FamilyRules.MemberHours` is split out of `Hours`. The sum is unchanged, so no number moves.
   - **Test:** `FamilyViewTests.Section`.
4. **The default work choice (Our fields) costs a family over time.** This is flagged to the owner below and not changed: spec 035 §3.6 sets the default.
5. **AC-10's test covered only the wife.**
   - **Fix:** `FamilyTests.Ageless` now has a grown son ageing a year in a season, and an elder passing away with the chance forced to 1. The household and the ageless wife stay.
6. **The Town sheet and its *Why?* counted different people once you're married.**
   - **Fix:** one count, `HouseholdRules.Jobs`, serves the "Work in town" row and the employment rate. The subtitle says "… in 2 households and your family".
   - **Test:** `FamilyViewTests.TownCountsFamily`.
7. **Stale docs and comments.**
   - **Spec 035 §5:** `NameChild` is refused with `InvalidArgument`.
   - **Spec 035 §3.2:** an older town gets the page while the match is due.
   - **`sprints.md`:** US-293 to US-295 are recorded as approved. My approval edit had marked US-078 (Sprint 4) approved instead; that row is reverted.
   - **`FarmEvents.cs`:** each event's summary is back on its own class.
   - **`STATUS.md`:** brought current.
8. **Edge cases.**
   - **Divide by zero:** the child-wish row no longer divides by zero when the content sets the birth chance to 0. It shows "On".
   - **Grandson's wife:** she reads "Your grandson's wife", with you as "Grandfather-in-law" (`FamilyViewTests.Relations`).
   - **Elders:** an elder's work choice is refused `NotOffered`, as ADR 0216 §1 says (`FamilyTests.GrownWork`, spec 035 §5).
9. **Hygiene:** `Assets/_Recovery` is never committed.

## Flagged to the owner

The owner took both recommendations on 2026-12-05 (A and A). They were built before Sprint 38: see ADR 0220.


- **The default "Our fields"** (finding 4). ADR 0218 measured a family left on the default:
  - at year 16 it costs 12–24% of net worth;
  - with grown members working outside, it gains 6–16%.

  The card shows "8 h a day on your fields · no wage" beside "about 4,753 coins a day" outside. It doesn't say when your fields are already fully cared for, so extra hours add little. The options are:
  - **A:** say so on the Our fields row when Care is already full;
  - **B:** make Work outside the default for a grown child;
  - **C:** leave it as it is.

  My recommendation is A: a line of words, with no rule change.
- **The wife's literacy** (finding 8). `Marry` never draws her schooling, so she is always unable to read. Marrying lowers the town's literacy rate, which the Township gate counts at 60%, by one adult. A son's bride is drawn by spec 014's share. The options are:
  - **A:** draw her schooling as a son's bride's is drawn;
  - **B:** leave her as she is; she can join the adult class.

  My recommendation is A: it matches the town's brides and costs nothing.

## Consequences

- **Editor check:** `SheetLayoutCheck` opened 76 sheets with 0 problems on the owner's town after the fixes. Saves were restored and are identical.
- **No save change and no rule change.** The only behaviour change is that an elder's work choice is refused; elders' work already counted as none.
- **Tests:** every test project was run after the fixes. The results are in the test checklist.
