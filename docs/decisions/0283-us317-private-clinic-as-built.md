# 0283. US-317 as built: the private clinic

- Date: 2026-12-22
- Status: Accepted (the owner, 2026-12-23)
- Deciders: Claude (as built); the owner (Preview 48)
- Related: spec 043 §3.2, ADR 0282 (plan check), spec 023 (the public clinic), ADR 0281

## Decision

- `private_clinic`: one, on a commercial plot, a hired doctor, no *Run it yourself* and no manager. `PrivateClinicRules` keeps no state of its own (the fee preset is the business's fee); one new command, `SetClinicFee`.
- Each day's patients pay at closing from their health money after the chemist's share. While the doctor is in post it adds 250 to the public clinic's capacity and its own 1,500 m reach.
- Stars move a tenth a day to the doctor, fee and queue target.
- Screens as Preview 48; art: the building and it being built.
- **Fault found and fixed in US-320:** the dairy farm (and the clinic) were scored at midnight like a shop. `ShopRules.Rated` now excludes both.
- The clinic is not a food business to the events engine.

## Measured (16 seeds)

- About 494 served: a median 12,525 a season, inside 8,000 to 25,000. About 194 served: a loss of about 32,500.
- The plan shows more (about 29,500): it leaves breakdown days out, as every business's plan does.

## Render

Set-pass calls are flagged against US-318 and US-320 (5 to 8 on the farm view) and equal to US-315 and US-316: the weather at the reading. Draw calls, triangles and sprites are flat.
