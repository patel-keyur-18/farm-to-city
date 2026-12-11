using System;
using System.Collections.Generic;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>
    /// US-298 (ADR 0226 §7): money never enters <see cref="Fixed"/> (Q31.32: about ±2.1 × 10⁹, i.e. 2 crore coins in 1/100 coin). A town with a
    /// net worth of 50 crore, a treasury of a 20,000-person City and a crore bond runs four game years with no system failing and every ledger exact.
    /// </summary>
    public class RichTownTests
    {
        private const long Crore = 10_000_000L * Money.Coin; // 1,00,00,000 coins, in 1/100 coin

        /// <summary>A Township with a founder of 50 crore net worth, a 20,000-person treasury (the old village's cohort grown) and a crore bond.</summary>
        private static Simulation Rich()
        {
            Simulation sim = TreasuryTests.Start();
            TreasuryTests.Family(sim);
            TreasuryTests.Township(sim);
            long t = sim.State.Clock.SimTime;

            // the founder: 50 crore in all (cash; land counts at the market's price, not from the ledger)
            sim.State.Ledger.Post(t, sim.AccrualPeriod, "test.fortune", "test", new Posting(Account.Cash, 50 * Crore), new Posting(Account.OpeningEquity, -50 * Crore));
            // a crore bond the founder holds as a loan
            sim.State.Ledger.Post(t, sim.AccrualPeriod, "test.bond", "test", new Posting(Account.Cash, Crore), new Posting(Account.BankLoans, -Crore));

            // the treasury of a City: 20,000 people (4,000 households of the old village's cohort) and 5 crore in cash, a crore bond owed
            CohortState cohort = CohortRules.State(sim);
            cohort.Joined = true;
            cohort.Households = 20_000 / CohortRules.Def(sim).PeoplePerHousehold;
            sim.State.Treasury.Ledger.Post(t, sim.AccrualPeriod, "test.treasury", "test", new Posting(Account.Cash, 5 * Crore), new Posting(Account.GrantUntied, -5 * Crore));
            sim.State.Treasury.Ledger.Post(t, sim.AccrualPeriod, "test.bond", "test", new Posting(Account.Cash, Crore), new Posting(Account.BankLoans, -Crore));
            return sim;
        }

        private static List<string> RunFourYears(Simulation sim)
        {
            var failed = new List<string>();
            Action<Sim.Core.Scheduling.ISimSystem, Sim.Core.Scheduling.ItemClass, Exception> keep = (s, c, e) => failed.Add(s.GetType().Name + ": " + e.GetType().Name + " " + e.Message);
            Simulation.SystemFailed = keep;
            try
            {
                long end = sim.State.Clock.SimTime + 4 * sim.Clock.SecondsPerYear;
                for (long t = sim.State.Clock.SimTime; t < end; t += sim.Clock.SecondsPerSeason) sim.AdvanceTo(System.Math.Min(end, t + sim.Clock.SecondsPerSeason));
            }
            finally { Simulation.SystemFailed = null; }
            return failed;
        }

        // The town is as rich as the story says (a test of nothing otherwise).
        [Test]
        public void TheTownIsRich()
        {
            Simulation sim = Rich();
            Assert.That(Reporting.NetWorth(sim).Total, Is.GreaterThanOrEqualTo(50 * Crore));
            Assert.That(TreasuryRules.Residents(sim), Is.GreaterThanOrEqualTo(20_000));
            Assert.That(sim.State.Treasury.Cash, Is.GreaterThan(5 * Crore));
        }

        // AC-a: no system throws in four game years of a rich town, and what the sheets read of it (the hub's band, every department's cap) stays exact.
        [Test]
        public void NoSystemFailed()
        {
            Simulation sim = Rich();
            Assert.That(RunFourYears(sim), Is.Empty);
            NetWorthSnapshot worth = Reporting.NetWorth(sim);
            Assert.That(() => Hub.Band(sim, worth), Throws.Nothing);
            for (int d = 0; d < 7; d++) Assert.That(() => TreasuryRules.MaxBudget(sim, d), Throws.Nothing);
        }

        // A department of City size: its cap is 1.2 × its needs, to the coin, with the needs far past Fixed's 2.1 × 10⁹.
        [Test]
        public void BudgetAtCrore()
        {
            Simulation sim = TreasuryTests.Start((f, j) => f == "treasury.json" ? j.Replace("\"clerkWage\": 20000", "\"clerkWage\": 20000000") : j);
            TreasuryTests.Family(sim);
            TreasuryTests.Township(sim);
            long needs = TreasuryRules.Needs(sim, 0);
            Assert.That(needs, Is.GreaterThan(int.MaxValue), "a City-sized wage bill");
            Assert.That(TreasuryRules.MaxBudget(sim, 0), Is.EqualTo(needs * 12 / 10));
        }

        // AC-b: every ledger balances to the coin: yours, the treasury's and each business's.
        [Test]
        public void LedgerExact()
        {
            Simulation sim = Rich();
            RunFourYears(sim);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null, "your books");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null, "the treasury's books");
            if (sim.State.Businesses != null)
                foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses) Assert.That(b.Ledger.Reconcile(), Is.Null, b.Id.ToString());
        }
    }
}
