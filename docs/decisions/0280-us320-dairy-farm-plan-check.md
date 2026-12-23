# 0280. US-320 plan check: the dairy farm

- Date: 2026-12-22
- Status: Accepted (the owner, one question per message)
- Deciders: the owner; Claude
- Related: spec 043 §3.5, spec 012 (animals), spec 038 §3.1 (crews), ADRs 0060, 0136 §3, 0262, 0279

## Context

Spec 043 §3.5 as written could not work. From the content's prices a cow leaves about 10,600 coins a season after feed and a buffalo about 8,300; 4 animals with a herdsman (30,000) and 2 milkers (36,000) lose about 24,000 a season. "About 1,50,000 with its animals" could not buy 4 cows (3,00,000). The spec also left out dung, the food plant and sickness.

## Decision

1. **A farm shed holds 8 animals**: sizes 8, 16 and 24, with a herdsman and 1, 2 or 3 milkers. One worker to 8 to 10 milking animals is what real dairies do.
2. **Dung is the farm's income**: sold each morning to neighbouring farmers at the compost price.
3. **Milk goes where your herd's goes**: your tea stall, your dairy, the food plant, then the co-op, all at the co-op price. Your own herd's milk goes first and the farm fills what is still needed; neighbours' milk fills only what both leave. The spec's +2 from your dairy is dropped.
4. **Two sheds stay the most your own herd has**; the "third shed" is the farm's.
5. **The farm's milk is a steady average**: each animal gives its lactation's average every game day, dry spells spread across the herd; concentrate feed is averaged the same way.
6. **One vet and vaccine line a season**, at the average cost of your own herd's vaccine and sick visits; no random sickness.
7. **A shed arrives full**: cows or buffaloes are chosen when it is built, 8 come with it, one price (shed and animals). Sheds may differ.

## Settled without a question

- On one agricultural field of yours, from the Town, with its own books; the art shows one, two or three sheds.
- The herdsman is hired from the board, or you (the one business you run, ADR 0173).
- Feed is bought at market each morning from the farm's cash; short cash is handled as for any business (spec 016).
- A flood on the low ground shuts it as any business; its animals still eat.
- Selling or closing values the animals at their sell share (80%).
- Targets, to be measured on 200 seeds: one shed of cows with a hired herdsman 30,000 to 55,000 a season, payback 12 to 20 seasons (the spec's 8 to 14 was shorter than real dairies).

## Consequences

Spec 043 §3.5 is amended. Numbers live in `content/`; the economy model tunes them.
