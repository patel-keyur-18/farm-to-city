# 0276. US-316 plan check: the hardware store

- Status: Accepted
- Date: 2026-12-22
- Deciders: the owner (option A each, one question per message); Claude
- Related: spec 038 §3.6, spec 017 §3.3 (customer choice), ADRs 0129 and 0240 (the kiln), 0226 §13 (council money), 0238 (roads)

## Gaps closed (spec 038 §10, G17 to G21)

1. **G17 Paying for stock.** The district supplies on credit: the store pays at 18:00 only for what it sold, at 0.87 of the market price (as the mill buys grain, spec 038 §3.3). It never needs cash for stock and can't be stuck. In the books a sale and its cost are posted together; the price is never below the cost, so cash never goes negative.
2. **G18 When your build takes from it.** At the start, like the kiln's bricks: what the store has left today goes into your build at the store's cost, the rest waits on the trader's day as before; the card says how much came from your store. Order: the kiln's yard first, then the store. The builders buy from the store as deliveries go out (at the store's price), and that money lands in its books.
3. **G19 Choosing the store or the trader.** Spec 017's attraction with the price weight four times as big (6, not 1.5), because materials are alike and buyers watch price. Price levels 0.95, 1.00, 1.05, 1.10 of market. The trader is a 3-star rival at market price; the store starts at 2.5 stars. Builders take that share of each draw from the store, the rest from the trader. The villages around buy 40,000 coins a game day (indexed) from your store at market price and 2.5 stars, moved by your share against the share at those (about 49%).
4. **G20 The wage and the target.** The shopkeeper is paid 12,000 (as the other shopkeepers), not 30,000; buying stays at 0.87. On the spec's numbers a 30,000 wage and a 13% margin could not reach 15,000 to 35,000.
5. **G21 Your kiln's bricks.** The store takes only the kiln's leftovers: after the morning sale to the trader, bricks still in the yard go to the store at 0.87, the district's price. Buying the kiln's bricks first at its 97% would have left owning both about 0.80 a brick worse than owning them apart.

## Settled without a question

- **The council never buys from it.** Council money reaches your businesses only through a tender (ADR 0226 §13, spec 038 §3.4), so council works draw from the trader alone.
- **"Your firm's jobs"** are your builds and the builders' builds the firm serves (the firm sells labour; materials are bought by the client).
- **Pucca new** takes the upgrade's swap: 200 kg steel, cement 96 to 90, timber 36 to 28. The treatment and sewage plants and the founder's pucca home keep their recipes (spec 038 §3.6 names neither).
- **Builds under way at load** draw their steel like any other material; their total cost is unchanged, so nothing is charged.
- **Save schema 38**, hashed once used.
- **One store**, as the crewed businesses: a second is refused.
- **Steel is a construction material**, not a market good: it lives in `township.json` `construction`, not `goods.json` (amends spec 038 §4).
- **The founder's pucca home** (spec 034) keeps the kiln's bricks only; the haveli takes from the store like any build.
- **The villages' 40,000** is what they buy at market price from a new store; it moves with your share against that share.
