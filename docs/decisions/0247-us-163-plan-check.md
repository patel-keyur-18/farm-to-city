# 0247. US-163 plan check: your lots in the town's bonds

- Status: Accepted
- Date: 2026-12-18
- Deciders: the owner (option A each, one gap per message); Claude
- Related: spec 040 §3.7, ADRs 0242, 0245, 0246

## Decisions

1. **Selling early (G15):** the sale pays 95% of face and the coupon earned since the last close, so selling never throws away interest already earned. Each lot keeps the date its coupon last paid.
2. **Choosing lots (G16):** a *Your lots* choice on the bond's issue row (None, 2, 4 or Most); `CommissionWorks` gains `Lots`, so one tap issues the bond and buys. Cash short for the lots refuses the whole command. Later buying, still in the first season, is on the *Debt* tab row.
3. **Bots (G17):** the archetype bots never buy lots, so ADR 0016's balance rule (1.178) is untouched. A scripted buyer in `GateTests` covers buy, hold, sell early and maturity; AC-12 is checked on every bot's run and on that buyer's.
4. **Set in the story without a question:** a lot counts at face in net worth, coupons count as passive income, lots are never collateral and never seized, and the treasury's own books do not change when you buy or sell.

Preview 32 (ten screens) shows the screens; the owner approves it before any UI code.
