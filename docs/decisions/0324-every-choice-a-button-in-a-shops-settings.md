# 0324. A shop's settings open on the day's choices, every choice a button

- Date: 2026-12-26
- Status: Accepted (owner, Preview 65, option A)
- Related: spec 017 §7 (amended), spec 028 §3.10, ADR 0323
- Found by: the Phase 3 Editor check, B20

## Context

A shop's *Settings* opened on its manager and its worth; hours, price and quality were below the screen. *Change* showed only the next value: to charge 20% more took three taps, the first of them to 10% less. A shop with its own hours (a kirana, 7:00 to 21:00) could never get them back once changed.

## Options

- **A. The day's settings first, every choice a button** (recommended).
- B. The same order with the *Change* buttons kept.

## Decision

Option A, for every shop (vegetable stall, tea stall, sweet shop, restaurant, kirana, tailor, carpenter).

1. The page opens on what you set for the day: hours, price, quality, then kg a day of each good (a restaurant's sittings and dishes). A row holds every choice with the one in use in green, and its *Why?*. One tap sets any of them.
2. Prices run from cheapest to dearest and say how far they are from the usual. A shop's own usual hours are always among the choices. An amount in use that is no longer a preset stays on the row.
3. Then marketing and khata, their budgets and limits as the same rows; the manager; benefits, the workplace and the night shift. Cash, worth, selling, moving and closing come last.
4. A shop with a manager opens on his section. What he sets each morning (price, quality, the goods put out) stays a plain row with no choices.
5. Other businesses (mills, bakery, dairy, kiln) keep their page: the owner was asked about shops only.

## Consequences

- No rule, number or save changes: the same commands, sent with the value tapped.
- `LineVm.Tabs` with a name draws a row of choices, now with a second line, a *Why?* and a note (`SheetPresenter.PickRow`).
- A sweet's *Why?* speaks of the shop's own customers; it said "the shops buy 0.0 kg".
- Tested by `ShopSettingsTests`: the order, one tap for every choice of every shop, the price example, the kirana's hours, a managed shop.
