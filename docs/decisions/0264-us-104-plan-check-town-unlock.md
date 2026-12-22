# 0264. US-104 plan check: the Town unlock

- Status: Accepted
- Date: 2026-12-21
- Deciders: the owner (one question per message); Claude
- Related: spec 036 §3.7 to §3.9, §10 (G14 to G16), ADRs 0226 (§5, §6), 0232, 0116 and 0120 (the Township's gate), 0250 (the first poll), 0252, 0261 (the carry-in), 0262

## Gaps closed (spec 036 §10, G14 to G16)

1. **G14 What counts as a budget surplus.** The credit rating's own test (`TownDebtRules.Read`): the season's regular income (grants, taxes, rents and fees; never gifts, the start-up grant or borrowed money) was above what the departments needed plus the debt payments, and no line went unpaid. Works the town built are capital and do not count against it. A town that is gifted into a surplus gets nothing for it. The gate's goal is two closes in a row (`SurplusRun`, reset by any close that fails the test).
2. **G15 Goals latch.** As the Township's do (ADR 0116): population, the school, *Jobs in town* and the surplus run each stay met once reached; the Town unlocks when the last is met, once.
3. **G16 The Mayor's title** shows on the sheets and on the HUD's town pill: the Town sheet's heading ("Mayor Sanjay · Chandanwadi"), the Founder sheet's subtitle, the council hall's sheet and the pill's third line, "Mayor" while you hold the chair and "Founder" in opposition; a *Why?* on the title says what the chair can do. The owner asked for both (A and B); the pill's height at 125% text is checked in the Editor. *As built: the owner replaced the pill's line with a Council button in the bottom row (ADR 0268).*

## Set in the story without a question

- **Already there, so only hooked:** the ring (`LandRules.Locked` opens with `TownReached`), the estate's plots (`opens: town`), the first poll a season after the Town (`ElectionRules`, ADR 0250), the Town sheet's poll countdown (`ElectionViews`), the *what opens* list on the progress sheet (`progress.open.*`, including `townLand`), the celebration banner (`GameRoot.Celebrate`, strings `<era>.banner`) and the Chronicle's era line.
- **New:** `eras.json` `town` gets `"townGate": true` (the developer-only flag goes; `DebugNextEra` still jumps to it); `TownGateRules` with four goals in a bitmask and `SurplusRun` in `TownshipState` (schema 37, hashed once used); the check at the end of the treasury's close and when a goal changes (a household forming or leaving, a job filled or lost, the school opening); *Becoming a Town* on the progress sheet; the `town` letter chapter; the Chronicle line; the Codex card *A town council*; `TownBot` and its saver in the Balancer.
- **Population** is `TreasuryRules.Residents`: every citizen (your people, the family, builders' tenants) and the old village's cohort.
- **Preview 40** shows *Becoming a Town*, the Town sheet's *Jobs in town* row and title, the pill, the letter and the celebration before any UI code.
