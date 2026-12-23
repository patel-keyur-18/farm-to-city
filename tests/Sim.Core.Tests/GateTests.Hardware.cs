using System;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-316's balance and exploit checks (spec 038 §9, AC-14; ADR 0276): a hired hardware store's season profit at market price, and no money from nothing.</summary>
    public partial class GateTests
    {
        private static int HardwareSeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 16; } }

        // A growing town (6 families waiting at each close): the builders buy and build, the villages buy every day. A quiet town sells to the villages only.
        [TestCase(true, 15_000, 35_000)]
        [TestCase(false, 0, 15_000)] // villages only: never a loss
        public void HardwareTargets(bool growing, long low, long high)
        {
            var profits = new double[HardwareSeeds];
            long cost = 0;
            var turned = typeof(TownshipState).GetProperty("TurnedAway").GetSetMethod(true);
            for (int i = 0; i < HardwareSeeds; i++) // in turn: the test kit builds a town through static switches (TestContent.WithCohort)
            {
                Simulation sim = Uses.Town((ulong)(i + 1));
                Business.Business b = HardwareKit.Open(sim);
                for (int close = 0; close < 5; close++)
                {
                    sim.AdvanceTo(TreasuryTests.NextClose(sim) - 1);
                    turned.Invoke(sim.State.Township, new object[] { growing ? 6 : 0 });
                    sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
                    sim.State.Township.Events.Effects.Clear();
                }
                GrowthReconciles(sim);
                profits[i] = BusinessBooks.NetProfit(b.Reports.Last()) / (double)Coin;
                if (i == 0) cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b));
            }
            var ok = profits.OrderBy(p => p).ToList();
            double median = ok[ok.Count / 2];
            TestContext.Out.WriteLine("STORE " + (growing ? "growing" : "quiet") + ": profit a season median " + median.ToString("0") + ", 10th " + ok[ok.Count / 10].ToString("0")
                + ", 90th " + ok[ok.Count * 9 / 10].ToString("0") + " over " + ok.Count + " seeds; cost " + cost / Coin + ", payback " + (median > 0 ? (cost / Coin / median).ToString("0.0") : "never"));
            Assert.That(median, Is.InRange((double)low, (double)high), "the median season's profit is inside the band");
        }

        // AC-14, no money loop: your own build through your store and a close leave you no richer than you started (the 13% you save is the district's margin, not new money).
        [Test]
        public void StoreBuildAndClose()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            long before = Worth(sim);
            Business.Business b = HardwareKit.Open(sim);
            Ok(sim, new BuildFamilyHouse(sim.State.Clock.SimTime, HardwareKit.FreeTile(sim, Zone.Residential)));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3 * 86_400);
            Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            GrowthReconciles(sim);
            TestContext.Out.WriteLine("STORE build and close: net worth " + (Worth(sim) - before) / Coin);
            Assert.That(Worth(sim), Is.LessThanOrEqualTo(before), "closing never returns more than it cost");
        }
    }
}
