# 0327. The Phase 3 Editor check's smaller fixes

- Date: 2026-12-26
- Status: Accepted (owner: "keep small events as they are, then fix the remaining findings")
- Related: ADR 0320 to 0326, spec 027 §3.1 (E1 kept), `docs/test-checklists/phase-3-editor-check-findings.md`

## Context

Part 1 of the check found 100 faults. The larger ones went to the owner one at a time (ADR 0320 to 0326). This records what the rest decided that later work should keep to.

## Decision

1. **Small events stay at 9 days in 10** (E1). Measured: 27 in 32 real days.
2. **Counted nouns.** `StringTable.Tidy` puts a counted noun after a lone 1 in the singular ("1 mason", not after "of 1") and drops a unit said twice. A text that names a number needs no second form for it.
3. **People are "they"** in every text about a hand, worker, manager, supervisor, doctor or keeper. The trader stays "he".
4. **A sweep test,** `WhyTests.EveryScreenReadsRight`, reads every sheet and *Why?* of every test town for code names, bare plurals, "−0", doubled units, capitals mid-sentence and headlines that repeat their title.
5. **A work's budget guard counts the tax rates already set for the seasons it will run in,** not today's (`TreasuryRules.ShortBy`).
6. **A health inspection's "low stars" weight applies only to a business that has stars.**
7. **What happens if you do not answer an event is named with its cost,** since for two events it is not free.
8. **Giving a benefit asks first,** because it takes the season's cost for every worker at once.
9. **A confirm card's total and warning stay in sight** above its buttons at any text size; its rows scroll.
10. **A message over an open page sits on the title,** and one said during an era's banner waits for it to go.
11. **Overlay colours are converted to linear** like every sprite's; unconverted, each step looked a shade paler than its key.
12. **Land value is said in coins and as a percent over a plain acre,** never as a multiplier.

## Consequences

- No save change. Points 5 and 6 change what the sim answers, so the balance set runs on the branch before the pull request, with ADR 0321's festival rule.
- Tested by `Phase3FindingsTests` and the tests named there.
