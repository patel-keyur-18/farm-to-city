using System;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-318's balance and exploit checks (spec 043 §10, ADR 0278): what a flood costs a place of yours, what the embankment saves, how often the two events come.</summary>
    public partial class GateTests
    {
        private static int FloodSeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 16; } }

        private enum River { Dry, Flooded, Banked }

        // One season of a tea stall on the square with its town's embankment built, the same seed three ways: the flood never comes, it comes with no bank, it comes against the bank.
        private static (double profit, double worth) FloodSeason(ulong seed, River river)
        {
            Simulation sim = Uses.Town(seed);
            CashTo(sim, 5_000_000 * Coin);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Finance.Posting(Finance.Account.Cash, 1_000_000 * Coin), new Finance.Posting(Finance.Account.GiftsFromFounder, -1_000_000 * Coin));
            Ok(sim, new CommissionWorks(sim.State.Clock.SimTime, "embankment"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "tea_stall", 0, 500_000 * Coin, false, pitch: 0));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(Math.Max(b.ReadyAt, FloodRules.State(sim).ReadyAt) + 60);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600); // a whole season ahead
            EventRules.Raise(sim, EventRules.State(sim), EventRules.Def(sim).IndexOf("flood"), 0, 0, 0, sim.State.Clock.SimTime, true);
            PendingEvent p = EventRules.State(sim).Waiting.Last();
            sim.AdvanceTo(p.ExpiresAt - 60);
            if (river == River.Dry) EventRules.State(sim).DisasterDef = -1;
            if (river == River.Flooded) typeof(DistrictBuildState).GetProperty("Status").GetSetMethod(true).Invoke(FloodRules.State(sim), new object[] { DistrictBuildStatus.None });
            sim.DrainEvents();
            sim.AdvanceTo(p.ExpiresAt + 60);
            foreach (SimEvent e in sim.DrainEvents()) if (e is FloodStruck x) TestContext.Out.WriteLine("FLOOD " + river + " fam " + x.Families + " biz " + x.Businesses + " fields " + x.Fields + " stall tile " + b.TileId + " stock " + b.Stock.Sum() + " shut " + EventRules.Shut(sim, b) + " at " + p.ExpiresAt);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            GrowthReconciles(sim);
            return (BusinessBooks.NetProfit(b.Reports.Last()) / (double)Coin, Worth(sim) / (double)Coin);
        }

        private static double Median(double[] v) { return v.OrderBy(x => x).ToArray()[v.Length / 2]; }

        // Spec 043 §10: the bank saves most of a flood's cost, and a flood never leaves you richer.
        [Test]
        public void FloodCostsAPlace()
        {
            var profit = new double[FloodSeeds];
            var bare = new double[FloodSeeds];
            var banked = new double[FloodSeeds];
            for (int i = 0; i < FloodSeeds; i++) // in turn: the test kit builds a town through static switches
            {
                var dry = FloodSeason((ulong)(i + 1), River.Dry);
                var wet = FloodSeason((ulong)(i + 1), River.Flooded);
                var bank = FloodSeason((ulong)(i + 1), River.Banked);
                profit[i] = dry.profit;
                bare[i] = dry.worth - wet.worth;
                banked[i] = dry.worth - bank.worth;
                Assert.That(bare[i], Is.GreaterThanOrEqualTo(0), "seed " + (i + 1) + ": a flood made you richer");
                Assert.That(banked[i], Is.GreaterThanOrEqualTo(0), "seed " + (i + 1) + ": a flood made you richer behind the bank");
            }
            TestContext.Out.WriteLine("FLOOD stall season " + Median(profit).ToString("0") + ", loss bare " + Median(bare).ToString("0") + ", banked " + Median(banked).ToString("0") + " over " + FloodSeeds + " seeds");
            // A shop's loss is mostly its drowned stock and its shut days (ADR 0279 has the measured numbers against spec 043 §10).
            Assert.That(Median(bare), Is.GreaterThan(Median(profit)), "a flood hurts: more than a season of the place");
            Assert.That(Median(banked), Is.LessThanOrEqualTo(0.6 * Median(bare)), "the bank saves most of it; a shut day still costs a day");
        }

        // G19: the engine's own pace over five game years: a flood some years, a recession about every third or fourth.
        [Test]
        public void FloodAndRecessionPace()
        {
            const int years = 5;
            int floods = 0, recessions = 0;
            for (int i = 0; i < FloodSeeds; i++)
            {
                Simulation sim = Uses.Town((ulong)(i + 1));
                int flood = EventRules.Def(sim).IndexOf("flood"), recession = EventRules.Def(sim).IndexOf("recession");
                long end = sim.State.Clock.SimTime + years * 4 * sim.Clock.SecondsPerSeason;
                while (sim.State.Clock.SimTime < end)
                {
                    sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);
                    foreach (SimEvent e in sim.DrainEvents())
                        if (e is DisasterWarned w && w.Def == flood) floods++;
                        else if (e is EventRaised r && r.Def == recession) recessions++;
                }
            }
            double f = floods / (double)(FloodSeeds * years), r2 = recessions / (double)(FloodSeeds * years);
            TestContext.Out.WriteLine("FLOOD pace: floods " + f.ToString("0.00") + " a year, recessions " + r2.ToString("0.00") + " a year over " + FloodSeeds + " seeds");
            Assert.That(f, Is.InRange(0.15, 0.5));
            Assert.That(r2, Is.InRange(0.2, 0.45), "about one in three or four years");
        }
    }
}
