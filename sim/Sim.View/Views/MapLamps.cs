using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>A street lamp on the map: its acre, where it stands from the acre's centre (render.py's axes) and the way its arm points.</summary>
    public sealed class LampVm
    {
        public int TileId { get; internal set; }
        public float X { get; internal set; }
        public float Y { get; internal set; }

        /// <summary>An avenue's lamps are drawn in the avenue's own picture: here only their light.</summary>
        public const string Avenue = "avenue";

        /// <summary>"x", "xb", "y" or "yb": the end of its picture's name (real_streets.py); or <see cref="Avenue"/>.</summary>
        public string Arm { get; internal set; }
        public bool Lit { get; internal set; }
    }

    /// <summary>
    /// The street lamps the town pays for (ADR 0388, Preview 104): along the village lane, every paved road and the district's highway from end to end, by the public buildings, a few among the houses, so that none is far from one and every group of them has its own, and a few in the old village's streets. A picture only, no state: they stand
    /// from the day the treasury pays for the streets, are lit from 19:00 to 6:00, and as many of the town's stay dark as Roads goes short.
    /// </summary>
    public static class MapLamps
    {
        public const int From = 19, To = 6;

        /// <summary>No house is further than this many acres from a lamp; in the old village's streets there is one to this many lengths.</summary>
        private const int Reach = 2, Apart = 3;

        /// <summary>The village's main street, lit before it is paved.</summary>
        private const string MainStreet = "village_lane";

        public static bool Night(int hour) { return hour >= From || hour < To; }

        /// <summary>The town's own buildings: every one on a plot of its own, the council hall and the two stands by the highway; not the shops, the houses, the temple and the square.</summary>
        public static bool Public(string kind) { return kind.EndsWith("_plot", System.StringComparison.Ordinal) || kind == "council_hall" || kind == "bus_stand" || kind == "truck_stop"; }

        /// <summary>Where families go in the evening: always a lamp, whichever acre they stand on (the owner; the hospital's two acres and the clinic's have one by the pattern).</summary>
        private static bool Always(string kind) { return kind == "school_plot" || kind == "playground_plot" || kind == "hall_plot"; }

        /// <summary>Whether anything is drawn on a public acre yet: the later eras' plots are bare grass until their sign, their works or their building stands there, and no lamp waits in a meadow.</summary>
        private static bool Shown(MapVm map, TileVm t, string kind)
        {
            if (VillagePictures.Pieces(t.PlaceId, kind).Count > 0 || map.SecondaryTile == t.Id || map.EmbankmentTile == t.Id) return true;
            bool On(IReadOnlyList<int> tiles) { if (tiles != null) foreach (int n in tiles) if (n == t.Id) return true; return false; }
            return On(map.StationTile) || On(map.UtilityTile) || On(map.SolarTiles) || On(map.CollegeTiles) || On(map.HospitalTiles) || On(map.MallPlot) || On(map.ItPlot) || On(map.ExportPlot)
                || map.Businesses.Exists(b => b.TileId == t.Id || b.SecondTile == t.Id);
        }

        internal static void Add(Simulation sim, MapVm map)
        {
            if (!TreasuryRules.IsOpen(sim)) return;
            MapDef m = sim.Config.Game.Map;
            var home = new bool[map.Tiles.Count]; // the acres with houses, the builders' too, in the order the first of each was built
            var houses = new List<int>();
            foreach (Building b in sim.State.Land.Buildings)
                if (b.TileId >= 0 && !home[b.TileId] && HouseRules.IsHouse(sim, b)) { home[b.TileId] = true; houses.Add(b.TileId); }

            // Whether a road's acre has lamps, asked of its road: the town's paved ones and the village lane; not a dirt road. The highway has the district's.
            bool Lights(int tile) { int way = RoadWayRules.OfTile(sim, tile); return way >= 0 && (RoadWayRules.Paved(sim, way) || sim.Config.Game.Roads.Roads[way].Id == MainStreet); }
            bool Road(int x, int y) { int n = m.TileAt(x, y); return n >= 0 && (map.Tiles[n].Kind == TileKind.Road || map.Tiles[n].LaneBuilt); }

            bool night = Night(map.Hour);
            long service = TreasuryRules.State(sim).Condition[TreasuryRules.RoadsDepartment].MulRatio(100, 1).RoundToLong();
            void Put(int tile, float x, float y, string arm, bool district = false) { map.Lamps.Add(new LampVm { TileId = tile, X = x, Y = y, Arm = arm, Lit = night && (district || (tile * 37 + 11) % 100 < service) }); }

            var open = new Dictionary<int, string>(); // the public buildings' acres and plots
            foreach (PlaceDef p in m.Places) if (Public(p.Kind)) open[p.Tile] = p.Kind;

            foreach (TileVm t in map.Tiles)
            {
                if (t.Kind == TileKind.Road || t.LaneBuilt)
                {
                    // On one side of the road, then on the other; none on a crossing.
                    bool across = Road(t.X - 1, t.Y) || Road(t.X + 1, t.Y), down = Road(t.X, t.Y - 1) || Road(t.X, t.Y + 1);
                    if (across && down || !Lights(t.Id)) continue;
                    if (t.Avenue) { Put(t.Id, 0f, 0f, LampVm.Avenue); continue; }
                    bool far = (t.X + t.Y) % 2 == 0;
                    if (across) Put(t.Id, 0f, far ? 0.28f : -0.28f, far ? "yb" : "y"); else Put(t.Id, far ? 0.28f : -0.28f, 0f, far ? "xb" : "x");
                }
                else if (t.Kind == TileKind.Highway)
                {
                    // The highway runs along the map's rows: lit by the district, whatever the town can pay; none where a road of the town meets it or its junction stands.
                    if (Road(t.X, t.Y - 1) || Road(t.X, t.Y + 1) || t.Landmark != null) continue;
                    bool far = (t.X + t.Y) % 2 == 0;
                    Put(t.Id, 0f, far ? 0.28f : -0.28f, far ? "yb" : "y", true);
                }
                else if (open.TryGetValue(t.Id, out string kind))
                {
                    if (((t.X + t.Y) % 2 == 0 || Always(kind)) && !t.Locked && Shown(map, t, kind)) Put(t.Id, 0.47f, -0.47f, "xb");
                }
            }

            // Wherever houses stand: none further than two acres from a lamp, and one beside every group of them, touching by a side or a corner. The oldest house's acre first, so a
            // lamp stays where it is when more houses come.
            bool LampWithin(int tile, int acres) { return map.Lamps.Exists(l => System.Math.Abs(m.X(l.TileId) - m.X(tile)) <= acres && System.Math.Abs(m.Y(l.TileId) - m.Y(tile)) <= acres); }
            foreach (int h in houses) if (!LampWithin(h, Reach)) Put(h, 0.47f, -0.47f, "xb");
            var counted = new HashSet<int>();
            foreach (int first in houses)
            {
                if (!counted.Add(first)) continue;
                var group = new List<int> { first };
                for (int i = 0; i < group.Count; i++)
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++) { int n = m.TileAt(m.X(group[i]) + dx, m.Y(group[i]) + dy); if (n >= 0 && home[n] && counted.Add(n)) group.Add(n); }
                if (!group.Exists(h => LampWithin(h, 1))) Put(first, 0.47f, -0.47f, "xb");
            }
            if (!CohortRules.Joined(sim)) return;
            List<StreetPiece> streets = VillagePictures.Streets(map);
            for (int i = 1; i < streets.Count; i += Apart) // the old village's own streets
            {
                StreetPiece p = streets[i];
                int tile = m.TileAt(p.X, p.Y);
                if (tile < 0 || map.Lamps.Exists(l => l.TileId == tile)) continue; // a road or a public building lights it
                if (p.Sprite == "street_x") Put(tile, p.OffsetX, p.OffsetY + 0.13f, "yb"); else Put(tile, p.OffsetX + 0.13f, p.OffsetY, "xb");
            }
        }
    }
}
