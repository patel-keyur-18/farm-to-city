# Sprint 45 build: tenders, council votes, the food processing plant, pollution and noise

> The Development build and its device checks wait for the end of Phase 4A (owner, 2026-12-13). This list is for the Editor now and the device later; rows marked *Device only* need the phone.

- **Build:** the Sprint 45 code, from branch `sprint/45-tenders-votes-plant` or `main` once merged
- **Built from:** commit `<fill in when built>`
- **Device:** iPhone 13
- **Tested by / date:** the owner, `<date>`
- **How to install:** `how-to-build-ios.md`. Quit Xcode before building.

## Before you install: keep your town safe

1. In the old app, go to Menu → Settings → **Export** and keep that copy.
2. **Install over the old app. Don't delete it first.**
3. This build moves your save to schema 36. Nothing is lost; a town that is not yet a Town loads as it was.

## What this build changes

- **Tenders (US-167).** On the council's building work your construction firm can bid 85, 90 or 95% of the council's own price against two secret outsiders. Favouring your own land (works that raise it, widening the plan onto your parcel, winning a tender) builds a conflict score; a high score risks a newspaper scandal that costs approval and can hold a grant.
- **Protests and council votes (US-311).** Under a hostile council a budget change you make waits for a vote that passes with the council's approval as its chance; an unanswered petition becomes a protest for up to 4 closes.
- **The food processing plant (US-162).** From the Town, on a ready estate plot with the grid: chips, cornflakes, fruit pulp and packed milk. Three sizes; the valley's daily limit is once, twice or three times for small, medium and large.
- **Pollution and noise (US-312).** The kiln, generator, plant, rice and oil mill, truck depot and construction yard lower land value, health and happiness around them, less with distance. A **Pollution** layer in Overlays shows it; the sixth policy, *Pollution limits*, halves it and costs your polluting businesses 5% of their sales.

## Checks

| # | What to try | What to expect | Device only | Result |
| --- | --- | --- | --- | --- |
| 1 | Open the app with your town | It loads as it was, nothing lost | | PASS (Editor, 2026-12-25) |
| 2a | A civic plot's sheet (community hall) with your construction firm open | *Who builds it*: the masons' price beside your three bids and the chance each wins; *Don't bid* | | PASS (Editor, 2026-12-25) |
| 2b | Bid 85% | A card of six rows, the chance, never the result; then a toast with the outside bids; won or lost the work is built | | PASS (Editor, 2026-12-25) |
| 2c | Widen the town plan onto a parcel you own, or pay for a work that lifts your land | The conflict score on Town life rises with the reason; each row has a *?* | | PASS (Editor, 2026-12-25) |
| 2d | Let the score pass 40 and close seasons | A newspaper card (scandal): approval falls; above 70 the next district grant waits one close | | PASS (Editor, 2026-12-25) |
| 3a | With a hostile council change a department's budget | The strip says the chance ("55 in 100 pass") and offers *Put to the council* | | PASS (Editor, 2026-12-25) |
| 3b | Put it to the council | A vote card (each change, approval, chance); a toast with the result | | PASS (Editor, 2026-12-25) |
| 3c | Leave a petition unanswered under a hostile council | It stays open as a protest (red note) for up to 4 closes; Promise and Decline still work; people gather at the council hall | | PASS after a fix (Editor, 2026-12-25) |
| 4a | Menu → Businesses → start a food processing plant (Town; a ready estate plot with the grid built) | Plan sheet: the plot's checklist includes *Power: the grid* with the way to build it, each line's margin, the valley's limits "for a small one" | | PASS (Editor, 2026-12-25) |
| 4b | Found and staff it; wait a day | Its sheet: crew, yesterday's figures, four lines each with *Set*; a line's sheet shows your own crop steps and the valley's limit for its size | | PASS (Editor, 2026-12-25) |
| 4c | Stop the grid | The plant is idle, the crew still paid, a red banner and one bell line | | PASS after a fix (Editor, 2026-12-25) |
| 4d | Open its Books | The lines say chips, cornflakes, pulp and milk sold (not the mill's words); no *Grinding fees* | | PASS (Editor, 2026-12-25) |
| 5a | Overlays | A seventh tile, *Pollution*: greyed ("no factory, kiln or generator yet") until one stands | | PASS (Editor, 2026-12-25) |
| 5b | Pick it with the plant open | Five soot-brown steps on acres near it, a key with Faint to Severe; Coverage has no red hatching | | PASS (Editor, 2026-12-25) |
| 5c | Tap an acre near the plant | A card: *Heavy*, each source's smoke and noise there, the total; *?* opens a words-only *Why?*; *Open the acre* | | PASS (Editor, 2026-12-25) |
| 5d | Menu → Town → Taxes and policies → Policies | *Pollution limits* with *Saves, today* and *Costs you, today*, each with a *?*; with no factory "No factory has opened yet. Nothing to limit." | | PASS (Editor, 2026-12-25) |
| 5e | Enact it; wait two closes | The card says first paid at the close and works from the season after; then the layer and the card show halved figures; the plant's Books gain a *Compliance* line (5% of its sales) | | PASS (Editor, 2026-12-25) |
| 5f | Found a food plant, mill or kiln on an acre beside homes | The confirm card says its smoke and noise lower land value on N acres, M of them yours, and the health of K homes; a refusal for homes beside industry names the source and its reach | | PASS (Editor, 2026-12-25) |
| 6 | Open every new sheet at Text size 80, 100 and 125% (Menu → Settings) | Nothing clipped or overlapping | | PASS (Editor, 2026-12-25) |
| 7 | Frame time over the plant's estate and the layer | Both p95s within ADR 0094 | Yes | **PASS** (the owner, 2026-12-25; ADR 0319). Farthest zoom: main p95 4.62 ms, GPU p95 7.50 ms, 60.0 fps, 0.00% over 25 ms. Default view: passed, figures not given |
| 8 | Close and reopen the app with the plant, the policy and the layer used | Everything as left; a 72 h away catch-up is fine | Yes | **PASS** (the owner, 2026-12-25; ADR 0319) |

## What to report

The screen, what you did, what you saw, what you expected, and a screenshot. Anything you could not understand without help.
