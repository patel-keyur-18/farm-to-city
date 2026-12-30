# 050. Cotton and the textile mill

- Status: Approved (the owner, 2026-12-28)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: the crop list and calendar, the City's businesses, supply chains ("Cotton → gin → spinning mill → weaving → tailor → clothes")
- Related ADRs: 0341 (§7 the textile mill with cotton; ginning is part of the mill), 0084 (the crop ladder), 0257 (a plant's own rules), 0302 (the tailor buys cloth), 0347 (evening light), 0352 (the solar park)
- Depends on specs: 003 and 020 (crops), 038 (crews), 042 (the food plant, smoke, the river), 043 (the tailor, cloth), 049 (the `city` era)
- Stories: US-352 (cotton, 3, S56), US-353 (the textile mill, 8, S56)

## 1. Goal

Your fields and the valley's grow cotton, and the City's largest employer turns it into cloth.

**Lesson:** a crop is worth more the further it is worked, and most of that worth is people's wages.

## 2. Scope

**In:** cotton as a field crop; the textile mill (ginning, spinning and weaving under one roof), its crew, buyers, smoke, noise and water.

**Out:** selling cloth to other cities by contract (spec 052, the export house); sugarcane, tomato and onion (after launch); a furniture factory (after launch, ADR 0341).

## 3. Rules and formulas

Every number is content and a first figure; the 200-seed run sets them.

### 3.1 Cotton (G1, US-352)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Sown | In the Monsoon only (kharif). A crop sown late in the Monsoon ripens in the Winter, as every crop does | |
| Opens | From the Village. Before it the sow sheet and a hand's list leave it out, and the crop calendar shows it with *From the Village* | `era` village |
| Growth | 48 hours, the only field crop longer than 15 | `growthMinutes` 2,880 |
| Harvest | 450 kg of raw cotton an acre a season, so about 225 kg a crop | `seasonYieldPerAcre` 450 |
| Price | 75 a kg | `basePrice` 75 |
| Keeps | 0.1% a day: kept for a better price or for the mill | `spoilagePerDay` 0.001 |
| Soil | Likes drier soil than rice | moisture 30 to 65 |

### 3.2 The textile mill: cotton to cloth (G2, US-353)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Makes | 1 kg of raw cotton gives 2 m of cloth (about a third is fibre) and 0.6 kg of cottonseed | yields 2.0 and 0.6 |
| Worth | 75 coins of cotton becomes about 155 of goods: 140 of cloth (70 a metre, spec 043) and 15 of seed | `cottonseed` about 25 a kg |
| Lines | One. Ginning, spinning and weaving are inside it and have no switches | |

### 3.3 Sizes and crew (G3, US-353)

First figures, at base prices, a mill run by a hired head. The profits and paybacks were the aim before it was measured; what it earns stands below (ADR 0374).

| Size | Workers | Raw cotton a day | Building and machines | Pay a season, in advance | Profit a season | Payback |
| --- | --- | --- | --- | --- | --- | --- |
| Small | 40 | 5.6 t | 16,00,000 | 12,00,000 | about 1,50,000 | 9 to 11 seasons |
| Medium | 70 | 9.8 t | 28,00,000 | 21,00,000 | about 3,00,000 | 9 to 11 |
| Large | 100 | 14 t | 40,00,000 | 30,00,000 | about 4,50,000 | 9 to 11 |

The crew follows spec 038 §3.1: a worker's post pays 30,000 a season, your townspeople first, neighbours fill the rest, so the mill always runs full. One of the posts is the head's.

**The pay is large beside the profit**, so a day standing still costs a lot: about 3,20,000 for the small mill. Measured 2026-12-30 on 1,000 towns (ADR 0374) in a town where the mill is the only business, so every event of a business lands on it (the hardest case), a season earns:

| Size | Cards answered | Cards left to the head (G7) | No events at all |
| --- | --- | --- | --- |
| Small | 98,000 | 1,04,000 | 3,27,000 |
| Medium | 1,81,000 | 1,93,000 | 5,83,000 |
| Large | 2,67,000 | 2,94,000 | 8,53,000 |

**The plan page shows an average season of the year** with nothing going wrong, the same on every day you look: 2,14,000, 3,84,000 and 5,54,000 for a head of ordinary skill, so the price comes back in 7 to 8 seasons, and in 12 to 20 in the hardest case above. In a real City the events fall on all your businesses: in three with thirteen each, a large mill earned about 9,00,000 a season in the middle (from 24,000 to 17,90,000), back in about 5. Cotton's price swings: a mill earns nearly three times as much in the best season as in the worst.

Before G7 a small mill left alone lost about 4,25,000 a season. The reserve matters: a mill that holds no cash beyond its pay can miss the next season's.

### 3.4 Selling (G4, US-353)

| Rule | Behaviour | Default |
| --- | --- | --- |
| First | Your own tailor, at the market price | 70 a metre |
| Then | The village's small demand, at the market price | a few dozen metres a day |
| The rest | The wholesaler, every morning, with no limit, by the other mills' share and haulage (spec 038 §3.2, spec 039 §3.4) | about 66.50 a metre |
| Later | The export house takes what its contracts promise before the wholesaler does (spec 052) | |

### 3.5 Running the mill (US-353)

It follows the food plant (spec 042 §3.1) unless this section says otherwise.

| Rule | Behaviour | Default |
| --- | --- | --- |
| Opens | From the City, on an industrial plot with a road, water and the grid; one mill, on two acres side by side on one plot at every size (G8): the estate's long plots are two acres, at the rent already paid | era `city`, `acres` 2 |
| Hours | 7:00 to 19:00. It buys power by the kilo, so it pays no evening light (spec 049 §3.10) | |
| Run by | You (your one business), a hired head at 36,000 a season, or a manager | |
| Your cotton | First, from your store, up to a daily setting (none, 500 kg, 2 t, all), at today's market price; never cotton that a running forward contract still needs | 500 kg |
| The valley's cotton | The rest of the day's need, at the regional price + 3%, all year | |
| Only while it pays | On a day when cotton costs more than its goods bring, it buys none and says so; the crew is still paid | |
| Power | By the kilo of cotton, 30% less with the solar park | 4 a kg |
| No power | With the grid stopped, or the solar park closed for want of upkeep (spec 049 §3.4), it is idle that hour, the crew still paid, one alert | |
| Settled | At 19:00: goods sold, cotton paid from the day's sales, so it needs no cash for stock | |
| Haulage | Cotton, cloth and seed by weight, on your trucks or a hired lorry (spec 039 §3.4) | cloth 0.15 kg a metre |
| Enlarged | From small to medium to large, where it stands, for the difference in price | |
| A strike or breakdown you left unanswered (G7) | Its hired head deals with it, from the mill's cash or overdraft: the quick repair of a breakdown (6 hours, 2,500), or a second supplier in a strike (1,000). You can always answer first, and then you pay, as everywhere. Run by you, or past its overdraft, the card's free choice applies | `headAnswers` |

### 3.6 Neighbours and the river (G5, US-353)

| Rule | Behaviour | Default |
| --- | --- | --- |
| Smoke and noise | A source like the others (spec 042 §3.3) | reach 300 m; smoke 0.03 land value, 0.02 health; noise 0.04 land value, 1 happiness |
| The river's load | 15, 25 or 35 by size; none while it is closed or idle for the season | `river.effluent` |
| Its own cleaning plant | Bought once: **10%** of the mill's building and machines (1,60,000, 2,80,000 or 4,00,000). It leaves **a fifth** of the load: 3, 5 or 7. A bigger mill needs a bigger one: enlarging adds 10% of the difference to the price | `cleaning.share` 0.10, `cleaning.leaves` 0.20 |
| Its running cost | From the mill's cash each season, in its books as *Repairs and upkeep* | 6,000, 10,500 or 15,000 |
| Under the limits policy | A mill with a cleaning plant pays **no compliance**; its smoke and noise are halved like everyone's. Without one it pays 5% of its sales, and its load is halved | |

Example: every home served by the sewage plant, a large food plant (30) and a large rice and oil mill (15): the river stands at 55. A large textile mill takes it to 20, *foul*; with its cleaning plant to 48, *murky*.

## 4. Data

| Definition | Field | Default | Bounds |
| --- | --- | --- | --- |
| `crops.json` `cotton` | `era` (a new optional field; none means from the first day), season, growth, yield, moisture as §3.1; seed 0.9 kg an acre a season, never saved (hybrid); labour 4 h an acre a day; fertility 5 a season | | the loader's crop bounds |
| `goods.json` | `cotton` (kg, 75, not eaten), `seed_cotton` (kg, 2,000), `cottonseed` (kg, 25, not eaten); `cloth` gains `kgEach` 0.15 | | price > 0 |
| `region.json` | `cotton`: season factors Spring 1.05, Summer 1.08, Monsoon 0.91, Winter 0.96 (cheapest when the valley picks it); the trader takes 1,000 kg a day; `cottonseed` and `seed_cotton` | | |
| `businesses.json` `textile_mill` | era, needs, sizes (§3.3), one line with its two outputs, power a kg, `cleaning` | §3.3 to §3.6 | share 0 to 1; leaves 0 to 1 |
| `township.json` `emissions`, `town.json` `river.effluent` | `textile_mill` | §3.6 | |

**State** (save schema 45, Sprint 56, hashed once used): the mill's own state as the food plant's (today's kilos, your daily setting); `CleaningPlant`, a yes or no; the business's `SecondTile`.

**Processing order:** as the food plant's: hourly work, 19:00 the settlement, the close its pay, upkeep and compliance, then the river.

## 5. Commands and events

| Command | Validation | Effect |
| --- | --- | --- |
| `FoundBusiness`, `EnlargeBusiness` with `textile_mill` | the City; a ready plot; one mill; the cash | the mill, or its next size |
| `BuildCleaningPlant(business)` | a textile mill of yours, open; none yet; the cash in the mill | the load falls from the next close |
| `SetPlantOwn` as the food plant's | | your cotton a day |

| Event | Consumers |
| --- | --- |
| `PlantIdle` (existing) | the bell, the sheet |
| `CleaningPlantBuilt` | the mill's page |
| `RiverTurned` (existing) | the Town page, the Chronicle |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Sow cotton | seed and an acre for 2 days | about 17,000 coins a crop | the acre grows nothing else meanwhile | clear the crop |
| Keep it or sell it | none | Winter's harvest price is lowest; Summer and the Monsoon pay about 17% more | room in the store | any day |
| Build the mill | 16,00,000 to 40,00,000 | a payback of 9 to 11 seasons | 40 to 100 jobs; noise, the river | sell or close it |
| A season's pay | 12,00,000 to 30,00,000, in advance | the mill runs full | the cash you hold back for a bad season | paid each close |
| The cleaning plant | 1,60,000 to 4,00,000 | no compliance to pay, a cleaner river | canal fields, riverside land, reputation | none |

## 7. UI

Previewed before any UI code, as artifacts drawn in the game: cotton's four pictures in a field and its sow row; the mill at its three sizes on the estate; its founding page, Today page and settings; the cleaning plant's row and card. Every number has a *Why?*. The pages are the food plant's, with these rows of its own:

```
Textile mill · 100 workers
  Today            14 t of cotton · 28,000 m of cloth
  100 of 100 working · 74 from your town
  Your cotton      [ None ] [ 500 kg ] [ 2 t ] [ All ]
  The river        takes 35 off it · [ Clean its water · 4,00,000 ]
```

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Cotton is refused before the Village; it is sown in the Monsoon only, ripens in 48 hours (72 hours away included) and yields 450 kg an acre a season at every factor 1; its seed is never saved | `CottonTests.Season`, `CropTests.CropLadder_SeasonTotals` |
| AC-2 | An acre of cotton earns within 15% of an acre of rice a season, seed paid | `CottonTests.Margin` |
| AC-3 | A kilo of cotton gives 2 m of cloth and 0.6 kg of seed, to the gram over a day | `TextileTests.Recipe` |
| AC-4 | Your cotton first, by the setting and never contract-held; the valley's fills the rest; none is bought on a day it would lose | `TextileTests.Buying` |
| AC-5 | Your tailor, the village, then the wholesaler with no limit; the day settles without cash for stock | `TextileTests.Selling` |
| AC-6 | 40, 70 and 100 posts, your townspeople first; pay in advance; enlarging keeps the crew | `TextileTests.Crew` |
| AC-7 | Refused before the City, off a ready plot, without the grid, and a second one | `TextileTests.Ready` |
| AC-8 | Idle with the grid or the solar park stopped, the crew paid, one alert | `TextileTests.NoPower` |
| AC-9 | The river's load by size; a fifth of it with the cleaning plant; no compliance then; enlarging charges its share | `TextileTests.Cleaning` |
| AC-10 | Save, load and clone keep it; older saves load without it | `TextileTests.SavedAndCloned`, `MigrationTests.City45` |
| AC-11 | Every page at 80, 100 and 125%, every number with a *Why?* | `TextileViewTests`, `SheetLayoutCheck` |
| AC-14 | It covers both acres of a two-acre plot at every size; a one-acre plot, or one half taken, is refused; closing it frees both | `TextileTests.TwoAcres`, `TextileViewTests.OnTheMap` |
| AC-13 | A strike or breakdown left unanswered is dealt with by the head from the mill's cash or overdraft; not when you run it, nor past the overdraft; answered by you, you pay | `TextileTests.HeadAnswers` |
| AC-12 | On 200 seeds: §3.3's measured profits and paybacks; no money loop; cotton doesn't move the eras' pace or the 20% rule beyond their limits | `GateTests.TextileTargets`, `TextileTests.Season`, `NoLoop`, `ArchetypeTests` |

## 9. Balancing hooks

| Metric | Expected | Lever |
| --- | --- | --- |
| The mill's profit a season, hired, in the hardest case | about 98,000, 1,81,000 and 2,67,000, the middle of 200 towns within about a third to a half of it (the owner, 2026-12-30: the mill stays as it is, the target follows what 1,000 towns show; it was 1,50,000, 3,00,000 and 4,50,000) | cloth's price, power a kg, cotton a worker |
| Jobs held by the town | most of the posts at 1,500 people | wage |
| Cotton's share of sown acres in the Monsoon | a fifth to a half on a large farm | yield |
| The river in a city with every factory | murky with the cleaning plant, foul without | `effluent` |

**Pictures** (within the 80 computed MB of the four City businesses, ADR 0341): the mill at three sizes, open and being built; cotton's four stages; icons for cotton, its seed, cottonseed: about 20 MB.

## 10. Gaps closed (owner, one per message)

| Gap | Decision |
| --- | --- |
| G1 When cotton is sown and how long it takes (2026-12-28) | A: sown in the Monsoon only, 48 hours to grow, one large harvest that hardly spoils; about rice's income an acre a season; the mill buys from the valley's stores the rest of the year |
| G2 What the mill makes (2026-12-28) | A: one line, cotton to cloth; the cottonseed is sold as a by-product. No yarn: nothing else in the game uses it |
| G3 How many people work there, and its sizes (2026-12-28) | A: 40, 70 or 100 workers, the City's largest employer; a season's pay in advance as in the other mills |
| G4 Who buys the cloth (2026-12-28) | A: your tailor, then the village, then the wholesaler takes all the rest at about 5% under the market; the export house's contracts (spec 052) pay more and are a choice, never a rescue |
| G5 What it does to its neighbours and the river (2026-12-28) | A: a heavy load on the river (15, 25 or 35), and a cleaning plant of its own, bought once for 10% of the mill's price, that leaves a fifth of it; a mill with one pays no compliance under the limits policy (5% of a large mill's sales, about 4,10,000, would be nearly all its profit) |
| G8 How much land the mill covers (2026-12-29) | A: two acres at every size, so making it larger never needs new land. The estate has 10 acres; the mill takes 2 and leaves 8 for the other five kinds of factory |
| G7 What happens to the mill when a strike or breakdown card goes unanswered (2026-12-29) | A: the mill's head takes the cheap fix from the mill's own cash. One night away could cost more than a season's profit |
| G6 From when cotton can be sown (2026-12-28) | A: from the Village; the first weeks stay simple, and it serves about 360 days before the mill |

**Open:** none.
