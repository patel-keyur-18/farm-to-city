using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>Haulage (spec 039 §3.4, US-161, AC-6, AC-8): who pays it, by what route and what a road's condition does to it.</summary>
    public class HaulageTests
    {
        private const int Estate = 5;

        /// <summary>Every road paved and sound: what a town that has done its roads looks like (the main road is a track until its link road).</summary>
        private static void PaveAll(Simulation sim)
        {
            for (int i = 0; i < RoadWayRules.Def(sim).Roads.Count; i++) { RoadWayRules.Of(sim, i).Status = WayStatus.Paved; RoadWayRules.Of(sim, i).Condition = (int)RoadCondition.Paved; }
        }

        private static long Hired(Simulation sim, Business.Business b, long grams)
        {
            return Money.Value(grams, HaulageRules.Def(sim).RatePerKg * sim.State.Market.PriceIndex * HaulageRules.RouteFactor(sim, b.TileId), 1000);
        }

        // AC-8: a route runs from the business's acre along road acres to the highway; with every road paved its factor is 1.00.
        [Test]
        public void Route()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            var route = HaulageRules.Route(sim, b.TileId);
            Assert.That(route, Is.Not.Empty, "an estate plot has its spur to the highway");
            Assert.That(sim.State.Land.Tiles[route.Last()].Terrain, Is.EqualTo(Terrain.Highway));
            Assert.That(route.First(), Is.EqualTo(b.TileId), "an estate plot stands on its own street");
            Assert.That(HaulageRules.RouteFactor(sim, b.TileId), Is.GreaterThan(Fixed.One), "the main road is a track until its link road: its acre costs double");
            PaveAll(sim);
            Assert.That(RoadWayRules.Paved(sim, Estate), Is.True, "the district paved the estate road with the Town");
            Assert.That(HaulageRules.RouteFactor(sim, b.TileId), Is.EqualTo(Fixed.One), "all paved");
        }

        // AC-6: a worn road costs more along its acres, a worse one more, and nothing is cheaper than paved.
        [Test]
        public void Condition()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            PaveAll(sim);
            Fixed paved = HaulageRules.RouteFactor(sim, b.TileId);
            long cost = HaulageRules.HiredCost(sim, b.TileId, 20_000_000);
            RoadWayRules.Of(sim, Estate).Condition = (int)RoadCondition.Worn;
            Fixed worn = HaulageRules.RouteFactor(sim, b.TileId);
            Assert.That(worn, Is.GreaterThan(paved));
            Assert.That(worn, Is.LessThanOrEqualTo(Fixed.FromRatio(125, 100)), "the estate road is part of the way: its worn factor is 1.25 on its acres only");
            Assert.That(HaulageRules.HiredCost(sim, b.TileId, 20_000_000), Is.GreaterThan(cost));
            RoadWayRules.Of(sim, Estate).Condition = (int)RoadCondition.Gravel;
            Fixed gravel = HaulageRules.RouteFactor(sim, b.TileId);
            Assert.That(gravel, Is.GreaterThan(worn));
            RoadWayRules.Of(sim, Estate).Status = WayStatus.Unpaved;
            Assert.That(HaulageRules.RouteFactor(sim, b.TileId), Is.EqualTo(gravel), "a road never paved is as gravel (2.00 on its acres)");
            Assert.That(paved, Is.GreaterThanOrEqualTo(Fixed.One), "nothing is cheaper than paved");
        }

        // AC-8: the rice and oil mill pays for the grain it brings in (yours and bought), not for the villagers' own, by its route's factor.
        [Test]
        public void Mill()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            PaveAll(sim);
            RiceMill.Set(sim, b, 500_000, 0);
            sim.State.Market.Stock[RiceMill.Good(sim, "rice")] = 50_000_000;
            RiceMill.Day(sim, b);
            long brought = b.Crewed.Last.OwnGrams + b.Crewed.Last.BoughtGrams;
            Assert.That(brought, Is.GreaterThan(0));
            Assert.That(b.Haul, Is.Not.Null);
            Assert.That(b.Haul.Grams, Is.EqualTo(brought), "the villagers' grain pays no haulage");
            Assert.That(b.Haul.Paid, Is.EqualTo(Hired(sim, b, brought)));
            Assert.That(b.Haul.Paid, Is.GreaterThan(0));
            Assert.That(b.Ledger.Entries.Any(e => e.DescriptionKey == "ledger.haulage"), Is.True, "its Haulage line");
        }

        // AC-8: the kiln pays for the bricks it sends to the trader (3 kg each), nothing for the bricks your own builds take.
        [Test]
        public void Kiln()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Business.Business b = KilnTests.Kiln(sim, Uses.Tile(sim, "est1"));
            for (int i = 0; i < 12 && b.KilnSold == 0; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);
            Assert.That(b.KilnSold, Is.GreaterThan(0), "the trader took bricks");
            Assert.That(b.Haul.Grams, Is.EqualTo(b.KilnSold * HaulageRules.Def(sim).BrickGrams), "a brick weighs 3 kg");
            Assert.That(b.Haul.Paid, Is.GreaterThan(0));
        }

        // AC-8: the firm pays 10 a mason-day, by its route, for its tools and gang to a site: here the leftover pool it sells to outside contracts at the close.
        [Test]
        public void Firm()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FirmKit.Open(sim);
            PaveAll(sim);
            Assert.That(b.Firm.PoolLeft, Is.EqualTo(240));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            HaulageDef d = HaulageRules.Def(sim);
            long grams = 240 * Money.QuantityFor(d.PerMasonDay, d.RatePerKg, 1000);
            Assert.That(b.Haul.LastGrams, Is.EqualTo(grams), "240 mason-days at 10 coins' worth of kg each");
            Assert.That(b.Haul.LastPaid, Is.EqualTo(Hired(sim, b, grams)).Within(Hired(sim, b, grams) / 50));
            Assert.That(b.Haul.LastPaid, Is.EqualTo(MarketRules.Indexed(sim, 10 * Coin * 240)).Within(MarketRules.Indexed(sim, 10 * Coin * 240) / 50), "10 a mason-day on paved roads, 2,400 a season");
        }
    }
}
