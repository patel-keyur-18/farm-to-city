using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Politics35Fixture { get { return Path.Combine(Dir, "schema35-politics.ftc"); } }

        /// <summary>
        /// Sprint 44 (US-163, US-164, US-309, US-310): every part schema 35 added, in one Town: a town bond with 2 of your lots, a rival (the tax-cutter) in the chair with their shares read
        /// at the closes, a plan item you paid the share of, the report card's history and the next poll. Written while schema 35 is current (<c>FTC_UPDATE_SAVES=1</c>); once schema 36 exists it is frozen.
        /// </summary>
        private static void WritePolitics35Fixture()
        {
            Simulation sim = RivalTests.Opposed(0);
            TownDebtRules.Borrow(sim, "water_tower", true, 300_000 * Coin, 16);
            var bond = sim.State.Treasury.Debts.Single(d => d.Bond);
            Ok(sim, new BuyTownBond(sim.State.Clock.SimTime, bond.Id, 2));
            Ok(sim, new PayPlanShare(sim.State.Clock.SimTime, "watchman_post"));
            for (int i = 0; i < 2; i++) sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600); // two closes: the history and the rival's shares
            sim.DrainEvents();
            File.WriteAllBytes(Politics35Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
        }

        // Sprint 44: the lots, the chair, the shares, the history and the next poll load as they were, and the town carries on through a close.
        [Test]
        public void Schema35_Politics()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Politics35Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            PoliticsState p = sim.State.Township.Politics;
            Assert.That(p.Lots.Single().Lots, Is.EqualTo(2), "your lots");
            Assert.That(p.Rival, Is.EqualTo(0), "the tax-cutter holds the chair");
            Assert.That(p.OutSince, Is.GreaterThan(0));
            Assert.That(p.Shares, Is.Not.Empty, "the rival's shares at the closes");
            Assert.That(p.History, Is.Not.Empty, "the report card's closes");
            Assert.That(p.NextPoll, Is.GreaterThan(sim.State.Clock.SimTime));
            Assert.That(sim.State.Treasury.Works.Exists(w => w.WorkId == "watchman_post"), Is.True, "the share you paid");
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");

            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
