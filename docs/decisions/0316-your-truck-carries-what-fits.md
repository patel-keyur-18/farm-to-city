# 0316. Your truck carries what fits, a hired lorry the rest

- Date: 2026-12-25
- Status: Accepted (owner)
- Related: ADR 0240 (haulage), ADR 0244 (loads share trips), spec 039 §3.4 (amended)

## Context

A truck makes 12 trips a day of 4,000 kg. It took a business's load only when the whole day's load fitted in the legs left. A medium rice and oil mill brings in 52,800 kg a day, 14 trips, so one truck carried nothing for it, ever, and the mill hired a lorry for all of it, while the truck's sheet said your own businesses go first (Sprint 51, finding A12).

## Options

- **A. Carry what fits and hire a lorry for the rest** (recommended).
- B. Keep the rule and say on the truck's sheet that it takes whole loads only.

## Decision

Option A. The truck takes the room in the trip under way and the legs it has left; the business pays it 0.8 of the hired rate for that, and the hired rate for the rest. A load that fits is charged exactly as before.

## Consequences

- At starting prices and on paved roads a medium mill with one truck saves about 3,360 coins a day; the truck earns about 1,760 less than it would outside; about 6,400 a season to the player. No money is made by hauling for yourself (`OwnHaulingMakesNoMoney`).
- The business's books carry two haulage entries on such a day, on one Haulage row. No save change.
- Tests: `TruckTests.OverTheDay`, `TruckTests.BiggerThanADay`.
