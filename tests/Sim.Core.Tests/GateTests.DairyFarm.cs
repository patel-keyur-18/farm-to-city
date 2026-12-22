using System;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-320's balance and exploit checks (spec 043 §3.5, ADR 0280): a hired dairy farm's season profit at market price, and no money from nothing.</summary>
    public partial class GateTests
    {
        private static int DairySeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 16; } }

        // One shed with a hired herdsman, a season's book profit after five closes. Cows meet ADR 0280's target; buffaloes are reported.
        [TestCase("cow", 0, 30_000, 70_000)]
        [TestCase("buffalo", 0, 15_000, 55_000)]
        [TestCase("cow", 2, 150_000, 280_000)]
        public void DairyFarmTargets(string animal, int size, long low, long high)
        {
            var profits = new double[DairySeeds];
            long cost = 0;
            for (int i = 0; i < DairySeeds; i++) // in turn: the test kit builds a town through static switches
            {
                Simulation sim = Uses.Town((ulong)(i + 1));
                int kind = sim.Config.Game.Livestock.Animals.ToList().FindIndex(a => a.Id == animal);
                CashTo(sim, 50_000_000 * Coin);
                Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "dairy_farm", HardwareKit.FreeTile(sim, Sim.Core.Town.Zone.Agricultural), 8_000_000 * Coin, false, size: size, animal: kind));
                Business.Business b = sim.State.Businesses.Businesses.Last();
                BusinessTests.Staff(sim, b);
                sim.AdvanceTo(b.ReadyAt + 60);
                for (int close = 0; close < 5; close++)
                {
                    sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                    sim.State.Township.Events.Effects.Clear();
                }
                GrowthReconciles(sim);
                profits[i] = BusinessBooks.NetProfit(b.Reports.Last()) / (double)Coin;
                if (i == 0) cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, size) + (size + 1) * DairyFarmRules.ShedAnimalsCost(sim, BusinessRules.TypeOf(sim, b), kind);
            }
            var ok = profits.OrderBy(p => p).ToList();
            double median = ok[ok.Count / 2];
            TestContext.Out.WriteLine("DAIRY " + (size + 1) + " shed " + animal + ": profit a season median " + median.ToString("0") + ", 10th " + ok[ok.Count / 10].ToString("0")
                + ", 90th " + ok[ok.Count * 9 / 10].ToString("0") + " over " + ok.Count + " seeds; cost " + cost / Coin + ", payback " + (median > 0 ? (cost / Coin / median).ToString("0.0") : "never"));
            Assert.That(median, Is.InRange((double)low, (double)high), "the median season's profit is inside the band");
        }

        // No money loop: build and close at once, and you are poorer by the buildings' and animals' discount.
        [Test]
        public void DairyFarmBuildAndClose()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 50_000_000 * Coin);
            Business.Business b = DairyFarmKit.Open(sim);
            long before = Worth(sim);
            Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            GrowthReconciles(sim);
            long lost = before - Worth(sim);
            TestContext.Out.WriteLine("DAIRY close: net worth " + -lost / Coin);
            Assert.That(lost, Is.GreaterThan(DairyFarmRules.ShedAnimalsCost(sim, BusinessRules.TypeOf(sim, b), DairyFarmKit.Cow(sim)) / 10), "the herd goes at four fifths, the shed at its sale share");
        }
    }
}
