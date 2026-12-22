using System;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-317's balance and exploit checks (spec 043 §3.2, ADR 0282): a private clinic's season profit, and no money from nothing.</summary>
    public partial class GateTests
    {
        private static int ClinicSeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 16; } }

        // A Town of about 500 served makes 8,000 to 25,000 a season (band widened for events and health); a small one may lose.
        [TestCase(170, 8_000, 40_000)]
        [TestCase(20, -45_000, 0)]
        public void ClinicTargets(int families, long low, long high)
        {
            var profits = new double[ClinicSeeds];
            long cost = 0;
            int served = 0;
            for (int i = 0; i < ClinicSeeds; i++) // in turn: the test kit builds a town through static switches
            {
                Simulation sim = PrivateClinicKit.Town(families, (ulong)(i + 1));
                Business.Business b = PrivateClinicKit.Open(sim);
                for (int close = 0; close < 4; close++)
                {
                    sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                    sim.State.Township.Events.Effects.Clear();
                }
                GrowthReconciles(sim);
                profits[i] = BusinessBooks.NetProfit(b.Reports.Last()) / (double)Coin;
                if (i == 0) { cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b)); served = ClinicRules.Served(sim); }
            }
            var ok = profits.OrderBy(p => p).ToList();
            double median = ok[ok.Count / 2];
            TestContext.Out.WriteLine("CLINIC served " + served + ": profit a season median " + median.ToString("0") + ", 10th " + ok[ok.Count / 10].ToString("0")
                + ", 90th " + ok[ok.Count * 9 / 10].ToString("0") + " over " + ok.Count + " seeds; cost " + cost / Coin);
            Assert.That(median, Is.InRange((double)low, (double)high), "the median season's profit is inside the band");
        }

        // No money loop: build and close at once and you are poorer by the building's and equipment's discount.
        [Test]
        public void ClinicBuildAndClose()
        {
            Simulation sim = PrivateClinicKit.Town(20);
            Business.Business b = PrivateClinicKit.Open(sim);
            long before = Worth(sim);
            Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            GrowthReconciles(sim);
            long lost = before - Worth(sim);
            TestContext.Out.WriteLine("CLINIC close: net worth " + -lost / Coin);
            Assert.That(lost, Is.GreaterThan(BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b)) / 10));
        }
    }
}
