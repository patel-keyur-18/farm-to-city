using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Trade34Fixture { get { return Path.Combine(Dir, "schema34-trade.ftc"); } }

        /// <summary>Sprint 43 (US-161, US-307, US-166, US-308): the fixture holds a truck company, a bus company, haulage, a loan and a bond, and a market fee. Frozen since schema 35 exists.</summary>
        // Sprint 43: the companies, the haulage, the debts and the fee load as they were, and the town carries on through a close that pays them.
        [Test]
        public void Schema34_Trade()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Trade34Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            var businesses = sim.State.Businesses.Businesses;
            Assert.That(businesses.Exists(b => b.Trucks != null), Is.True, "your truck company");
            Assert.That(businesses.Exists(b => b.Bus != null && b.Bus.Roads != 0), Is.True, "your bus company and its roads");
            Assert.That(businesses.Exists(b => b.Haul != null), Is.True, "haulage paid");
            Business.Business stall = businesses.Single(b => BusinessRules.TypeOf(sim, b).IsShop);
            Assert.That((sim.State.Treasury.MarketRate, stall.FeeHeld > 0), Is.EqualTo((Fixed.Parse("0.02"), true)), "the fee and what is held");
            Assert.That(sim.State.Treasury.Debts.Select(d => (d.Bond, d.Owed)), Is.EqualTo(new[] { (false, 150_000 * Coin), (true, 300_000 * Coin) }));

            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            TreasuryReport report = sim.State.Treasury.Reports.Last();
            Assert.That(report.DebtService, Is.GreaterThan(0), "the debts were paid");
            Assert.That(-report.Balance(Account.MarketFeeIncome), Is.GreaterThan(0), "the fee reached the town");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
