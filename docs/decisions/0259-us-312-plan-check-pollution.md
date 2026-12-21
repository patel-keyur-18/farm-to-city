# 0259. US-312 plan check: pollution, noise and the limits policy

- Status: Accepted
- Date: 2026-12-20
- Deciders: the owner (G15 to G19, each A); Claude
- Related: spec 042 §3.3, §3.4, §10; spec 025 §3.3, §3.4; ADRs 0129, 0130, 0133, 0143, 0257, 0258

## Context

Spec 042 §3.3 and §3.4 were approved before code. Reading them against `SmokeRules` (kiln and generator, flat), the Coverage overlay's smoke hatch, the buffer rule's refusal and the five policies found five gaps, closed one per message.

## Decisions

1. **G15 When a source pollutes.** While it stands open (a kiln or plant that is closed or still being built, or a generator the grid replaced, takes nothing; a kiln open in the Monsoon still counts), not by the day's output: the player can read the map and plan a plot from what stands.
2. **G16 Compliance.** Under the pollution limits each of your polluting businesses (kiln, food plant, rice and oil mill, truck depot, construction yard) pays 5% of its season's sales at the close from its own cash, as a new expense account *Compliance* in its own books (save schema 36). Overdraft allowed, a firm is never closed by it, a business with no sales pays nothing.
3. **G17 The map.** A Pollution layer of its own in the chooser (the worse of smoke and noise per acre, five steps, one hue, one mesh), locked until the first source stands; the smoke hatch inside Coverage is removed so Coverage is about services only; a tap card lists each source reaching the acre with its smoke and noise there and whether the limits halve it; the buffer rule's refusal names the source and its reason.
4. **G18 The policy's sheet.** The sixth policy (`pollutionLimits`: cut 0.5, compliance 0.05, inspector 2,000, lag 1) in the Policies department with spec 022's machinery. Its sheet shows a saving (land value kept on the acres you own near a source, homes spared a health loss) and a cost (the inspector, compliance by business), each with a *Why?*, worked out live; with no source standing it says "No factory has opened yet. Nothing to limit." and warns that adopting it only costs money.
5. **G19 Bands for the old sources.** The three bands (1, 0.6, 0.3 at a third, two thirds and the edge of the reach) apply to every source. Over a footprint the average is about 48% of a flat value (1/9 of the area is in the first band, 3/9 in the second, 5/9 in the third), so the kiln's and generator's spec 025 figures become *centre* values and hurt the town about half as much as before. Their caps stay. US-243's and spec 025's tests take new numbers; the balance pass at the sprint's end re-checks the kiln.

## Consequences

Spec 042 §3.3, §3.4 and §10 are amended in the same commit (no GDD change). `township.json` `smoke.sources` become `emissions.sources` with smoke and noise per source; `SmokeRules` is generalised (sources, reaching, bands, caps, limits). One new account (*Compliance*) enters schema 36, already open this sprint. Preview 38 shows the layer, the tap card, the buffer refusal and the policy's sheet before any UI code.
