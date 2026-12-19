using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>The highway junction (spec 040 §3.5, US-309; AC-8): offered from the Town while the main road is paved, built by the district in 8 days, the highway tier and terminal fees after.</summary>
    public class HighwayTests
    {
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Fill(Simulation sim, long coins)
        {
            T(sim).Ledger.Post(Now(sim), sim.Period, "ledger.townGift", "test", new Posting(Account.Cash, coins * Coin), new Posting(Account.GiftsFromFounder, -coins * Coin));
        }

        /// <summary>A Town with the link road built and the main road paved, and a full treasury.</summary>
        private static Simulation Ready()
        {
            Simulation sim = Uses.Town();
            sim.State.Township.Road.Status = RoadStatus.Built;
            RoadWayRules.Mend(sim);
            Fill(sim, 2_000_000);
            Assert.That(RoadWayRules.Paved(sim, 0), Is.True);
            return sim;
        }

        // AC-8: nothing before the Town, nothing while the main road is unpaved, never twice.
        [Test]
        public void Offered()
        {
            Simulation before = Uses.Township();
            Assert.That(before.Execute(new CommissionWorks(Now(before), "highway_junction")).Reason, Is.EqualTo(RejectReason.EraLocked));
            Simulation sim = Uses.Town();
            Fill(sim, 2_000_000);
            Assert.That(sim.Execute(new CommissionWorks(Now(sim), "highway_junction")).Reason, Is.EqualTo(RejectReason.MainRoadNotPaved));
            sim = Ready();
            Ok(sim, new CommissionWorks(Now(sim), "highway_junction"));
            Assert.That(sim.Execute(new CommissionWorks(Now(sim), "highway_junction")).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
        }

        // AC-8: the district builds it in 8 days; the trader's transport goes from the road tier (1.00) to the highway tier (0.50); a worn main road still costs more.
        [Test]
        public void Junction()
        {
            Simulation sim = Ready();
            Fixed before = RoadRules.TransportPerKg(sim);
            long cash = T(sim).Cash, cost = HighwayRules.Cost(sim);
            Ok(sim, new CommissionWorks(Now(sim), "highway_junction"));
            Assert.That(cash - T(sim).Cash, Is.EqualTo(cost));
            Assert.That(HighwayRules.Status(sim), Is.EqualTo(JunctionStatus.Building));
            Assert.That(RoadRules.TransportPerKg(sim), Is.EqualTo(before), "not before it stands");
            sim.AdvanceTo(Now(sim) + 7 * TestSim.Day);
            Assert.That(HighwayRules.IsBuilt(sim), Is.False);
            sim.AdvanceTo(Now(sim) + 2 * TestSim.Day);
            Assert.That(HighwayRules.IsBuilt(sim), Is.True);
            Assert.That(sim.DrainEvents().OfType<Events.HighwayOpened>().Count(), Is.EqualTo(1));
            Assert.That(before, Is.EqualTo(Fixed.One), "the road tier");
            Assert.That(RoadRules.TransportPerKg(sim), Is.EqualTo(Fixed.Parse("0.50")));
            RoadWayRules.Of(sim, 0).Condition = (int)RoadCondition.Worn; // × 1.12
            Assert.That(RoadRules.TransportPerKg(sim), Is.EqualTo(Fixed.Parse("0.50") * Fixed.Parse("1.12")));
        }

        // AC-8: the terminal fees reach the treasury at each close, and count as the town's own income.
        [Test]
        public void TerminalFees()
        {
            Simulation sim = Ready();
            Ok(sim, new CommissionWorks(Now(sim), "highway_junction"));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + TestSim.Day * 8);
            Assert.That(HighwayRules.IsBuilt(sim), Is.True);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            TreasuryReport r = T(sim).Reports.Last();
            Assert.That(-r.Balance(Account.TerminalFees), Is.EqualTo(HighwayRules.Fee(sim)));
            Assert.That(HighwayRules.Fee(sim), Is.GreaterThanOrEqualTo(12_000 * Coin));
            Assert.That(T(sim).Ledger.Reconcile(), Is.Null);
        }

        // The card's "this also earns you": last season's earning from the link road, scaled by what the junction saves over it (both 0.50 a kg: the same).
        [Test]
        public void Gain()
        {
            Simulation sim = Ready();
            Assert.That(HighwayRules.Gain(sim), Is.Zero, "no season read yet");
            sim.State.Township.Road.EarnedLast = 18_000 * Coin;
            Assert.That(HighwayRules.Gain(sim), Is.EqualTo(18_000 * Coin));
            RoadWayRules.Of(sim, 0).Condition = (int)RoadCondition.Worn; // saving 0.44, junction saves 0.44 + ... still about the same ratio
            Assert.That(HighwayRules.Gain(sim), Is.GreaterThan(0));
        }

        // Spec 040 G14: at the council's 30% share the junction by a 24-season bond at grade A costs 23,280 a season and fits a 90,000 regular income.
        [Test]
        public void ByBond()
        {
            Simulation sim = Ready();
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            T(sim).Reports.Clear();
            for (int i = 0; i < 4; i++)
                T(sim).Reports.Add(new TreasuryReport { Period = i, Balances = new List<KeyValuePair<Account, long>> { new KeyValuePair<Account, long>(Account.GrantUntied, -90_000 * Coin) }, Rows = new List<DepartmentRow>() });
            T(sim).RatingPoints = 6;
            long cost = HighwayRules.Cost(sim);
            long income = TownDebtRules.RegularIncome(sim);
            Assert.That(TownDebtRules.NewCost(sim, true, cost, 24), Is.LessThanOrEqualTo(TownDebtRules.Limit(sim)), "income " + income);
            Ok(sim, new CommissionWorks(Now(sim), "highway_junction", borrow: cost, bond: true, seasons: 24));
            Assert.That(T(sim).Debts.Single().Bond, Is.True);
            Assert.That(T(sim).Debts.Single().Borrowed, Is.EqualTo(cost));
        }
    }
}
