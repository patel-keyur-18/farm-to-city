# 034. Names, the founder's home, the loader and people indoors

- Status: Approved (the owner, 2026-12-04; every gap closed one per message). As built: US-288 ADR 0208, US-289 ADR 0209, US-290 ADR 0210, US-291 ADR 0211 (each amends this spec where it says so)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: The founder, The map (the yard and the house), UI/UX (first session, settings), Art (people on the map)
- Related ADRs: 0001, 0003, 0023, 0030, 0034, 0040, 0070, 0083, 0101, 0109, 0125, 0129, 0131, 0145, 0149, 0172, 0173, 0175, 0178, 0179, 0192, 0194, 0206, 0207
- Depends on specs: 003 (founder), 005 (ledger), 007 (saves), 009 (first session), 014 (citizens), 025 (construction), 026 (reputation), 031 (two towns), 032 (art)

## 1. Goal

The town feels like the player's own from the first second: they name the founder and the town, the game opens on its own loading screen (a farm-to-city panorama, not Unity's splash), the founder's mud hut grows era by era into a haveli, and the people on the map live a day (in at night, in from the storm) instead of standing at their doors. The lesson: a home is capital you build toward, and a name is cheap to set and costly to change.

## 2. Scope

**In:**
- **Names (US-288):** a naming card for the founder and the town; one paid rename of each, then locked; the town's name everywhere "Town 1" shows today; save schema 26.
- **The loader (US-289):** "Made with Unity" off; a still iOS launch image; our own loading screen (a farm-to-city panorama, a cart along a road-bar, one smoke wisp, honest step words, a tip); the boot split over frames and the away catch-up in slices.
- **The founder's home (US-290):** the mud hut, then a khaprail house (Hamlet), a pucca house (Village) and a haveli (Township), each built once, in order, for money and building time, each giving more store and rest.
- **People indoors (US-291):** a daily rhythm and weather for who is drawn outside.

**Out** (and where it goes):
- **The founder's family** (a spouse, children as citizens): spec 035, Sprint 37. This spec only adds each home's *family room* number, which nothing reads until spec 035.
- A woman founder: backlog (the owner, 2026-12-04).
- The Town and City homes (bungalow, villa): the Phase 4 specs.
- A bad-word filter on names: at Launch, if the store asks (F19.5).
- Anything drawn inside a house.

## 3. Rules

### 3.1 Names (US-288)

| Rule | Behaviour |
| --- | --- |
| What is named | Each town has a **founder name** and a **town name**, both in the town's sim state (saved and hashed). Each slot (spec 031) is its own game: Town 2 has its own founder and town names. |
| The naming card | A new town opens with one card before Dadi's letter: "Name your founder and your town", two text boxes each pre-filled with a suggestion, a dice button beside each for another suggestion, and **Start**. Time waits for the card (as ADR 0173's card). Under the boxes: "The family name can wait. Each can be changed once, for coins." Since spec 048 (Preview 74) a third box, *Family name*, may be left empty. |
| Existing towns | A save with no names (schema ≤ 25) shows "Town 1" / "Town 2" as today and, at its next load, the same card once, free. |
| Suggestions | The founder's: the men's names from the people names list (`people.json`). The town's: `naming.json` `townSuggestions`, invented valley names (ADR 0001, no real places). Picked by a hash of the town's seed and the die's count (ADR 0208 §6), so a dice roll is repeatable; the town's suggestion skips the other town's name. |
| Valid name | After tidying (trim, collapse double spaces, capitalise the first letter): `minLength`–`maxLength` characters (2–16); only letters (Latin, accented Latin), space, hyphen, apostrophe, period. Anything else is refused with a reason under the box ("Use 2–16 letters"; "Letters only"). **Start** stays locked until both names are valid. |
| The two towns | A town name must differ (case-insensitively) from the other slot's town name, read from that slot's `summary.json`: "Your other town is already called {name}". Founder names may repeat. |
| Paid rename | One for the founder (`founderRenameCost` 5,000) and one for the town (`townRenameCost` 20,000), each × the price index (ADR 0034), from the wallet into account 5290 *Name changes* (outside farm profit, with living costs). Too little cash: the button is locked, "Need {cost}"; no loan, no overdraft. After it, the name is set for good: the row reads "Name set for good". The treasury never pays. |
| Where it is changed | The founder: a **Change name** row on *You and your family*. The town: its row in Settings → *Your towns*. Each opens the naming card with one box and the price on its Pay button; that button is the confirm (no second card). |
| Where the names show | The town's name: the time card (always, not only with two towns), Settings → *Your towns*, the switch cards, notifications from both towns (ADR 0179, from `summary.json`), the loader ("Opening {town}…"). The founder's name: *You and your family*, Dadi's letter ("My dear {name}"), the Chronicle's lines that name the founder. |

