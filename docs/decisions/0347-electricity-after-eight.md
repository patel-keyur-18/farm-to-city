# 0347. A business open after 20:00 pays for its light

- **Date:** 2026-12-28
- **Status:** Accepted (the owner, closing spec 049 C6)
- **Amends:** ADR 0341's plan (US-362 added: Sprint 54 is 24 points, Phase 4B 129), spec 025 §3.1 (evening hours were free), spec 045 (the town's electricity income)
- **Related:** ADR 0337 (homes' bills), spec 049 §3.4 and §3.10

## Context

While settling who gains from the solar park's cheaper power, it showed that only the mills, the food plant and the pumps pay for electricity. The owner: homes, shops and whatever is open after 20:00 use it too. Homes have paid since ADR 0337; businesses never have.

## Options

- **A: by the hour after 20:00**, 50 coins, 100 for a large place, only where the town's power reaches, paid to the town.
- **B: one fixed bill a season** for whoever is ever open late.

## Decision

**A.** An evening hour then has a cost to weigh against its customers. The solar park makes homes' and evening bills 30% cheaper, as it does the mills'. Who already pays by the kilo pays nothing more.

## Consequences

- A new story, US-362 (3 points), in Sprint 54 beside the solar park, with save schema 43.
- The kirana, the restaurant and the hotel are measured again on 200 seeds; the amounts are content and are tuned if a target breaks.
- With the park the town takes less from bills and earns from the spare power; the two nearly balance in a large City, and the park's page shows both.
