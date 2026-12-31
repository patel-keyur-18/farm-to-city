# Art inventory (2026-11-26, US-271)

Everything the game draws, from the code at `main` (`5e5a4301`) and `sprint/28-business-hub`. Written for the graphics redesign (ADR 0172 §7, spec 032). Sprites are rendered in Blender by `tools/blender/render.py` into `unity/FarmToCity/Assets/Resources/Art/Blender/` (imported uncompressed in the Editor and ASTC 4×4 on iOS since US-283, max 2048 px, the hills 4,096); a few things are drawn in code.

**605 Blender sprites** in 10 categories as counted at US-271, plus the things drawn in code (section K). The redesign has added and deleted sprites since (`sprites.json` holds 583 on 2026-12-03); sections D and E are brought up to date to US-277, F to US-278, G to US-279, H to US-280, J to US-282, I and K to US-285, the other sections' counts are US-271's.

| Category | Sprites |
| --- | --- |
| A. Ground, terrain and boundaries | 48 |
| B. Crops and the kitchen garden | 69 |
| C. Trees and orchards | 22 |
| D. People and portraits | 139 |
| E. Animals, vehicles and machines | 20 |
| F. Your farm: houses, sheds, stores, water | 49 (current to US-278) |
| G. Your businesses and stalls | 59 (current to US-279) |
| H. The village and town | 48 (current to US-313) |
| I. Icons | 78 (current to US-285) |
| J. Effects, markers, marks and weather textures | 22 (current to US-282) |
| K. Drawn in code | 5 kinds (below, current to US-285) |

## A. Ground, terrain and boundaries (48)

- **bund_worn** (2): `bund_worn_x`, `bund_worn_y`
- **bund** (2): `bund_x`, `bund_y`
- **corner_stone** (1): `corner_stone`
- **edge_earth** (1): `edge_earth`
- **edge_grass** (1): `edge_grass`
- **edge_paved** (1): `edge_paved`
- **edge_road** (1): `edge_road`
- **edge_soil** (1): `edge_soil`
- **edge_water** (1): `edge_water`
- **fence** (2): `fence_x`, `fence_y`
- **grass_detail** (3): `grass_detail_0`, `grass_detail_1`, `grass_detail_2`
- **ground_bank** (2): `ground_bank_0`, `ground_bank_1`
- **ground_cattle** (1): `ground_cattle`
- **ground_commons** (1): `ground_commons`
- **ground_earth** (1): `ground_earth`
- **ground_grass** (1): `ground_grass`
- **ground_paved** (5): `ground_paved_11`, `ground_paved_12`, `ground_paved_3`, `ground_paved_4`, `ground_paved_8`
- **ground_road** (5): `ground_road_11`, `ground_road_12`, `ground_road_3`, `ground_road_4`, `ground_road_8`
- **ground_scrub** (1): `ground_scrub`
- **ground_soil** (1): `ground_soil`
- **ground_square** (1): `ground_square`
- **ground_village** (2): `ground_village_0`, `ground_village_1`
- **ground_water** (1): `ground_water`
- **hedge_gate** (2): `hedge_gate_x`, `hedge_gate_y`
- **hedge** (2): `hedge_x`, `hedge_y`
- **hill** (3): `hill_0`, `hill_1`, `hill_2`
- **scrub** (1): `scrub`
- **street** (2): `street_x`, `street_y`

## B. Crops and the kitchen garden (69)

