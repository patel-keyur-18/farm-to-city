using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>
    /// US-304's balance and exploit checks (spec 038 §9, AC-14): the rice and oil mill's profit a season by size on many seeds at base prices, its payback,
    /// and that no pair of actions with your own businesses makes money from nothing.
    /// </summary>
    public partial class GateTests
    {
        private const int MillSeeds = 200;

        /// <summary>A Town with the mill of <paramref name="size"/> open and staffed by a hired head miller, the town's events cleared each day so a strike or fire does not decide the figure.</summary>
        private static (Simulation Sim, Business.Business Mill) HiredMill(ulong seed, int size)
        {
            Simulation sim = Uses.Town(seed);
            Business.Business b = RiceMill.Open(sim, size);
            return (sim, b);
        }

        // AC-14: the mill's hired profit a season (§3.3's table) over four seasons on MillSeeds seeds, on paved roads (spec 039: it pays haulage by its route). The band is the spec's; the median must sit inside it, and the payback (what it cost over a
        // median season's profit) must be 5 to 12 seasons.
        [TestCase(0, 40_000, 80_000)]
        [TestCase(1, 130_000, 190_000)]
        [TestCase(2, 250_000, 320_000)]
        public void MillTargets(int size, long low, long high)
        {
            var profits = new double[MillSeeds];
            var cost = 0L;
            for (int i = 0; i < MillSeeds; i++) // in turn: the test kit builds a town through static switches (TestContent.WithCohort)
            {
                (Simulation sim, Business.Business b) = HiredMill((ulong)(i + 1), size);
                long paid = b.Ledger.Balance(Account.Cash);
                TruckKit.PaveAll(sim);
                PlayDays(sim, 16, d => { sim.State.Township.Events.Effects.Clear(); TruckKit.PaveAll(sim); });
                GrowthReconciles(sim);
                long season = 0;
                int n = 0;
                foreach (BusinessReport r in b.Reports.Skip(1)) { season += BusinessBooks.NetProfit(r); n++; }
                profits[i] = n == 0 ? double.NaN : season / (double)n / Coin;
                if (i == 0) cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, size);
            }
            var ok = profits.Where(p => !double.IsNaN(p)).OrderBy(p => p).ToList();
            double median = ok[ok.Count / 2];
            TestContext.Out.WriteLine("MILL size " + size + ": profit a season median " + median.ToString("0") + ", 10th " + ok[ok.Count / 10].ToString("0") + ", 90th " + ok[ok.Count * 9 / 10].ToString("0")
                + " over " + ok.Count + " seeds; cost " + cost / Coin + ", payback " + (cost / Coin / median).ToString("0.0") + " seasons");
            Assert.That(median, Is.InRange((double)low, (double)high), "the median season's profit is inside the band");
            Assert.That(cost / Coin / median, Is.InRange(5.0, 12.0), "payback in seasons");
        }

        // AC-14, no money loop: found a mill and close it at once, found and enlarge and close: each leaves the owner with less than he started, never more.
        [TestCase(false)]
        [TestCase(true)]
        public void MillFoundAndClose(bool enlarge)
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            long before = Worth(sim);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "rice_oil_mill", Uses.Tile(sim, "est1"), 3_000_000 * Coin, false, size: 0));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            if (enlarge) { Ok(sim, new EnlargeBusiness(sim.State.Clock.SimTime, b.Id, 1)); sim.AdvanceTo(sim.State.Clock.SimTime + 3 * 86_400); }
            Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            GrowthReconciles(sim);
            TestContext.Out.WriteLine("MILL found" + (enlarge ? ", enlarge" : "") + " and close: net worth " + (Worth(sim) - before) / Coin);
            Assert.That(Worth(sim), Is.LessThanOrEqualTo(before), "closing never returns more than it cost");
        }

        // AC-14 (US-305): the firm's hired profit a season by size on MillSeeds seeds at base prices (§3.4: a small firm earns about 10,000 on outside work alone, 66,000 in a usual season and
        // 1,00,000 kept busy by the town; the town's builders are what make it pay). Printed: the median, the spread, and where the mason-days went.
        [TestCase(0, false, 8_000, 25_000)]
        [TestCase(1, false, 30_000, 60_000)]
        [TestCase(2, false, 70_000, 110_000)]
        [TestCase(0, true, 45_000, 80_000)]
        [TestCase(1, true, 75_000, 110_000)]
        [TestCase(2, true, 110_000, 155_000)]
        public void FirmTargets(int size, bool growing, long low, long high)
        {
            var profits = new double[MillSeeds];
            var builders = new double[MillSeeds];
            var cost = 0L;
            for (int i = 0; i < MillSeeds; i++)
            {
                Simulation sim = Uses.Town((ulong)(i + 1));
                Business.Business b = FirmKit.Open(sim, size);
                var turned = typeof(Town.TownshipState).GetProperty("TurnedAway").GetSetMethod(true);
                for (int close = 0; close < 5; close++) // families waiting (or none) at each close: builders buy an acre and build, and the firm serves them
                {
                    sim.AdvanceTo(TreasuryTests.NextClose(sim) - 1);
                    turned.Invoke(sim.State.Township, new object[] { growing ? 6 : 0 });
                    sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
                    sim.State.Township.Events.Effects.Clear();
                }
                GrowthReconciles(sim);
                BusinessReport last = b.Reports.Last(); // the last closed season, the firm in its steady state
                profits[i] = BusinessBooks.NetProfit(last) / (double)Coin;
                builders[i] = b.Firm.LastEarned[FirmState.Builders] / (double)Coin;
                if (i == 0) cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, size);
            }
            var ok = profits.OrderBy(p => p).ToList();
            double median = ok[ok.Count / 2];
            TestContext.Out.WriteLine("FIRM size " + size + (growing ? " growing" : " outside work only") + ": profit a season median " + median.ToString("0") + ", 10th " + ok[ok.Count / 10].ToString("0") + ", 90th " + ok[ok.Count * 9 / 10].ToString("0")
                + " over " + ok.Count + " seeds; builders' work last season median " + builders.OrderBy(x => x).ElementAt(MillSeeds / 2).ToString("0") + "; cost " + cost / Coin
                + (median > 0 ? ", payback " + (cost / Coin / median).ToString("0.0") + " seasons" : ", no payback"));
            Assert.That(median, Is.InRange((double)low, (double)high), "the median season's profit is inside the band");
            if (growing) Assert.That(cost / Coin / median, Is.InRange(4.0, 9.0), "payback in seasons when the town keeps it busy");
        }

        // AC-14, no money loop: found a firm and close it at once, with a build of your own made in between: each leaves the owner with less than he started with, never more.
        [TestCase(false)]
        [TestCase(true)]
        public void FirmFoundAndClose(bool ownBuild)
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            long before = Worth(sim);
            Business.Business b = FirmKit.Open(sim);
            if (ownBuild)
            {
                Ok(sim, new BuyParcel(sim.State.Clock.SimTime, "e1"));
                int tile = Uses.Tile(sim, "e1");
                Uses.Zoned(sim, tile, Sim.Core.Town.Zone.Residential);
                Ok(sim, new BuildToSell(sim.State.Clock.SimTime, tile));
                sim.AdvanceTo(sim.State.Clock.SimTime + 3 * 86_400);
            }
            Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            GrowthReconciles(sim);
            TestContext.Out.WriteLine("FIRM found" + (ownBuild ? ", build to sell" : "") + " and close: net worth " + (Worth(sim) - before) / Coin);
            Assert.That(Worth(sim), Is.LessThanOrEqualTo(before), "founding and closing never returns more than it cost");
        }

        // AC-14, no money loop: a house built to sell and bought by a waiting family adds to your net worth only the margin, your firm's saving and what the half acre is worth over its book (about a fifth of the
        // price at the start; the land part cannot be repeated), never the whole price; a second house for the same waiting family is not sold.
        [Test]
        public void BuildToSellGainIsTheMargin()
        {
            Simulation sim = Uses.Town();
            FirmKit.Open(sim);
            Ok(sim, new BuyParcel(sim.State.Clock.SimTime, "e1"));
            int tile = Uses.Tile(sim, "e1");
            Uses.Zoned(sim, tile, Sim.Core.Town.Zone.Residential);
            long before = Worth(sim);
            Ok(sim, new BuildToSell(sim.State.Clock.SimTime, tile));
            Sim.Core.Land.Building house = null;
            foreach (Sim.Core.Town.BuildProject p in Sim.Core.Town.ConstructionRules.Projects(sim).ToList()) // finished at once
            {
                if (p.Working) sim.CompleteJob(sim.State.Jobs.Find(p.JobId));
                else Sim.Core.Town.ConstructionRules.Finish(sim, p);
            }
            foreach (Sim.Core.Land.Building x in sim.State.Land.Buildings) if (x.ForSale) house = x;
            Assert.That(house, Is.Not.Null, "the house stands for sale");
            long price = Sim.Core.Town.BuildToSellRules.Price(sim, house);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) - 1);
            typeof(Sim.Core.Town.TownshipState).GetProperty("TurnedAway").GetSetMethod(true).Invoke(sim.State.Township, new object[] { 1 });
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            GrowthReconciles(sim);
            long gain = Worth(sim) - before;
            TestContext.Out.WriteLine("BUILD TO SELL: price " + price / Coin + ", net worth change " + gain / Coin + " (sold " + (house.ForSale ? "no" : "yes") + ")");
            Assert.That(house.ForSale, Is.False, "bought by the waiting family");
            Assert.That(gain, Is.LessThan(price * 3 / 10), "the 10% margin, your firm's saving on its masons and the half acre's value over its book, not the price");
        }
    }
}
