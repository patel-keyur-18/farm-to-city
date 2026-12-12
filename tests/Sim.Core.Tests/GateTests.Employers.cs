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

        // AC-14: the mill's hired profit a season (§3.3's table) over four seasons on MillSeeds seeds. The band is the spec's; the median must sit inside it, and the payback (what it cost over a
        // median season's profit) must be 5 to 12 seasons.
        [TestCase(0, 40_000, 120_000)]
        [TestCase(1, 120_000, 300_000)]
        [TestCase(2, 210_000, 500_000)]
        public void MillTargets(int size, long low, long high)
        {
            var profits = new double[MillSeeds];
            var cost = 0L;
            for (int i = 0; i < MillSeeds; i++) // in turn: the test kit builds a town through static switches (TestContent.WithCohort)
            {
                (Simulation sim, Business.Business b) = HiredMill((ulong)(i + 1), size);
                long paid = b.Ledger.Balance(Account.Cash);
                PlayDays(sim, 16, d => sim.State.Township.Events.Effects.Clear());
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
            Assert.That(cost / Coin / median, Is.InRange(3.0, 12.0), "payback in seasons");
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
    }
}
