# 0241. US-307 the bus company as built

- Status: Accepted
- Date: 2026-12-16
- Deciders: the owner (spec 039 G13 to G16, Preview 27, the small-mill case); Claude (as built)
- Related: spec 039 (§3.6, §9, AC-10, AC-11, AC-13), ADRs 0226, 0240

## Context

Spec 039 §3.6 left open how many roads one bus covers, whether the old village rides and what a dearer fare does; the owner added that estate workers who live far should ride to work.

## Decisions

- **Roads (G13):** you tick roads; the fleet's trips are split equally and each road needs at least 4 a day, so one bus covers up to 4 and two cover all 6.
- **Riders:** 300 highway travellers, every household within 2 acres of a ticked road, the old village along the village lane (G14), and estate workers living over 1 km from work, whose ride home is a second fare and whose families are 3 points happier (G15, G16).
- **Fares:** 15, 20, 25, 30 with 141%, 100%, 77% and 62% of riders (spec 017's rule at elasticity 1.2): 20 earns most in a quiet town, 25 when people are left waiting.
- **The company** has no head (as the truck company); the office costs 40,000 (the spec gave no price); a bus is drawn on each served road.
- **Measured:** one bus in a bot-played town earns 10,200 a season in year-0 coins (target 5,000 to 12,000), the bus's own payback 11.3 seasons.
- **Roads left to decay (owner):** medium and large mill towns lose more than they save (52,500 and 83,600 against 38,200 over four seasons). A small mill and a bus lose 28,100, but carting your own crops on a decayed main road costs about 7,700 more per 10 tonnes sold, so it roughly breaks even. Accepted; no figure changes.

## Consequences

A never-paved road runs 55% of its trips, so a bus there loses money and the plan card says so. No balancer bot runs the truck or bus company; `GateTests` measures them directly.
