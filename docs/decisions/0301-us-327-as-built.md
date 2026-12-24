# 0301. US-327 as built: the yard sheet, the nudge and toasts, a greyed button's reason

- Status: Accepted (owner approved the gap and Preview 56, 2026-12-24)
- Date: 2026-12-24
- Deciders: Keyur Patel; Claude (as built)
- Related: ADR 0222 §3, ADR 0226 §14; F21.4

## Context

US-327 carries three small items from F21.4's backlog. The story did not say whether the yard sheet's rows act or only tell.

## Decision

1. **Each row tells and takes you there** (the owner, 2026-12-24): the store (*Open*), the well (*See field*) and every bed (*Sow*, *See* or *Pick*), each with a *Why?*. The bottom *Open the store* button goes.
2. **The yard stays open after a pick**, so the next bed is one more tap (other field sheets still close).
3. **A greyed button's reason and the nudge keep their last two words together**, so no word sits alone on a line.
4. **The nudge wraps between *Collect all* and the round buttons.** At 125% text it was one unwrapped line that covered *Collect all* and *Orders* (found by this story's check; older than it).

## Consequences

- No sim or save change, no new art.
- The layout check at 80, 100 and 125% opens 104 sheets with no problem; it does not tap the map, so the yard was looked at by hand.
