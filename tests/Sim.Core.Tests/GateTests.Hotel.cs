using System;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-319's balance and exploit checks (spec 043 §3.4, ADR 0284): a hired hotel's season profit by size, and no money from nothing.</summary>
    public partial class GateTests
    {
        private static int HotelSeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 16; } }

        // A hired head on a paved road, in a normal season (events cleared each day: this one-business town would take every breakdown): 8 rooms earn inside the spec's target and each size more.
        [TestCase(0, 20_000, 60_000)]
        [TestCase(1, 110_000, 190_000)]
        [TestCase(2, 200_000, 300_000)]
        public void HotelTargets(int size, long low, long high)
        {
            var profits = new double[HotelSeeds];
            long cost = 0;
            for (int i = 0; i < HotelSeeds; i++) // in turn: the test kit builds a town through static switches
            {
                Simulation sim = HotelKit.Town((ulong)(i + 1));
                Business.Business b = HotelKit.Open(sim, size);
                for (int close = 0; close < 5; close++)
                {
                    long end = TreasuryTests.NextClose(sim) + 3600;
                    while (sim.State.Clock.SimTime < end)
                    {
                        sim.State.Township.Events.Effects.Clear();
                        sim.AdvanceTo(System.Math.Min(end, sim.State.Clock.SimTime + 3600));
                    }
                    HotelKit.Paved(sim, Definitions.RoadCondition.Paved); // the road kept up
                }
                GrowthReconciles(sim);
                profits[i] = BusinessBooks.NetProfit(b.Reports.Last()) / (double)Coin;
                if (i == 0) cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, size);
            }
            var ok = profits.OrderBy(p => p).ToList();
            double median = ok[ok.Count / 2];
            TestContext.Out.WriteLine("HOTEL size " + size + ": profit a season median " + median.ToString("0") + ", 10th " + ok[ok.Count / 10].ToString("0")
                + ", 90th " + ok[ok.Count * 9 / 10].ToString("0") + " over " + ok.Count + " seeds; cost " + cost / Coin + ", payback " + (median > 0 ? (cost / Coin / median).ToString("0.0") : "never"));
            Assert.That(median, Is.InRange((double)low, (double)high), "the median season's profit is inside the band");
        }

        // No money loop: build and close at once and you are poorer by the building's and equipment's discount.
        [Test]
        public void HotelBuildAndClose()
        {
            Simulation sim = HotelKit.Town();
            Business.Business b = HotelKit.Open(sim);
            long before = Worth(sim);
            Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            GrowthReconciles(sim);
            long lost = before - Worth(sim);
            TestContext.Out.WriteLine("HOTEL close: net worth " + -lost / Coin);
            Assert.That(lost, Is.GreaterThan(BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, 0) / 10));
        }
    }
}
