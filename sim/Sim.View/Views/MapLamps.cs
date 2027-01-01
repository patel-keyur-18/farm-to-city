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
    /// The street lamps the town pays for (ADR 0388, Preview 104): along the roads near homes, by the public buildings, a few among the houses and in the old village's streets. A picture only, no state: they stand
    /// from the day the treasury pays for the streets, are lit from 19:00 to 6:00, and as many stay dark as Roads goes short.
    /// </summary>
    public static class MapLamps
    {
        public const int From = 19, To = 6;

        /// <summary>A road's lamps reach this many acres from the nearest home; among the houses there is one to this many acres each way.</summary>
        private const int Near = 3, Apart = 3;

        public static bool Night(int hour) { return hour >= From || hour < To; }

        /// <summary>The town's own buildings: every one on a plot of its own, the council hall and the two stands by the highway; not the shops, the houses, the temple and the square.</summary>
        public static bool Public(string kind) { return kind.EndsWith("_plot", System.StringComparison.Ordinal) || kind == "council_hall" || kind == "bus_stand" || kind == "truck_stop"; }

        /// <summary>Where families go in the evening: always a lamp, whichever acre they stand on (the owner; the hospital's two acres and the clinic's have one by the pattern).</summary>
        private static bool Always(string kind) { return kind == "school_plot" || kind == "playground_plot" || kind == "hall_plot"; }

        internal static void Add(Simulation sim, MapVm map)
        {
            if (!TreasuryRules.IsOpen(sim)) return;
            MapDef m = sim.Config.Game.Map;
            var home = new bool[map.Tiles.Count];
            var near = new bool[map.Tiles.Count];
            void Round(int tile)
            {
                for (int dy = -Near; dy <= Near; dy++)
                    for (int dx = -Near; dx <= Near; dx++) { int n = m.TileAt(m.X(tile) + dx, m.Y(tile) + dy); if (n >= 0) near[n] = true; }
            }
            foreach (Building b in sim.State.Land.Buildings)
            {
                if (b.TileId < 0 || home[b.TileId] || !HouseRules.IsHouse(sim, b)) continue;
                home[b.TileId] = true;
                Round(b.TileId);
            }
            foreach (PlaceDef p in m.Places) if (p.Kind == "house" || p.Kind == "old_house") Round(p.Tile); // the old village's homes
            bool Road(int x, int y) { int n = m.TileAt(x, y); return n >= 0 && (map.Tiles[n].Kind == TileKind.Road || map.Tiles[n].LaneBuilt); }
            bool Home(int x, int y) { int n = m.TileAt(x, y); return n >= 0 && home[n]; }

            bool night = Night(map.Hour);
            long service = TreasuryRules.State(sim).Condition[TreasuryRules.RoadsDepartment].MulRatio(100, 1).RoundToLong();
            void Put(int tile, float x, float y, string arm) { map.Lamps.Add(new LampVm { TileId = tile, X = x, Y = y, Arm = arm, Lit = night && (tile * 37 + 11) % 100 < service }); }

            var open = new Dictionary<int, string>(); // the public buildings' acres and plots
            foreach (PlaceDef p in m.Places) if (Public(p.Kind)) open[p.Tile] = p.Kind;

            foreach (TileVm t in map.Tiles)
            {
                if (t.Kind == TileKind.Road || t.LaneBuilt)
                {
                    // On one side of the road, then on the other; none on a crossing.
                    bool across = Road(t.X - 1, t.Y) || Road(t.X + 1, t.Y), down = Road(t.X, t.Y - 1) || Road(t.X, t.Y + 1);
                    if (!near[t.Id] || across && down) continue;
                    if (t.Avenue) { Put(t.Id, 0f, 0f, LampVm.Avenue); continue; }
                    bool far = (t.X + t.Y) % 2 == 0;
                    if (across) Put(t.Id, 0f, far ? 0.28f : -0.28f, far ? "yb" : "y"); else Put(t.Id, far ? 0.28f : -0.28f, 0f, far ? "xb" : "x");
                }
                else if (open.TryGetValue(t.Id, out string kind))
                {
                    if (((t.X + t.Y) % 2 == 0 || Always(kind)) && !t.Locked) Put(t.Id, 0.47f, -0.47f, "xb");
                }
                else if (sim.State.Land.Tiles[t.Id].Terrain == Terrain.Farm && t.X % Apart == 1 && t.Y % Apart == 1)
                {
                    // On the bund where four acres meet, when one of them has houses; not beside a road, which has its own.
                    bool homes = false, road = false;
                    for (int dy = 0; dy < 2; dy++)
                        for (int dx = 0; dx < 2; dx++) { homes |= Home(t.X + dx, t.Y + dy); road |= Road(t.X + dx, t.Y + dy); }
                    if (homes && !road) Put(t.Id, 0.47f, -0.47f, "xb");
                }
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
