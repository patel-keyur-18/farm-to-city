using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>
    /// US-301 (spec 036 §3.1, ADR 0229): the 32 × 24 map. Layout approved as Preview 1 (2026-12-09, river redrawn at the owner's word): the
    /// 24 × 18 map stands at (4, 3), the Town ring's 336 tiles follow in row order from id 432, closed until the Town.
    /// </summary>
    public class TownRingTests
    {
        private static Simulation Start(bool townEra = false)
        {
            GameDefs game = townEra
                ? TestContent.Game((f, j) => f == "eras.json" ? j.Replace("{ \"id\": \"township\", \"conditions\": { \"townshipGate\": true } }", "{ \"id\": \"township\", \"conditions\": { \"townshipGate\": true } },\n    { \"id\": \"town\", \"conditions\": { \"developerOnly\": true } }") : j)
                : TestContent.Game();
            Simulation sim = NewFarm(game: game, options: new SimOptions { DevCommandsEnabled = true });
            TreasuryTests.Era(sim, "village");
            sim.DrainEvents();
            return sim;
        }

        private static (int x, int y)[] Around(MapDef map, int tile)
        {
            int x = map.X(tile), y = map.Y(tile);
            return new[] { (x - 1, y - 1), (x, y - 1), (x + 1, y - 1), (x - 1, y), (x + 1, y), (x - 1, y + 1), (x, y + 1), (x + 1, y + 1) };
        }

        // AC-1 (layout): 32 × 24, the 24 × 18 map inside at (4, 3), 336 new tiles from id 432 in row order, every tile in one parcel.
        [Test]
        public void Layout()
        {
            MapDef map = TestContent.Game().Map;
            Assert.That((map.Width, map.Height, map.Tiles.Count, map.RingTwoFromId), Is.EqualTo((32, 24, 768, 432)));
            Assert.That(map.RingOne, Is.EqualTo((4, 3, 27, 20)), "the 24 × 18 map's rectangle: where the camera stays until the Town");
            Assert.That((map.X(432), map.Y(432)), Is.EqualTo((0, 0)));
            Assert.That((map.X(767), map.Y(767)), Is.EqualTo((31, 23)));
            for (int t = 432; t < 768; t++)
            {
                bool inside = map.X(t) >= 4 && map.X(t) <= 27 && map.Y(t) >= 3 && map.Y(t) <= 20;
                Assert.That(inside, Is.False, "tile " + t + " lies outside the 24 × 18 map");
                if (t > 432) Assert.That(map.Y(t) * 32 + map.X(t), Is.GreaterThan(map.Y(t - 1) * 32 + map.X(t - 1)), "row order at " + t);
            }
            Assert.That(map.Parcels.SelectMany(p => p.Tiles).OrderBy(t => t), Is.EqualTo(Enumerable.Range(0, 768)));
            Assert.That(map.Parcels.Skip(99).All(p => p.Opens == "town"), Is.True, "all 62 new parcels open with the Town");
            Assert.That(map.Parcels.Take(99).All(p => p.Opens != "town"), Is.True);
            var kinds = map.Tiles.Skip(432).GroupBy(t => t.Terrain).ToDictionary(g => g.Key, g => g.Count());
            Assert.That(kinds[Terrain.Farm], Is.EqualTo(148));
            Assert.That(kinds[Terrain.River], Is.EqualTo(102));
            Assert.That(kinds[Terrain.Hill], Is.EqualTo(24));
            Assert.That(kinds[Terrain.Estate], Is.EqualTo(15));
            Assert.That(kinds[Terrain.Forest], Is.EqualTo(9));
            Assert.That(kinds[Terrain.Scrub], Is.EqualTo(14));
            Assert.That(kinds[Terrain.Road], Is.EqualTo(14));
            Assert.That(kinds[Terrain.Highway], Is.EqualTo(8));
            Assert.That(kinds[Terrain.Village], Is.EqualTo(2), "the bus stand and the truck stop");
            Assert.That(map.Parcels.Skip(99).Where(p => p.ForSale).Sum(p => p.Tiles.Count), Is.EqualTo(148), "acres for sale at the Town (spec: about 120–150)");
            Assert.That(map.Parcels.Skip(99).Where(p => p.ForSale).All(p => p.Tiles.All(t => map.Tiles[t].Terrain == Terrain.Farm)), Is.True);
            Assert.That(map.Parcels.Skip(99).Where(p => p.ForSale).All(p => p.Tiles.Count <= 4), Is.True);
        }

        // The river runs unbroken along the whole north (3 acres across the map, on past its ends), widens into the old pool and tapers off
        // to the east: no acre of it stands alone (the owner's river fix, 2026-12-09).
        [Test]
        public void RiverRunsAcrossTheNorth()
        {
            MapDef map = TestContent.Game().Map;
            for (int x = 0; x < 32; x++)
                for (int y = 0; y < 3; y++)
                    Assert.That(map.Tiles[map.TileAt(x, y)].Terrain, Is.EqualTo(Terrain.River), "north river at " + x + "," + y);
            int water = 0;
            for (int t = 0; t < map.Tiles.Count; t++)
            {
                if (map.Tiles[t].Terrain != Terrain.River) continue;
                water++;
                int x = map.X(t), y = map.Y(t);
                int joined = new[] { (x - 1, y), (x + 1, y), (x, y - 1), (x, y + 1) }.Count(n => map.TileAt(n.Item1, n.Item2) >= 0 && map.Tiles[map.TileAt(n.Item1, n.Item2)].Terrain == Terrain.River);
                Assert.That(joined, Is.GreaterThanOrEqualTo(2), "river acre (" + x + ", " + y + ") has water on two sides at least");
            }
            Assert.That(water, Is.EqualTo(51 + 102));
            // the pool tapers east of the old map: 3, 2, 1, 0 acres below the channel at columns 28 to 31
            int[] below = { 3, 2, 1, 0 };
            for (int i = 0; i < 4; i++)
            {
                int rows = 0;
                for (int y = 3; y < 8; y++) if (map.Tiles[map.TileAt(28 + i, y)].Terrain == Terrain.River) rows++;
                Assert.That(rows, Is.EqualTo(below[i]), "column " + (28 + i));
            }
        }

        // The estate: 15 acres inside a wall east of the village, a street and six plots, a tree belt between it and the old houses, a spur road
        // from its gate over the district road to the highway.
        [Test]
        public void EstateBeltAndSpur()
        {
            MapDef map = TestContent.Game().Map;
            int[] estate = Enumerable.Range(432, 336).Where(t => map.Tiles[t].Terrain == Terrain.Estate).ToArray();
            Assert.That((estate.Min(t => map.X(t)), estate.Max(t => map.X(t)), estate.Min(t => map.Y(t)), estate.Max(t => map.Y(t))), Is.EqualTo((29, 31, 8, 12)));
            string[] plots = { "est1", "est2", "est3", "est4", "est5", "est6" };
            Assert.That(plots.All(p => map.IndexOfParcel(p) >= 0), Is.True);
            Assert.That(plots.Sum(p => map.Parcels[map.IndexOfParcel(p)].Tiles.Count), Is.EqualTo(10));
            Assert.That(map.Parcels[map.IndexOfParcel("est_street")].Tiles.Count, Is.EqualTo(5));
            Assert.That(plots.Concat(new[] { "est_street" }).All(p => !map.Parcels[map.IndexOfParcel(p)].ForSale), Is.True, "not for sale until US-302 gives them their use");
            // no estate acre touches (side or corner) a village acre, a yard, a quarters or a home acre of the old map (the buffer rule's footing, spec 036 §3.4)
            foreach (int t in estate)
                foreach ((int x, int y) in Around(map, t))
                {
                    int n = map.TileAt(x, y);
                    if (n < 0) continue;
                    Terrain terrain = map.Tiles[n].Terrain;
                    Assert.That(terrain == Terrain.Village || terrain == Terrain.Yard || terrain == Terrain.Quarters, Is.False, "estate acre " + t + " touches " + terrain);
                }
            Assert.That(Enumerable.Range(0, 432).Where(t => map.Tiles[t].Terrain == Terrain.Village).Max(t => map.X(t)), Is.LessThanOrEqualTo(27));
            int[] belt = Enumerable.Range(432, 336).Where(t => map.Tiles[t].Terrain == Terrain.Forest).ToArray();
            Assert.That(belt.All(t => map.X(t) == 28 && map.Y(t) >= 8 && map.Y(t) <= 16), Is.True, "the belt: column 28, rows 8 to 16");
            // the spur: the estate's street (30, 12) → road acres (30, 13) to (30, 19) → the highway (30, 20)
            for (int y = 13; y <= 19; y++) Assert.That(map.Tiles[map.TileAt(30, y)].Terrain, Is.EqualTo(Terrain.Road), "spur at row " + y);
            Assert.That(map.Tiles[map.TileAt(30, 12)].Terrain, Is.EqualTo(Terrain.Estate));
            Assert.That(map.Tiles[map.TileAt(30, 20)].Terrain, Is.EqualTo(Terrain.Highway));
            // the highway and the district road run across the whole map; their ring acres are in the district road's list (paved with it)
            for (int x = 0; x < 32; x++)
            {
                Assert.That(map.Tiles[map.TileAt(x, 20)].Terrain, Is.EqualTo(Terrain.Highway), "highway at " + x);
                Assert.That(map.Tiles[map.TileAt(x, 17)].Terrain, Is.EqualTo(Terrain.Road), "district road at " + x);
            }
            Simulation sim = Start();
            Assert.That(Enumerable.Range(0, 32).All(x => People.LeaseRules.IsDistrictRoad(sim, map.TileAt(x, 17))), Is.True, "the district road's ring acres are on its list");
            Assert.That(map.Places.Single(p => p.Kind == "bus_stand").Tile, Is.EqualTo(map.TileAt(16, 21)));
            Assert.That(map.Places.Single(p => p.Kind == "truck_stop").Tile, Is.EqualTo(map.TileAt(29, 21)));
        }

        // AC-2: closed before the Town, whatever the era before it; nothing of it can be bought; its land is not simulated; the Town opens it.
        [Test]
        public void LockedUntilTown()
        {
            Simulation sim = Start(townEra: true);
            TreasuryTests.Township(sim);
            MapDef map = sim.Config.Game.Map;
            int west = map.IndexOfParcel("tw1"), neighbour = map.IndexOfParcel("tw2");
            Assert.That(LandRules.Locked(sim, west), Is.True, "the Township does not open the Town ring");
            Assert.That(LandRules.Locked(sim, map.IndexOfParcel("rw1a")), Is.False, "but it opened the first ring");
            Assert.That(sim.Execute(new BuyParcel(sim.State.Clock.SimTime, "tw1")).Reason, Is.EqualTo(RejectReason.LandClosed));
            Assert.That(LandRules.LockedParcels(sim).Count(x => x), Is.EqualTo(62));
            int tile = map.Parcels[west].Tiles[0];
            sim.State.Land.Tiles[tile].Moisture = Maths.Fixed.FromInt(5);
            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * Day);
            Assert.That(sim.State.Land.Tiles[tile].Moisture, Is.EqualTo(Maths.Fixed.FromInt(5)), "a closed acre is not simulated");
            TreasuryTests.Era(sim, "town");
            Assert.That(LandRules.Locked(sim, west), Is.False, "the Town opens it");
            Assert.That(LandRules.LockedParcels(sim), Is.Null.Or.All.False);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.OpeningEquity, -5_000_000 * Coin));
            Assert.That(sim.Execute(new BuyParcel(sim.State.Clock.SimTime, "tw1")).Reason, Is.EqualTo(RejectReason.NotAdjacent), "open, but beside nothing of yours");
            sim.State.Land.Parcels[neighbour].Owned = true;
            Assert.That(sim.Execute(new BuyParcel(sim.State.Clock.SimTime, "tw1")).Accepted, Is.True, "beside land of yours it is accepted");
        }

        // AC-1: a save of schema 28 loads on the 32 × 24 map: tiles 0–431 keep their ids and land, the Town ring's 336 come from content, closed.
        [Test]
        public void Migration()
        {
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Path.Combine(TestContent.TestFile("saves"), "schema28-family.ftc")), config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.Header.Schema, Is.EqualTo(28));
            MapDef map = config.Game.Map;
            Assert.That(r.State.Land.Tiles.Count, Is.EqualTo(768));
            for (int t = 0; t < 768; t++) Assert.That(r.State.Land.Tiles[t].Id, Is.EqualTo(t));
            Assert.That(r.State.Land.Parcels.Count, Is.EqualTo(map.Parcels.Count));
            Assert.That(r.State.Land.Parcels.Skip(99).Any(p => p.Owned), Is.False, "nothing of the Town ring is owned");
            Assert.That(r.State.Land.Tiles[432].Terrain, Is.EqualTo(Terrain.River), "the Town ring's first acre is from content");
            Assert.That(r.State.Land.Tiles.Skip(432).All(t => t.ParcelId >= 99), Is.True);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(LandRules.LockedParcels(sim).Skip(99).All(x => x), Is.True, "closed");
            sim.AdvanceTo(sim.State.Clock.SimTime + 3 * Day);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            LoadResult again = SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0), config, 3);
            Assert.That(again.Header.Schema, Is.EqualTo(SaveCodec.SchemaVersion));
            Assert.That(again.State.Land.Tiles.Count, Is.EqualTo(768));
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()), "and round-trips");
        }
    }
}
