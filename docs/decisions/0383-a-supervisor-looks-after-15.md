# 0383. A supervisor looks after 15 people

- **Date:** 2026-12-31
- **Status:** Accepted (the owner, 2026-12-31: "it should oversee 15 people instead of 5 because that's how it works in real life in real industry")
- **Related:** spec 028 §3.9 (amended); ADR 0168 (the supervisor's wage and output, unchanged), 0167; US-259, US-368

## Context

One supervisor covered the farm's first 5 hands, and a farm can have only one. The sixth hand and the rest had none, however large the farm grew. In factories and on large farms one supervisor usually has ten to twenty people.

The span of 5 also meant a supervisor almost never paid. A hand's work is worth about 48,000 a season; each star adds 1.2% to it. Over 5 hands a three-star supervisor added 8,640 for a wage of 15,000.

## Decision

`supervisorSpan` in `content/workplace.json` is 15. Nothing else changes: the wage (15,000 a season at first-year prices), 1.2% a star, half the accidents, quarrels settled, and at least 3 hands before one can be hired.

## Consequences

| Hands covered | Three stars add a season | Five stars add a season |
| --- | --- | --- |
| 5 | 8,640 | 14,400 |
| 10 | 17,280 | 28,800 |
| 15 | 25,920 | 43,200 |

- A three-star supervisor pays for themselves from about 9 hands, a five-star one from about 5. Below that they still buy fewer accidents and no quarrels, as the page says.
- The most one can add beyond their wage is about 28,000 a season, on a farm that pays 15 hands about 4,50,000. It is no money loop.
- A town with a supervisor and more than 5 hands gets the wider cover as soon as it is opened. No save change.
