# 0345. US-347 as built: everyone has a name of their own

- **Date:** 2026-12-27
- **Status:** Accepted (the owner approved Preview 74; the story waits for the owner's review)
- **Related:** ADR 0341 §4 (names), 0070 (a bride moves in, a daughter marries away), 0207 (the founder's name), 0213 to 0216 (his family); spec 048

## Context

The town had 40 first names and no family names, so a town of 1,100 people held some 27 of each: a family could have two brothers called Naresh.

## What was built

1. **The lists** (`people.json`, the spec's annex): 300 men's and 300 women's first names, 150 family names, seven naming customs with their shares, and 121 pairs of a first and a family name never given together (the 120 of the annex and Mohan Reddy, one of the game's rivals).
2. **`PersonName`**, a first and a family name together, wherever a name was a number: people, hands, neighbours, applicants, workers, posts, reports, events and the Chronicle's lines. The compiler then showed every place that shows one.
3. **`NameRules`** is the only rule that reads a family name (`NameTests.NothingReadsIt`). A new family takes the least used family name of a custom drawn by its share; a new person the least used first name nobody of that family name has. A random stream of its own, so no other draw moves. Newcomers are a man or a woman first, half and half, and the name follows.
4. **Families** as spec 048 §3.3: a child and a bride carry the husband's name, a daughter who marries away takes hers there (the news still calls her by her own family's), a son keeps his. The founder's household carries his name as he typed it, so a later change shows everywhere at once.
5. **Older towns** (save schema 42, shared with US-344): named once, on the saved state before anything else in it is touched. Related households share a name; of two alike in a family the younger gets a new first name; a hand who is a citizen stays one person; the Chronicle's lines follow. The town becomes its own replay base.
6. **The founder's family name:** a third box on a new town's card, one card in an older town, a row in *You and your family* while there is none, and one paid rename for either name or both. The dice (found in the Editor, "Joseph Randhawa"): a first name brings a family name that belongs with it, never over one the player typed, and the family die always turns.

## On screen (Preview 74)

- The full name where somebody is introduced: their card, the hiring board, lists, letters' titles, the Chronicle, phone notes.
- The first name on buttons, on a family's own page and tree, and once a text has given the full one.
- A family is "The Verma family"; two of one name on a page also say whose: "The Verma family (Shankar)". How many people live there moved to the row's second line.
- The Town page's ribbon stays "Mayor Sanjay": two long names and a town's would not fit.
- The naming cards' texts are shorter, so that three boxes fit at 125%.

## Consequences

- Any new record of a person holds a `PersonName`, and a view asks `PeopleWords.Name` or `First` for it.
- The lists may be added to at the end, never reordered: the Chronicle keeps a name by its place in them, as it always has.
- The clinic's own record of its doctor keeps a first name only; nothing shows it (the doctor is a citizen).
- A past season's report shows the people of its day by first name only.
