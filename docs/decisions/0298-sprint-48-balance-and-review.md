# 0298. Sprint 48 balance pass and independent review

- Date: 2026-12-23
- Status: Accepted (the owner's pick on pay, 2026-12-23)
- Deciders: the owner (teacher and nurse pay); Claude (the rest)
- Related: specs 037 and 043, ADRs 0287 to 0297

## Teacher and nurse pay (owner, "top both up to 30,000")

A school-leaver with Secondary earns about 23,760 a season at day work (base prices); a tutor or nurse earned 20,000, so a 36,000 scholarship bought the family a pay cut. **The district tops a trained teacher's and nurse's family up to 30,000 a season.** You still pay a teacher the hired tutor's wage; the nurse is the district's. Amends ADR 0296 §2 and its small calls.

Payback to the family (study cost over what it earns above day work): teacher and nurse about 5.8 seasons, engineer 1.8, doctor 3.0. Spec 043 §9's "about 6 to 10" becomes "within 10".

## Balance

- **A holding** (200 seeds, saving less pay a season): a rice mill with a flour mill, bakery and dairy about +19,800; four small food businesses about −19,000; two stalls about −20,900. It pays for big buyers only, as chosen (ADR 0294). Leaving and rejoining saves less than staying.
- **Flats and the milk round** (`FlatsExploits`, 200 seeds): no money loop.
- **Scholarships:** they only spend; stopping returns nothing. A small firm's engineer brings about 6,000 a season more than they cost, repaid within the bond.
- **Older targets and pace:** the whole balance set holds.
- **Render:** no metric grew over 10% at the last reading; draw calls flat across the sprint.

## Independent review (Opus, high effort): no blocker, 5 important, 14 minor

Fixed, each with a test where it is behaviour (`Sprint48ReviewTests`):

- A graduate hired since the card could still be sponsored.
- The next season of study was missing from what the close takes, so the savings cover skipped it.
- The milk round ran on after the herd was sold.
- A trained engineer's family got the plain foreman's wage.
- A shop-house being made into flats could be let for ever; one on a shop street could be made into flats.
- Moving a shop to a pitch paid no pitch rent that season.
- A nurse or doctor never married, a nurse never retired.
- A student whose family left vanished silently; the away card never showed a shopkeeper coming or going.
- *Jobs in town* counted a student and not the nurse; two income *Why?* rows were wrong or missing.
- The tuition centre's books were left out of buying together; a random stream was used twice.
- Wording: the general manager is *they*; two refusals said the wrong thing; stale lines in the GDD and specs.

Flagged, not changed: a shop lease renews from a row on the house sheet, not a card (as approved in Preview 51).

Also found at the sprint's end: a business's crew answered the hiring board and every offer refused them (since Sprint 42). Fixed.

## Carried, not fixed

- **The Township balance bot is foreclosed** about 11 days after the Township: it borrows 11 to 14 lakh on 14 loans for houses and land and can't meet a season's payments. The bot's fault, not the game's; a borrowing limit would move every number measured with it, so it waits for its own change.
- **The milk round** adds 30% over the co-op's price for what the town drinks, about an hour or two of a hand's day. Spec value, unchanged.
- **A hardware store in a quiet town** pays back in about 59 seasons.
- **With one business in town,** every breakdown falls on it.
- **The election count card** reads "approval were your weakest line".
