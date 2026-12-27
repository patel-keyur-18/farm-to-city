# 0333. The balance run is weekly

- Date: 2026-12-26
- Status: Accepted (owner)
- Related: ADR 0307 (amended: §1 and §3), ADR 0016

## Context

The balance set at 200 seeds takes almost 5 hours (4 h 52 min on 2026-12-26), and pull requests waited for it even when no rule had changed.

## Decision

1. **`balance.yml` runs once a week on `main`**, on Sunday at 19:37 UTC (Monday 1:07 in India), at 200 seeds.
2. **It is started by hand only on a branch that changes a rule or a balancing number**, before that branch's pull request is merged. A sprint's end no longer asks for it by itself.
3. **A session that finds the latest weekly run failed** reads why and fixes that first.

## Consequences

- Other pull requests wait only for the usual tests, which still run the balance tests on fewer seeds.
- A slip in balance that no rule change explains is seen within a week, not at once.
- Runs stay free (the repository is public). GitHub starts a schedule only from the default branch, so the first weekly run comes after this is merged, and it pauses schedules after 60 days without activity in the repository.
