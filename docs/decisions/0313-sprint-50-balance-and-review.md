# 0313. Sprint 50 balance pass and independent review

- Date: 2026-12-24
- Status: Proposed (for the owner's review of the pull request); the archetype decision Accepted (owner)
- Related: ADR 0226 §15 A1 and A7, ADRs 0308 to 0312

## The 20% rule: judged at year 8, year 12 a known gap (owner)

ADR 0226 A7 asks for ADR 0016's rule on 200 seeds to game year 12. It had never been run that far. At year 8 it passes (best to worst net worth 1.179, happiness 1.066); at year 12 it is 1.299 on this branch and, to the coin, on `main`. The agri-hub bot owns 18 parcels whose value doubles from about 37 lakh to 76 lakh between those years, while the education bot owns 4 and holds 34 lakh idle.

- A: keep the rule at year 8, record year 12, tune it with the City half's own gate (1,000 seeds, about year 19).
- B: slow land value now, moving every measured figure before the Town playtest.

**Decision: A.** This amends A7 for 4A. The sprint's balance run uses the default 32 seasons.

## Flagged, not changed

- **Road upkeep:** skipping is dearer for the trucks, buses and a paved town, but not for a small mill (ADR 0241); A7's "never dearer to skip" carries that exception.
- **Narrowing the plan over unowned land:** an acre at the land value ceiling could be narrowed, bought and sold for about 6%. No screen offers narrowing land you don't own.
