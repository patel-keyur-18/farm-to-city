# 0382. Moving traffic on the roads and at the businesses

- **Date:** 2026-12-31
- **Status:** Accepted (the owner's idea, 2026-12-31; Preview 99, animated, approved with its rules the same day, with one fix: vehicles are drawn above a business's way in and out)
- **Related:** ADR 0369 (traffic), 0381 (traffic police), 0241 (the bus company, whose buses stood still), 0363, 0366 and 0367 (the mall, the IT firm, the export house, whose pictures had cars painted in), 0340 (pictures), 0094 (frame time); spec 053 §3.5, spec 011 §7; US-367

## Context

A road's page said it was jammed, and the road on the map was empty. A constable directed nobody. Cars were painted into three buildings and never moved.

## Decision

**Vehicles move on the map, as a picture only.** Nothing about them is state: they cost nothing, earn nothing and change no number, and a save does not know them.

1. **The road's own word decides.** Clear: a vehicle now and then, at full speed. Busy: more, a little slower. Jammed: bumper to bumper, stop and go, and only motorbikes squeeze past. With traffic police: still full, but moving, one road at a time as the constable signals.
2. **It grows with the town.** None before the Village. A few motorbikes and tempos from the Village, cars and auto-rickshaws from the Township, goods lorries from the Town, all of it from the City.
3. **It follows the day.** (The night and a festival's evening amended by ADR 0386: empty roads from 20:00 to 6:00.) An eighth of it at night, half early and late, about a third in heavy rain. A road that is full by day is empty enough at night.
4. **Businesses have visitors.** Cars, auto-rickshaws and motorbikes at the mall, cars and motorbikes at the IT firm, lorries and tempos at the export house. They turn in from the highway by the way in, park or back up to a dock, stay and leave by the way out. Nobody comes to a closed one, and who is inside drives home. The three buildings' pictures have no cars painted in any more.
5. **Yours too.** Your buses drive up and down the roads they serve, turning round at the end; your truck company's trucks are among the lorries. All vehicles are drawn at the road's size, about half the old parked truck, so two pass each other.
6. **The trader's truck and the supermarket's van** keep left through the traffic and wait on the grass beside the road's end, off the lanes. A tap on them opens what it did.
7. **Reduced motion:** every vehicle stands still.

## How it works

- `TrafficModel` (Sim.View, plain C#, no Unity) drives; `MapTraffic` tells it what the sim says; `MapPresenter.Traffic` draws. So tests run minutes of traffic without the game.
- Only the acres the camera sees, and a little round them, have vehicles. An acre is filled as it comes into view, with as many as its word asks for.
- They keep left, follow each other, take turns at a crossing (the longest waiting first), and enter one only with room to clear it.
- A vehicle before a business is drawn over that building's picture, whose drive and gates are part of it; its front wall and near pillars are cut from the same picture and drawn again over whoever is inside.
- At most 200 vehicles, and 110 when more than 6 acres across are in view, where each is a few pixels long.

## Consequences

- Sixteen new pictures at half size: 0.8 computed MB. Six pictures of the three buildings rendered again at the same size.
- Drawing (the Editor, the City of 2,260): the whole map 1,613 draw calls with vehicles and 1,452 without, 11% more; a crossing up close 176 and 136. A frame's driving takes under 1 ms with 225 vehicles in the Editor. The phone is read with the next device build.
- Nobody stands on the mall's drive any more, as at the IT firm and the export house.
- No command, no save change, no balance change.
- The figures of how many and how fast are in the code beside the drawing, not in `content/`: they balance nothing.
