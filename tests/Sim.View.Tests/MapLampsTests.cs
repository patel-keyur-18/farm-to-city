using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-373 (ADR 0388, Preview 104): where the street lamps stand, when they are lit, and that a town short of money has dark ones.</summary>
    public class MapLampsTests
    {
        private static MapVm Map(Simulation sim) { return MapView.Build(ViewKit2.Context(sim)); }

        private static void To(Simulation sim, int hour) { sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + hour * 3600 + 60); }

        // None before the treasury pays for them; then along the village lane from end to end and by the public buildings, every one on a road beside its lane and none on a crossing.
        [Test]
        public void TheyComeWithTheTreasury()
        {
            Assert.That(Map(Situations.Town()).Lamps, Is.Empty);
            MapVm map = Map(Situations.Township());
            Assert.That(map.Lamps, Is.Not.Empty);
            Assert.That(map.Lamps.Select(l => l.TileId), Is.Unique, "one to an acre");
            int roads = 0;
            foreach (LampVm l in map.Lamps)
            {
                TileVm t = map.Tiles[l.TileId];
                if (t.Kind != TileKind.Road && !t.LaneBuilt) continue;
                roads++;
                Assert.That(System.Math.Abs(l.X) + System.Math.Abs(l.Y), Is.EqualTo(0.28f).Within(0.001f), "on the verge");
                Assert.That(l.Arm, Is.EqualTo(l.X > 0 ? "xb" : l.X < 0 ? "x" : l.Y > 0 ? "yb" : "y"), "its arm over the lane");
            }
            Assert.That(roads, Is.GreaterThan(3));
        }

        // Wherever players and builders put houses: none further than two acres from a lamp, one beside every group of them, never two side by side among them, and few: at most one to six acres of
        // houses, or one to a group. Houses built later move no lamp that stands. The public buildings keep theirs.
        [Test]
        public void WhereverHousesStand([Values(1, 2, 3, 4, 5, 6)] int layout)
        {
            Simulation sim = Situations.Township();
            var fields = sim.State.Land.Tiles.Where(t => t.Terrain == Sim.Core.Definitions.Terrain.Farm && !Sim.Core.Land.LandRules.Locked(sim, t.ParcelId)).Select(t => t.Id).ToList();
            var mine = sim.State.Land.Buildings.First(b => Sim.Core.People.HouseRules.IsHouse(sim, b));
            var rng = new System.Random(layout);
            MapVm bare = Map(sim);
            System.Func<int, bool> pick = layout == 1 ? t => true : layout == 2 ? t => bare.Tiles[t].Y == 9 : layout == 3 ? t => bare.Tiles[t].X % 4 == 0 && bare.Tiles[t].Y % 4 == 0 // full, one long row, each alone
                : layout == 4 ? t => bare.Tiles[t].Y == 12 || bare.Tiles[t].X == 12 : layout == 5 ? t => rng.Next(10) < 2 : (System.Func<int, bool>)(t => rng.Next(10) < 5); // a cross, scattered, half full
            long id = 9000;
            void Build(int t, int owner)
            {
                var b = new Sim.Core.Land.Building();
                foreach ((string name, object value) in new (string, object)[] { ("Id", id++), ("Def", mine.Def), ("TileId", t), ("Cost", mine.Cost), ("Owner", owner) }) typeof(Sim.Core.Land.Building).GetProperty(name).SetValue(b, value);
                sim.State.Land.Buildings.Add(b);
            }
            foreach (int t in fields.Where(pick).OrderBy(_ => rng.Next()).ToList()) Build(t, rng.Next(2));
            MapVm map = Map(sim);
            int Far(int a, int b) { return System.Math.Max(System.Math.Abs(map.Tiles[a].X - map.Tiles[b].X), System.Math.Abs(map.Tiles[a].Y - map.Tiles[b].Y)); }
            var homes = sim.State.Land.Buildings.Where(b => b.TileId >= 0 && Sim.Core.People.HouseRules.IsHouse(sim, b)).Select(b => b.TileId).Distinct().ToList();
            foreach (int h in homes) Assert.That(map.Lamps.Min(l => Far(l.TileId, h)), Is.LessThanOrEqualTo(2), "a house far from every lamp, acre " + h);
            int groups = 0;
            var seen = new System.Collections.Generic.HashSet<int>();
            foreach (int first in homes)
            {
                if (!seen.Add(first)) continue;
                groups++;
                var group = new System.Collections.Generic.List<int> { first };
                for (int i = 0; i < group.Count; i++) foreach (int h in homes) if (Far(group[i], h) == 1 && seen.Add(h)) group.Add(h);
                Assert.That(group.Any(h => map.Lamps.Any(l => Far(l.TileId, h) <= 1)), Is.True, "a group with no lamp beside it, acre " + first);
            }
            var among = map.Lamps.Where(l => homes.Contains(l.TileId)).ToList();
            Assert.That(among.Count, Is.LessThanOrEqualTo(groups + homes.Count / 6), "few");
            foreach (LampVm a in among) foreach (LampVm b in among) if (a != b) Assert.That(Far(a.TileId, b.TileId), Is.GreaterThanOrEqualTo(2));
            foreach (var p in sim.Config.Game.Map.Places.Where(p => MapLamps.Public(p.Kind) && (map.Tiles[p.Tile].X + map.Tiles[p.Tile].Y) % 2 == 0 && !map.Tiles[p.Tile].Locked && map.Tiles[p.Tile].Kind == TileKind.Village && VillagePictures.Pieces(p.Id, p.Kind).Count > 0))
                Assert.That(map.Lamps.Any(l => l.TileId == p.Tile), Is.True, p.Id + " keeps its lamp");

            foreach (int t in fields.Where(t => !homes.Contains(t)).OrderBy(_ => rng.Next()).Take(12).ToList()) Build(t, 0);
            MapVm later = Map(sim);
            int moved = among.Count(l => !later.Lamps.Any(n => n.TileId == l.TileId));
            Assert.That(moved, Is.LessThanOrEqualTo(groups), "a lamp that lights houses stays; only a small group's own may go when the group grows into a lit one");

            foreach (string kind in new[] { "hospital_plot", "hall_plot", "playground_plot", "school_plot", "clinic_plot" }) // on one acre of it; the hospital's once the Town's ring opens
            {
                var acres = sim.Config.Game.Map.Places.Where(p => p.Kind == kind).Select(p => p.Tile).ToList();
                Assert.That(acres.Any(t => map.Lamps.Any(l => l.TileId == t)) || kind == "hospital_plot", Is.True, kind);
            }
            foreach (string kind in new[] { "mall_plot", "it_plot", "export_plot", "solar_plot", "college_plot", "hospital_plot" }) // bare grass in a Township: no lamp in a meadow
                Assert.That(map.Lamps.Any(l => map.Tiles[l.TileId].Place == kind), Is.False, kind);
        }

        // The owner's town (2027-01-01): a paved road is lit from end to end, however far the homes are, a dirt road not at all; the highway as well, by the district; and each group of houses has a lamp beside it.
        [Test]
        public void EveryPavedRoad_AndEachGroupOfHouses()
        {
            Simulation sim = Situations.Township();
            int main = Enumerable.Range(0, RoadWayRules.Count(sim)).Single(i => sim.Config.Game.Roads.Roads[i].Id == "main"), farm = Enumerable.Range(0, RoadWayRules.Count(sim)).Single(i => sim.Config.Game.Roads.Roads[i].Id == "farm_road"), lane = Enumerable.Range(0, RoadWayRules.Count(sim)).Single(i => sim.Config.Game.Roads.Roads[i].Id == "village_lane");
            bool Crossing(MapVm m, int t) { bool R(int dx, int dy) { int n = sim.Config.Game.Map.TileAt(m.Tiles[t].X + dx, m.Tiles[t].Y + dy); return n >= 0 && (m.Tiles[n].Kind == TileKind.Road || m.Tiles[n].LaneBuilt); } return (R(-1, 0) || R(1, 0)) && (R(0, -1) || R(0, 1)); }
            void Whole(MapVm m, int way, bool lit)
            {
                foreach (int t in sim.Config.Game.Roads.Roads[way].Tiles.Where(t => !Crossing(m, t))) Assert.That(m.Lamps.Any(l => l.TileId == t), Is.EqualTo(lit), sim.Config.Game.Roads.Roads[way].Id + " " + t);
            }
            Assert.That(RoadWayRules.Paved(sim, farm), Is.False);
            MapVm map = Map(sim);
            Whole(map, lane, true);
            Whole(map, farm, false);
            var highway = map.Tiles.Where(t => t.Kind == TileKind.Highway).ToList();
            Assert.That(highway.Count(t => map.Lamps.Any(l => l.TileId == t.Id)), Is.GreaterThanOrEqualTo(highway.Count - 3), "the highway too, but where a road meets it");
            Assert.That(RoadWayRules.Paved(sim, main), Is.EqualTo(map.Lamps.Any(l => sim.Config.Game.Roads.Roads[main].Tiles.Contains(l.TileId))));

            typeof(RoadWayState).GetProperty("Status").SetValue(RoadWayRules.Of(sim, farm), WayStatus.Paved);
            Whole(Map(sim), farm, true);

            var mine = sim.State.Land.Buildings.First(b => Sim.Core.People.HouseRules.IsHouse(sim, b));
            var field = sim.State.Land.Tiles.First(t => t.Terrain == Sim.Core.Definitions.Terrain.Farm && !map.Lamps.Any(l => System.Math.Abs(map.Tiles[l.TileId].X - map.Tiles[t.Id].X) <= 2 && System.Math.Abs(map.Tiles[l.TileId].Y - map.Tiles[t.Id].Y) <= 2) && map.Tiles[t.Id].X % 3 != 1);
            var alone = new Sim.Core.Land.Building();
            foreach ((string name, object value) in new (string, object)[] { ("Id", 9999L), ("Def", mine.Def), ("TileId", field.Id), ("Cost", mine.Cost) }) typeof(Sim.Core.Land.Building).GetProperty(name).SetValue(alone, value);
            sim.State.Land.Buildings.Add(alone);
            MapVm with = Map(sim);
            Assert.That(with.Lamps.Count(l => System.Math.Abs(with.Tiles[l.TileId].X - with.Tiles[field.Id].X) <= 1 && System.Math.Abs(with.Tiles[l.TileId].Y - with.Tiles[field.Id].Y) <= 1), Is.EqualTo(1), "a house alone in the fields has one lamp");
        }

        // In the City the later plots have their signs and buildings, and their lamps with them.
        [Test]
        public void TheCitysPlotsGetTheirs()
        {
            Simulation sim = Situations.Traffic();
            MapVm map = Map(sim);
            foreach (string kind in new[] { "hospital_plot", "college_plot", "solar_plot", "mall_plot", "it_plot", "export_plot" })
                Assert.That(map.Lamps.Any(l => map.Tiles[l.TileId].Place == kind), Is.True, kind);
        }

        // Dark by day, lit from 19:00 to 6:00; half paid, about half of them; not paid at all, none. Reading the map changes nothing.
        [Test]
        public void LitAtNightAsFarAsTheTownPays()
        {
            Simulation sim = Situations.Township();
            To(sim, 12);
            Assert.That(Map(sim).Lamps.Any(l => l.Lit), Is.False);
            To(sim, 21);
            ulong hash = sim.State.ComputeHash();
            MapVm night = Map(sim);
            Assert.That(sim.State.Treasury.Condition[TreasuryRules.RoadsDepartment], Is.EqualTo(Sim.Core.Maths.Fixed.One));
            Assert.That(night.Lamps.All(l => l.Lit), Is.True);
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash));
            sim.State.Treasury.Condition[TreasuryRules.RoadsDepartment] = Sim.Core.Maths.Fixed.FromRatio(1, 2);
            int n = night.Lamps.Count(l => night.Tiles[l.TileId].Kind != TileKind.Highway), lit = Map(sim).Lamps.Count(l => l.Lit && night.Tiles[l.TileId].Kind != TileKind.Highway);
            Assert.That(lit, Is.InRange(n / 4, 3 * n / 4));
            sim.State.Treasury.Condition[TreasuryRules.RoadsDepartment] = Sim.Core.Maths.Fixed.Zero;
            MapVm poor = Map(sim);
            Assert.That(poor.Lamps.Where(l => l.Lit).All(l => poor.Tiles[l.TileId].Kind == TileKind.Highway), Is.True, "only the district's highway is lit in a town that pays nothing");
            Assert.That(new[] { 18, 19, 23, 0, 5, 6 }.Select(MapLamps.Night), Is.EqualTo(new[] { false, true, true, true, true, false }));
        }
    }
}
