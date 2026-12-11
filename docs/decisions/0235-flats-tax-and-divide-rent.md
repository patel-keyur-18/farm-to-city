# 0235. A pucca house is taxed as one building; a divided house's family pays its flat's rent

- Status: Accepted (the owner, 2026-12-11, one question at a time, taking each recommendation)
- Date: 2026-12-11
- Deciders: Keyur Patel
- Amends: spec 037 §3.1 and §3.3
- Related: ADR 0109 (house tax), ADR 0131 (pucca upgrades), ADR 0226 §3, spec 022 §3.1
- Stories: US-303

## Context

Two gaps found while reading spec 037 against the code, before building it.

1. Spec 037 assesses each flat on 60,000 (2,40,000 ÷ 4) and says nothing about a pucca house let to one family. The code assesses every family house, pucca or not, on 60,000, although spec 022 §3.1 gives the pucca house 2,40,000. The same building would pay four times the tax because of its inside walls: 1,104 a season as flats, 276 as one family.
2. Spec 037 §3.3 says the family keeps its lease when a one-family house is divided. Read literally it would go on paying about 7,000 a season for one flat that lets at 2,750, until the lease ends.

## Decision

1. **A pucca house is assessed on 2,40,000 whatever its layout.** Flats split it into four bills of 60,000; one family pays one bill on 2,40,000. Each bill stays within 15% of its own rent (a let home's lease rent, else its kind's base rent). This also brings the code in line with spec 022 §3.1.
2. **A family is never charged for rooms taken away.** When it moves back after a divide, its rent drops to its flat's market rent if it was higher; the lease's dates stay. A conversion never raises a rent: after a join the family keeps its rent and rises by the usual capped steps at each renewal.

## Consequences

- A town saved with a one-family pucca house pays the higher tax from its next close.
- Four flats still earn clearly more than one family (about 10,300 against 5,950 a season after tax).

## Smaller points settled while building (told to the owner, not asked)

- The one family's "Livability +1" (spec 037 §3.1) is 1 point of that household's happiness.
- A flat holds 6 people, as a family house does.
- The family moves out when work really starts (the materials are in), not while a build waits for them.
- Nobody new moves into a home under works.
