# ADR 0277: US-316 as built, the hardware store and steel

Date: 2026-12-22. Status: accepted (the owner approved the story, 2026-12-22). Plan check: ADR 0276. Preview 45 (approved; the plan counts villages only).

## As built

- `HardwareRules` (sim): a day's supply (4,000 bricks, 40 bags, 40 × 0.1 m³ timber, 800 kg steel) on district credit at 0.87; your build takes it at cost at the start
  (`ConstructionRules.Quote`), builders take its share of each draw by price and stars (price counts 4×), villages buy 40,000 a day at 18:00, the kiln's leftovers go first.
  State in `Business.Hardware` and `BuildProject.Steel`/`TownshipState.TakenSteel`, save schema 38, hashed once used. Numbers in `businesses.json` (last entry) and `township.json`.
- Steel (600 kg a day, 60 a kg) in the pucca upgrade, pucca new, the haveli and the water tower, at about the same total.
- One store only; `BusinessTypeDef.OneOnly` (also the crewed businesses) hides *open another* on their sale sheet (it was offered and then refused).
- Screens: research, plan, Today, Settings (four price levels, the current one gold), Why cards, the build card's "From your store" line, steel and your store on the materials sheet, the
  progress sheet's unlock line. No Orders tab (it does not sell to other businesses on terms).
- Art: two pictures (`hardware_store_s`, `hardware_store_building_s`) from `real_business.py`.

## Measured

- `GateTests.Hardware` (16 seeds; 200 at the sprint's end): growing town 21,030 a season, payback 5.7; villages only 2,041, never a loss (a festival day shuts the store, so the plan's
  villages-only 6,000 is high by about a day's custom). Your own build and a close leave you no richer.
- `SheetLayoutCheck` 113 sheets at 80, 100 and 125%: 0 problems. Render statistics: no metric grew over 10%.
- The village-view triangle carry-in (ADR 0274): triangles swung 8,799, 10,190, 8,656, 11,949, 10,598 across the last five readings with draw calls flat at 300 to 350; a sprite is only a few
  triangles and visible sprites rose by 17 in the 38% step, so the rise was the town's state (crop tiles), not art.