- **bed** (1): `bed_empty`
- **bed_garden_coriander** (4): `bed_garden_coriander_g1`, `bed_garden_coriander_g2`, `bed_garden_coriander_g3`, `bed_garden_coriander_ready`
- **bed_garden_radish** (4): `bed_garden_radish_g1`, `bed_garden_radish_g2`, `bed_garden_radish_g3`, `bed_garden_radish_ready`
- **bed_garden_spinach** (4): `bed_garden_spinach_g1`, `bed_garden_spinach_g2`, `bed_garden_spinach_g3`, `bed_garden_spinach_ready`
- **crop_amaranth** (4): `crop_amaranth_g1`, `crop_amaranth_g2`, `crop_amaranth_g3`, `crop_amaranth_ready`
- **crop_berseem** (5): `crop_berseem_cut`, `crop_berseem_g1`, `crop_berseem_g2`, `crop_berseem_g3`, `crop_berseem_ready`
- **crop_lentils** (4): `crop_lentils_g1`, `crop_lentils_g2`, `crop_lentils_g3`, `crop_lentils_ready`
- **crop_maize** (4): `crop_maize_g1`, `crop_maize_g2`, `crop_maize_g3`, `crop_maize_ready`
- **crop_methi** (4): `crop_methi_g1`, `crop_methi_g2`, `crop_methi_g3`, `crop_methi_ready`
- **crop_mustard** (4): `crop_mustard_g1`, `crop_mustard_g2`, `crop_mustard_g3`, `crop_mustard_ready`
- **crop_okra** (4): `crop_okra_g1`, `crop_okra_g2`, `crop_okra_g3`, `crop_okra_ready`
- **crop_peas** (4): `crop_peas_g1`, `crop_peas_g2`, `crop_peas_g3`, `crop_peas_ready`
- **crop_potato** (4): `crop_potato_g1`, `crop_potato_g2`, `crop_potato_g3`, `crop_potato_ready`
- **crop_radish** (4): `crop_radish_g1`, `crop_radish_g2`, `crop_radish_g3`, `crop_radish_ready`
- **crop_rice** (4): `crop_rice_g1`, `crop_rice_g2`, `crop_rice_g3`, `crop_rice_ready`
- **crop_sorghum** (5): `crop_sorghum_cut`, `crop_sorghum_g1`, `crop_sorghum_g2`, `crop_sorghum_g3`, `crop_sorghum_ready`
- **crop_sugarcane** (1): `crop_sugarcane_g2`
- **crop_wheat** (4): `crop_wheat_g1`, `crop_wheat_g2`, `crop_wheat_g3`, `crop_wheat_ready`
- **tree_pit** (1): `tree_pit`

## C. Trees and orchards (22)

- **tree_apple** (4): `tree_apple_mature`, `tree_apple_ripe`, `tree_apple_sapling`, `tree_apple_young`
- **tree_babul** (1): `tree_babul`
- **tree_banana** (4): `tree_banana_mature`, `tree_banana_ripe`, `tree_banana_sapling`, `tree_banana_young`
- **tree_guava** (4): `tree_guava_mature`, `tree_guava_ripe`, `tree_guava_sapling`, `tree_guava_young`
- **tree_mango** (4): `tree_mango_mature`, `tree_mango_ripe`, `tree_mango_sapling`, `tree_mango_young`
- **tree_neem** (1): `tree_neem`
- **tree_papaya** (4): `tree_papaya_mature`, `tree_papaya_ripe`, `tree_papaya_sapling`, `tree_papaya_young`

## D. People and portraits (139)

