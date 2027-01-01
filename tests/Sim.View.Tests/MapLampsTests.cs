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

        // None before the treasury pays for them; then along the roads near homes and by the public buildings, every one on a road beside its lane and none on a crossing.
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

        // Few among the houses and in the old village's streets: never two within three acres there; the public buildings keep theirs.
        [Test]
        public void FewAmongTheHouses()
        {
            Simulation sim = Situations.Township();
            var farm = sim.State.Land.Tiles.Where(t => t.Terrain == Sim.Core.Definitions.Terrain.Farm).ToList();
            var mine = sim.State.Land.Buildings.First(b => Sim.Core.People.HouseRules.IsHouse(sim, b));
            long id = 9000;
            foreach (var t in farm) // a house on every field of the town
            {
                var b = new Sim.Core.Land.Building();
                foreach ((string name, object value) in new (string, object)[] { ("Id", id++), ("Def", mine.Def), ("TileId", t.Id), ("Cost", mine.Cost), ("Owner", 1) }) typeof(Sim.Core.Land.Building).GetProperty(name).SetValue(b, value);
                sim.State.Land.Buildings.Add(b);
            }
            MapVm map = Map(sim);
            var among = map.Lamps.Where(l => farm.Any(t => t.Id == l.TileId)).ToList();
            Assert.That(among.Count, Is.InRange(1, farm.Count / 9 + 1), "at most one to nine acres of houses");
            foreach (LampVm a in among) foreach (LampVm b in among)
                if (a != b) Assert.That(System.Math.Max(System.Math.Abs(map.Tiles[a.TileId].X - map.Tiles[b.TileId].X), System.Math.Abs(map.Tiles[a.TileId].Y - map.Tiles[b.TileId].Y)), Is.GreaterThanOrEqualTo(3));
            foreach (var p in sim.Config.Game.Map.Places.Where(p => MapLamps.Public(p.Kind) && (map.Tiles[p.Tile].X + map.Tiles[p.Tile].Y) % 2 == 0 && !map.Tiles[p.Tile].Locked && map.Tiles[p.Tile].Kind == TileKind.Village))
                Assert.That(map.Lamps.Any(l => l.TileId == p.Tile), Is.True, p.Id + " keeps its lamp");
            foreach (string kind in new[] { "hospital_plot", "hall_plot", "playground_plot", "school_plot", "clinic_plot" }) // on one acre of it; the hospital's once the Town's ring opens
            {
                var acres = sim.Config.Game.Map.Places.Where(p => p.Kind == kind).Select(p => p.Tile).ToList();
                Assert.That(acres.Any(t => map.Lamps.Any(l => l.TileId == t)) || acres.All(t => map.Tiles[t].Locked), Is.True, kind);
            }
            Assert.That(new[] { "tower_plot", "drains_plot", "collection_plot", "police_plot", "council_hall" }.All(MapLamps.Public) && !MapLamps.Public("old_house") && !MapLamps.Public("temple"), Is.True);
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
            int n = night.Lamps.Count, lit = Map(sim).Lamps.Count(l => l.Lit);
            Assert.That(lit, Is.InRange(n / 4, 3 * n / 4));
            sim.State.Treasury.Condition[TreasuryRules.RoadsDepartment] = Sim.Core.Maths.Fixed.Zero;
            Assert.That(Map(sim).Lamps.Any(l => l.Lit), Is.False);
            Assert.That(new[] { 18, 19, 23, 0, 5, 6 }.Select(MapLamps.Night), Is.EqualTo(new[] { false, true, true, true, true, false }));
        }
    }
}
