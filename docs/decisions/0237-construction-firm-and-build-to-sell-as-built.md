# 0237. The construction firm and Build to sell as built (US-305)

- Status: Accepted (owner approval of the stories' previews 11, 12 and 15, 2026-12-12; the story review passed 2026-12-12)
- Date: 2026-12-12
- Deciders: Keyur Patel (G14, G15, G16 and the previews), Claude
- Related: spec 038 §3.4, §3.5, ADR 0226, ADR 0236, ADR 0230
- GDD sections: Businesses, City building

## Context

US-305 builds the construction firm (a crewed business on an estate plot) and Build to sell (the GDD's real estate developer). Three gaps were closed with the owner one per message, and the balance run found a bug in the order of the season close.

## Decision

1. **G14.** A build takes all its mason-days from the firm's pool or none; with too few left it is built by masons or the gang as today, and the card says so.
2. **G15.** A cancelled build keeps the firm's pay: the days were used.
3. **G16.** Every build card has one line about the firm: it takes the build, or why not (no foreman, closed, short of mason-days, the council's work before tenders).
4. **The builders at the close.** The households' close (where builders buy an acre and start building) runs before the new season's crew wages are paid. The firm serves a builders' build then if the crew was paid for the season that is closing; the work counts in that season's books, drawn from its pool, and the pool is refilled afterwards. Before this fix the firm never served the builders at a close, so a growing town paid it nothing at the builders' rate.
5. **Balance (200 seeds, base prices, hired foreman, last closed season).** Outside work only: small 14,468, medium 46,468, large 88,468 a season. With a town that keeps the firm as busy as one builders' acre a season: 58,468, 90,468 and 1,32,468, paybacks 5.1, 6.1 and 6.8 seasons. Spec 038 §3.4's "about 10,000 outside, 66,000 usual" holds for the small firm. A house built to sell adds to net worth the 10% margin, the firm's saving on its masons and what the half acre is worth over its book (about a fifth of the price at the start); `GateTests.Employers` (`FirmTargets`, `FirmFoundAndClose`, `BuildToSellGainIsTheMargin`).
6. **Art (Preview 15).** Seven pictures (a yard at three sizes, open and going up, and a For sale sign drawn on a house while it waits for a family), about 6 of the 25 computed MB spec 038 gives mills, firm and store.

## Consequences

- Save schema 32 (the firm's season, a build's `ByFirm`, a house's `ForSale`, a parcel's `SoldHalves`).
- A sold house can still be upgraded by builders, as any builders' house.
- The founder's own home is not served by the firm (its builds stay with masons).