- **person_boy** (10): `person_boy_back`, `person_boy_back_walk0`, `person_boy_back_walk1`, `person_boy_back_walk2`, `person_boy_back_walk3`, `person_boy_front`, `person_boy_front_walk0`, `person_boy_front_walk1`, `person_boy_front_walk2`, `person_boy_front_walk3`
- **person_elder_f** (10): `person_elder_f_back`, `person_elder_f_back_walk0`, `person_elder_f_back_walk1`, `person_elder_f_back_walk2`, `person_elder_f_back_walk3`, `person_elder_f_front`, `person_elder_f_front_walk0`, `person_elder_f_front_walk1`, `person_elder_f_front_walk2`, `person_elder_f_front_walk3`
- **person_elder_m** (10): `person_elder_m_back`, `person_elder_m_back_walk0`, `person_elder_m_back_walk1`, `person_elder_m_back_walk2`, `person_elder_m_back_walk3`, `person_elder_m_front`, `person_elder_m_front_walk0`, `person_elder_m_front_walk1`, `person_elder_m_front_walk2`, `person_elder_m_front_walk3`
- **person_founder** (12): `person_founder_back`, `person_founder_back_walk0`, `person_founder_back_walk1`, `person_founder_back_walk2`, `person_founder_back_walk3`, `person_founder_back_work`, `person_founder_front`, `person_founder_front_walk0`, `person_founder_front_walk1`, `person_founder_front_walk2`, `person_founder_front_walk3`, `person_founder_front_work`
- **person_girl** (10): `person_girl_back`, `person_girl_back_walk0`, `person_girl_back_walk1`, `person_girl_back_walk2`, `person_girl_back_walk3`, `person_girl_front`, `person_girl_front_walk0`, `person_girl_front_walk1`, `person_girl_front_walk2`, `person_girl_front_walk3`
- **person_hand_f** (12): `person_hand_f_back`, `person_hand_f_back_walk0`, `person_hand_f_back_walk1`, `person_hand_f_back_walk2`, `person_hand_f_back_walk3`, `person_hand_f_back_work`, `person_hand_f_front`, `person_hand_f_front_walk0`, `person_hand_f_front_walk1`, `person_hand_f_front_walk2`, `person_hand_f_front_walk3`, `person_hand_f_front_work`
- **person_hand_m** (12): `person_hand_m_back`, `person_hand_m_back_walk0`, `person_hand_m_back_walk1`, `person_hand_m_back_walk2`, `person_hand_m_back_walk3`, `person_hand_m_back_work`, `person_hand_m_front`, `person_hand_m_front_walk0`, `person_hand_m_front_walk1`, `person_hand_m_front_walk2`, `person_hand_m_front_walk3`, `person_hand_m_front_work`
- **person_labourer_f** (12): `person_labourer_f_back`, `person_labourer_f_back_walk0`, `person_labourer_f_back_walk1`, `person_labourer_f_back_walk2`, `person_labourer_f_back_walk3`, `person_labourer_f_back_work`, `person_labourer_f_front`, `person_labourer_f_front_walk0`, `person_labourer_f_front_walk1`, `person_labourer_f_front_walk2`, `person_labourer_f_front_walk3`, `person_labourer_f_front_work`
- **person_labourer_m** (12): `person_labourer_m_back`, `person_labourer_m_back_walk0`, `person_labourer_m_back_walk1`, `person_labourer_m_back_walk2`, `person_labourer_m_back_walk3`, `person_labourer_m_back_work`, `person_labourer_m_front`, `person_labourer_m_front_walk0`, `person_labourer_m_front_walk1`, `person_labourer_m_front_walk2`, `person_labourer_m_front_walk3`, `person_labourer_m_front_work`
- **person_town_f** (12): `person_town_f_back`, `person_town_f_back_walk0`, `person_town_f_back_walk1`, `person_town_f_back_walk2`, `person_town_f_back_walk3`, `person_town_f_back_work`, `person_town_f_front`, `person_town_f_front_walk0`, `person_town_f_front_walk1`, `person_town_f_front_walk2`, `person_town_f_front_walk3`, `person_town_f_front_work`
- **person_town_m** (12): `person_town_m_back`, `person_town_m_back_walk0`, `person_town_m_back_walk1`, `person_town_m_back_walk2`, `person_town_m_back_walk3`, `person_town_m_back_work`, `person_town_m_front`, `person_town_m_front_walk0`, `person_town_m_front_walk1`, `person_town_m_front_walk2`, `person_town_m_front_walk3`, `person_town_m_front_work`
- **portrait_advisor_bank** (1): `portrait_advisor_bank`
- **portrait_advisor_farm** (1): `portrait_advisor_farm`
- **portrait_advisor_people** (1): `portrait_advisor_people`
- **portrait_advisor_planner** (1): `portrait_advisor_planner`
- **portrait_boy** (1): `portrait_boy`
- **portrait_elder_f** (1): `portrait_elder_f`
- **portrait_elder_m** (1): `portrait_elder_m`
- **portrait_founder** (1): `portrait_founder`
- **portrait_girl** (1): `portrait_girl`
- **portrait_labourer** (2, added by US-276): `portrait_labourer_f`, `portrait_labourer_m`
- **portrait_hand_f** (1): `portrait_hand_f`
- **portrait_hand_m** (1): `portrait_hand_m`
- **portrait_town_f** (1): `portrait_town_f`
- **portrait_town_m** (1): `portrait_town_m`

