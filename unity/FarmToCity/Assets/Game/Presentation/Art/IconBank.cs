using UnityEngine;

namespace Game.Presentation.Art
{
    /// <summary>The HUD, sheet and produce icons: realistic Blender renders (tools/blender/real_icons.py), framed square (spec 033 §3.4, US-285).</summary>
    public static class IconBank
    {
        public static Sprite Weather(string id) { return SpriteBank.Rendered("icon_weather_" + id) ?? SpriteBank.Rendered("icon_weather_sun"); }
        public static Sprite Coin { get { return SpriteBank.Rendered("icon_coin"); } }
        public static Sprite Sack { get { return SpriteBank.Rendered("icon_sack"); } }
        public static Sprite Basket { get { return SpriteBank.Rendered("icon_basket"); } }
        public static Sprite Close { get { return SpriteBank.Rendered("icon_close"); } }
        public static Sprite Gear { get { return SpriteBank.Rendered("icon_gear"); } }
        public static Sprite Letter { get { return SpriteBank.Rendered("icon_letter") ?? Basket; } }
        public static Sprite Bell { get { return SpriteBank.Rendered("icon_bell") ?? Basket; } }
        public static Sprite Cart { get { return SpriteBank.Rendered("icon_cart") ?? Basket; } }
        public static Sprite Ledger { get { return SpriteBank.Rendered("icon_menu") ?? Basket; } }
        public static Sprite Orders { get { return SpriteBank.Rendered("icon_orders") ?? Basket; } }

        /// <summary>The Overlays button's picture (US-153): an enamel medallion with two layers (spec 033 §3.4, the 77th icon).</summary>
        public static Sprite Overlays { get { return SpriteBank.Rendered("icon_overlays"); } }

        /// <summary>The council button's picture (ADR 0264 G16): the council hall as the map draws it, no new art.</summary>
        public static Sprite Council { get { return SpriteBank.Rendered(Sim.View.Views.VillagePictures.Screen("place_council_hall")); } }

        /// <summary>The Businesses button's picture (US-267): a little shopfront (spec 033 §3.4, the owner's B1; 224 px, the 78th icon).</summary>
        public static Sprite Business { get { return SpriteBank.Rendered("icon_business"); } }

        /// <summary>A skill star (ADR 0039 §7): 0 empty, 1 faded (possible), 2 solid (sure).</summary>
        public static Sprite Star(int kind) { return SpriteBank.Rendered("icon_star_" + kind); }

