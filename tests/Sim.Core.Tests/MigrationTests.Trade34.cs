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

        /// <summary>
        /// Sprint 43 (US-161, US-307, US-166, US-308): every part schema 34 added, in one town: a truck company, a bus company, a rice mill that has paid
        /// haulage, a loan and a bond, and a market fee with a shop's share still to reach the town. Written while schema 34 is current
        /// (<c>FTC_UPDATE_SAVES=1</c>); once schema 35 exists it is frozen.
        /// </summary>
        private static void WriteTrade34Fixture()
        {
            Simulation sim = Uses.Town();
            TruckKit.PaveAll(sim);
            TruckKit.Open(sim);
            BusKit.Open(sim);
            Business.Business mill = RiceMill.Open(sim);
            RiceMill.Set(sim, mill, 500_000, 0);
            sim.State.Market.Stock[RiceMill.Good(sim, "rice")] = 50_000_000;
            RiceMill.Day(sim, mill); // it brings your grain in: haulage paid
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "tea_stall", HomeTile, 200_000 * Coin, false, null, 0));
            BusinessTests.Staff(sim, sim.State.Businesses.Businesses.Last());
            sim.State.Treasury.MarketRate = Fixed.Parse("0.02");
            TruckKit.FreshSeason(sim);
            for (int hour = 0; hour < 48; hour++) // two working days with no strike or fire deciding what the fixture holds
            {
                sim.State.Township.Events.Effects.Clear();
                sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            }
            TownDebtRules.Borrow(sim, "water_tower", false, 150_000 * Coin, 16);
            TownDebtRules.Borrow(sim, "highway_junction", true, 300_000 * Coin, 16);
            sim.DrainEvents();
            File.WriteAllBytes(Trade34Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
        }

        // Sprint 43: the companies, the haulage, the debts and the fee load as they were, and the town carries on through a close that pays them.
        [Test]
        public void Schema34_Trade()
        {
            if (Update && SaveCodec.SchemaVersion == 34) WriteTrade34Fixture();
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
