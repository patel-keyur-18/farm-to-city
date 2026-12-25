# 0309. The Township's pace target is about day 125

- Date: 2026-12-24
- Status: Accepted (owner). Supersedes the Township pace of ADR 0120 (competent day 101)
- Related: ADR 0308 (the bot's borrowing), ADR 0269, spec 023 AC-15

## Context

ADR 0120 measured the Township at a median of day 101 with a bot that borrowed up to the bank's collateral limit. It was then foreclosed about 11 days after the Township (ADR 0286). Held to what it can repay (ADR 0308), the same bot arrives at a median of day 125; the saver is unchanged at 135; the Town comes at day 246.

## Options

- A: take day 125 as the target.
- B: make the game faster to keep day 101 (cheaper houses or clinic), moving approved balance before the Town playtest.

## Decision

A. The competent bot's median is about day 125 (allowed 100 to 150). The saver's range (115 to 160) stands. No content or rule changes.

## Consequences

`GateTests.Township`, the GDD, specs 026 to 028's pace rows and F09.4 updated. The Town's target (about day 260, ADR 0269) stands. The playtest town (US-332) is saved nearer day 225, since the bot's Town is at about 246.
