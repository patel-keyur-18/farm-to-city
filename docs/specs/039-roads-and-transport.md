# 039. Roads and transport: petitions, upkeep and wear, trucks, the bus company, traffic

- Status: Draft (Sprint 40; gaps are being closed with the owner one per message, and the rules are written after them)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: City building, Businesses, Governance and public finance, Roadmap (Phase 4A)
- Related ADRs: 0226 (§10.5 petitions, §10.6 upkeep and wear, §10.7 roads do work), 0116 (the link road's petition and share), 0162 (the tempo's legs), 0129 (materials)
- Depends on specs: 021 (the treasury and budget), 023 (the link road), 025 (gravel lanes, materials, masons), 036 (the ring, the estate, the bus stand and truck stop), 038 (the construction firm)
- Stories: US-306 (roads between areas, 8, S42), US-161 (truck transport, 5, S43), US-307 (the bus company, 5, S43), US-328 (traffic, 3, S49)

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 Which roads (2026-12-10) | A: the six roads already on the map, each named, paved whole by one petition, each with its own condition and upkeep: the main road (district road), the village lane, the farm road, the west road, the east road, the estate road. The highway is the district's: it never wears and costs nothing. Nothing new is drawn |
| G2 When a renewal falls due (2026-12-10) | A: the Roads budget pays it by itself; warned a season ahead with the cost road by road; unfunded, that road wears one step a season, and the budget screen and the road's page say why; funding it or **Repair now** on the road brings it back |
| G3 How trucks get work (2026-12-10) | A: by themselves: your own loads first (mill, shops, farm, mandi) when your truck is cheaper than hiring, then the town's businesses, then outside hauls; the sheet shows the day's trips, what each earned and what the roads cost it; you choose the number of trucks and the rate |
| G4 Who pays haulage (2026-12-10) | A: only businesses that move bulk (the rice and oil mill, the brick kiln, the hardware store, the construction firm) get a **Haulage** line; a worse road makes it dearer (gravel about double paved); your own truck does it for less; shops and the bakery pay nothing; figures set so that on paved roads the mill still earns spec 038's targets |
| G5 What a bus does (2026-12-11) | A: from the bus stand, on the roads you choose; a home near a bus road reaches the school, clinic, square and shops as if next door (happier homes, custom for shops, land along the route worth more); you earn the fares; more routes and buses cost drivers and fuel; a bad road slows them |
| G6 Traffic (2026-12-11) | A: **move traffic and its overlay (US-328) to the City half, 4B.** A town of about 500 with a few trucks and buses doesn't jam, and limits set low enough to make it happen would be unrealistic; roads already matter through wear and haulage. Frees 3 points in Sprint 49 |
