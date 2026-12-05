# 0216. US-294 grown children as built

- **Date:** 2026-12-05
- **Status:** Proposed (awaiting the owner's approval of US-294)
- **Spec:** 035 §3.6, AC-7, AC-8, AC-14; ADR 0213, 0214, 0215

## Context

Spec 035 §3.6 lets grown children work on your fields or outside, marry by a card, bring a son's bride home or send a daughter to her husband's village, and have grandchildren. Preview 48 (https://claude.ai/artifact/3iivMBTHWfCbt6SdHLTSkY) showed the member card and the match card and was approved. Building it, a few details needed a choice.

## Decision

1. **The work choice** is `SetFamilyWork(citizen, work)`. The wife chooses **Our fields** or **At home**. A grown child or a son's wife chooses **Our fields** or **Work outside**; any other pairing is refused (`NotOffered`), as is anyone outside the family (`NotFamily`) or a child (`NotAdult`). Elders retire: they get no choice, and their card says so.
2. **Outside work is paid at the town's rate** (`HouseholdRules.OutsideDayPay`: `outsideDaysShare` of eight hours of the indexed day-labour wage, literate +10%). It is posted each day after the town's own outside pay as one entry, "ledger.familyOutside", Cash against 4100 Day-labour earnings. So it stops on a festival day, as the town's does.
3. **A match** is rolled at the close after the town's marriages (`FamilyRules.Matches`), for each unmarried grown child or grandchild aged 22–30 with none pending. It uses spec 014's `marriageChance` (0.25) on stream Births, keyed by the citizen's id and the season. `Citizen.Match` holds the season of the pending match, and the match's village is drawn from that season. A pending match is never rolled again; **Not yet** clears it (`Match = -1`), so a new one can come at a later close.
4. **The match card** opens from `MaybeOpenLetter` after any unnamed child's card and ahead of the guide's pages: after a close in play, after the away card, and at load while a match is pending. There is no bell, and nothing defaults. The away card has a row, "Arjun has a match from Bhawanipur". Each card is the naming card's frame: who, from where, the cost, where the couple will live and what that does to your home or living costs. **Hold the wedding** shows Pay {cost}; it is locked with "Need {cost}" or "No room at home". **Not yet** closes the card, and a second pending match follows.
5. **A son's wedding** brings his bride into the founder's household (`BringBride` with `mayMove: false`, so the couple never moves to a free family house). Hold is locked while the home is full. **A daughter's wedding** is spec 014's `MarryOut`: she leaves for the drawn village and is kept in the tree while a parent lives (ADR 0070). Each wedding posts `weddingCost` × index to 5295 Weddings, only on Hold.
6. **Grandchildren** come at the same close as the founder's children, after them. A son's wife married to a man at home, aged 20–40, under spec 014's `maxChildren`, with room at home, has the family's `birthChance` (0.35) a season. That is the family's chance, not the town's, so one roll rule covers the whole household. The child is named by the draw; there is no naming card. The away card says "Your grandson Kishore is born" (or granddaughter).
7. **A member's card** (Preview 48 picture 4):
   - The subtitle says who they are to you and what they do ("Your son · works outside").
   - "Lives in" reads "Your home · lives with you and 2 others" and opens *You and your family*. There is no Job row.
   - The work choice comes after schooling, each option with its *Why?* (`family.fields`: hours × food × health; `family.outside`: the day × the share, literate +).
   - The founder is the first row of the member's family, "Sanjay (you) · Father", with no age. This closes US-293's note ("Hut 2 · Bimla's family").
8. **The Family section's rows** say "Works outside · about 4,753 coins a day", or "Retired" for an elder.

## Consequences

- No save change: `Citizen.FamilyWork` and `Citizen.Match` came with schema 28 (US-292) and are hashed only once used. There are two new commands, `SetFamilyWork` and `AnswerMatch`, each in `CommandCodec`, and new reject reasons `NotFamily`, `NotAdult` and `NoMatch`. `MatchOffered` is a new event.
- Tests:
  - `FamilyTests.GrownWork` (AC-7: the fields' hours, and the outside pay into 4100, literate +10%).
  - `FamilyTests.Matches` (AC-8: the card, the bride, the full home, the daughter in the tree, the cost only on Hold).
  - `FamilyTests.EveryPath` (AC-14).
  - `FamilyViewTests.MemberCard` and `ChildMatch`.

  Each AC test was broken once to see it fail.
- Editor check by scripted touch on the owner's Hamlet town, married to Bimla. Captures are in `docs/art/s37-294-*.png`. Saves were restored and are identical. `SheetLayoutCheck` found 74 sheets and 0 problems. `RenderStats` showed no metric over 10%.
  - Setup by script: a son Arjun and a daughter Asha, grown by script.
  - The member card: subtitle, lives with, the founder row and the work choice.
  - Arjun to **Work outside**, and its *Why?*. Bimla to **At home**.
  - The marriage chance set to 1 for the session only, then a season advanced. Both children got a match.
  - Arjun's card locked with "No room at home" (4 of 4), answered **Not yet**. Asha's card followed, and **Hold the wedding** paid 31,686.
  - After Asha's wedding: 3 people and living costs 38,023, as her card said.
- Left to US-295: the founder's household tree drawn on its card, the family on the map, the Chronicle kinds and the wife's own look.
