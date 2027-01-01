using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>A business whose visitors drive in (US-367): the mall, the export house, the IT firm. Its forecourt lies on the highway, over two acres of one row.</summary>
    public readonly struct YardVm
    {
        public readonly long Business;
        public readonly string TypeId;

        /// <summary>The middle of its two acres on the row, and the row.</summary>
        public readonly float Centre;
        public readonly int Row, Bays;

        /// <summary>It is open now: nobody turns in at a closed one, and who is inside drives home.</summary>
        public readonly bool Open;

        public YardVm(long business, string typeId, float centre, int row, int bays, bool open) { Business = business; TypeId = typeId; Centre = centre; Row = row; Bays = bays; Open = open; }
    }

    /// <summary>What the map tells the moving traffic (US-367, ADR 0382). Presentation only: nothing here is state, costs anything or changes a number.</summary>
    public sealed class TrafficVm
    {
        /// <summary>How much of a full day's traffic is out now: by the town's size, the time of day and the weather (over 1 on a large town's festival evening). 0: none.</summary>
        public float Flow { get; set; }

        /// <summary>The night's empty roads (ADR 0386): not even the trader's truck is seen driving.</summary>
        public bool Quiet { get; set; }

        /// <summary>Cars and auto-rickshaws (from the Township), and goods lorries (from the Town); motorbikes and tempos come first.</summary>
        public bool Cars { get; set; }
        public bool Lorries { get; set; }

        /// <summary>You run the truck company, so its trucks are on the road.</summary>
        public bool OwnTrucks { get; set; }

        /// <summary>By tile: the named road, or −1; and by named road its word (0 clear, 1 busy, 2 jammed) and whether traffic police keep it moving.</summary>
        public int[] RoadOfTile { get; set; } = System.Array.Empty<int>();
        public int[] Word { get; set; } = System.Array.Empty<int>();
        public bool[] Police { get; set; } = System.Array.Empty<bool>();

        /// <summary>The named road each of your buses serves.</summary>
        public List<int> Buses { get; } = new List<int>();

        public List<YardVm> Yards { get; } = new List<YardVm>();
    }

    public static class MapTraffic
    {
        private const int Hour = 3600, Morning = 6 * Hour, Night = 20 * Hour, FestivalEvening = 17 * Hour, FestivalNight = 22 * Hour;

        /// <summary>
        /// Traffic by the time of day (the owner, 2026-12-31, ADR 0386): half of it from 6:00, all of it from 7:00, slowing from 19:00, and empty roads from 20:00 to 6:00. A festival's
        /// evening, from 17:00, brings out more, the larger the town; from 21:00 they go home, and the roads are empty from 22:00, as the festival's crowd goes home.
        /// </summary>
        public static float ByTime(long secondOfDay, bool festival, long people)
        {
            if (Quiet(secondOfDay, festival)) return 0f;
            float full = secondOfDay < 7 * Hour ? 0.5f : festival && secondOfDay >= FestivalEvening ? Evening(people) : 1f;
            return full * System.Math.Min(1f, ((festival ? FestivalNight : Night) - secondOfDay) / (float)Hour);
        }

        /// <summary>A festival's evening against a full day: a tenth more in a village, half as much again at 2,000 people.</summary>
        private static float Evening(long people) { return 1.1f + 0.4f * System.Math.Min(1f, people / 2000f); }

        /// <summary>The night's empty roads: nobody comes, and whoever is still out drives home.</summary>
        public static bool Quiet(long secondOfDay, bool festival) { return secondOfDay < Morning || secondOfDay >= (festival ? FestivalNight : Night); }

        /// <summary>By the weather: a third in heavy rain or a storm, a little less in rain.</summary>
        public static float ByWeather(string weather) { return MapIndoors.Storm(weather) ? 0.35f : MapIndoors.Rain(weather) ? 0.8f : 1f; }

        /// <summary>By the town's size: a few vehicles from the Village, more from the Township and the Town, all of it from the City.</summary>
        private static float ByEra(Simulation sim)
        {
            if (TownshipRules.CityReached(sim)) return 1f;
            if (TownshipRules.TownReached(sim)) return 0.8f;
            if (TownshipRules.Reached(sim)) return 0.55f;
            return TownshipRules.Reached(sim, "village") ? 0.25f : 0f;
        }

        internal static void Fill(Simulation sim, MapVm map)
        {
            TrafficVm t = map.Traffic;
            float era = ByEra(sim);
            bool festival = FestivalRules.IsDay(sim);
            t.Quiet = Quiet(map.SecondOfDay, festival);
            t.Flow = era * ByTime(map.SecondOfDay, festival, TreasuryRules.Residents(sim)) * ByWeather(map.Weather);
            t.Cars = TownshipRules.Reached(sim);
            t.Lorries = TownshipRules.TownReached(sim);
            int roads = RoadWayRules.Def(sim) == null ? 0 : RoadWayRules.Count(sim);
            t.RoadOfTile = new int[map.Tiles.Count];
            for (int i = 0; i < t.RoadOfTile.Length; i++) t.RoadOfTile[i] = roads == 0 ? -1 : RoadWayRules.OfTile(sim, i);
            t.Word = new int[roads];
            t.Police = new bool[roads];
            if (TrafficRules.On(sim))
                for (int r = 0; r < roads; r++)
                {
                    t.Word[r] = TrafficRules.Step(sim, r);
                    t.Police[r] = TrafficPoliceRules.On(sim) && TrafficPoliceRules.Working(sim, r);
                }
            foreach ((int from, int _) in map.Buses) t.Buses.Add(t.RoadOfTile[from]);
            foreach (BusinessVm b in map.Businesses)
            {
                if (b.TypeId == "truck_company" && !b.Building) t.OwnTrucks = true;
                bool mall = b.TypeId == "mall", it = b.TypeId == "it_firm";
                if (b.Building || b.SecondTile < 0 || !mall && !it && b.TypeId != "export_house") continue;
                TileVm a = map.Tiles[b.TileId], c = map.Tiles[b.SecondTile];
                t.Yards.Add(new YardVm(b.Id, b.TypeId, (a.X + c.X) / 2f, a.Y, it ? 2 + b.Size : 4, b.Working));
            }
        }
    }
}
