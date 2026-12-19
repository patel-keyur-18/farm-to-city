# 0245. Sprint 44 plan check: the junction's share, Jobs in town, the regional grant, the stand-in bot, tax averages and the rivals' names

- Status: Accepted (owner, 2026-12-17; six gaps closed one per message, option A each)
- Date: 2026-12-17
- Deciders: Keyur Patel
- Related: specs 040 (§3.5, G14), 041 (§3.1, §3.4, §3.5, G13 to G17), 036 (§3.7), ADRs 0226, 0227, 0242 to 0244

## Context

Sprint 44 builds the highway junction (US-309), town bonds for you (US-163), elections and the council mood (US-164) and losing (US-310). Reading specs 040 and 041 against the code, and measuring bot-played Townships forced to the Town era (the Town unlock itself is Sprint 46), found six gaps.

## Decisions

1. **The junction by bond (spec 040 G14).** Measured regular income of a Town was 89,000–98,000 a season in year-zero coins, not 1,20,000, so the 30% limit was 27,000–29,000 and a 24-season bond on the council's 4,80,000 share cost 31,040: over the limit in all 6 seeds. The council's share is **30% (3,60,000)**: the bond costs 23,280 and fits, and the work is still over the bond's 3,00,000 minimum.
2. **Jobs in town built now (spec 041 G13).** One function, exactly as spec 036 §3.7 defines it. `JobsInTownTests.Counts` moves from Sprint 46 to US-164; US-104 uses it for the gate and replaces the employment rate where it is still read.
3. **The regional grant (G14).** Automatic, on the first town work costing 1,00,000 or more, before cash and borrowing, as a card line; a remainder carries to the next such work; lapses at the next poll.
4. **Balancing the vote now (G15).** Eight passive bot Townships had a median approval of 39 and 6 of 8 would lose, because the bots never answer petitions and have no employers. A stand-in competent bot (the Township bot forced to the Town era, with the rice mill and construction firm, answering petitions as promised) is measured on 200 seeds in this sprint, content is tuned if the loss rate is far over 1 in 10, and the check repeats with a real bot in Sprint 46.
5. **Tax lines on the card (G16).** A tax is "above its default" when the average of the rates the last 4 closes billed at is above it; a small history is kept in the save (schema 35).
6. **The rivals (G17).** Harbans Lal (tax-cutter, `portrait_elder_m`), Mohan Reddy (builder, `portrait_town_m`) and Savitri Devi (populist, `portrait_town_f`), in `elections.json`. No new pictures.

## Consequences

- Spec 040's junction numbers, spec 041's card, grant and rivals, F15.5, F18.2 and F09.4 are amended in this commit.
- Save schema 35 holds only Sprint 44's state (the poll, the fixed share, the mood, the chair, the rival, the grant, the rate and jobs history, your bond lots and the junction); Sprint 45's conflict score, scandals, held grant and protests are schema 36.
- The junction is the only plan item and the only bond-sized work until Sprint 46, so AC-13's "every plan work built" and the favour-myself bot (conflict score, Sprint 45) are measured in part now and in full later.
