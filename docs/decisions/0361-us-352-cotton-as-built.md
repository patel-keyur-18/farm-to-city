# 0361. US-352 cotton as built

- **Date:** 2026-12-28
- **Status:** Accepted with the story (the owner approved Preview 84 before the screens' code)
- **Related:** ADR 0341 (§7 the textile mill with cotton), 0084 (the crop ladder), 0085 (dry soil); spec 050 §3.1, §7 and AC-1, AC-2

## As built

1. **A field crop like the others**: sown in the Monsoon only, 48 hours, 225 kg a crop at every factor 1, its seed always bought. One new optional field, `era` (cotton: `village`), and one rule that reads it, `FarmRules.Opened`.
2. **Before the Village** only the crop calendar shows it, marked *from the Village*, and its page opens with *Opens · From the Village*. The sow sheet, a hand's own pick and his *Other seasons* list, the seed to buy, the truck's room and Dadi's season letters leave it out.
3. **The calendar has a line of its own for it**, *About 2 d*: with the 15-hour crops the line read "15–48 h".
4. **Two first figures tuned** (spec 050's defaults updated, ADR 0027). At 3.5 hours of work and a Monsoon price above its base, cotton beat every other Monsoon crop, and the crop ladder's balance rule failed.
   - Work: 4 hours a day an acre, as rice.
   - Season factors: Spring 1.05, Summer 1.08, Monsoon 0.91, Winter 0.96 (cheapest when the valley picks it).
5. **Save schema 45.** A new crop and its goods change what is drawn, so an older town's history can't replay and it becomes its own replay base, as schema 13 did. Schema 44's fixtures are frozen.
6. **Pictures:** the field at four stages and the cotton icon. The icons' memory limit goes from 7.5 to 7.6 MB for it.

## Measured

| | Cotton | Rice |
| --- | --- | --- |
| An acre a season at every factor 1, seed paid | 28,631 coins | 29,140 coins |
| An acre a Monsoon with real weather and full care (30 seeds) | about 22,400 (two crops of 11,191) | 24,032 |
| Its water factor in a Monsoon | 0.82 (it likes drier soil) | 0.96 |

The farm bots with a fixed crop for each season still sow rice in the Monsoon. The random and longest-crop bots sow cotton, and so may a hand told to choose. No bot grows it on purpose or builds a mill yet: that is US-358's (Sprint 58), with the rest of 4B's bots.
