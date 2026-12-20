# 0260. US-312 as built: pollution and noise, the Pollution layer and the pollution limits

- Status: Accepted (waits for the owner's review of the story)
- Date: 2026-12-20
- Deciders: the owner (Preview 38); Claude
- Related: spec 042 §3.3, §3.4, §7, AC-5 to AC-7, AC-13; ADRs 0259 (plan check), 0258, 0143, 0130, 0129

## What was built

1. **One rule for every source (`SmokeRules`).** Six sources in `township.json` `emissions` (the old `smoke` block, renamed): the kiln (150 m), the generator (250 m), the food plant (300 m), the rice and oil mill (150 m), the truck depot (200 m) and the construction yard (120 m); each with smoke (land value, health) and noise (land value, happiness points) at its centre. Three bands (1, 0.6, 0.3 at a third, two thirds and the edge of the reach, by Manhattan metres), four caps (smoke 0.10 and health 0.08 as before; noise 0.05 and 3 happiness points). A source pollutes while its business stands open (the generator while it is not replaced by the grid). `LandValueRules` has a *smoke* and a *noise* part; `HappinessRules` takes the noise's points; `HouseholdRules` the smoke's health.
2. **The sixth policy.** `PolicyId.Pollution`, `treasury.json` `policies.pollutionLimits` (lag 1, Policies department, cut 0.5, compliance 0.05, inspector 2,000): the same machinery as the five, three slots, a season's wait after repeal. It halves each source's smoke and noise before the caps. Save schema 36: the sixth `PolicyState` is read from schema 36 and written (and hashed) only once used.
3. **Compliance.** At each close, in `CloseBooks` beside repairs, each open polluting business of yours pays 5% of its season's sales (Sales + Service income) from its own cash (overdraft first, like repairs), as the new account *Compliance* (5850, schema 36) on its own books; a business that sold nothing pays nothing; nothing closes a firm. A report line, a *Why?*, a cash-flow row.
4. **The Pollution layer.** `OverlayKind.Pollution`: the worse of smoke and noise on each acre against its cap, five steps of one soot-brown hue (`SmokeRules.Step`), a clean acre untinted; greyed until a source stands (it still opens, saying why). The smoke hatch left Coverage (its mesh, `OverlayVm.Smoke` and four strings deleted). The tap card lists each source's smoke and noise at the acre, then the total after the caps, and says when the limits halved it; its *?* opens a words-only *Why?* (distance, reach, share, the caps, the limits). The placement ghost and the founding card count smoke *and noise* for the plant and the other sources as for the kiln; the buffer rule's refusal adds the source's reach.
5. **The policy's row.** *Saves, today* (the value kept on the acres you own near a source, and the health homes keep) and *Costs you, today* (each business's estimate from last season's sales, and the town's inspector), each with a *?*; with no source, the note "No factory has opened yet. Nothing to limit."
6. **Found on the way.** (a) `food_plant` had been inserted in the middle of `businesses.json`'s types in US-162; types are saved by index, so the older fixture saves (`MigrationTests.EverySchemaLoads`, `Schema33_Employers`) loaded a construction firm as a plant. It is now the last type. (b) The plant's books spoke of the mill ("Grinding fees", "Atta and bran sold"): it has its own sales and cost lines and no fees line. (c) The Why? with one long row broke into vertical text: the caps are four short rows.

## Differences from Preview 38

- The founding card is the usual confirm card with one sentence (acres, yours, homes, time) and no "average land value" row.
- A source row's two effects share a line when they fit and wrap otherwise (the labels are the business's own name).
- The policy's two lines are rows with a *?* under the policy's row, as the preview's text lines.
- A kiln open in the Monsoon still pollutes (spec 042 G15 said "shut for the Monsoon"; the map reads what stands).

## Checks

`EmissionTests` (6), `EmissionViewTests` (6), `PolicyTests.PollutionLimits`; the kiln, generator, treasury-content and overlay tests take the banded numbers; Sim.View 668 and Game.Services 9 pass; Sim.Core's related subsets and the migration tests pass (the schema 36 fixtures wait for the sprint's end). Editor by scripted touch on the owner's town (the chooser, the layer, a tap before and with the limits, the Why?, the policy row and its enact card, the plant's books with the compliance line); `SheetLayoutCheck` 125 sheets, 0 problems; render statistics no growth; saves restored and identical; captures `docs/art/s45-312-*.png`.

## Flagged

- **Balance is T4's:** the bands halve the kiln's and the generator's old reach on average (ADR 0259 G19); the pace and archetype checks at the sprint's end re-read them, and AC-12's money-loop check flips the policy each season.
- The plant's picture does not smoke yet (no new art in this story).
