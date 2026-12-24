# 0305. The recycling yard as built

- Status: Proposed (for the owner's review)
- Date: 2026-12-24
- Deciders: Keyur Patel
- Related: ADR 0304; spec 042 §3.5; US-330; Preview 58

## Context

US-330 adds recycling to waste collection.

## Decision

1. **One sheet.** The yard is a section under the collection post's rows: offered once the post stands and the town is a Town, then the building site's rows, then what it does. It has no plot of its own.
2. **Paying** follows every large town work: the Build button sits in the "Town money" row beside the loan and bond rows, not at the bottom of the sheet as Preview 58 drew it.
3. **The budget guard** on the card counts what the yard will earn, so it does not report the town shorter than it would be.
4. **The Town tab's Waste row** points to the yard from the Town and reads "Recycling yard · 100%", like the other rows.
5. **On the map** the yard replaces the post's picture while it is built and after. Two new pictures, `village_recycling_building_e` and `village_recycling_e` (`real_village.py`), in the post's frame.
6. **Fixed on the way:** the map view's utility arrays held seven entries for eight utilities.

## Consequences

- The yard earns 1,500 a season at base prices against 4,000 upkeep: it is bought for Belonging and capacity, not for money.
- The Sim's save schema stays 40.
