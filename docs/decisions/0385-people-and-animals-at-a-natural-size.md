# 0385. People and animals at a natural size

- **Date:** 2026-12-31
- **Status:** Accepted (the owner, 2026-12-31, Preview 100: "approved, build the 55% size")
- **Related:** ADR 0039 (people about the hut door's height), 0088 (machines at 70%), 0189 (the ploughman, the tractor's driver), 0382 (vehicles at the road's size); spec 032 §3.1 and §3.9 (amended); US-369

## Context

The owner: people "are a bit bigger than like house, vehicles and all and it does not look natural at all … also animal size as well". Measured in the models: a person was 0.23 tall, a family house's or a shop's front door 0.10, and the man on a motorbike in the moving traffic 0.10. Cattle were too large by the same share. People had been sized for the founder's first hut, before the family houses, the shops and the traffic were drawn.

## Options

| | A person beside a family house's door | Beside the traffic |
| --- | --- | --- |
| **A: 55% (chosen)** | about a quarter taller | about a third bigger than a motorbike's rider |
| B: 42% | the same height | the same size |

B matches the vehicles exactly, but people get lost beside the shops (a counter is taller than they are) and are hard to see on a phone.

## Decision

1. **People and animals are drawn at 55% of the size their pictures were made at:** everybody on the map, the ploughman, the traffic constable, your cattle and calves, the bullocks at the plough, the neighbours' cow and buffalo. One table says it: `FigureSizes` in Sim.View.
2. **What goes with them:** the mangers and the water trough at 72%; your tractor and tempo at 50% (they were 70%), so the tractor's driver matches the people walking past; the tempo waiting at the bus stand the same, and the truck at the truck stop at the road's size (45%); the rope cots outside the houses at 55% (they were twice as long as a person); the shadow under each, and the ploughman's place behind the plough.
3. **They walk at 55% of the speed too,** so their feet don't slide.
4. **Pictures made again:** the bakery with its bicycle at 60%, and the dairy farm's three with their herd at the herd's size on the map.
5. **Nothing else changes:** houses, shops, roads, the road's vehicles, fields, trees, the portraits and pictures on the pages. No rule, no number, no save.

## Consequences

- The four pictures keep their frames: no more memory on the phone.
- With the furthest zoom at about 6 acres (ADR 0384), a grown person is never less than about 34 pixels tall on the iPhone 13.
