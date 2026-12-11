using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-301 (spec 036 §3.1): the Town ring on the map: what it draws, where the camera stays, the valley's edge round it.</summary>
    public class TownRingViewTests
    {
        private static MapVm Map() { return MapView.Build(ViewKit2.Context(ViewKit.NewGame())); }

        // The map view knows the 32 × 24 frame, the 24 × 18 map's rectangle (the camera stays inside it until the Town) and the highway's row.
        [Test]
        public void MapKnowsItsRings()
        {
            MapVm map = Map();
            Assert.That((map.Width, map.Height, map.TownRingMap), Is.EqualTo((32, 24, true)));
            Assert.That((map.RingOneLeft, map.RingOneTop, map.RingOneRight, map.RingOneBottom), Is.EqualTo((4, 3, 27, 20)));
            Assert.That(map.HighwayRow, Is.EqualTo(20));
            Assert.That((map.RingOpen, map.TownOpen), Is.EqualTo((false, false)), "a new town has neither ring");
            Assert.That((map.LegacyX, map.LegacyY, map.LegacyW, map.LegacyH), Is.EqualTo((8, 6, 16, 12)));
            Assert.That(map.Tiles.Where(t => t.Id >= 432).All(t => t.Locked), Is.True, "the Town ring is closed");
        }

        [Test]
        public void EstateAndBeltAreDrawnAsKinds()
        {
            MapVm map = Map();
            TileVm[] estate = map.Tiles.Where(t => t.Kind == TileKind.Estate).ToArray();
            Assert.That(estate.Length, Is.EqualTo(15));
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Forest), Is.EqualTo(9));
            Assert.That(estate.Count(t => t.ParcelKey == "est_street"), Is.EqualTo(5), "the street");
            Assert.That(estate.Count(t => t.ParcelFirst && t.ParcelKey != "est_street"), Is.EqualTo(6), "one sign for each of the six plots");
            Assert.That(map.Tiles.Count(t => t.ForSaleSign && t.Id >= 432), Is.EqualTo(0), "closed land shows no for-sale sign");
            Assert.That(map.Tiles.Where(t => t.Place == "bus_stand" || t.Place == "truck_stop").Count(), Is.EqualTo(2));
            Assert.That(map.Tiles.Where(t => t.Id >= 432 && t.Kind == TileKind.Unowned).All(t => t.Neighbour == NeighbourLand.Scrub), Is.True, "closed land is plain scrub until the Town");
        }

        // The valley's edge round the Town ring: the river runs inside the map and on past its ends, the far bank lies past row 0, the highway
        // runs on from its own row.
        [Test]
        public void EdgeRoundTheTownRing()
        {
            Assert.That(EdgeView.Kind(-1, 1, 32, 24, true, 20), Is.EqualTo(EdgeKind.River), "the river on past the west end");
            Assert.That(EdgeView.Kind(33, 0, 32, 24, true, 20), Is.EqualTo(EdgeKind.River), "and the east end");
            Assert.That(EdgeView.Kind(5, -1, 32, 24, true, 20), Is.Not.EqualTo(EdgeKind.River), "the far bank past row 0");
            Assert.That(EdgeView.Kind(-3, 20, 32, 24, true, 20), Is.EqualTo(EdgeKind.Road), "the highway runs on");
            var tiles = EdgeView.Tiles(32, 24, true, 20);
            Assert.That(tiles.Any(t => t.Y < 0 && t.Kind == EdgeKind.River), Is.False, "no second river north of the map");
            Assert.That(tiles.Any(t => t.X == 40 && t.Y == 1 && t.Kind == EdgeKind.River), Is.True);
            Assert.That(tiles.Any(t => t.X == 40 && t.Y == 20 && t.Kind == EdgeKind.Road), Is.True);
            Assert.That(tiles.Any(t => t.Y == 23 && t.Kind == EdgeKind.Road), Is.False, "the last row is farm land, not a road");
            // a map without the ring keeps its old edge
            Assert.That(EdgeView.Kind(5, -1, 24, 18), Is.EqualTo(EdgeKind.River));
            Assert.That(EdgeView.Kind(-3, 17, 24, 18), Is.EqualTo(EdgeKind.Road));
        }

        [Test]
        public void SheetsForTheNewLand()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            MapDef map = sim.Config.Game.Map;
            Assert.That(FieldSheets.ForTile(ctx, map.TileAt(30, 10)).Title, Is.EqualTo("The industrial estate"));
            Assert.That(FieldSheets.ForTile(ctx, map.TileAt(28, 10)).Title, Is.EqualTo("Tree belt"));
            Assert.That(FieldSheets.ForTile(ctx, map.TileAt(16, 21)).Title, Is.EqualTo("Bus stand"));
            Assert.That(FieldSheets.ForTile(ctx, map.TileAt(29, 21)).Title, Is.EqualTo("Truck stop"));
        }
    }
}
