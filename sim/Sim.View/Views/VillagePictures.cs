using System;
using System.Collections.Generic;

namespace Sim.View.Views
{
    /// <summary>A picture on a village acre, at render.py's world units from the acre's centre (+x lower right, +y upper right on screen).</summary>
    public readonly struct VillagePiece
    {
        public readonly string Sprite;
        public readonly float X, Y;
        public VillagePiece(string sprite, float x, float y) { Sprite = sprite; X = x; Y = y; }
    }

    /// <summary>A length of village street: its grid place, its picture and where it lies from that acre's centre.</summary>
    public readonly struct StreetPiece
    {
        public readonly int X, Y;
        public readonly string Sprite;
        public readonly float OffsetX, OffsetY;
        public StreetPiece(int x, int y, string sprite, float offsetX, float offsetY) { X = x; Y = y; Sprite = sprite; OffsetX = offsetX; OffsetY = offsetY; }
    }

    /// <summary>
    /// What the village draws and where (ADR 0061; spec 032 §3.12, US-280): the map reads it, and so do the screens, so a building's
    /// screen shows the building the map shows. The shops and public buildings face their street where their fronts face the camera.
    /// </summary>
    public static class VillagePictures
    {
        private static VillagePiece[] P(params VillagePiece[] pieces) { return pieces; }
        private static VillagePiece At(string sprite, float x, float y) { return new VillagePiece(sprite, x, y); }

        /// <summary>By the place's id: its building first, then its yard's props.</summary>
        private static readonly Dictionary<string, VillagePiece[]> Layout = new Dictionary<string, VillagePiece[]>
        {
            { "dealer", P(At("village_dealer_e", 0.10f, 0f), At("village_tree", -0.3f, 0.28f)) },
            { "temple", P(At("village_temple_e", -0.1f, 0f), At("village_peepal", 0.26f, 0.24f)) },
            { "pond", P(At("village_pond", 0.05f, 0f)) },
            { "council_hall", P(At("village_council_hall_s", -0.02f, -0.1f), At("village_tree", -0.3f, 0.3f)) },
            { "grocery", P(At("village_grocery_s", 0f, -0.12f), At("village_handpump", 0.36f, -0.36f)) },
            { "tea_stall", P(At("village_tea_stall_s", 0f, -0.18f), At("village_charpai", 0.12f, 0.28f)) }, // the cot at the back: pitch I's stall hid it
            { "banyan", P(At("village_banyan", 0f, 0.05f)) },
            { "chemist", P(At("village_chemist_e", 0.10f, 0f)) },
            { "school_plot", P(At("place_school_plot", 0f, 0f), At("village_tree", -0.38f, -0.40f)) }, // its sprite follows the school (MapPresenter.School)
            { "dairy", P(At("village_dairy_e", 0.08f, 0f)) },
            { "house_6", P(At("village_house_2_s", 0f, 0.05f), At("village_haystack", -0.28f, 0.25f)) },
            // The old village (spec 025): the farmsteads' house views and the farm's well.
            { "old_house_1", P(At("village_house_0_s", 0f, 0.05f)) },
            { "old_house_2", P(At("village_house_1_e", 0f, 0.05f)) },
            { "old_house_3", P(At("village_house_2_s", 0f, 0.05f)) },
            { "old_house_4", P(At("village_house_0_e", 0f, 0.05f)) },
            { "old_house_5", P(At("village_house_1_e", 0f, 0.05f)) },
            { "village_well", P(At("well", 0f, 0f)) },
            { "tea_stall_well", P(At("well", 0f, 0f)) },
            // The Town ring's highway verge (spec 036 §3.1), idle until spec 039: a thatched shelter and a tempo, a truck and a woodpile stand in until their pictures are drawn (spec 036 §12).
            { "bus_stand", P(At("chhappar", -0.1f, 0.02f), At("tempo", 0.16f, -0.1f)) },
            { "truck_stop", P(At("truck_front", 0f, 0f), At("woodpile", -0.24f, 0.12f)) },
        };

        /// <summary>What stands on a place's acre: its layout, else its empty plot's picture; the spare plot and the stations' plots are bare until their era.</summary>
        public static IReadOnlyList<VillagePiece> Pieces(string placeId, string kind)
        {
            if (Layout.TryGetValue(placeId ?? "", out VillagePiece[] pieces)) return pieces;
            return kind == "spare_plot" || kind == "police_plot" || kind == "fire_plot" || kind == "treatment_plot" || kind == "sewage_plot" || kind == "embankment_plot" || kind == "solar_plot" || kind == "college_plot" || kind == "hospital_plot" || kind == "mall_plot" || kind == "it_plot" || kind == "export_plot" ? new VillagePiece[0] : P(At("place_" + kind, 0f, 0f));
        }

        /// <summary>
        /// The picture a screen shows for a <c>place_…</c> name: the building's picture on the map. An empty plot's picture is itself,
        /// and so is the banyan's own panel picture.
        /// </summary>
        public static string Screen(string icon)
        {
            if (icon == null || !icon.StartsWith("place_", StringComparison.Ordinal) || icon == "place_banyan" || icon.EndsWith("_plot", StringComparison.Ordinal)) return icon;
            string place = icon.Substring("place_".Length);
            if (place == "halwai") return "sweet_shop_s"; // the town's sweet shop, off the map (spec 017)
            if (place == "house" || place == "house_1") place = "house_6"; // the village's own house (a house, and the house tax's row)
            return Layout.TryGetValue(place, out VillagePiece[] pieces) ? pieces[0].Sprite : icon;
        }

        /// <summary>
        /// The village's streets, measured from its centre's acres alone (the first map's: the Township's ring adds village acres that
        /// aren't the centre). The main street runs between the second and third rows, from the village lane west of the centre to the
        /// fields; the side lane between its second and third columns, end to end.
        /// </summary>
        public static List<StreetPiece> Streets(MapVm map)
        {
            int minX = int.MaxValue, minY = int.MaxValue, maxX = int.MinValue, maxY = int.MinValue;
            foreach (TileVm t in map.Tiles)
            {
                if (t.Kind != TileKind.Village || t.X < map.LegacyX || t.X >= map.LegacyX + map.LegacyW || t.Y < map.LegacyY || t.Y >= map.LegacyY + map.LegacyH) continue;
                minX = Math.Min(minX, t.X); minY = Math.Min(minY, t.Y); maxX = Math.Max(maxX, t.X); maxY = Math.Max(maxY, t.Y);
            }
            var streets = new List<StreetPiece>();
            if (minX > maxX) return streets;
            int row = minY + 1, col = minX + 1;
            for (int x = minX - 1; x <= maxX; x++)
                streets.Add(new StreetPiece(x, row, "street_x", x < minX ? 0.5f : 0f, -0.5f)); // the first from the lane's middle to the centre
            for (int y = minY; y <= maxY; y++)
                streets.Add(new StreetPiece(col, y, "street_y", 0.5f, 0f));
            return streets;
        }
    }
}
