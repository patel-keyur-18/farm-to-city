# ADR 0270: US-314 plan check: police and fire are the district's staff, and crime grows with the town

Date: 2026-12-22. Status: accepted (owner, one question per message). Amends spec 043 §3.1 and spec 026 §3.5.

## Context

Measured on three bot towns at the Town: the treasury earns about 1,30,000 a season and has 0 to 45,000 spare. Spec 043's stations cost the town 1,73,000 a
season to run, so a town could not keep them. Crime there is 26 to 47, and the watchman's post already takes about 36 points off, so a police station
(gain 0.8) would change almost nothing.

## Options

- Cost: A the district pays the constables and firefighters; B smaller stations the town pays for (about 50,000 a season); C keep the numbers.
- Effect: A crime grows with the town's size and the watchman stands down; B only the watchman stands down.

## Decision

A and A.

- The district posts and pays the 4 constables and 3 firefighters, as it does the secondary school's teachers: no hiring, no vacancy, and, like the teachers, not counted as town jobs.
- The town pays a 40% share of building (police 1,60,000; fire 1,20,000) and the upkeep (6,000 and 5,000 a season). The district builds in 96 hours, as the school.
- From the Town, crime gets +1 for every 10 residents above 350, at most +30.
- While the police station is open, the watchman's post is stood down: not paid, not counted.

## Consequences

- Nothing changes before the Town. The Town's gate is not affected.
- Spec 043's watchman fallback goes: the station's staff never leave.
- Balance check in `GateTests.Services`: a left-alone town pays both upkeeps; the size term does not push happiness or approval out of their bands.