        /// <summary>A good's icon: produce by its id, seeds and saplings by kind, the inputs by name.</summary>
        public static Sprite Good(string goodId)
        {
            goodId = Sim.View.Views.PersonPictures.InUi(goodId); // a person is shown by their portrait (spec 032 §3.1)
            if (goodId.StartsWith("weather_", System.StringComparison.Ordinal)) return Weather(goodId.Substring(8));
            if (goodId == "coin") return Coin;
            if (goodId == "basket") return Basket;
            if (goodId == "sack") return Sack;
            if (goodId == "gear") return Gear;
            if (goodId == "sign") return SpriteBank.Sign;
            if (goodId == "well" || goodId == "bed_empty") return SpriteBank.Rendered(goodId) ?? Basket; // the yard's rows (US-327)
            if (goodId == "hut" || goodId.StartsWith("home_", System.StringComparison.Ordinal)) return SpriteBank.Rendered(goodId) ?? Basket; // your home and its steps (US-290)
            if (goodId == "hand_hut" || goodId == "hand_hut_building" || goodId == "granary" || goodId == "cold_store" || goodId == "silage_pit" || goodId == "chaff_cutter" || goodId == "solar_panel" || goodId == "highway_gantry") return SpriteBank.Rendered(goodId) ?? Basket; // granary: your godown in town (ADR 0087)
            if (goodId == "big_building") return SpriteBank.Rendered("big_building_s") ?? Basket; // the acre's big building (US-345)
            if (goodId == "truck") return SpriteBank.Rendered("truck_front") ?? Cart; // the truck company's rows (spec 039)
            if (goodId == "bus") return SpriteBank.Rendered("bus_front") ?? Cart; // the bus company's rows
            if (goodId == "avenue") return SpriteBank.Rendered("ground_avenue_3") ?? Basket; // spec 053 §3.6
            if (goodId == "road") return SpriteBank.Rendered("ground_road_3") ?? Basket; // the haulage route's row
            if (goodId == "family_house" || goodId == "family_house_building" || goodId == "flour_mill" || goodId == "flour_mill_building" || goodId == "bakery" || goodId == "bakery_building" || goodId == "dairy" || goodId == "dairy_building" || goodId == "brick_kiln" || goodId == "brick_kiln_building" || goodId == "tuition" || goodId == "tuition_building" || goodId == "restaurant" || goodId == "restaurant_building" || goodId == "kirana" || goodId == "kirana_building" || goodId == "hardware_store" || goodId == "hardware_store_building") return SpriteBank.Rendered(goodId + "_s") ?? Basket;
            if (goodId.StartsWith("rice_oil_mill", System.StringComparison.Ordinal) || goodId.StartsWith("food_plant", System.StringComparison.Ordinal) || goodId.StartsWith("textile_mill", System.StringComparison.Ordinal) || goodId == "mall" || goodId == "mall_1" || goodId == "mall_building" || goodId.StartsWith("it_firm", System.StringComparison.Ordinal) || goodId.StartsWith("export_house", System.StringComparison.Ordinal) || goodId.StartsWith("dairy_farm", System.StringComparison.Ordinal) || goodId.StartsWith("construction_firm", System.StringComparison.Ordinal) || goodId.StartsWith("truck_company", System.StringComparison.Ordinal) || goodId.StartsWith("bus_company", System.StringComparison.Ordinal) || goodId.StartsWith("hotel", System.StringComparison.Ordinal)) return SpriteBank.Rendered(goodId + "_s") ?? Basket; // by size (US-304)
            if (goodId == "veg_stall" || goodId == "veg_stall_building" || goodId == "tea_stall" || goodId == "tea_stall_building" || goodId == "sweet_shop" || goodId == "sweet_shop_building" || goodId == "tailor" || goodId == "tailor_building" || goodId == "carpenter" || goodId == "carpenter_building")
                return SpriteBank.Rendered(goodId + "_s") ?? Basket; // shops (spec 017), half built while being built (spec 032 §3.11)
            if (goodId == "school" || goodId == "school_building") return SpriteBank.Rendered(goodId == "school" ? "village_school_e" : "village_school_building_e") ?? Basket; // spec 018
            if (goodId == "clinic" || goodId == "clinic_building") return SpriteBank.Rendered(goodId == "clinic" ? "village_clinic_e" : "village_clinic_building_e") ?? Basket; // spec 023 §3.1
            if (goodId == "watchman_post" || goodId == "community_hall" || goodId == "playground") return SpriteBank.Rendered(goodId == "watchman_post" ? "village_watchman_e" : goodId == "community_hall" ? "village_hall_e" : "village_playground_e") ?? Basket; // spec 023 §3.7
            if (goodId == "doctor_quarters" || goodId == "doctor_quarters_building") return SpriteBank.Rendered(goodId == "doctor_quarters" ? "village_quarters_e" : "village_quarters_building_e") ?? Basket;
            if (goodId.StartsWith("utility_", System.StringComparison.Ordinal)) return SpriteBank.Rendered("village_" + goodId.Substring(8) + "_e") ?? Basket; // the utilities (spec 025 §3.1)
            if (goodId == "pitch") return SpriteBank.Rendered("pitch_empty_1") ?? Basket;
            if (goodId.StartsWith("newcomer_", System.StringComparison.Ordinal)) return SpriteBank.Rendered(goodId + "_cart_s") ?? Basket; // a newcomer's cart (spec 017 §3.7)
            if (goodId.StartsWith("trade_", System.StringComparison.Ordinal)) return SpriteBank.Rendered("icon_" + goodId) ?? Basket; // the mall's trades (US-354)
            if (goodId == "shares" || goodId.StartsWith("company_", System.StringComparison.Ordinal)) return SpriteBank.Rendered("icon_" + goodId) ?? Coin; // the share market and its companies' signs (spec 053 §3.1)
            if (goodId.StartsWith("title_", System.StringComparison.Ordinal)) return SpriteBank.Rendered("icon_" + goodId) ?? Basket; // a City title's crest (spec 053 §3.4)
            if (goodId == "star") return Star(2) ?? Basket; // a shop's stars (spec 017 §3.5)
            if (goodId == "field") return SpriteBank.SoilTile;
            if (goodId.StartsWith("village_", System.StringComparison.Ordinal)) return SpriteBank.Rendered(goodId) ?? Basket; // a station's picture (spec 043 §3.1)
            if (goodId.StartsWith("place_", System.StringComparison.Ordinal)) return SpriteBank.Rendered(Sim.View.Views.VillagePictures.Screen(goodId)) ?? Basket; // the map's picture of it (spec 032 §3.12)
            if (goodId.StartsWith("portrait_", System.StringComparison.Ordinal)) return SpriteBank.Rendered(goodId) ?? Basket;
            if (goodId.StartsWith("seed_", System.StringComparison.Ordinal)) return SpriteBank.Rendered("icon_seed");
            if (goodId.StartsWith("sapling_", System.StringComparison.Ordinal)) return SpriteBank.Rendered("icon_sapling");
            if (goodId == "fertiliser_chemical") return SpriteBank.Rendered("icon_fertiliser");
            if (goodId.StartsWith("milk_", System.StringComparison.Ordinal)) return SpriteBank.Rendered("icon_good_milk"); // buffalo and cow milk: the co-op's can (spec 033 AC-5)
            if (goodId == "tractor" || goodId == "plough_team" || goodId == "tempo") return SpriteBank.Rendered(goodId) ?? Sack; // equipment (spec 013 §7)
            return SpriteBank.Rendered("icon_good_" + goodId) ?? SpriteBank.Rendered("icon_" + goodId) ?? Sack;
        }
    }
}
