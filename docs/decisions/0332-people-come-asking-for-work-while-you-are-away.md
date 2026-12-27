# 0332. People come asking for work while you are away

- Date: 2026-12-26
- Status: Accepted (owner, option A)
- Related: ADR 0002 (stands: a decision waits for the player), ADR 0041 §7 (amended: a regular asks while away too), spec 006 §3.3, §3.5, spec 015 §3.1
- Found by: the owner, in their second town

## Context

Applicants came only at an hourly pass that ran live, so somebody arrived only if the town was open on screen at the moment its clock passed a full hour. A post's days ran out whether the town was open or not. The owner's second town had an empty hut and three posts in ten days, and nobody came: the next applicant had been due for 250 hours.

Measured on a test town over 32 days, a manager's post renewed whenever it ran out:

- One visit of 2 minutes a day: nobody, in 6 tries of 6.
- One visit of 5 minutes a day: about 2 people.
- Open all day: about 48 people.

## Options

- **A. People come live or away** (recommended).
- B. One person can come each time the town is opened. One visit a day then brings at most one person for each job.

## Decision

Option A. Applicants for a farm hand's hut, applicants for any post, and regulars who ask to move in come at the same seeded times, live or away.

- At most `maxApplicants` (3) from outside wait for each job, as before.
- Nobody leaves while the player is away: `applicantWaitDays` still counts live hours only, so nobody is missed.
- A lapsed hand's grace is unchanged (live only).

## Consequences

- A town opened for a few minutes a day hires like one left open: the 2-minute visits above bring about 47 people.
- The People button's count and the hiring board show who came. No new screen and no save change; the owner's town gets its people at its next load.
- An away advance now draws the same applicants as a live one.
- Investors' and buy-out offers still come only at a close the player is there for (ADR 0159), and their *Why?* says so. Left as a separate decision.
- Tested by `ApplicantTests.Arrival_Queue_Away`, `ApplicantTests.Arrival_ShortVisits`, `HiringTests.Board_Applicants_Away` and `DayLabourTests.Regular_AsksToMoveIn`.
