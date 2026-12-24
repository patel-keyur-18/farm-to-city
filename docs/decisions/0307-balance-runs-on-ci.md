# 0307. The balance set runs on CI, at 200 seeds by hand

- Status: Accepted (owner, 2026-12-24)
- Date: 2026-12-24
- Deciders: Keyur Patel
- Related: ADR 0016, ADR 0025

## Context

A sprint's end asks for the balance checks on 200 seeds. On the owner's 8 GB Mac the set took hours. The push and pull request checks run every test, but most balance tests use 4 to 24 seeds there.

## Decision

1. **A second workflow, `balance.yml`,** started by hand (`gh workflow run balance.yml`), runs the balance set with `FTC_SEEDS` (default 200) in four parallel jobs. Inputs: seeds, seasons, and a filter for one test.
2. **It is not a pull request check.** It runs on a pull request only when the workflow file itself changes.
3. **The balance set is no longer run on the Mac.** At a sprint's end Claude starts the workflow and reads the results.
4. **The first 200-seed run found one small-sample threshold** (owner, 2026-12-24): `EveryTaxAtZero` asked every seed to keep 14 households; 2 of 200 kept 13, as did 6 of 200 at the default rates. It now compares the lowest seed with the default-rate run's.

## Consequences

- Runs are free (the repository is public). One job may take up to 350 minutes.
- A test added to the balance set joins a part by itself.
