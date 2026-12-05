# 0207. Spec 034: names, the founder's home, the loader and people indoors

- **Date:** 2026-12-04
- **Status:** Accepted (the owner, 2026-12-04; eleven gaps closed one per message). Amended by ADR 0210 (the home taxed by its step and able to burn) and ADR 0211 (labourers shelter by the home's front; open shops and a festival stay out at night)
- **Spec:** 034; spec 035 to come

## Context

After Sprint 35, and before the Phase 3.5 Development build, the owner asked for four changes:

- naming the founder (and his family);
- naming the town, each once more for coins and then locked;
- a custom loading screen in place of "Made with Unity";
- upgrading the founder's home era by era.

He later added a fifth: people should not stand at their doors all day.

The founder's home upgrade was in F21.4's backlog (the owner, 2026-11-29, at US-278), held until the art was done. The founder had no name in the sim (`FounderState` holds his diet, hours, fatigue and health). Town names were made from the slot ("Town {n}", spec 031). The boot does everything in one frame of `GameRoot.Awake`, so nothing can draw meanwhile. People at home were drawn at their doors from 7:00 to 19:00 whatever the weather, and the founder and hands stood at their doors all night.

## Decision

1. **The family (option B):** the founder marries once (his wife ageless with him), and children are real citizens who age, go to school and work. The founder never dies and there is no succession. This is its own spec, 035, in Sprint 37. Its ADR amends ADR 0003 then.
2. **The founder is a man,** named with the town on one card before Dadi's letter, with suggestions and a dice. A woman founder is backlog.
3. **Names are free on the card only,** then one paid change each, then locked:
   - The founder costs 5,000 and the town 20,000, × the price index, from the wallet into account 5290 *Name changes*.
   - With too little cash the change is locked.
4. **The names live in the sim state** (save schema 26, hashed once set), with the town's name copied to `summary.json`. An older save gets the card once, free.
5. **Name rules:**
   - 2–16 Latin letters (accents, space, hyphen, apostrophe and period allowed), tidied.
   - The two towns' names differ.
   - No bad-word filter.
6. **Unity's splash off** by one approved ProjectSettings commit (ADR 0206).
7. **The loader:**
   - A farm-to-city panorama, with a bullock cart on a road-bar and one wisp of smoke. Little motion (the owner).
   - Honest step words and a Codex tip.
   - At least 1 s on screen, then a 0.3 s fade.
   - The boot split over frames, and the away catch-up in 6 h slices as one away period, bit-identical.
8. **The home ladder:**

   | Home | Era | Cost | Build |
   | --- | --- | --- | --- |
   | Khaprail | Hamlet | 45,000 | 24 h |
   | Pucca | Village | 1,40,000, bricks from your kiln at cost | 48 h |
   | Haveli | Township | a materials project like the pucca upgrade ×2, about 3,50,000 | 96 h |

   - Store: 2,000 / 2,500 / 3,000 / 4,000 kg. Beds: 2 / 2 / 4 / 4. Both are included in the price (the owner).
   - Rest: 0.80 to 0.95. Family room: 4 / 6 / 8 / 12 (read by spec 035).
   - Livability +2 / +5 from the Township.
   - Capitalised onto the home. Protected, never on fire and never taxed (amended by ADR 0210: taxed by its step and able to burn, insurable; still never seized).
9. **People indoors** (a drawing rule only):
   - Everyone is in at night.
   - The family is out mornings and evenings, and one hour in three at midday.
   - Light rain sends the family in. Heavy rain and storms send everyone in, with labourers under the verandah (amended by ADR 0211: labourers from outside wait by the home's front).
   - Everyone rests through a heatwave's afternoon, and frost mornings start at 8:00.
10. **Plan:** Sprint 36 is spec 034 (US-288 to US-291, 26 points), Sprint 37 is spec 035, and Sprint 38 is the Phase 3.5 Development build.

## Consequences

- Save schema 26.
- Golden replays are unchanged: every new field is hashed only once used.
- New art: three homes and their build sites, the loader panorama with the city skyline, and the launch image, shown in Previews 44 to 46 before any UI or render code.
- The GDD's founder and yard text now names the founder and the home ladder.
