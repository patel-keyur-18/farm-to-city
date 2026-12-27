# 0325. One net worth on the two year cards, then what prices did

- Date: 2026-12-26
- Status: Accepted (owner, Preview 66, option A)
- Related: spec 029 §3.4 and §7 (amended), ADR 0101 §5, ADR 0168 (finding 11)
- Found by: the Phase 3 Editor check, B45

## Context

At each Winter close *Your year* opens, then the Almanac. In one year the first said net worth went up 2,25,538 and the second that it went down 1,85,329. Both were right: the Almanac counted in the coins of the first year, so that rising prices do not look like growth (ADR 0168), and said so only in its *Why?*.

## Options

- **A. The same figures on both cards, then what prices did** (recommended).
- B. Keep the first-year coins and label them on the card.

## Decision

Option A.

1. The Almanac shows the net worth of that Winter's close and its change on last year, the same as *Your year* to the coin.
2. Then prices: how much they rose over the year, how much net worth had to go up to keep pace, and whether it buys more or less than a year ago. Amber when it fell behind or went down; plain when it kept up.
3. Its *Why?* has the sum: a year before, the change, the price rise, what keeping pace needed, and how far ahead or short.
4. The Chronicle's list of Almanacs shows the same net worth.

## Consequences

- No save or rule change. The entry is still written in first-year coins; the card reads the close's own report, which is never dropped, and falls back to converting the entry.
- Almanacs of different years count in the coins of their own years, so they do not compare directly; the money hub's trend, in today's coins, is for that.
- Changes on both cards are taken between the whole coins shown, so the figures add up.
- Tested by `ChronicleViewTests.Almanac_Worth_Is_YourYears` and `Almanac_Worth_Against_Prices`.
