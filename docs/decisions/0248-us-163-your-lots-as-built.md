# 0248. US-163 your lots in the town's bonds as built

- Status: Accepted (owner approval of the story pending; Preview 32 approved 2026-12-18)
- Date: 2026-12-18
- Deciders: Claude; the owner (Preview 32)
- Related: spec 040 §3.7, ADRs 0242, 0246, 0247

## Decision

- **Rules** (`YourBondRules`): lots of 10,000 (`borrowing.lot`), at most 25% of an issue (`lotMaxShare`, in whole lots), only in the bond's first season (before its first close), a rival's issue included; one `BondLot` record per purchase time (`PoliticsState.Lots`, save schema 35, hashed once used). `BuyTownBond` and `SellTownBond` are commands; `CommissionWorks.Lots` buys in the issue's own tap, all or nothing.
- **Money:** your lots are `TownBondsHeld` (1030) at face, your coupon `InterestOnTownBonds` (4410, other income, passive income). Both are new accounts (schema 35). The coupon is paid in your books at the close before the statements (`YourBondRules.AtClose`, called from `FinanceSystem`), at the bond's rate times the part of the season held (the first close pays from the day bought); the face comes back at the bond's last close. A sale pays 95% of face plus the coupon earned since the last close (G15); the difference from face is a loss under Other. The treasury's books never change, and the founder's books carry no `ledger.town*` key (AC-12).
- **Net worth:** a lot counts at face (`NetWorthSnapshot.TownBonds`, a slice of the wealth pie); never collateral, never seized.
- **Screens** (Preview 32): the *Your lots* choice under a bond's issue rows (chips reopen the sheet in place with `lots:N`, handed to the view as `ViewContext.PayLots`); lots on the issue card; a line under the bond on the Debt tab; the lots sheet (buy only in the first season, sell any time; two chip rows); *Town bonds you hold* on Your wealth; a tap card to buy and a hold card to sell; every figure's *Why?*; the season page's line; the away card's rows (`YourBondPaid`). The lots sheet stays open after a buy or sell.
- **Found in the Editor:** a chip reopened the sheet with debt id 0, which closed it; the card's warning ran over two lines and clipped; the bond's card said "Borrow for the The highway junction?" (an article twice, from US-309's string). All fixed and tested.
- **Bots:** the archetype bots never buy lots (ADR 0247); `YourBondTests` covers the paths, and `YourBondTests.NeverPaysYou` checks that only your own lots' coupon, sale and principal reach your books.

## Consequences

- `YourBondTests` (4), `YourBondViewTests` (3), a `Bonds` situation in every *Why?* and layout check. Editor by scripted touch (`docs/art/s44-163-*.png`): `SheetLayoutCheck` 133 sheets, 0 problems.
- Render statistics (no new art): the whole-map reading is 1182 draw calls against 1194 for US-309's first reading (the 807 beside it in `render-stats.json` was a thin town); it is flagged against that one only.
- Schema 35's fixtures are written at the sprint's end, with US-164's state.
