# 0258. US-162 the food processing plant as built

- Status: Accepted (waits for the owner's review of the story)
- Date: 2026-12-20
- Deciders: the owner (Preview 37); Claude
- Related: spec 042 §3.1, §3.2, §7, AC-1 to AC-4, AC-11, AC-13; ADRs 0257, 0236, 0238, 0239

## What was built

1. **The plant (`PlantRules`, `PlantState`).** A crewed business of its own type (`food_plant`, era Town, industrial, needs road · the grid · water), three sizes (10, 20, 30 posts; 15, 32, 50 t a day; 3,60,000 + 5,40,000, 6,60,000 + 9,90,000, 10,80,000 + 16,20,000), 7:00 to 19:00, a head hired. Each open hour adds capacity while the grid works (`PlantIdle` on the first idle hour; the crew is paid either way); at 19:00 the day settles: each line that is on takes your own input by its setting, then the valley's up to its daily limit (potato 3,000 kg, maize 2,000, the four fruits 800 together, neighbours' milk 500 L) only while it pays, the best margin first until the capacity is full; chips 0.25, cornflakes 0.5, fruit pulp 0.6667 and packed milk 1.0 a kilo of input. Your own milk reaches it at the 6:00 milking (`MilkIn`) by its setting, cheapest fruit first for the fruit line. A change to a switch or a setting counts from the next settlement (`NextOn`, `NextOwn`). `SetPlantLine` and `SetPlantOwn` are everyday commands.
2. **The grid is a plot need (`PlotNeed.Grid`).** `LandUseRules.Missing` asks for the grid even of an estate plot (which otherwise lacks nothing): the plant is refused with `PlotNotReady` until the grid works.
3. **Goods and shops.** Four new goods (chips 64, cornflakes 76, fruit pulp 114, packed milk 75), the region's demand (40 kg, 20 kg, 10 kg, 30 L), the village's list, and the kirana stocks chips, cornflakes and packed milk (its staple shares rebalanced to 100%: atta 0.32, rice 0.22, lentils 0.09, ghee 0.05, rusk 0.04, pav 0.09, paneer 0.05, curd 0.04, chips 0.05, cornflakes 0.02, packed milk 0.03; two Kirana tests' figures updated).
4. **Save schema 36** (`Business.Plant`, hashed once a plant exists); `PlantState` holds both the settings in force and the next.
5. **Screens (Preview 37).** The plan sheet (the plot's grid with the way to build it, each line's margin, the valley's limits, three sizes whose *Plan* is greyed until the grid is built), the plant's sheet (workers, yesterday's used, made, sold, left before wages, kept back for shops, the four lines each with a *Set* button), a line's sheet (the switch, your own crop none · 500 kg · 2 t · all you have, the valley's limit, the "would lose" lines, the settlement note), the idle banner and bell line, every number's *Why?*; Blender models (three sizes, open and going up, in `real_business.py`) and four icons (`real_icons.py`); the picture follows the size.

## Differences from Preview 37

- The plant's sheet shows one *Sold to the wholesaler* total and *Kept back for shops* (what the kirana and the village take stays in the plant's stock and sells in the morning's rounds): the kirana and village sales are not separate rows.
- No separate "can't open yet" card: the plan sheet says so on its Power row and greys the size buttons.
- The idle banner is the sheet's green banner with its red-toned text colour left plain (banners have one colour).
- Own-crop steps are none, 500 kg, 2,000 kg, all you have.

## Checks

`PlantTests` (8), `PlantViewTests` (5), Sim.View 663 and Game.Services 9 pass; a Sim.Core subset passes (the full run is at the sprint's end). The Editor by scripted touch on the owner's town taken to the Town with a plant (saves restored and diffed identical): the plant's sheet, a line's sheet (a choice made, the sheet staying open), the idle state and its bell line, the picture on the estate; `SheetLayoutCheck` 127 sheets, 0 problems; render statistics no growth. Captures `docs/art/s45-162-*.png`.

## Flagged

- **Balance is T4's.** At the valley's limits a hired small plant's margin is about 95,000 a day (3.8 lakh a season) against about 3.7 lakh of wages: it breaks even on the valley alone and earns by your own crop. The spec's band (50,000 to 1,50,000) needs the T4 pass on 200 seeds.
- Bought fruit follows each fruit's own season in availability as well as in price (owner, 2026-12-20: `PlantRules.InSeason`; a line's sheet says "out of season: none is sent"); your own stored fruit is not subject to it.
- A tap on the plant's picture opens the business's card as the mill's does; its smoke arrives with US-312.
