# 0236. Sprint 42 plan check: milled prices, Rice orders, your grain and the main road's locked acres

- Status: Accepted (owner, 2026-12-11)
- Date: 2026-12-11
- Deciders: Keyur Patel (four gaps, one per message), Claude
- Related: ADR 0226 (the Phase 4 plan), specs 038 and 039, spec 036 AC-8, ADR 0229
- GDD sections: Businesses, City building

## Context

Sprint 42 builds the rice and oil mill (US-304), the construction firm (US-305) and the six roads (US-306). Checking specs 038 and 039 against the code found one rule that was missing, one that could not work, one that harmed the player and one that charged for unseen land. Specs 040 and 041 (council work by tender) were checked too: nothing in Sprint 42 blocks them.

## Decision

1. **Milled prices (spec 038 G11).** Rice follows paddy's seasonal factor and mustard oil follows mustard's; bran and oil cake stay flat. Flat output prices would lose a small mill about 69,000 every Summer.
2. **Rice orders (spec 038 G12).** The supermarket never orders Rice: orders are filled from your store, which never holds the mill's Rice.
3. **Your grain (spec 038 G13).** The mill takes your paddy and mustard up to a daily setting (none, 500 kg, 2 t, all; default 500 kg), and neither it nor the flour mill takes grain a running forward contract still needs.
4. **The main road (spec 039 G9).** A renewal counts open acres only: 26 before the Town, 34 after.

Readings that needed no spec change of substance:

- **The kitchen** eats stored food up to a coin allowance (ADR 0032), not a rice ration: stored Rice is eaten as Rice, stored paddy is valued as the Rice it husks into (0.67), and an empty store is the food plan's money, as today.
- **An older save's** rice stocked in a kirana or restaurant becomes Rice.
- **Jobs in town** (spec 036 §3.7) arrives in Sprint 46: spec 038 AC-1 is tested on today's employment rate.
- **The firm's mason-days** are first come, first served.
- **US-306 closes partly:** haulage and buses arrive in Sprint 43, so their parts of spec 039 AC-6 and AC-13 (with "skipping upkeep is never cheaper") and the road sheet's hauling lines close with US-161 and US-307.
- **Tenders (spec 041):** road paving is an ordinary construction build with mason-days, the firm's pool is drawn through one function and each build records its contractor.
- **ADR 0229's profiling:** the device build reads main-thread p95 with the Town ring open at the furthest zoom; off-screen sprites are switched off only if it is over 8.3 ms.

## Consequences

- US-304 gains spec 038 AC-17; the flour mill changes in one place (contract grain kept).
- US-161 and US-307 inherit the parts of US-306's criteria named above.
