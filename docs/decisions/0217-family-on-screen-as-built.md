# 0217. US-295 the family on screen as built

- **Date:** 2026-12-05
- **Status:** Proposed (awaiting the owner's approval of US-295)
- **Spec:** 035 §7, AC-12, AC-13, AC-15, AC-16; ADR 0213 to 0216

## Context

Spec 035 G10 (B) gives the founder's wife a look of her own. §7 adds:
- the household's tree;
- the family on the map by US-291's rhythm;
- the Chronicle's family moments.

Preview 49 (https://claude.ai/artifact/5rUrbC7ekjXd5o7fViGKtc) showed three colourways and a question about sindoor. The owner chose **B**. I read that as the recommendation as written: B with sindoor.

## Decision

1. **Her look** is `wife` in `render.py`'s PEOPLE, on the shared woman's body:
   - a turmeric-yellow cotton saree with a red border;
   - a red blouse, which answers the founder's red gamchha;
   - sindoor along her parting, an opt-in `sindoor` flag in `real_people.py` that no other figure uses;
   - head uncovered, hair in a bun, bindi, earrings and bangles.

   `real_people.py` renders her 12 map pictures at 8× and `portrait_wife`. That is front and back, each standing, walking (frames 0–3) and at work. She is a working kind. Her 13 rows in `sprite-world-sizes.json` copy the farm hand woman's (the same body and saree). `SpriteSizeCheck` finds 0 problems.
2. **She is drawn as herself everywhere**:
   - `MapView.Look` gives "wife" for the ageless wife.
   - Her card, her row and the tree use `portrait_wife` through `TownWords.Portrait`.
3. **The tree** comes first in *Your family* (`FamilyView.Tree`). It is `HouseholdSheet.Tree` of the founder's household with you prepended:
   - "Sanjay (you)" with your portrait, your wife beside you, your children below them;
   - a son's wife beside her husband, their children below them.

   You are not a citizen, so your place in the tree opens *You and your family*. Your wife's place reads as on her card (age and village), like every tree.
4. **On the map** (`MapView.AddFamily`, from `AddPeople` after the founder):
   - **At work:**
     - A grown member on Our fields is drawn 7:00–19:00 like a labourer from town: a `Labourer` from your home, walking the growing fields.
     - The wife on Our fields works from 7:00 for her hours: 4 h, or 2 h while nursing.
     - Someone working outside is away by day.
     - On a festival's day nobody works.
     - In a storm, the heat's midday or a frost morning the workers are in.
     - With nothing growing, nobody is on the fields.
   - **At home:** whoever is not at work is home by US-291's rhythm, as a town family is:
     - one grown woman (or an elder) and one child by your home's door, with a walk to the well or the shop now and then;
     - in at night and in the rain;
     - in the festival's crowd on its day.
5. **A baby under 2 is carried indoors** (`MapView.InfantYears`): never drawn walking about, in your family and in the town's families. This was found in the Editor check: a newborn was drawn as the 8-year-old boy figure at the door.
6. **The Chronicle** has three new kinds, added at the end because the numbers are saved:
   - **`founderWedding` (25), once:** "You married Bimla of Bhawanipur."
   - **`familyBirth` (26), each birth:** "Your son Harish was born." For a birth in your family it replaces `firstChild`, which stays the town's first child, a settler's.
   - **`familyWedding` (27), each grown child's wedding:** "Arjun brought his bride home from Rampur.", "Asha married into a family in Rampur."

   The family's lines are pinned (the home's room bounds how many there are) and carry the names you gave.
7. **The away card** names a grown child's wedding as the Chronicle does, by the name you gave (`FamilyCard.WeddingNews`). It shows the child's own portrait on a match and a wedding.

## Consequences

- No save change: the Chronicle's kinds are numbers in schema 24's entries, and a town without a family never writes them. Golden replays don't move.
- Tests:
  - `FamilyViewTests.Section` (AC-12: the tree, each row opening its card, every *Why?* in the section, the Chronicle's three lines, the away card's wedding line).
  - `MapViewTests.FounderFamily` (AC-13: the wife and a son at work, outside away, her hours done, at home by the rhythm, a baby never drawn, in a storm and at night).
  - `PeopleArtTests.Wife` and `EveryPersonPictureIsRendered`, now 136 map pictures and 16 portraits (AC-16).

  Each AC test was broken once to see it fail. Spec 035 AC-16's test names are corrected to these.
- Editor check by scripted touch on the owner's Hamlet town. Captures are in `docs/art/s37-295-*.png`. Saves were restored and are identical.
  - Steps: the naming card at load, the away card, Dadi's letter, the wedding held (Bimla).
  - Set up by script: a grown son Arjun and radish sown at 8:00.
  - The season's close: a real birth (Harish) and his naming card.
  - The map: Bimla at work in her own look beside the hand, Arjun and the founder on the next field; at 18:02 Bimla at home by the door and Harish not drawn.
  - The tree, the rows with her portrait, her card from the tree, the Chronicle's two lines.
  - Checks: `SheetLayoutCheck` 70 sheets, 0 problems; `SpriteSizeCheck` 0 problems.
  - `RenderStats` at US-294's framing: 1,080 draw calls (+0.9%), triangles +0.9%. `Frame("all")` centred at −5.6 instead of −7.3 this time and read 1,227 there: a different view, not the story.
- Fixed at the owner's word, older than this story: `docs/planning/render-stats.json` had not been valid JSON since `9e9e69d3`. A pretty-printed reading broke `RenderStats.Record`'s comma join, which expects one reading a line (`{,`, and commas before `}`). The file is rewritten one reading a line (all 195 readings kept), and `RenderedArtTests.RenderStatsLogIsOneReadingALine` guards it (broken once on the old file).