### 3.2 The loader (US-289)

| Rule | Behaviour |
| --- | --- |
| The splash | Unity's splash off (`m_ShowUnitySplashScreen: 0`, `m_ShowUnitySplashLogo: 0`); the iOS launch screen an image (`loader_launch`, the panorama's first frame with the title). Committed once as the owner's exception to "never commit ProjectSettings" (ADR 0206), guarded by a test. |
| The look | The panorama: left to right, your hut and fields, the village with its temple, the township, the city skyline (towers, a water tank) far off; the title "Farm to City" in Baloo 2. A road along the bottom is the progress bar; a bullock cart rolls along it from the farm to the city as loading fills. One slow wisp of smoke from the hut's chimney. Nothing else moves (the owner: "not too much moving"). |
| The words | Under the road, the step: "Opening {town}…", "Catching up {hours} hours…" (under 2 hours in minutes, rounded up: "Catching up 2 minutes…"), "Building the valley…". A tip from the Codex cards (each card's first sentence), starting at a random one, changed every 4 s. |
| Reduced motion | The cart still moves (it is the progress); the smoke holds still. |
| Minimum time | At least 1 s on screen, then a 0.3 s fade into the game. No other waiting. |
| Boot steps | `GameRoot` boots over frames: (1) content and strings, (2) the save read, (3) the away catch-up in slices, (4) the scene built, (5) the fade. The bar's share of each: 10%, 10%, 60% (by sim hours done ÷ hours to do), 20%; with nothing to catch up step 3 is skipped and its share added to step 4. |
| Catch-up in slices | The away advance runs as slices of `awaySliceHours` (6 h) over frames, as **one** away period: one `AwayAdvanceCompleted`, one away card, the same rules as one call. The state after the slices equals the state after one call, bit for bit (spec 001 AC-10's chunking invariance). |
| Reused | The same loader for switching towns (spec 031's veil, which it replaces), starting the second town and loading a backup. |
| Held | A town that must choose which business it runs (spec 030 §7.3) or is not named yet (§3.1) is not caught up behind the loader: its catch-up runs after the answer, as before. A game clock ahead of the phone's waits as before (ADR 0170). |

### 3.3 The founder's home (US-290)

| Step | Opens in | Home | Cost | Build | Store | Rest | Garden beds | Family room | Livability |
| --- | --- | --- | --- | --- | --- | --- | --- | --- | --- |
| 0 | start | Mud hut, thatch (today's `hut`) | inherited (book 40,000) | — | 2,000 kg | 0.80 | 2 | 4 | — |
| 1 | Hamlet | Khaprail: mud walls, a clay-tile roof | 45,000 coins | 24 h | 2,500 kg | 0.85 | 2 | 6 | — |
| 2 | Village | Pucca brick house, lime mortar | 1,40,000 coins (see the bricks) | 48 h | 3,000 kg | 0.90 | 2 (ADR 0292) | 8 | +2 |
| 3 | Township | Haveli: two storeys round a courtyard | materials and masons, 3,50,000 at index 1.00 | 96 h (144 h by a hired gang) | 4,000 kg | 0.95 | 2 (ADR 0292) | 12 | +5 |

| Rule | Behaviour |
| --- | --- |
| Order | One step at a time, in order, once each; a step opens only in its era or later. No skipping, no going back. |
| Paying | Steps 1 and 2 are paid upfront in coins × the price index. Step 2's price includes 8,000 bricks: bricks in your kiln's yard (ADR 0129) are taken at their cost and the step costs less by the trader's price of those bricks; the rest is in the coin price. Step 3 is a build project like the pucca upgrade (spec 025, ADR 0131), `founder_haveli`: 16,000 bricks, 160 cement, 48 timber, 100 mason-days (ADR 0210); its building time starts when the materials are in. Too little cash: locked, "Need {cost}". |
| While building | You live in the old home. Every one of its numbers holds until the new one is done. The home is drawn as the build site (scaffolding round the old home, ADR 0192: nothing being built looks finished). One step builds at a time. |
| When done | The home's definition becomes the new step's: its store, rest and beds follow at once (new beds are empty, ready to sow). An event and a Chronicle line. |
| Books | The cost is capitalised onto the home (account 1600): book value = the old book value + the step's cost (40,000 → 85,000 → 2,25,000 → 5,75,000 at index 1.00, before depreciation), and each step's useful life applies from its completion. |
| Protected | Never seized, never collateral (ADR 0030). As amended by ADR 0210 (the owner's choice): it can burn like any building (ADR 0148) and property insurance covers it (ADR 0149); the house tax assesses it at its step's value (hut 40,000, khaprail 85,000, pucca 2,25,000, haveli 5,75,000 at index 1.00), capped as every house is (ADR 0109): at index 1.00 the hut pays 160 and the khaprail 340 a season, and the pucca and haveli the cap's 375 (kept by the owner, ADR 0212). |
| Store over capacity | Never happens on an upgrade (capacity only grows). |
| Livability | From the Township (when reputation is read, ADR 0145): + the home's `livability` points to the Livability score, shown as its own row in its *Why?*. |
| Family room | A number on each step for spec 035; nothing reads it in this spec. |
| Roof panel | A solar panel's place (ADR 0191) set on each new roof. |

### 3.4 People indoors (US-291)

A drawing rule only (`Sim.View`): who is drawn outside, from the clock and the weather. No sim, save or replay change.

| When | Who | Drawn |
| --- | --- | --- |
| Night, 19:00–7:00 | everyone (the founder and hands too, who stand at the door all night today) | walk to their door and go in: not drawn. Except (owner, 2026-12-05): a shop's keeper and its customers while it is open (stalls till 20:00, the kirana till 21:00, the restaurant till 22:00), and a festival's crowd till 22:00 |
| 7:00–10:00 and 16:00–19:00 | the family at home | out by their door; now and then (one walk an hour in three, by house) to the well (morning: the nearest of the old village's wells and your farm well) or the shop (evening: the nearest open one, the village grocer or your stall or kirana) and back; no pot or bag (existing frames only) |
| 10:00–16:00 | the family at home | out one hour in three, by a hash of the house's id and the hour, so the street is never all empty or all full |
| Light rain (`rain`) | the family at home, pupils | in; workers keep working, a shop's customers stay under its awning |
| `heavy_rain`, `storm` | everyone | in; labourers from outside shelter by the front of your home, beside its door under the roof's edge (owner, 2026-12-05; up to 6 drawn) until it passes; your townspeople hired as labourers go to their own house |
| `heatwave`, 12:00–15:00 | everyone, workers too | in; labourers from outside by the front of your home as in a storm |
| `frost` mornings | everyone | out from 8:00, not 7:00 |
| A festival's day | everyone | at the venue as today; rain or a storm sends them home, back when it passes |
| Animals (owner, 2026-12-05) | the herd in each cattle shed | at night (20:00–6:00), in heavy rain or a storm, and in the heatwave's 12:00–15:00 they go into their shed: one lies in each of its two open bays, seen; any others are inside, unseen. Light rain and frost: they stay out |

The weather is the one the map shows (the dev weather picker moves people too; without it, the sim's weather).

- **Going in:** a person walks to their door and fades over 0.3 s; **coming out:** appears at the door and walks off. With reduced motion they appear and vanish. Labourers from outside still walk off west at the day's end.
- **Taps:** a house or hut opens its sheet with nobody outside, as today.
- **Art:** existing frames only (stand, walk, hoe).

## 4. Data

**New or changed definitions:**

| Definition | Field | Type | Default | Bounds | Notes |
| --- | --- | --- | --- | --- | --- |
| `naming.json` | `minLength`, `maxLength` | int | 2, 16 | 1–24 | after tidying |
| `naming.json` | `founderRenameCost`, `townRenameCost` | long (1/100 coin) | 5,000, 20,000 | ≥ 0 | × the price index |
| `naming.json` | `townSuggestions` | string[] | about 30 invented names | ≥ 10, each valid | |
| `buildings.json` | `founderHome` | step[] | the four steps of §3.3 | in order | each: `id`, `era`, `cost`, `buildHours`, `storeCapacityKg`, `restRecovery`, `gardenBeds`, `familyRoom`, `livability`, `usefulLifeSeasons`, `value` (step 0); step 2 `bricks` 8,000; step 3 `project` `founder_haveli` |
| `township.json` | `builds` | | + `founder_haveli` | | 16,000 bricks, 160 cement, 48 timber, 100 mason-days, 96 h |
| `treasury.json` | `taxes.homeAssessedAs` | | removed | | your home is taxed at its step's `value` (ADR 0210) |
| `saves.json` | `awaySliceHours` | int | 6 | 1–24 | |
| `ui.json` | `loader` | | `minSeconds` 1.0, `fadeSeconds` 0.3, `tipSeconds` 4 | | |
| `ui.json` | `indoors` | | the hours of §3.4 | | |

**New or changed state** (save schema 26; `HomeStep` and `HomeBuildReadyAt` schema 27, ADR 0210):

| Entity | Field | Type | Notes |
| --- | --- | --- | --- |
| `FounderState` | `Name` | string | empty until named; hashed once set (ADR 0175's pattern) |
| `FounderState` | `RenameUsed` | bool | |
| `FounderState` | `TownName`, `TownRenameUsed` | string, bool | hashed once set (with the founder's name: the two are set together; ADR 0208) |
| `FounderState` | `HomeStep`, `HomeBuildReadyAt` | int, long | 0 and 0 for an older save; hashed once above 0 |
| `TownSummary` (`summary.json`) | `name` | string | a copy, for Settings and notifications |

## 5. Commands and events

| Command | Parameters | Validation and rejection reasons | Effect |
| --- | --- | --- | --- |
| `NameTown` | founder, town | `InvalidName` (a name fails §3.1), `AlreadyNamed` (names set) | both names set, free |
| `Rename` | town (bool), name | `NotNamed`, `RenameUsed`, `InvalidName`, `InsufficientFunds`; the other town's name is checked by the app before the command, from `summary.json` | the name changed, the cost paid to 5290, `RenameUsed` or `TownRenameUsed` (one command for both, ADR 0208) |
| `UpgradeHome` | — | `EraLocked` (era, or the haveli before construction opens), `HomeBuilding`, `HomeTopStep`, `InsufficientFunds` (ADR 0210) | steps 1–2: paid, `HomeBuildReadyAt` set; step 3: the project started |

| Event | Payload | Emitted when |
| --- | --- | --- |
| `HomeUpgradeStarted`, `HomeUpgraded` | step, cost | start; completion (a Chronicle line) |

## 6. Decision card

| Decision | Immediate cost | Delayed effect | Side effects | Reversibility |
| --- | --- | --- | --- | --- |
| Rename | 5,000 / 20,000 | none | the name everywhere | none: once, then locked |
| Upgrade the home | 45,000 / 1,40,000 / about 3,50,000 | more store, rest (less fatigue), room for family, Livability | cash spent instead of land, animals or a business | none |

## 7. UI

Previews before code: 44 the naming card (new town; rename with a price), 45 the loader (still and moving), 46 the three homes and their build sites on the map, and the home's row on *You and your family*.

```
+------------------------------------------------+
|        Name your founder and your town         |
|  Founder  [ Ravi            ] (dice)           |
|  Family name [ Patel        ] (dice)           |
|  Town     [ Kesarpur        ] (dice)           |
|  The family name can wait. Each can be         |
|  changed once, for coins.                      |
|                  [ Start ]                     |
+------------------------------------------------+

 hills ~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~~ skyline
 [hut+fields] .. [village] .. [township] .. [city]
 ════🐂🛒══════════════════════════════════════
 Catching up 31 hours…             tip line
```

*You and your family* gains: the founder's name with **Change name** (or its price, or "Name set for good") and **Your home**: the step, its numbers, the next step's cost, era and building time, **Build** (or "Opens in the Village", "Need {cost}", "Building · ready at 14:00"). *Why?* rows on the store's capacity, rest and Livability name the home.

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Given a new town, when it opens, then the naming card comes before the letter, time waits, and Start with the suggestions names both | `NamingTests.NewTownNamed`, `NamingViewTests.NamingBeforeLetter` |
| AC-2 | Given a name with digits, emoji, 1 or 17 characters, then it is refused with its reason; "  ravi  kumar " is kept as "Ravi kumar" | `NamingTests.Rules`, `NamingViewTests.CardReasons` |
| AC-3 | Given the other slot's town is "Kesarpur", when "kesarpur" is entered, then it is refused | `NamingViewTests.TownNameDiffers` |
| AC-4 | Given a named town, when the founder is renamed with enough cash, then 5,000 × the index goes to 5290 and a second rename is refused `RenameUsed`; with too little cash `InsufficientFunds` | `NamingTests.RenameOnce`, `NamingViewTests.RenameRows` |
| AC-5 | Given a schema 25 save, when it loads, then the names are empty, "Town 1" shows, the card comes once, and the hash before naming equals the old hash | `MigrationTests.Schema26_Names`, `MigrationTests.Schema25_LoadsUnnamed`, `NamingTests.OldTownHashUnchanged` |
| AC-6 | Given a named town, then the time card, *Your towns*, the switch card, a notification title and the loader show its name | `NamingViewTests.NameEverywhere` (the loader's line with US-289) |
| AC-7 | ProjectSettings has the splash off and the launch image set | `LoaderTests.SplashOff` |
| AC-8 | Given 72 h away, when caught up in 6 h slices, then the state hash equals one call's, with one `AwayAdvanceCompleted` | `AwayTests.SlicesEqualOne` |
| AC-9 | The loader's progress only rises, reaches 1 at the fade, and its words follow the steps | `LoaderViewTests.Progress`, `LoaderViewTests.Tips` |
| AC-10 | Given the Hamlet, when the home is upgraded, then 45,000 is paid, the store holds 2,000 until 24 h pass, then 2,500 and rest 0.85; step 2 refused before the Village | `HomeTests.Ladder` |
| AC-11 | Given bricks in your kiln's yard, then step 2 takes them at cost and costs less by their trader price | `HomeTests.PuccaBricks` |
| AC-12 | Given the Township, then the haveli is a project that waits for materials and builds in 96 h (144 h by a hired gang) | `HomeTests.Haveli` |
| AC-13 | The home's book value adds each step's cost; it is never seized and never collateral; it is taxed by its step and can burn (ADR 0210) | `HomeTests.Books`, `HomeTests.Protected` |
| AC-14 | Given a haveli in the Township, then Livability has a +5 row | `HomeTests.Livability`, `HomeViewTests.LivabilityRow` |
| AC-15 | At 23:00 nobody is drawn outside, and at 21:00 only people at an open shop or a festival; at 12:00 in a storm nobody but labourers sheltering by your home, and the animals in their shed; at 12:00 on a clear day about one house in three has someone out; in a heatwave at 13:00 nobody but sheltering labourers | `MapViewTests.Indoors`, `FestivalViewTests.Crowd_AtVenue` |
| AC-16 | Every home step and its build site is drawn within spec 032 AC-1 | `FarmArtTests.FounderHomes`, `SpriteSizeCheck` |
| AC-17 | Editor check by scripted touch: a new town named, a rename, the loader on a 72 h return, each home step built, a night and a storm on the map | test checklist `s36-names-home-loader.md` |

## 9. Balancing hooks

| Metric | Expected effect | Tolerance |
| --- | --- | --- |
| Archetype bots upgrade the home | each step bought when cash allows after the era's gate | the 20% rule holds (ADR 0016) |
| Village and Township pace (ADR 0097, 0120) | the home is optional: the pace unchanged when bots skip it; with it, no more than +3 days | the pace bots never build it, so the measured pace is unchanged (the Balance suite's pace tests pass); the archetypes build only with 1,50,000 spare (ADR 0210 §13), so it can't hold back an era; the +3 days with it is not measured separately |
| Founder fatigue | lower with each step's rest | no new exploit |

## 10. Decisions (with the owner, 2026-12-04)

1. The founder's family is real citizens with an ageless founder (option B): spec 035.
2. The founder is a man, named with the town on one card before Dadi's letter; a woman founder is backlog.
3. Names free on the card only; one paid change each (5,000 and 20,000, indexed); then locked.
4. The names live in the sim state (schema 26), copied to `summary.json`; old saves get the card once, free.
5. 2–16 Latin letters, tidied; the two towns' names differ; suggestions with a dice; no bad-word filter.
6. Unity's splash off by one approved ProjectSettings commit with a test (ADR 0206).
7. The loader: a farm-to-city panorama, a cart on the road-bar, one smoke wisp, step words and a tip; little motion.
8. The home ladder: khaprail (Hamlet), pucca (Village), haveli (Township).
9. Store 2,000 / 2,500 / 3,000 / 4,000, two garden beds at every step (ADR 0292), included in each step's price; rest, family room and Livability as §3.3; taxed by its step and can burn, insurable (amended at US-290, ADR 0210).
10. People indoors by the rhythm and weather of §3.4.
11. Sprint 36 is this spec; Sprint 37 spec 035; Sprint 38 the Phase 3.5 Development build.
12. US-291's plan check (owner, 2026-12-05): open shops and a festival keep their people out after 19:00; labourers from outside shelter by the front of your home; the animals go into their shed, one seen in each bay; the walks to the well and the shop are built.

## 11. Cut first

1. The walks to the well or shop (§3.4): family out by the door only.
2. The tip line on the loader.
3. The Livability bonus (§3.3).