## E. Animals, vehicles and machines (20)

- **animal_buffalo** (3): `animal_buffalo_eat`, `animal_buffalo_lie`, `animal_buffalo_stand`
- **animal_bullock** (3): `animal_bullock_eat`, `animal_bullock_lie`, `animal_bullock_stand`
- **animal_cow** (3): `animal_cow_eat`, `animal_cow_lie`, `animal_cow_stand`
- **plough_team** (1): `plough_team`
- **tempo** (1): `tempo`
- **tractor** (1): `tractor`
- **tractor_cultivator** (1): `tractor_cultivator`
- **tractor_trolley** (1): `tractor_trolley`
- **truck** (2): `truck_back`, `truck_front`
- **van** (2): `van_back`, `van_front`
- **village_buffalo** (1, moved from H by US-277): `village_buffalo`
- **village_cow** (1, moved from H by US-277): `village_cow`

## F. Your farm: houses, sheds, stores, water (49, current to US-278)

- **canal** (15): `canal_x` and its 12 frames `canal_x_0` to `canal_x_11`, `canal_x_dry`, `canal_end`
- **field water** (5): `channel_y`, `channel_y_dry`, `channel_gate`, `drip`, `pump_outlet`
- **water sources** (4): `well`, `well_pump`, `tubewell`, `solar_panel` (on a roof)
- **yard and hands** (5): `hut`, `hand_hut`, `hand_hut_building`, `tulsi`, `woodpile`
- **houses** (4, all facing south): `family_house_s`, `family_house_building_s`, `pucca_house_s`, `pucca_house_building_s`
- **cattle yard** (14): `cattle_shed`, `cattle_shed_front` (the roof and front pillars only, drawn over the animals in the bays), `cattle_shed_building`, `cattle_manger`, `water_trough`, `straw_stack_empty`, `straw_stack_low`, `straw_stack_mid`, `straw_stack_high`, `compost_pit_0`, `compost_pit_1`, `compost_pit_2`, `silage_pit`, `chaff_cutter` (sheets only)
- **stores and shelter** (3): `granary` (sheets only), `cold_store` (sheets only), `chhappar` (neighbours' farmsteads)

Deleted at US-278 (never drawn): the house pictures facing e, n and w (12) and `haystack`. `village_haystack` and `village_charpai` (section H) were redrawn at US-278.

## G. Your businesses and stalls (59)

Current to US-279. All realistic at 8× (`tools/blender/real_business.py`). Every one is drawn by the game.

- **on your acre, open** (10): `flour_mill_s`, `bakery_s`, `dairy_s`, `brick_kiln_s`, `tuition_s`, `restaurant_s`, `kirana_s`, `veg_stall_s`, `tea_stall_s`, `sweet_shop_s`
- **on your acre, being built (the three small shops new at US-279)** (10): `flour_mill_building_s`, `bakery_building_s`, `dairy_building_s`, `brick_kiln_building_s`, `tuition_building_s`, `restaurant_building_s`, `kirana_building_s`, `veg_stall_building_s`, `tea_stall_building_s`, `sweet_shop_building_s`
- **veg_stall on the square** (3): `veg_stall_pitch_1`, `veg_stall_pitch_2`, `veg_stall_pitch_3`
- **tea_stall on the square** (3): `tea_stall_pitch_1`, `tea_stall_pitch_2`, `tea_stall_pitch_3`
- **sweet_shop on the square** (3): `sweet_shop_pitch_1`, `sweet_shop_pitch_2`, `sweet_shop_pitch_3`
- **restaurant on the square** (3): `restaurant_pitch_1`, `restaurant_pitch_2`, `restaurant_pitch_3`
- **kirana on the square** (3): `kirana_pitch_1`, `kirana_pitch_2`, `kirana_pitch_3`
- **pitches, empty and being set up (set-up new at US-279; one for any shop)** (6): `pitch_empty_1`, `pitch_empty_2`, `pitch_empty_3`, `pitch_building_1`, `pitch_building_2`, `pitch_building_3`
- **newcomer_veg** (4): `newcomer_veg_pitch_1`, `newcomer_veg_pitch_2`, `newcomer_veg_pitch_3`, `newcomer_veg_cart_s`
- **newcomer_chai** (4): `newcomer_chai_pitch_1`, `newcomer_chai_pitch_2`, `newcomer_chai_pitch_3`, `newcomer_chai_cart_s`
- **newcomer_sweets** (4): `newcomer_sweets_pitch_1`, `newcomer_sweets_pitch_2`, `newcomer_sweets_pitch_3`, `newcomer_sweets_cart_s`
- **newcomer_meals** (4): `newcomer_meals_pitch_1`, `newcomer_meals_pitch_2`, `newcomer_meals_pitch_3`, `newcomer_meals_cart_s`
- **chimney smoke (new at US-279; drawn only while the chimney is in use)** (2): `kiln_smoke`, `kitchen_smoke`

Deleted at US-279 (never drawn): the e, n and w views of the mill, bakery, dairy, kiln, tuition centre, restaurant and kirana, open and being built (42).

## H. The village and town (48)

Current to US-313 (the secondary school, three pictures). All realistic at 8× (`tools/blender/real_village.py`; the trees `real_trees.py`, the haystack and charpai `real_farm.py`). Every one is drawn. The tethered `village_cow` and `village_buffalo` are in section E. The old village's two wells use the farm's `well` (section F).

- **the village's shops and public buildings (a building's screen shows the same picture)** (7): `village_grocery_s`, `village_chemist_e`, `village_dealer_e`, `village_tea_stall_s`, `village_temple_e`, `village_council_hall_s`, `village_dairy_e`
- **house views (the village house, the old village and the neighbours' farmsteads)** (4): `village_house_0_s`, `village_house_0_e`, `village_house_1_e`, `village_house_2_s`
- **school, secondary school, clinic, doctor's quarters and civic buildings** (11): `village_school_e`, `village_school_building_e`, `village_secondary_e`, `village_secondary_building_e`, `village_clinic_e`, `village_clinic_building_e`, `village_quarters_e`, `village_quarters_building_e`, `village_watchman_e`, `village_hall_e`, `village_playground_e`
- **the watchman's posts beside the roads** (4, US-365): `village_watch_post_s`, `village_watch_post_e` (facing a road along the map's rows, or its columns), `village_watch_post_building_s`, `village_watch_post_building_e`; the ghost while placing is the same picture, larger
- **the moving traffic** (16, US-367, at half size: 528 pixels a world unit): `traffic_car_white`, `_red`, `_blue`, `_grey`, `traffic_auto`, `traffic_bike`, `traffic_lorry`, `traffic_tempo`, each `_front` and `_back`; `truck_*`, `bus_*` and `van_*` are drawn at the same road size; the mall's, the IT firm's and the export house's pictures have no cars painted in
- **the traffic police** (4, US-366): `traffic_constable`, `traffic_constable_signal0`, `traffic_constable_signal1` (at the crossing, by day), `portrait_constable` (the road's page and the police station's)
- **the town's works (the generator without smoke once the grid came)** (6): `village_tower_e`, `village_generator_e`, `village_generator_off_e`, `village_grid_e`, `village_drains_e`, `village_collection_e`
- **empty plots (map and screens)** (12): `place_school_plot`, `place_secondary_plot`, `place_clinic_plot`, `place_quarters_plot`, `place_watchman_plot`, `place_hall_plot`, `place_playground_plot`, `place_tower_plot`, `place_generator_plot`, `place_grid_plot`, `place_drains_plot`, `place_collection_plot`
- **pond, hand pump, trees and yard things (the trees from US-275, the haystack and charpai from US-278)** (7): `village_pond`, `village_handpump`, `village_banyan`, `village_peepal`, `village_tree`, `village_haystack`, `village_charpai`
- **the banyan's panel picture (US-275)** (1): `place_banyan`

