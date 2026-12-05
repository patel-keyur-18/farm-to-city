# 0220. The fields-full line and the wife's schooling

- **Date:** 2026-12-05
- **Status:** Accepted (the owner took both recommendations, 2026-12-05)
- **Spec:** 035 §3.3, §3.6, §7; ADR 0218, 0219

## Context

The Sprint 37 review (ADR 0219) flagged two items to the owner.

1. **The default "Our fields"** (spec 035 §3.6) costs a family 12–24% of net worth by year 16 (ADR 0218). Nothing on screen says when your fields already have all the hands they need. Care beyond the need adds at most a tenth, so a member there earns the family little.
2. **The wife was never given schooling.** Every wife could not read, and each wedding lowered the town's literacy rate, which the Township gate needs at 60%. A son's bride's schooling is drawn by spec 014's `primaryEducationShare`.

The owner chose A for both: a line of words on the fields choice, and the bride's draw for the wife. Both are built before Sprint 38.

## Decision

1. **Fields full** (`FamilyCard.FieldsFull`).
   - **When it shows:** when Care's supply without this member already meets what the crops and animals need.
   - **Where:** under **Our fields** on their card, and on their row in *You and your family*:
     - for a grown son: "Your fields have all the hands they need now, so his hours add little. Work outside pays.";
     - for a daughter: the same with "her";
     - for the wife: "… so her hours add little." (She can't work outside.)
   - **When it goes:** as soon as the crops need the member.
   - It is words only: no rule, default or content changes.
2. **The wife's schooling.** At the wedding, `Marry` draws her `Education` exactly as `BringBride` does for a son's bride: `primaryEducationShare` (0.60), on her own citizen id with key 11.
   - It is a keyed draw, so no other roll moves.
   - She can read or not, and literacy counts her either way.
   - She can still join the adult class.

## Consequences

- **No save change.** `Education` is already a citizen's field. A town married before this keeps its wife as she was. The golden replays don't marry.
- **Tests** (each broken once to see it fail):
  - `FamilyTests.WifeSchooling`: 40 seeds give between 40% and 80% of wives able to read, and the same seed gives the same wife.
  - `FamilyTests.Counting`: literacy counts her as she is.
  - `FamilyViewTests.FieldsFull`: the line shows with nothing growing, on the card and on the row, and goes once radish on every field needs her.
- **Editor check** by scripted touch on the owner's town. Saves were restored and are identical. Captures are in `docs/art/s37-220-*.png`.
  - The wedding was held by touch (Bimla, who can't read by her draw).
  - The line shows on her row and under Our fields on her card, where Care's 15.5 h meets the 3.5 h the crops need.
  - Her hours' *Why?* reads "10% less".
  - Care's *Why?* rows add up: you 3.6, Bimla 3.6, Geeta 8.3.
  - `SheetLayoutCheck` opened 75 sheets with 0 problems.
