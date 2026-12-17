using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    internal static class BusKit
    {
        internal static Business.Business Open(Simulation sim, int buses = 1)
        {
            CashTo(sim, 5_000_000 * Coin);
            sim.State.Township.LanesBuilt = -1; // every lane built: a bus runs only on built roads
            int tile = KilnTests.FreeTile(sim, use: Zone.Commercial);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "bus_company", tile, 3_000_000 * Coin, false, size: buses - 1));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        internal static int Road(Simulation sim, string id) { return BusRules.Road(sim, id); }

        internal static void ToNight(Simulation sim)
        {
            long t = sim.State.Clock.SimTime, night = t / 86_400 * 86_400 + 20 * 3600 + 60;
            sim.AdvanceTo(night > t ? night : night + 86_400);
        }
    }

    /// <summary>The bus company (spec 039 §3.6, G13 to G16; AC-10, AC-11).</summary>
    public class BusTests
    {
        // No head, a driver a bus; it starts on the old village's lane and ticks no more roads than its trips cover (G13: one bus, four).
        [Test]
        public void RoadsAndDrivers()
        {
            Simulation sim = Uses.Town();
            Business.Business b = BusKit.Open(sim);
            Assert.That(b.Worker, Is.EqualTo(WorkerKind.Crew));
            Assert.That(BusRules.Has(b.Bus.Roads, BusKit.Road(sim, "village_lane")), Is.True);
            Assert.That(BusRules.Ticked(b.Bus.Roads), Is.InRange(1, 4));
            Assert.That(sim.Execute(new SetBusRoads(sim.State.Clock.SimTime, 0b11111)).Accepted, Is.False, "five roads need two buses");
            Assert.That(sim.Execute(new SetBusRoads(sim.State.Clock.SimTime, 0)).Accepted, Is.False);
            Ok(sim, new SetBusRoads(sim.State.Clock.SimTime, 0b1111));
            TruckKit.PaveAll(sim);
            Assert.That(BusRules.Trips(sim, 1, 0b0111), Is.EqualTo(16), "three roads share sixteen trips without losing one");
        }

        // AC-10: highway travellers and the old village on its lane ride; a day earns each rider the fare and pays each trip's diesel; a dearer fare loses riders; the seats cap them.
        [Test]
        public void Riders()
        {
            Simulation sim = Uses.Town();
            Business.Business b = BusKit.Open(sim);
            TruckKit.PaveAll(sim);
            int lane = 1 << BusKit.Road(sim, "village_lane");
            Ok(sim, new SetBusRoads(sim.State.Clock.SimTime, lane));
            BusRules.Riders r = BusRules.Demand(sim, lane);
            Assert.That(r.Highway, Is.EqualTo(300));
            Assert.That(r.OldVillage, Is.EqualTo(CohortRules.People(sim)).And.GreaterThan(0));
            Assert.That(BusRules.Demand(sim, 1 << BusKit.Road(sim, "west_road")).OldVillage, Is.Zero);
            BusRules.Day(sim, 1, lane, 1, out long usual, out long riding, out long trips);
            BusRules.Day(sim, 1, lane, 3, out long dear, out _, out _);
            Assert.That(trips, Is.EqualTo(16));
            Assert.That(riding, Is.EqualTo(System.Math.Min(usual, 640)));
            Assert.That(dear, Is.LessThan(usual));
            TruckKit.FreshSeason(sim);
            TruckKit.PaveAll(sim);
            BusKit.ToNight(sim);
            Assert.That(b.Bus.Riders, Is.EqualTo(riding));
            Assert.That(b.Bus.Earned, Is.EqualTo(riding * Market.MarketRules.Indexed(sim, 20 * Coin)));
            Assert.That(b.Bus.Cost, Is.EqualTo(16 * Market.MarketRules.Indexed(sim, 100 * Coin)));
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }

        // AC-10: a road never paved runs 0.55 of the trips.
        [Test]
        public void WornRoad()
        {
            Simulation sim = Uses.Town();
            BusKit.Open(sim);
            int lane = BusKit.Road(sim, "village_lane");
            Assert.That(BusRules.Trips(sim, 1, 1 << lane), Is.EqualTo(8), "16 x 0.55 on a gravel lane");
            TruckKit.PaveAll(sim);
            Assert.That(BusRules.Trips(sim, 1, 1 << lane), Is.EqualTo(16));
            RoadWayRules.Of(sim, lane).Condition = (int)RoadCondition.Worn;
            Assert.That(BusRules.Trips(sim, 1, 1 << lane), Is.EqualTo(13), "16 x 0.85 worn");
            RoadWayRules.Of(sim, lane).Condition = (int)RoadCondition.Potholed;
            Assert.That(BusRules.Trips(sim, 1, 1 << lane), Is.EqualTo(11), "16 x 0.70 potholed");
        }

        // AC-11: a home near a served road reaches the school and clinic and its acre gains 0.05; with the drivers unpaid, not.
        [Test]
        public void Reach()
        {
            Simulation sim = Uses.Town();
            Business.Business b = BusKit.Open(sim);
            Ok(sim, new SetBusRoads(sim.State.Clock.SimTime, 1 << BusKit.Road(sim, "west_road")));
            var roads = RoadWayRules.Def(sim).Roads[BusKit.Road(sim, "west_road")];
            var map = sim.Config.Game.Map;
            int near = sim.State.Land.Tiles.First(t => CoverageRules.Metres(sim, t.Id, roads.Tiles[0]) == 200).Id;
            int far = sim.State.Land.Tiles.First(t => roads.Tiles.All(x => CoverageRules.Metres(sim, t.Id, x) > 200)).Id;
            Assert.That(BusRules.Near(sim, near), Is.True);
            Assert.That(BusRules.Near(sim, far), Is.False);
            Assert.That(ClinicRules.Covered(sim, near), Is.True);
            Assert.That(LandValueRules.Parts(sim, near).Count(p => p.Key == "bus"), Is.EqualTo(1));
            Assert.That(LandValueRules.Parts(sim, far).Count(p => p.Key == "bus"), Is.Zero);
            b.Crewed.PaidPeriod = -1;
            Assert.That(BusRules.Near(sim, near), Is.False, "no driver, no bus");
        }

        // G15, G16: an estate worker living more than 1 km from work rides there and back when the estate road is served, and the family is 3 points happier; one who lives near does not.
        [Test]
        public void Workers()
        {
            Simulation sim = Uses.Town();
            Business.Business b = BusKit.Open(sim);
            Business.Business mill = RiceMill.Open(sim);
            int lane = 1 << BusKit.Road(sim, "village_lane"), both = lane | 1 << BusKit.Road(sim, "estate_road");
            Ok(sim, new SetBusRoads(sim.State.Clock.SimTime, both));
            sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);
            Household x = sim.State.Citizens.Households.First(h => h.Members.Any(id => sim.State.Citizens.Citizen(id).Employer == mill.Id));
            var home = new Land.Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = mill.TileId }; // the test family has no house of its own
            sim.State.Land.Buildings.Add(home);
            x.HomeId = home.Id;
            home.TileId = sim.State.Land.Tiles.First(t => BusRules.Near(sim, t.Id) && CoverageRules.Metres(sim, t.Id, mill.TileId) > 1000).Id;
            Assert.That(BusRules.Happiness(sim, x), Is.EqualTo(3));
            Assert.That(BusRules.Demand(sim, both).Workers, Is.GreaterThan(0));
            Assert.That(BusRules.Demand(sim, lane).Workers, Is.Zero, "the bus doesn't go to the estate");
            Assert.That(b.Bus.Roads, Is.EqualTo(both));
            home.TileId = sim.State.Land.Tiles.First(t => BusRules.Near(sim, t.Id) && CoverageRules.Metres(sim, t.Id, mill.TileId) <= 1000).Id;
            Assert.That(BusRules.Happiness(sim, x), Is.Zero, "near enough to walk");
        }
    }
}
