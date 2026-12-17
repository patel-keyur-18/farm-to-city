using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Tools.Balancer;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-161's targets and exploit checks (spec 039 §3.5, AC-13).</summary>
    public partial class GateTests
    {
        private const int TruckSeeds = 16;

        // §3.5: per truck a season, hired drivers, usual rate, paved roads, no loads of yours, on a plot you bought: 5,000 to 9,000. The truck's own cash payback (its price over
        // profit plus its wear) is 13 to 19 seasons. A leased plot's rent comes on top (one truck then earns about 4,000): the plan says so (PlanCountsThePlotRent).
        [TestCase(1)]
        [TestCase(3)]
        public void TruckTargets(int trucks)
        {
            var profits = new double[TruckSeeds];
            double wear = 0, price = 0;
            for (int i = 0; i < TruckSeeds; i++) // in turn: the test kit builds a town through static switches
            {
                (Simulation sim, Business.Business b) = TruckOn((ulong)(i + 1), trucks, true);
                profits[i] = SeasonProfit(sim, b) / trucks;
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                price = Market.MarketRules.Indexed(sim, t.EquipmentValue) / (double)Coin;
                wear = price / t.EquipmentLifeSeasons;
            }
            double median = profits.OrderBy(p => p).ElementAt(TruckSeeds / 2), payback = price / (median + wear);
            TestContext.Out.WriteLine("TRUCK x" + trucks + ": profit a truck a season median " + median.ToString("0") + ", truck price " + price.ToString("0") + ", its cash payback " + payback.ToString("0.0"));
            Assert.That(median, Is.InRange(5_000.0, 9_000.0));
            Assert.That(payback, Is.InRange(13.0, 19.0));
        }

        // The plan card never promises more than the books give: a leased plot's rent is in it, a bought plot's is not.
        [TestCase(true)]
        [TestCase(false)]
        public void PlanCountsThePlotRent(bool bought)
        {
            (Simulation sim, Business.Business b) = TruckOn(1, 1, bought);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            TruckKit.PaveAll(sim); // the plan reads the route as it is now
            BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, t.OwnPerDay, t.Fee, 0, null, -1, b.TileId, 0);
            Assert.That(p.Rent, bought ? Is.Zero : Is.GreaterThan(0));
            double books = SeasonProfit(sim, b);
            TestContext.Out.WriteLine("TRUCK plan " + p.Profit / Coin + ", books " + books.ToString("0") + ", rent " + p.Rent / Coin);
            Assert.That(books, Is.EqualTo(p.Profit / (double)Coin).Within(p.Profit / (double)Coin * 0.15));
        }

        // The mill's plan counts the haulage its books will pay, on the same road.
        [TestCase(0)]
        [TestCase(2)]
        public void MillPlanCountsHaulage(int size)
        {
            Simulation sim = Uses.Town(1);
            Business.Business b = RiceMill.Open(sim, size);
            TruckKit.PaveAll(sim);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, t.OwnPerDay, t.Fee, 0, null, -1, b.TileId, size);
            TruckKit.FreshSeason(sim);
            PlayDays(sim, 8, d => { sim.State.Township.Events.Effects.Clear(); TruckKit.PaveAll(sim); });
            TestContext.Out.WriteLine("MILL plan haulage " + p.Haulage / Coin + ", books " + b.Haul.LastPaid / Coin + ", rent " + p.Rent / Coin);
            Assert.That(p.Rent, Is.GreaterThan(0), "est1 is leased");
            Assert.That(b.Haul.LastPaid, Is.EqualTo(p.Haulage).Within(p.Haulage / 7));
        }

        private static (Simulation, Business.Business) TruckOn(ulong seed, int trucks, bool bought)
        {
            Simulation sim = Uses.Town(seed);
            CashTo(sim, 5_000_000 * Coin);
            if (bought) Ok(sim, new BuyEstatePlot(sim.State.Clock.SimTime, "est2"));
            else Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est2"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "truck_company", Uses.Tile(sim, "est2"), 3_000_000 * Coin, false, size: trucks - 1));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            return (sim, b);
        }

        /// <summary>The company's mean profit over three full seasons on paved roads, in coins, the town's events cleared.</summary>
        private static double SeasonProfit(Simulation sim, Business.Business b)
        {
            TruckKit.PaveAll(sim);
            TruckKit.FreshSeason(sim);
            int skip = b.Reports.Count;
            PlayDays(sim, 16, d => { sim.State.Township.Events.Effects.Clear(); TruckKit.PaveAll(sim); });
            GrowthReconciles(sim);
            return b.Reports.Skip(skip + 1).Average(r => (double)BusinessBooks.NetProfit(r)) / Coin;
        }

        // AC-13, no money loop: your truck hauling for your own businesses or your farm only moves your money from one pocket to another; the diesel then leaves it.
        [Test]
        public void OwnHaulingMakesNoMoney()
        {
            Simulation sim = Uses.Town();
            Business.Business trucks = TruckKit.Open(sim);
            Business.Business mill = RiceMill.Open(sim);
            TruckKit.PaveAll(sim);
            long Pockets() => sim.State.Ledger.Cash + mill.Ledger.Cash + trucks.Ledger.Cash;
            long before = Pockets(), millBefore = mill.Ledger.Cash;
            long paid = HaulageRules.Charge(sim, mill, 8_000_000);
            Assert.That(paid, Is.GreaterThan(0));
            Assert.That(mill.Ledger.Cash, Is.EqualTo(millBefore - paid));
            Assert.That(Pockets(), Is.EqualTo(before), "the company got exactly what the mill paid");
            long fare = TruckRules.MandiPrice(sim, 3_000_000);
            Assert.That(fare, Is.GreaterThan(0));
            TruckRules.TakeMandi(sim, fare);
            Assert.That(Pockets(), Is.EqualTo(before), "and exactly what the farm paid");
            GrowthReconciles(sim);
        }
    }
}
