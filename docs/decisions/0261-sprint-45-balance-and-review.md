# 0261. Sprint 45 balance and the independent review

- Status: Accepted
- Date: 2026-12-20
- Deciders: the owner (G20: option A); Claude
- Related: spec 042 §3.1, §10 (G20), spec 040 AC-12 and AC-14, spec 041 AC-13; ADRs 0253, 0257, 0258, 0260

## The plant's balance (T4, G20)

On 200 seeds a hired plant (no crop of your own, base prices) earned about 8,000 a season when small and lost 3,22,000 and 5,05,000 when medium and large: the valley's daily limit was the same for every size, so a bigger plant had only more wages. The owner chose option A: **the valley's daily limit grows with size (×1, ×2, ×3: a wider catchment)** and **the four goods' prices rise about 9%** (chips 64→70, cornflakes 76→83, fruit pulp 114→125, packed milk 75→82; 2.2, 2.1, 1.7 and 1.4 times their inputs). `PlantRules.Valley`; the plan, the plant's sheet and the *Why?* show the limit for the size. Measured on 200 seeds (`GateTests.PlantTargets`): small 88,817 a season (payback 10.1 seasons), medium 1,95,504 (8.4), large 2,90,373 (9.3), all inside spec 042's bands. ADR 0257 G14's "plant size buys capacity for your own crop, not more valley volume" is superseded.

## The sprint's gates (all in the full Sim.Core run: 1,332 pass)

- **Lots buyer** (spec 040 AC-14, G17), 200 seeds: a same-moment buy and sell costs 2,000 on average and never gains; a bond held with an early sale leaves 8,890 in cash over the principal (the coupons); the treasury pays nothing but the lots' own flows (`GateTests.LotsBuyer`).
- **Tender loop** (spec 041 AC-13), 200 seeds: 440 of 600 works won at 85%; each win strictly below the council's price; your firm paid exactly the winning price; the council paid your firm less than its own price for the same works; your worth rises by no more than the council paid (`GateTests.TenderLoop`).
- **Plant and policy loops** (spec 042 AC-12), 200 seeds: lines switched every day, the limits enacted and repealed at the closes (in force and compliance charged on every seed), the plant closed and founded again: never more than 0.00% richer than leaving it alone; a plant founded and closed at once never returns more than it cost (`GateTests.PlantAndPolicyLoops`, `PlantFoundAndClose`).
- **Favour-myself bot** (spec 041 AC-13), 56 seeds that polled (`FTC_ELECTION_SEEDS`, default 60): the bot buys three acres by the tower, widens the plan onto them and tenders; it ends 0.9% richer than the fair bot, with a conflict score of 19 against 0, and loses the same 17 polls. **Flagged:** its one widening stays under the scandal bar (40), so it does not lose *more* polls here; the test asserts "at least as many", a real conflict score and the 20% bound. A harsher favouring bot needs the real Town bot (Sprint 46).
- Elections (the stand-in competent bot): 17 of 56 polls lost, 0 with the Town gate's jobs line.

## The independent review (Opus 5.5, high effort)

22 findings, 14 important. Fixed: a won road tender is now a *Related party* entry in the town's books (`tender:road_*`) and each road has its own outside-bid draws; a road's share *Why?* reads the road's share; the widen and pave-road cards show the points they add; the generator's sheet and *Why?* say its figures are at its centre and add noise, the bands and the limits; the plant's *Why?*s, plan note and books use the plant's own words; the construction firm's, trucks' and buses' income is *Work done*, *Hauls* and *Fares* (not "Grinding fees"); band parsing no longer depends on the device's culture; the schema 36 fixture writer is frozen once schema 37 exists and the industry fixture holds a conflict score; the tender, favour-myself, plant-and-policy, selling and lots tests were made to assert what they claim; stale text, comments and docs (spec 040 AC-14, spec 042 G15 and ratios, the GDD's firms-leave and scandal lines, planning statuses, ADR statuses) corrected.

**Flagged, not changed:** the plant uses your own crop without the "only while it pays" check (your setting is the choice); a plant founded before a dairy takes your milk first in list order (spec 042 says the dairy first); the plant's `valleyKg` duplicates `region.json`'s `traderBuyPerDay`; emission source ids are not checked against business type ids; `PlantState.PowerDue` is saved and never set; `mark_hatch` stays in the art inventory; the scandal's approval drop emits no event; a household under two protests shrinks the map crowd; share rows clone the town on every sheet build (measure on the device at the end of Phase 4A); a held grant is paid back as untied.