Deleted at US-280: the 28 views never drawn (3 each of the chemist, input dealer, grocer, village tea stall, temple and council hall, 8 house views and 2 of the co-op dairy), `village_dairy_s` and the 9 screen-only `place_` pictures.

## I. Icons (78)

All rendered realistic by `tools/blender/real_icons.py` since US-285 (ADR 0201), 256 px square, the business icon 224.

- **icon_animal_buffalo** (1): `icon_animal_buffalo`
- **icon_animal_bullock** (1): `icon_animal_bullock`
- **icon_animal_cow** (1): `icon_animal_cow`
- **icon_basket** (1): `icon_basket`
- **icon_bell** (1): `icon_bell`
- **icon_borewell** (1): `icon_borewell`
- **icon_business** (1): `icon_business` (new in US-285: the Businesses button, Menu row and hub)
- **icon_cart** (1): `icon_cart`
- **icon_channel** (1): `icon_channel`
- **icon_close** (1): `icon_close`
- **icon_codex** (1): `icon_codex`
- **icon_coin** (1): `icon_coin`
- **icon_compost** (1): `icon_compost`
- **icon_deed** (1): `icon_deed`
- **icon_drip** (1): `icon_drip`
- **icon_fertiliser** (1): `icon_fertiliser`
- **icon_flame** (1): `icon_flame`
- **icon_gear** (1): `icon_gear`
- **icon_good_amaranth** (1): `icon_good_amaranth`
- **icon_good_apple** (1): `icon_good_apple`
- **icon_good_atta** (1): `icon_good_atta`
- **icon_good_atta_laddoo** (1): `icon_good_atta_laddoo`
- **icon_good_banana** (1): `icon_good_banana`
- **icon_good_berseem** (1): `icon_good_berseem`
- **icon_good_bran** (1): `icon_good_bran`
- **icon_good_cattle_feed** (1): `icon_good_cattle_feed`
- **icon_good_coriander** (1): `icon_good_coriander`
- **icon_good_curd** (1): `icon_good_curd`
- **icon_good_ghee** (1): `icon_good_ghee`
- **icon_good_green_fodder** (1): `icon_good_green_fodder`
- **icon_good_guava** (1): `icon_good_guava`
- **icon_good_lentils** (1): `icon_good_lentils`
- **icon_good_maize** (1): `icon_good_maize`
- **icon_good_mango** (1): `icon_good_mango`
- **icon_good_methi** (1): `icon_good_methi`
- **icon_good_milk** (1): `icon_good_milk`
- **icon_good_mustard** (1): `icon_good_mustard`
- **icon_good_okra** (1): `icon_good_okra`
- **icon_good_paneer** (1): `icon_good_paneer`
- **icon_good_papaya** (1): `icon_good_papaya`
- **icon_good_pav** (1): `icon_good_pav`
- **icon_good_peas** (1): `icon_good_peas`
- **icon_good_potato** (1): `icon_good_potato`
- **icon_good_radish** (1): `icon_good_radish`
- **icon_good_rasgulla** (1): `icon_good_rasgulla`
- **icon_good_rice** (1): `icon_good_rice`
- **icon_good_rusk** (1): `icon_good_rusk`
- **icon_good_sorghum** (1): `icon_good_sorghum`
- **icon_good_spinach** (1): `icon_good_spinach`
- **icon_good_straw** (1): `icon_good_straw`
- **icon_good_wheat** (1): `icon_good_wheat`
- **icon_happiness** (1): `icon_happiness`
- **icon_health** (1): `icon_health`
- **icon_letter** (1): `icon_letter`
- **icon_megaphone** (1): `icon_megaphone`
- **icon_menu** (1): `icon_menu`
- **icon_orders** (1): `icon_orders`
- **icon_overlays** (1): `icon_overlays` (new in US-285: the Overlays button's medallion, was drawn in code)
- **icon_population** (1): `icon_population`
- **icon_pump** (1): `icon_pump`
- **icon_sack** (1): `icon_sack`
- **icon** (1): `icon_sapling`
- **icon_savings** (1): `icon_savings`
- **icon_scroll** (1): `icon_scroll`
- **icon_seed** (1): `icon_seed`
- **icon_shield** (1): `icon_shield`
- **icon_solar_panel** (1): `icon_solar_panel`
- **icon_spray** (1): `icon_spray`
- **icon_star** (3): `icon_star_0`, `icon_star_1`, `icon_star_2`
- **icon_weather_cloudy** (1): `icon_weather_cloudy`
- **icon_weather_frost** (1): `icon_weather_frost`
- **icon_weather_heatwave** (1): `icon_weather_heatwave`
- **icon_weather_heavy_rain** (1): `icon_weather_heavy_rain`
- **icon_weather_rain** (1): `icon_weather_rain`
- **icon_weather_storm** (1): `icon_weather_storm`
- **icon_weather_sun** (1): `icon_weather_sun`

## J. Effects, markers, marks and weather textures (22, at US-282)

- **fire_flames** (8): `fire_flames_0` to `fire_flames_7`, played at 10 a second (US-282; the single `fire_flames` is deleted)
- **fire_smoke** (1): `fire_smoke`
- **marker_pest** (1): `marker_pest`
- **marker** (1): `marker_ready`
- **marker_spoil** (1): `marker_spoil`
- **sign_locked** (1): `sign_locked`
- **sign_sale** (1): `sign_sale`
- **mark** (6, US-281; drawn in code before): `mark_oval` (the contact oval), `mark_ring` (the selection ring), `mark_lit` (the lit acre), `mark_smoke` (the kiln's smoke acres), `mark_hatch` (the overlay's smoke hatch), `mark_arrow` (the guide arrow)
- **weather** (2, US-282; drawn in code before): `weather_rime` (a 2-unit tile of hoar frost), `weather_cloud` (a cloud shadow's shape)

## K. Drawn in code (not Blender)

- **Past the map's edge:** the camera's flat meadow colour, set by `MapPresenter` (spec 010 §3.6). The view looks down on the map, so no sky is drawn.
- **The weather:** rain streaks and splashes (Unity particles, their streak and ring textures made in code) and the screen layers (wash, mist, haze, glow) in `WeatherPresenter`. The rime and cloud shadows are rendered since US-282 (section J).
- **The overlays:** each overlay's tint in five steps (`MapPresenter.Overlays`). The Overlays button's picture is the rendered `icon_overlays` since US-285 (section I). The contact oval, selection ring, lit acre, guide arrow and smoke hatch are rendered since US-281 (section J).
- **The HUD and sheets:** UI Toolkit panels, pills, buttons and badges (`UiKit`), every colour from the skin `Resources/Art/Ui/ui-skin.json` (US-284, ADR 0200), the HUD's words on cream tags, the Baloo 2 and Noto Sans fonts (ADR 0036, 0038). One rendered frame: the madder ribbon behind each sheet's title (`Art/Ui/ribbon.png`, `real_ui.py`).
- **Fly-to icons** and bounces (`Fx`, `Tweens`): they reuse the icons above.

## Proposed redesign stories (sized after the samples, spec 032)

| Story | Category | Points |
| --- | --- | --- |
| US-273 | A. Ground, terrain and boundaries, with the river's banks | 5 |
| US-274 | B. Crops and the kitchen garden | 5 |
| US-275 | C. Trees and orchards | 3 |
| US-276 | D. People and portraits (walk and work frames) | 8 |
| US-277 | E. Animals, vehicles and machines, and from H the tethered `village_cow` and `village_buffalo` (the same models) | 3 |
| US-278 | F. Your farm: houses, sheds, stores, water | 5 |
| US-279 | G. Your businesses and stalls | 5 |
| US-280 | H. The village and town | 5 |
| US-281 | I. Icons, and the code-drawn shadow, ring, arrow and overlay pictures | 3 |
| US-282 | J. Effects and markers, and the weather's look | 3 |

The points above are as proposed at US-271; spec 032 §12 re-sized the stories after the style was picked, and its figures are the ones that count (US-276 is 13; the markers moved from US-282 to US-281, which became the code-drawn marks and markers at 3 points and US-282 effects and the weather's look at 2; the icons are spec 033's).

Total about 45 points: Sprints 30–32 at about 15 points each (each story's before/after preview approved before its renders; a `RenderStats` reading each).
