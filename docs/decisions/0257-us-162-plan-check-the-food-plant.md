# 0257. US-162 plan check: the food processing plant

- Status: Accepted
- Date: 2026-12-20
- Deciders: the owner (G8 to G14, each A); Claude
- Related: spec 042 §3.1, §3.2, §10; ADRs 0226, 0236, 0238, 0239, 0230

## Context

Spec 042 was approved before any of its code. Reading §3.1 and §3.2 against the rice and oil mill's code (`MillTradeRules`, `CrewRules`, `LandUseRules.Missing`, `region.json`) found seven gaps, closed one per message.

## Decisions

1. **G8 The machine.** A new `PlantRules` and `PlantState`, reusing the crew and wages, the power bill, haulage and the day's settlement pattern. The mill's state has two hard-wired lines (`OwnPerDay`, `OwnSecondPerDay`, `ShareToday`) and villagers the plant has no use for; generalising it would reshape the mill's saves and goldens for no gain.
2. **G9 Fruit.** One line takes banana, papaya, guava and mango: your own by the daily setting, cheapest first, then the valley's cheapest first, each only while it pays (margins per kg of fruit at pulp 114: papaya +46, banana +41, guava +31, mango +20).
3. **G10 Milk.** Bought from the neighbours like the dairy (co-op price + 2, about 59.5 against 71 at the wholesaler: +11), after your stall and your dairy, only while it pays.
4. **G11 Selling.** Your kirana (chips, cornflakes, packed milk) first at market price, then the village's small demand (chips 40 kg, cornflakes 20, pulp 10, packed milk 30 L a day, placeholders), then the wholesaler at 0.95.
5. **G12 The grid.** A new plot need, *the grid*, on any plot including the estate's (which otherwise "lack nothing"): the grid work built and not switched off. Without it the grid's only job would remain homes and AC-1 and AC-3 would test nothing.
6. **G13 Art.** A new Blender model in `real_business.py` (a packing hall: steel roof, loading dock, stainless tanks, a small boiler stack, cartons in the yard), three sizes open and going up, four goods icons in `real_icons.py`; the medium plant is rendered first and shown to the owner in Preview 37 before the other five pictures and the icons.
7. **G14 What it can buy.** Per line, bought input a day is limited to the region's daily trade volume for the good (`traderBuyPerDay`: potato 3 t, maize 2 t, the four fruits 0.8 t together; milk 500 L); your own crop is not counted against it, only by the daily setting and the plant's capacity. Without it the mill's unlimited-agent rule would let a 15 t plant press 27 lakh a season out of cheap fruit against a 50,000–1,50,000 target (per kg of input: chips +7, cornflakes +15, milk +11, papaya pulp +46). At the limits a small hired plant's valley margin is about 3.4 lakh a season against about 3.7 lakh of wages: the T4 balance pass tunes the prices on 200 seeds to the spec's bands and flags any price or limit that has to move.

## Consequences

Spec 042 §3.1, §3.2 and §10 are amended in the same commit (no GDD change). Plant size mostly buys capacity for your own crop, not more valley volume (changed at Sprint 45's balance pass: the valley's limit now grows with size, ADR 0261). New goods are appended to `goods.json` (saves are migrated the way the Township's goods were); the plant's state is hashed once a plant exists; schema 36 carries it.
