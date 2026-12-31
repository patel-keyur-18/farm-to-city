# 032. Graphics redesign: a realistic valley

- Status: Approved (the owner, 2026-11-27)
- Author: Claude
- Reviewer: Keyur Patel
- GDD sections: Art direction, Camera and map, Weather and the day's light
- Related ADRs: 0007, 0036, 0041 §8, 0043, 0088, 0094, 0172 §7 §8
- Depends on specs: 008 (the map, and the weather on the map, ADR 0083), 010 (the map's layout)

## 1. Goal

The valley looks real: lime-washed houses with their brick showing through, a wheat acre of thousands of stalks, people in their own clothes in the sun and the sky's light. A closer default view shows it, and the phone stays at about 60 fps without heating. No rule of the game changes.

## 2. Scope

**In:**
- **The pick (US-271, Preview 27):** the realistic style: physically lit materials, no outline. Option B (short baked shadows on buildings) was the first pick; **after the device check the owner dropped baked shadows altogether (ADR 0183, 2026-11-27): Option A.** The code-drawn contact oval under moving things stays.
- **The device check first (US-283, Sprint 30):** the realistic house, wheat acre and the hand and his wife in the game at the new zoom, read on the iPhone before the other sprites are re-rendered.
- **The redesign, one category a story (US-273 to US-282, Sprints 30 to 33):** every Blender sprite on the map re-rendered realistic at twice today's resolution; the map's code-drawn pictures to match.
- **The camera:** the default view 3 acres across; the closest zoom 2 acres across.

**Out:**
- **The UI** (sheets, buttons, fonts, the HUD and the 76 icons; but see §3.1: a person's picture in the UI is their portrait): restyled to match in its own spec, 033, written in Sprint 32 against the finished map, coded in Sprints 34 and 35 (the owner, 2026-11-27). Until then the icons stay as they are.
- **Any sim, content-balance or save change.** Goldens do not move.
- **New shaders, lights or particles in Unity.** Everything realistic is in the render; the game still draws sprites.
- **Time-of-day light on the buildings** (a sun that moves): the sun is fixed. **No baked shadows (ADR 0183).**

## 3. Rules

### 3.1 The style

| Rule | Behaviour | Why |
| --- | --- | --- |
| Renderer | Blender Cycles on the CPU, 96 samples, denoised (OpenImageDenoise), AgX view transform with the *Medium High Contrast* look, exposure +0.15. Transparent film. | Preview 27's realistic sample. Measured 2 to 19 s a sprite on the Mac: about an hour for all of them. |
| Materials | Physically based (`samples.py` `real_material`): each surface's colour from today's palette, a procedural pattern for its detail (plaster, brick, tile, wood, earth, grass, soil, cloth, skin, hair, wheat, leaf), a roughness for what it is made of, a bump. Skin, wheat and leaves let light through (subsurface). | The sample's look; today's palette keeps the valley's colours. |
| Outline | None. | The realistic sample. |
| Light | One sun from the screen's upper left as today (azimuth unchanged), **elevation 60°** (Preview 27 used 50°), warm (1.00, 0.92, 0.80), energy 5.2, a 2° disc for soft edges; the sky's blue fill (0.55, 0.70, 0.92) at 0.85. | The owner asked for short shadows (Option B): at 60° a shadow is 0.58 × the height (0.84 at 50°), so a house's shadow stays inside its own acre. |
| Camera | Today's: orthographic, 2:1 dimetric, rotated 45°, tilted 60°. | The map's tiles and pivots don't change. |
| People | Realistic in material and light, **6 heads tall**, modelled at the height of ADR 0039 (about the hut door's) and drawn at 55% of it since ADR 0385 (`FigureSizes`), a natural size beside houses and vehicles: heads about a quarter bigger than true proportion so a face just shows at the default zoom. Clothes as approved in Sprint 5 (pagdi, dhoti and vest; a cotton saree with the head uncovered, a bun, bindi and bangles). New bodies for every kind, with walk (4 frames) and work frames as today. **The device check's body is rebuilt before the kinds are dressed** (the hand and his wife are redrawn too): closed shoulders, one smooth skin with no ball joints, cloth that wraps and folds (pallu, pleats, gamchha, dhoti) in place of flat strips and rods, and a better face (softer brows, a blended nose, a real hairline). Built by script: clean, simple people, not lifelike faces. | The owner, 2026-11-27 (7.5 heads: a 6-point head at the default zoom, no face); the rebuild, the owner, 2026-11-28 (up close the device check's body reads as a jointed wooden doll, which a portrait shows). |
| Portraits | The card portraits rendered realistic and close up, in the same style, at today's 256 px. **Wherever the UI shows a person it shows their portrait** (the People button, list rows, sheet headers, person chips and buttons); full bodies are the map's. Day labourers get portraits of their own (a man and a woman): 15 portraits. Only which picture is loaded changes (sizes, layout and colours are spec 033's), except the People button as built below. **As built (ADR 0188):** a portrait keeps its own `ppu` 528, so `render.py` leaves it alone; its bottom tenth is clear with rounded corners; the People button's picture is 96 units and lifted as the Orders bag is, so the word reads clearly below it (the owner, 2026-11-28). | Faces show on the cards. The owner, 2026-11-28: a 6-head body's face is about 11 phone pixels on the People button and 7 on a chip (a portrait's head there is about 60, an estimate until rendered). |

### 3.2 Sizes and memory

| Rule | Behaviour | Why |
| --- | --- | --- |
| Render resolution | **8× the game's 1× density** (until every sprite is re-rendered the manifest keeps today's 528 and gives each realistic sprite its own `ppu` 1,056, ADR 0182) (`render.py` `SCALE` 8): 1,056 px an acre (today 528). The manifest's `pixelsPerUnit` becomes 1,056; `SpriteBank` reads it, so sprites keep their size on the map. | At the new default zoom an acre is 844 phone pixels on the iPhone 13: today's 528 would be stretched 1.6× and soft. |
| Largest sprite | `hill_2`, 2,318 × 1,608 at 8×: the import's maximum size becomes 4,096 for the hills only; everything else fits 2,048. | Measured: only one of today's 605 sprites is over 1,024 px at 4×. |
| Compression | iOS override on every rendered sprite: ASTC 4×4 (8 bits a pixel), mipmaps on. Unity skips it for a picture whose sides aren't powers of two, so the import step compresses each picture itself at its own size, and an iOS build with one that isn't ASTC 4×4 stops and names it (`PictureFormatCheck`, US-340). The default platform stays uncompressed. | 4× the pixels at a quarter of the bytes: about today's 195 MB (260 MB with mipmaps). |
| Memory budget | Rendered sprites aim at **320 MB** or less on the iPhone with mipmaps, read in Xcode's memory report at the device check. A target, not a hard limit (the owner, 2026-11-28, ADR 0184): each story reports its figure. | Today about 260 MB; Option B estimated about 300. |

### 3.3 Shadows (none baked: ADR 0183)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Baked shadows | **None.** No `_shadow` sprites, no shadow layer, no weather `shadow` value. | The owner, 2026-11-27, after the device check: "I don't want shadows at all." (US-283 built the mechanism and counted it: +9.6% draw calls at the whole map, ADR 0182; it was removed.) |
| Contact shadow | Today's code-drawn soft oval under people, animals, vehicles and some buildings stays; US-281 makes it softer to match. | The owner's answer to ADR 0183: without it moving things float on the realistic ground. |
| Light | The Blender sun at 60° lights each render (its own shading, not a cast shadow on the ground). | Shading stays; the ground carries no shadow. |

### 3.4 The camera

| Rule | Behaviour | Why |
| --- | --- | --- |
| Default view | **3 acres across the screen** for a new town, a reset and a town with no saved camera (the content value; it replaces `MapInput.OpeningHalfHeight` 1.4, about 6 acres across the iPhone). | The owner, 2026-11-27. |
| Played town | A town with a saved camera reopens where it was left, zoom included, at launch and on a town switch; each town keeps its own (so since Sprint 6, spec 031). There is no home button. | The owner, 2026-11-28 (Sprint 30 review, question 1): the player's own zoom is not reset at every launch. A home button would be new UI. |
| Closest zoom | **2 acres across** (`MapCamera.MinHalfHeight`, in `IsoGrid.cs`, from 3 to 2 acre widths). | The owner, 2026-11-27: room to look closer. At 2 across an acre is 1,266 phone pixels against 1,056 rendered: 1.2× stretched, still sharp enough. |
| Farthest zoom | **6.1 acres across** (`camera.furthestAcresAcross`, ADR 0384); while you choose a place on the map, as far as before (about 13.5). | The owner, 2026-12-31. The whole map until then. |
| Saved camera | A town saved with a zoom outside the new bounds opens clamped into them (already the rule, `IsoGrid.Clamp`). | No migration needed. |

### 3.5 The frame-time guard (ADR 0094, ADR 0172 §8)

| Rule | Behaviour |
| --- | --- |
| The bar | On the iPhone 13, at the most crowded view: main thread p95 ≤ 8.3 ms, GPU p95 ≤ 11 ms, about 60 fps, under 1% of frames over 25 ms, no heating over a 20-minute session (the phone warm, not hot; no iOS thermal warning). |
| The device check (US-283, read 2026-11-27: GPU p95 7.94 ms, main 4.43 ms, 59.3 fps, 2.03% over 25 ms; ADR 0182, 0183) | The realistic house, field and the hand and his wife replace today's in a branch build, with their shadows and the new zoom. One Development build (`Game.Editor.BuildCli`, Xcode quit first, `Builds/iOS` deleted first), both p95s and the memory read at the default view and at the farthest zoom with a Village bot town. **The GPU p95 passed; the owner chose no baked shadows anyway (ADR 0183).** The build stands the realistic house, wheat and people in for every house, crop and person, gives every other caster the house's shadow scaled, and loads a 271 MB ASTC ballast, behind a Development-only switch (*Art check*, off by default). Since Sprint 33, with every map picture real, the switch loads all 581 real pictures at launch (the worst case a player reaches: about 262 MB as ASTC 4×4) and a 5.1 MB ballast for spec 033's UI frames and icons (the owner, 2026-12-03, option B). |
| Every story | `Game.Editor.RenderStats` at all three views, growth over 10% reported (sprite pixels count too: a new column, `spritePixels`, the sum of visible sprites' screen area). |
| The phase's build | Both p95s read again on the iPhone before the last art pull request. |

### 3.6 The ground and the river (US-273, ADR 0184)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Ground texture | Seamless and procedural (no image textures): grass, earth, soil and scrub from the palette's colours through the same sun and AgX as every sprite (per-channel gains calibrated). Never two coplanar overlapping tops (Cycles renders the overlap black): patches step 0.4 mm, a road acre is built from boxes that don't overlap. | A tile must join its neighbours; the palette keeps the valley's colours. |
| Variants | Grass, earth, soil and scrub each have 3 variants (`ground_grass`, `_1`, `_2`), the same size and pivot; an acre's variant is `GroundVariants.Pick(x, y)`, a fixed hash of its place. | A field of acres doesn't repeat like wallpaper. No sim or save state. |
| The river | `ground_water` and `edge_water` are 12 frames each (`_0` to `_11`) played at 10 a second (`WaterFlow`); each frame leads into the next and frame 11 into 0; reduced motion holds frame 0. Presentation only: the clock is the app's. | The owner: "flowing naturally, with animation, realistic", "12 frames, 10 fps". About 28 MB of the budget. |
| Hills | Rendered at 8× with a 4,096 px import (`hill_2` 2,318 × 1,608). | §3.2. |
| Tile mesh | Ground, edge and hill sprites are imported as Sprites with a coarse mesh (at most 24 triangles): the tight mesh of an 8× render is about 190. | Measured: +245% triangles otherwise. |

### 3.7 The crops and the kitchen garden (US-274, ADR 0185)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Canopy | A full dense canopy: about three times the toon art's plants and leaves, a second set between the ridges once grown. | The owner, 2026-11-28. |
| Leaves and colour | Pointed folded blades; green materials take a per-channel gain and a matt surface so AgX renders the palette's own green; a few crops have their own gain; sarson's flowers have a faint light of their own in the render only. | Raw palette leaves render pale; reflected yellow renders cream. |
| Paddy | Still water. | The owner: real paddy water barely moves; no memory. |
| Beds | The same plank bed, 5 × 5 plants. | The owner: easy to find and tap. |
| Frame | Each render is held to the recorded frame and anchor. | AC-1. |
| Fodder cut | Once a fodder field's first cut is due it is drawn tall, whatever its stand's progress. After a morning's real cut it is drawn half cut (`crop_berseem_cut`, `crop_sorghum_cut`) until 12:00. A picture only: nothing in the sim changes. | The owner, 2026-11-28: you see the morning's cut, and the field doesn't look half empty all day. |

### 3.8 Trees and orchards (US-275, ADR 0186)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Crowns | Built leaf by leaf, each kind with its own leaf shape, limbs showing through the gaps. | The owner, 2026-11-28: matches the dense crops; the kinds can be told apart. |
| Fruit | In bunches on the side the camera sees, about half as long as the toon art's; about 2.5 to 4 times life size beside the tree. | A ripe tree must read at the game's zoom; closer to life size does not show. |
| Repeated trees | Orchards, neighbours' groves, the scrub's babul and the far bank's mango are each drawn 92% to 108% of size, fixed by their place. Single trees are not scaled. | The owner: break up identical copies at no memory cost. |
| Shade | None (ADR 0183): fallen leaves under the neem and the village tree; the basin's and the banyan's floors barely take shade. | The owner wants no shadows. |
| Frame | Each render is held to the recorded frame and anchor. | AC-1. |

### 3.9 Animals, vehicles and machines (US-277)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Pictures | 20: buffalo, cow and bullock (standing, eating, lying), the plough team, the tempo, the tractor (plain, with cultivator, with trolley), the truck and the van (front and back), and the neighbours' tethered cow and buffalo. Each keeps its frame and anchor; the game's draw scales are in `FigureSizes` since ADR 0385 (animals and the plough team 55%, young animals 70% of that, machines 50%; before: ADR 0088's). | AC-1; the owner's "every sprite keeps its world size and anchor". |
| Someone at work | The plough and the tractor at work have a man: a ploughman behind the plough team, drawn by the game from an existing person picture (he does not fit the plough's frame: 23% over its top at people's size), and a driver rendered into `tractor_cultivator` at 80% of other people's size. **As built (ADR 0189):** the tractor is open, with a bar behind the seat (a roof hid the driver's face and raising it broke AC-1); the ploughman is at people's size. Parked machines and the screens' equipment pictures have nobody. On a festival's day nobody works (ADR 0147), so no machine is drawn at work: the tractor stays parked and the bullocks rest (the sprint's review, ADR 0190). He is a picture only: not one of your people (a tap on the ploughman opens the field). Both wear the farm hand's clothes. | The owner, 2026-11-28: realistic work needs somebody at it. |
| Not now (done since: spec 044, US-326) | Hiring or assigning a person to a plough or tractor (and asking you to hire first when nobody is free) is a game rule: backlog until the whole redesign is done, then its own spec (amends spec 013). | The owner, 2026-11-28: art only for now. |

### 3.10 Your farm (US-278)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Pictures never drawn | **Deleted, 13:** `family_house`, `family_house_building`, `pucca_house` and `pucca_house_building` facing e, n and w (12: every house plot and the labour quarters face south, as do the sheets and the placement ghost), and `haystack` (no code asks for it, ADR 0064). Their PNGs, manifest rows, rows of `docs/art/sprite-world-sizes.json` and render-script entries go; the models stay in the scripts. | The owner, 2026-11-29: nothing on screen changes, and no preview could show them. |
| The canal flows | The minor canal in water is 12 frames at 10 a second, as the river (§3.6): each leads into the next and frame 11 into 0, and neighbouring segments meet; reduced motion holds frame 0. The dry canal, both field channels (wet and dry), and the water at the pump outlet and the tube-well stay still pictures. No shader or particles. | The owner, 2026-11-29: the canal runs beside the flowing river; a channel's water is about 12 phone pixels wide at the default view (the canal's about 23), too small for its movement to show. About 4.6 MB more. |
| Solar panels on roofs | A pump's panel lies on a roof, drawn just over the building: the well pump's on the founder's front thatch, the borewell's on its pump room's slab. One picture (`solar_panel`, a flat roof mount; no legs or post). A tap on a panel opens what it lies on: *You and your family* (as a tap on the hut) or the borewell's field. | The owner, 2026-11-29, reviewing Preview 31. Without the tap rule a panel's tap opened the tree place or acre behind it. |
| Beside the houses | `village_haystack` and `village_charpai` are redrawn here (moved from US-280), and so look new wherever they stand. A homestead acre keeps the shade tree and the charpai, at (0.06, −0.40) on the open front between the courtyards; **no haystack** there: at full size it fits nowhere clear of two houses (today's covered the right-hand house with 23% of its picture), and the families keep no cattle. | The owner, 2026-11-29: the old pictures beside the houses overlapped them. |
| A grander founder's house | Not in this redesign: the founder's house upgrades (hut, pucca house, grand haveli) are a game rule with its own spec after the art work (F21.4, "After the redesign"). | The owner, 2026-11-29 (option A). |

### 3.11 Your businesses and stalls (US-279)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Pictures the game draws | 51: ten businesses on your own acre seen from the front (`_s`), the half-built mill, bakery, dairy, kiln, tuition centre, restaurant and kirana (7), your five shops on the square's three pitches (15), the empty pitches (3), newcomers on pitches (12) and their carts (4). The same files are the sheets', the placement ghost's, the HUD's Businesses button (the mill), the town halwai's (the sweet shop) and the town dhaba's (the restaurant) pictures. | The plan check (US-279): every path that names a business picture. |
| Pictures never drawn | **Deleted, 42:** the e, n and w views of `flour_mill`, `bakery`, `dairy`, `brick_kiln`, `tuition`, `restaurant`, `kirana` and of their `_building` pictures. Their PNGs, manifest rows and size-table rows go; the models stay in the scripts. | The owner, 2026-12-01: nothing on screen changes, and no preview could show them. |
| Smoke only while working | The kiln and the restaurant are drawn with no smoke, and the kiln with no glow. A still smoke picture appears over the chimney only while it is in use: the kiln while it can fire (open, its worker at work in working hours, not the Monsoon, room in the yard, money for fuel); the restaurant, **on your own acre only**, while it serves lunch or dinner, with smaller, lighter smoke. The pitch restaurant's painted puff goes. No particles or shader; reduced motion changes nothing (nothing moves). | The owner, 2026-12-01: the painted smoke showed at night, in the Monsoon and with a full yard. |
| Nothing unfinished looks finished | A shop being built never draws its finished picture. **6 new pictures:** `veg_stall_building_s`, `tea_stall_building_s`, `sweet_shop_building_s` on your acre, and `pitch_building_1` to `_3`, one a pitch for all five shops (bamboo poles, rolled cloth, crates, the pitch's number). Their sheets and rows show the acre's half-built picture, a pitch shop's too (as the restaurant's and kirana's do). Each keeps a finished picture's frame and anchor. | The owner, 2026-12-01: a sweet shop looked ready for 36 hours before it could sell. |
| A tap on a pitch | A tap on a pitch's picture (empty, your shop or a newcomer's) opens the square, whose rows open your shop (**See**). It is checked before the village buildings' tap areas; their own pictures still open them. | The owner, 2026-12-01: the open vegetable stall on pitch I opened the village tea stall, and at its foot the school. |
| Rules and saves | The view model only reads state: no sim, rule, balance or save change; golden replays do not move. | Art and UX only. |

### 3.12 The village and town (US-280)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Map pictures | 39 re-rendered: 28 village pictures (the village's shops and public buildings, the four farmstead house views, the pond, the hand pump, the school, clinic and doctor's quarters with their half-built pictures, the watchman's post, hall and playground, the tower, the generator on and off, the grid, drains and collection post) and the 11 empty plots. The generator keeps its smoke while it runs (until the grid), as the sim counts it. | The plan check (US-280): every path that names a village picture. |
| Views never drawn | **Deleted, 28:** 3 each of the chemist, council hall, input dealer, grocer, village tea stall and temple, 8 of the three house designs and 2 of the co-op dairy. PNGs, manifest rows and size-table rows go; the models stay in the scripts. | The owner, 2026-12-01: nothing on screen changes, and no preview could show them. |
| Screens show the map's picture | A village place's screen, and every row that shows a village building, uses the same picture as the map, except the co-op dairy's sheet (its milk can) and the banyan (its own panel picture). The old village's houses and wells get one too. The 9 `place_` screen pictures and `village_dairy_s` are deleted (the 11 `_plot` pictures stay; the banyan's is already new). Only which picture is loaded changes. | The owner, 2026-12-01: the screens would show buildings that no longer look like the real ones. |
| The old village is drawn | Its five houses use the four farmstead house views and its two wells the farm's `well`; no new picture. The spare plot stays bare. Their places are previewed (ADR 0064). | The owner, 2026-12-01: spec 025's approved layout has them, and they were never drawn. |
| Streets keep to the centre | The main street (between the centre's second and third rows, from the village lane) and the side lane (between its second and third columns) are measured from the centre's acres alone, as ADR 0061 laid them out. | A fault since the Township's ring (US-253): the old village's acres moved the side lane out of the centre and ran the main street across bare land. |
| Rules and saves | No sim, rule, balance or save change; golden replays do not move. | Art and UX only. |

### 3.13 The map's code-drawn pictures and markers (US-281)

| Rule | Behaviour | Why |
| --- | --- | --- |
| Rendered once, at 8× | The pictures `SpriteBank` drew at runtime with `Painter` at 132 px a unit (the contact oval, the selection ring, the lit acre, the smoke's hatch, the guide arrow) become PNGs at 1,056 px a unit, loaded like every render (`SpriteBank.Rendered`, ASTC 4×4 with mipmaps on iOS). The flat ones are drawn by `tools/blender/marks.py` (PIL, supersampled), the arrow and markers by `tools/blender/real_marks.py` (Blender). | The plan check: at the default zoom the ring and lit acre were stretched 6.4× (9.6× at the closest), the oval's rings showed as bands. Drawing them in code at 8× needs a 170 MB buffer for the ring alone (the owner, 2026-12-02: option B). |
| The contact oval | Its old size and pivot (1 × 0.5 units), one smooth fade from the middle, a little softer than the old four rings. | ADR 0183: the ovals stay, softer. |
| The selection ring | A highlight, not a solid line: a thin feathered cream line on the acre's edge, about two-thirds opaque at its middle; it still pulses and the placing ghost's ring still tints it green or red. Old acre-sized frame (140 × 74 at 1×) and pivot. | The owner, 2026-12-02 (Preview 35, option A): "small thickness and fade colour, not pitch white". |
| The lit acre | A soft green glow from the acre's edge inward, a soft line on the edge and a faint wash, tinted green in code as today. The frame grows from the inset diamond to the whole acre (140 × 74). | Preview 35, option A: the same family as the ring. |
| The kiln's smoke acres | One picture of its own colours, not tinted: a smoky grey veil fading at the acre's edge and a soft red line. One renderer an acre (was a red-tinted lit acre and a red ring). | Preview 35, option A. |
| The overlay's smoke hatch | A smoky red-grey veil fading at the acre's edge and a red glow inside the edge, no stripes; the hatch mesh keeps its UVs (same 140 × 74 layout ×8). | Preview 35, option B: it says "smoke", as the kiln's acres do. |
| The markers | Ready, spoiling and pests: a small enamel disc (green, amber, red) with a white sign (a tick, "!", a beetle) on a cream rim, about 0.18 units across (was a 0.35-wide balloon), standing on its bottom edge where the old balloon's stand stood. They still bob. | The owner, 2026-12-02: the "warning arrow" (the "!" balloon) must be small and not obstruct; all three redesigned together (Preview 35, option A; it matches spec 033's medallions). Moved here from US-282. |
| The guide arrow | The same outline and pivot (at its tip), bevelled gold on a cream rim, facing the screen, about 0.11 units wide (was 0.20). | The owner, 2026-12-02: small, must not obstruct (Preview 35, option A). |
| Sizes | The markers' and the arrow's world size shrink on purpose: AC-1 judges only their anchor across (`SpriteSizeCheck.Resized`); each stands on its foot where the old one's foot was placed. Every other mark keeps its old world size. | The owner, 2026-12-02. |
| An oval under every animal | The cattle on both cattle acres (every pose; a heifer's oval at her 0.7) and the farmsteads' tethered cow and buffalo stand on the contact oval, sized to their footprint (`ContactOvals`), just under the animal. The plough team keeps its machine's. | ADR 0183 and §3.3 promise it under animals; the code drew none (the plan check). The owner, 2026-12-02. |
| Overlay tints | Unchanged: vertex colours on one mesh, nothing to stretch. | The plan check. |
| The Overlays button's picture | Not here: spec 033's US-285. | |
| Rules and saves | No sim, rule, balance or save change; golden replays do not move. | Art and UX only. |

### 3.14 Effects, signs and the weather's look (US-282)

| Rule | Behaviour | Why |
| --- | --- | --- |
| The last old pictures | `fire_flames`, `fire_smoke`, `sign_sale` and `sign_locked` re-rendered realistic at 8× (`tools/blender/real_effects.py`), each held to today's frame and anchor (AC-1). The 76 icons are spec 033's. | The plan check: these four are the only map sprites still in the old art. |
| A fire flickers | The flames are 8 frames played at 10 a second (`fire_flames_0` to `_7`, one size and pivot), each fire out of step with the others; the squash goes. The smoke rises and fades as today. Reduced motion holds frame 0 and the smoke still (before US-282 the fire moved with reduced motion on: a fault, now fixed). The flames and smoke about +5.8 MB (8 frames of 798 × 676). | The owner, 2026-12-03 (option B): real fire reads by its flicker; a squashed picture looks like rubber. |
| The signs | The same boards made realistic: weathered wood on a post; the sale sign a painted gold coin, the locked sign a brass padlock hanging on it. The screens' "land" picture shows the new sale sign until spec 033's icons. About +0.2 MB. | The owner, 2026-12-03 (option A): painted words would not read at the half size a for-sale acre draws it. |
| The weather's textures | The rime is a rendered tile of frost crystals (2 units at 528 px a unit, 1,056 px, ASTC; was 256 px at 128, stretched 6.6× on the phone), the cloud shadows a rendered cloud shape (was a round blob); the rain's streak and splash finer, still made in code. Same sprites and particle systems: no new particle, shader or light. About +1.8 MB (the old textures were made in code, not in `sprites.json`). | The owner, 2026-12-03 (option B). |
| The weather's grades | Every weather's colour, saturation, brightness, wash, mist and haze in `ui.json` `weatherLook` checked on the realistic map, today against retuned on real frames, all 7 (Preview 36, approved 2026-12-03). Retuned: the heatwave (multiply 1.0, 0.82, 0.6 at 0.25, no pale wash, haze 0.06, saturation 0.9, brightness 1.08), the frost (multiply 0.82, 0.88, 0.96 at 0.3, wash 0.04, saturation 0.82, brightness 1.02, rime 0.95) and the cloudy day's cloud shadows (0.3, was 0.22); sun, rain, heavy rain and storm kept. Look only: no sim, rule or balance change. | The owner, 2026-12-03 (option B): the October grades were set for the flat art; on the realistic map the heatwave washes out and the frost greys heavily. |
| Rules and saves | No sim, rule, balance or save change; golden replays do not move. | Art and UX only. |

## 4. Data

**Changed definitions** (`content/ui.json`, the map's look; not balance):

| Definition | Field | Type | Default | Bounds | Notes |
| --- | --- | --- | --- | --- | --- |
| `camera` (new) | `defaultAcresAcross` | float | 3 | 2 to 6 | The default view. |
| `camera` | `closestAcresAcross` | float | 2 | 1.5 to 3 | The closest zoom. |
| `camera` | `furthestAcresAcross` | float | 6.1 | 4 to 16 | The furthest zoom (ADR 0384). |
| `weatherLook.weathers` | `heatwave`, `frost`, `cloudy.clouds.alpha` | as spec 008 §3.4 | §3.14 (US-282) | the loader's (unchanged) | Retuned for the realistic map in Preview 36: values in §3.14's grades row. |

**State:** none. No save change; goldens unchanged.

**Art files:** every map picture in `Resources/Art/Blender/*.png` is re-rendered at 8× (done at US-282). `sprites.json`'s `pixelsPerUnit` stays 528 for the rows with no `ppu` of their own, the 76 icons (spec 033's, kept at 256 px); every realistic sprite states its own `ppu` (1,056; portraits and the rime 528; the cloud shadow 512) (ADR 0182, 0188).

## 5. Commands and events

None: presentation only.

## 6. Decision card

No player decisions.

## 7. UI

The map only, as in Preview 27's realistic column; every story shows a before and after of its category at the new default zoom, published as an exact-looking artifact, before its renders go in. No sheet is restyled (spec 033); a sheet shows its category's new pictures (US-276's portraits).

## 8. Acceptance criteria

| ID | Given / When / Then | Test |
| --- | --- | --- |
| AC-1 | Given each realistic sprite at 1,056 px a unit (its own `ppu`), when any rendered sprite is placed, then its anchor stays within 0.01 world units of today's (its pivot's distance from the frame's middle across and from its bottom up) and its frame within 5% (people 15%: new bodies). *Amended by ADR 0182 §7: 1% was not reachable for a realistic silhouette (no outline, real stalks, slimmer figures).* *The three markers and the guide arrow shrink on purpose (§3.13, the owner, 2026-12-02): only their anchor across is judged; each stands on its foot (the arrow on its tip) where the old one's foot was placed.* | `Game.Editor.SpriteSizeCheck` (new, Editor: every sprite's world size and anchor against `docs/art/sprite-world-sizes.json`, the table of today's recorded before any new art) |
| AC-2 | Every map sprite in `SpriteBank` has its realistic render. | `RenderedArtTests.EveryNameSpriteBankAsksForIsRendered` (new, Sim.View.Tests, Sprint 33: every fixed name the game asks for is in `sprites.json`, and the manifest and the PNGs match both ways); names made from content by the category tests (`CropArtTests`, `TreeArtTests`, `PeopleArtTests`, `AnimalArtTests`, `FarmArtTests`, `BusinessArtTests`, `VillageArtTests`, `MarkArtTests`, `EffectArtTests`). *Planned as an Editor check (`Game.Editor.RenderedArtCheck`); written as a dotnet test so CI runs it (ADR 0199).* |
| AC-3 | *Withdrawn (ADR 0183): no baked shadows.* | |
| AC-4 | For a new town, a reset or a town with no saved camera (the default half-height moves from `MapInput.OpeningHalfHeight` into `MapCamera`, read from `content/ui.json`) the view is 3 acres across; the closest zoom is 2 acres across; the farthest 6.1, and wider while you choose a place (ADR 0384). A town with a saved camera reopens as saved (AC-5). | `IsoGridTests.DefaultAndClosestZoom`, `.WiderWhileChoosingAPlace` (Sim.View) |
| AC-5 | A saved camera inside the bounds opens as saved; one outside them opens clamped. | `IsoGridTests.SavedZoomClamped` (new, Sim.View) |
| AC-6 | `content/ui.json` validates the camera fields and their bounds. | `UiContentTests.Camera` (new, Sim.View.Tests: `ui.json` is loaded by `Sim.View`'s `UiLoader`) |
| AC-7 | On the iPhone 13 the device check meets §3.5's bar, or the redesign switches to Option A. | Device: the US-283 test checklist (both p95s, memory, 20 minutes of play) |
| AC-8 | Every category's before/after preview approved before its renders go in; each story's `RenderStats` reading recorded. | Review: the story's ADR |
| AC-9 | Goldens unchanged. | The golden replay tests |
| AC-10 | The ground's three variants: each has the base's size and pivot and an acre's pick is steady and not striped. | `GroundVariantTests.PickIsSteadyEvenAndNotStriped`, `WaterFlowTests.EveryGroundVariantIsRenderedAtTheBaseSizeAndPivot` |
| AC-11 | The river is 12 frames at 10 a second that loop, all at one size and pivot; reduced motion holds frame 0. | `WaterFlowTests.TheLoopIsTwelveFramesAtTenAndComesBack`, `ReducedMotionHoldsFrameZero`, `EveryWaterFrameIsRenderedAtOneSizeAndPivot` |
| AC-12 | Every ground, edge and hill sprite has at most 24 triangles. | `Game.Editor.SpriteSizeCheck` (Editor) |
| AC-13 | Every field crop and garden crop of `content/crops.json` at all four stages, the empty bed, the planting pit and the neighbours' sugarcane is rendered at 8×. | `CropArtTests.EveryCropStageAndBedIsRenderedAt8x` |
| AC-14 | A fodder field is drawn tall once its first cut is due, half cut from a morning's cut until 12:00, then tall again. | `CattleViewTests.Fodder_LooksCut_TillNoon` (the two cut pictures: AC-13's test) |
| AC-15 | Every fruit tree of `content/trees.json` at all four stages, the neem, babul, village tree, the banyan, its panel picture and the temple's peepal is rendered at 8×. | `TreeArtTests.EveryTreePictureIsRenderedAt8x` |
| AC-16 | A repeated tree's size factor is the same every time for its place, within 0.92 to 1.08, and one acre's trees differ. | `TreeSizeTests.FactorIsSteadyWithinEightPercentAndMixed` |
| AC-17 | Every person's map picture (11 kinds, front and back: standing and 4 walk frames; a work frame for the founder, hands, labourers and townspeople: 124) is rendered at 8×, and every one of the 15 portraits is there (US-276). | `PeopleArtTests.EveryPersonPictureIsRendered` (new, Sim.View.Tests) |
| AC-18 | Every person picture the UI asks for (a full-body name, `people` or the founder) resolves to a portrait that is there; any other picture name is unchanged. | `PeopleArtTests.EveryUiPersonPictureIsAPortrait` (new, Sim.View.Tests), `OwnerViewTests.Owners_Show_Portraits` |
| AC-19 | The story toast asks only for a picture that is there: the person's portrait, or the Chronicle's scroll if the person is gone by then. | `ChronicleViewTests.Toast_PictureIsAlwaysThere` |
| AC-20 | Every animal, vehicle and machine picture of §3.9 (20) is rendered at 8×. | `AnimalArtTests.EveryAnimalAndVehiclePictureIsRendered` (new, Sim.View.Tests) |
| AC-21 | The plough team and the tractor with its cultivator, at work, have a man; the parked tractor and tempo have none; on a festival's day no machine is at work. The ploughman is on the map's view of the plough team only (the tractor's driver is in its render, so AC-20 and the preview cover him). | `EquipmentViewTests.Map` (extended: the plough team's ploughman picture, none on parked machines) |
| AC-22 | Every farm picture the game draws (39 with `village_haystack` and `village_charpai`, and the canal's 12 frames) is rendered at 8×; the 13 never drawn are gone from the manifest and the files (US-278). | `FarmArtTests.EveryFarmPictureIsRenderedAt8x`, `NeverDrawnPicturesAreGone` (new, Sim.View.Tests) |
| AC-23 | Only the river and the canal in water move: the dry canal, the channels and the pours stay still. The canal's 12 frames share one size and pivot and all differ; reduced motion holds frame 0. | `WaterFlowTests.OnlyTheRiverAndTheCanalInWaterFlow`, `EveryWaterFrameIsRenderedAtOneSizeAndPivot` (extended to the canal), `ReducedMotionHoldsFrameZero` |
| AC-24 | The roof panels sit on their roofs and open what they lie on when tapped; the homestead acre's charpai stands clear of every house picture on both plots. | Editor: scripted touch and captures (Unity layout, no dotnet test); the clearance measured pixel by pixel at the plan |
| AC-25 | Every business picture the game draws (51 of today's and the 6 new, and the smoke) is rendered at 8×; the 42 never drawn are gone from the manifest and the files (US-279). | `BusinessArtTests.EveryBusinessPictureIsRenderedAt8x`, `NeverDrawnPicturesAreGone` (new, Sim.View.Tests) |
| AC-26 | A kiln smokes only while it can fire: not at night, in the Monsoon, with a full yard, with no worker or no money for fuel, or while being built. A restaurant smokes only on your own acre while serving. | `BusinessPictureTests.KilnSmokesOnlyWhileItCanFire`, `RestaurantSmokesOnlyWhileServingOnYourAcre` (new, Sim.View.Tests) |
| AC-27 | A shop or business being built draws its half-built or set-up picture, on your acre and on each pitch, never its finished one. | `BusinessPictureTests.NothingBeingBuiltLooksFinished` (new, Sim.View.Tests) |
| AC-28 | The smoke sits on its chimney, the businesses and pitches overlap nothing they stand beside, taps on a pitch's picture open the square (empty, a newcomer's, being built and open), and every other tap opens what it did, the village tea stall's, the school's, the banyan's, the pond's and the temple's own pictures included. | Editor: scripted touch and captures (Unity layout, no dotnet test) |
| AC-29 | Every village picture the game draws (§3.12: 39) is rendered at 8×; the 28 views never drawn, `village_dairy_s` and the 9 `place_` screen pictures are gone from the manifest and the files. | `VillageArtTests.EveryVillagePictureIsRenderedAt8x`, `RemovedPicturesAreGone` (new, Sim.View.Tests) |
| AC-30 | A village building's screen picture is its picture on the map. | `VillagePictureTests.EveryPlaceScreenShowsItsMapPicture` (new, Sim.View.Tests) |
| AC-31 | Every place on the map but the spare plot has a picture that exists, the old village's houses and wells included. | `VillagePictureTests.EveryPlaceButTheSparePlotIsDrawn` (new, Sim.View.Tests) |
| AC-32 | The main street and the side lane stay in the village centre, whatever other village acres the map has. | `VillagePictureTests.StreetsKeepToTheVillageCentre` (new, Sim.View.Tests) |
| AC-33 | On the map nothing in the village, the old village or a neighbour's farmstead hides a house or a pitch, and taps open what they did. | Editor: scripted touch and captures (Unity layout, no dotnet test) |
| AC-34 | The contact oval, selection ring, lit acre, kiln smoke, smoke hatch, guide arrow and three markers are rendered at 8× (1,056 px a unit); the oval, ring, lit acre, smoke and hatch keep the acre's old frame and pivot, the arrow and markers their old pivot at their new size (§3.13). | `MarkArtTests.EveryMarkIsRenderedAt8xAtItsSize` (new, Sim.View.Tests) |
| AC-35 | Every animal picture the map draws (the cattle's 9 and the tethered cow and buffalo) has a contact oval no wider than the animal's picture. | `MarkArtTests.EveryAnimalHasAnOval` (new, Sim.View.Tests); Editor captures for where it is drawn |
| AC-36 | The fire's 8 frames, its smoke and the two signs are rendered at 8× within AC-1, the flames' frames at one size and pivot; the old single `fire_flames` is gone (US-282). | `EffectArtTests.EveryEffectIsRenderedAt8x` (new, Sim.View.Tests) |
| AC-37 | A fire's flames loop through 8 frames at 10 a second; fires whose ids are under 8 apart are out of step, and so are a house and a business of the same id; reduced motion holds frame 0. | `FireFlickerTests.LoopIsEightFramesAtTenOutOfStep`, `ReducedMotionHoldsFrameZero` (new, Sim.View.Tests); Editor capture |
| AC-38 | The rime and the cloud shadows are rendered textures (`weather_rime`, `weather_cloud`) at their stated sizes. | `EffectArtTests.WeatherTexturesAreRendered` (new, Sim.View.Tests); Editor captures of all 7 weathers |
| AC-39 | Every weather's retuned look loads within the loader's bounds and is the one approved in the preview. | `UiContentTests.WeatherLookIsTheApprovedOne` (the loader's bounds and the approved values); Preview 36 and Editor captures |

## 9. Balancing hooks

None: no rule or number of the game changes.

## 10. Open questions

- **ASTC 4×4 on fine detail** (wheat awns, saree borders): looked at on the phone at the device check; ASTC 5×5 or 6×6 for the ground if memory needs it.
- **Spec 033 (the UI restyle):** written and approved in Sprint 32 (ADR 0194).
- ~~Sprite memory measured above the computed figure~~ **(closed 2026-12-27, ADR 0340):** most pictures were not ASTC in the build (ADR 0319). Since US-340 every one is, and the iPhone 13 has 1,307 MB to spare with all 706 loaded (56 MB before).

## 11. Cut first

1. The work frames' extra poses (keep one work frame a kind).
2. *(Shadows: gone, ADR 0183.)*
3. The 4,096 import for the hills (render them at 6× instead).

## 12. The plan (re-sized after the pick)

| Sprint | Stories | Points |
| --- | --- | --- |
| 30 | US-283 the device check (2); US-273 ground, terrain and boundaries, with the river's banks (5); US-274 crops and the kitchen garden (5); US-275 trees and orchards (4) | 16 |
| 31 | US-276 people and portraits: new 6-head bodies, walk and work frames, portraits (13); US-277 animals, vehicles and machines, with the neighbours' tethered cow and buffalo (3) | 16 |
| 32 | US-278 your farm (6); US-279 businesses and stalls (6); US-280 the village and town (6); spec 033 written | 18 |
| 33 | US-281 the map's code-drawn pictures and markers (contact shadow, ring, lit acre, kiln smoke, arrow, overlays, markers) (3); US-282 effects and the weather's look (2); the phase's device build (spec 033 was approved in Sprint 32, ADR 0194: no review here) | 5 |
| 34–35 | The UI restyle (spec 033: US-284 8, US-285 6, US-286 5; the Overlays button's picture is US-285's) | 19 |

Was 45 points over Sprints 30 to 32; now 55 over Sprints 30 to 33 (people +5 for new bodies, shadows +4 across buildings and trees (dropped by ADR 0183; the points stay as slack), the device check +2, US-281's icons moved to spec 033 −1). Phase 4 starts about three sprints later than ADR 0172 planned.
