# 0293. US-323 as built: the founder's bungalow

- Date: 2026-12-23
- Status: Proposed (waits for the owner's approval of US-323)
- Deciders: Claude (as built); the owner (Preview 52, ADR 0292)
- Related: spec 037 §3.7, ADR 0291 (plan check), ADR 0292 (two garden beds), ADR 0210

## Decision

- A `bungalow` step after the haveli (`buildings.json`), built as the `founder_bungalow` construction kind (`township.json`) with two new fields, `fittings` and `direct`.
- The confirm card adds a fittings row (and what your hardware store saves), says everything comes straight from the district, and that the house earns nothing, with what the same money would let for as pucca flats on the home's acre. The *Why?* says the same.
- Bots build it only with 10,00,000 left over.
- Every home keeps two garden beds (ADR 0292); a town that had four keeps the first two when it loads.

Differences from Preview 52: with your store open the card also shows the materials it supplies at its cost (today's existing row).

Also fixed: the haveli's build card showed a "Your firm" line although your firm never builds your home.

## Checked

`HomeTests` (`Bungalow` = AC-16, `BungalowFittings_YourStore`, `FourBedTownLoadsWithTwo`, `BotsKeepTenLakhBeforeTheBungalow`), `HomeViewTests.Bungalow_Card_And_Why`, `ConstructionTests.Cost`, `FarmArtTests.FounderHomes`. Editor by scripted touch: the haveli with two beds and the tulsi by the door, the row and its *Why?*, the card (with and without your store, and scrolling at 125%), the site, the finished bungalow, the row before the Town. `SheetLayoutCheck` clean at 80, 100 and 125%.

AC-19: the reading flags batches +10% and pixels +15% against US-324's, from a different season and crops. The same scene with and without the bungalow, the flats and the shop-house reads the same (1,200 draw calls both), so their art adds nothing measurable.
