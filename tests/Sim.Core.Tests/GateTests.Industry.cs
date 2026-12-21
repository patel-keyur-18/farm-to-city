using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>
    /// US-162 and US-312's balance and exploit checks (spec 042 §3.1, §3.4, §9, AC-12): the food plant's hired profit a season by size on 200 seeds at base prices and its payback,
    /// and that no pair of actions with the plant or the pollution limits makes money from nothing.
    /// </summary>
    public partial class GateTests
    {
        private const int PlantSeeds = 200;

        private static void Calm(Simulation sim) { sim.State.Township.Events.Effects.Clear(); }

        // T4: the plant's hired profit a season over its first full seasons, with the town's events cleared each day (a fire or strike must not decide the figure).
        [TestCase(0, 50_000, 150_000)]
        [TestCase(1, 120_000, 300_000)]
        [TestCase(2, 200_000, 450_000)]
        public void PlantTargets(int size, long low, long high)
        {
            var profits = new double[PlantSeeds];
            long cost = 0;
            for (int i = 0; i < PlantSeeds; i++)
            {
                Simulation sim = Uses.Town((ulong)(i + 1));
                Business.Business b = FoodPlant.Open(sim, size);
                TruckKit.PaveAll(sim);
                PlayDays(sim, 16, d => { Calm(sim); TruckKit.PaveAll(sim); });
                GrowthReconciles(sim);
                long season = 0;
                int n = 0;
                foreach (BusinessReport r in b.Reports.Skip(1)) { season += BusinessBooks.NetProfit(r); n++; }
                profits[i] = n == 0 ? double.NaN : season / (double)n / Coin;
                if (i == 0) cost = BusinessRules.Cost(sim, BusinessRules.TypeOf(sim, b), -1, size);
            }
            var ok = profits.Where(p => !double.IsNaN(p)).OrderBy(p => p).ToList();
            double median = ok[ok.Count / 2];
            TestContext.Out.WriteLine("PLANT size " + size + ": profit a season median " + median.ToString("0") + ", 10th " + ok[ok.Count / 10].ToString("0") + ", 90th " + ok[ok.Count * 9 / 10].ToString("0")
                + " over " + ok.Count + " seeds; cost " + cost / Coin + ", payback " + (cost / Coin / median).ToString("0.0") + " seasons");
            Assert.That(median, Is.InRange((double)low, (double)high), "the median season's profit is inside the band");
            Assert.That(cost / Coin / median, Is.InRange(6.0, 12.0), "payback in seasons");
        }
    }
}
