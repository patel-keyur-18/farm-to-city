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
        private static string Industry36Fixture { get { return Path.Combine(Dir, "schema36-industry.ftc"); } }

        /// <summary>
        /// Sprint 45 (US-167, US-311, US-162, US-312): what schema 36 added, in one Town: a food plant open with its lines set and a day settled, the sixth policy (the pollution limits)
        /// enacted and working, a season's compliance in the plant's books, a tender won with its conflict score. Written while schema 36 is current (<c>FTC_UPDATE_SAVES=1</c>).
        /// </summary>
        private static void WriteIndustry36Fixture()
        {
            Simulation sim = Uses.Town();
            Business.Business plant = FoodPlant.Open(sim);
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est2")); // the construction firm, for the tender, beside the plant
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "construction_firm", Uses.Tile(sim, "est2"), 3_000_000 * Coin, false, size: 0));
            Business.Business firm = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, firm);
            sim.AdvanceTo(firm.ReadyAt + 3600);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 2_000_000 * Coin), new Posting(Account.GiftsFromFounder, -2_000_000 * Coin));
            Ok(sim, new SetPlantOwn(sim.State.Clock.SimTime, plant.Id, 0, 500_000));
            Ok(sim, new SetPlantLine(sim.State.Clock.SimTime, plant.Id, 3, false));
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_000 * Coin), new Posting(Account.GiftsFromFounder, -50_000_000 * Coin));
            Ok(sim, new EnactPolicy(sim.State.Clock.SimTime, PolicyId.Pollution));
            Ok(sim, new CommissionWorks(sim.State.Clock.SimTime, "community_hall", tender: 95));
            for (int i = 0; i < 4; i++)
            {
                plant.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 400_000 * Coin), new Posting(Account.Sales, -400_000 * Coin));
                sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                sim.State.Township.Events.Effects.Clear();
            }
            foreach (string work in new[] { "playground", "watchman_post", "collection_post", "drains" }) // a tender won now, so its score has not yet faded at a close
            {
                for (int i = 0; i < 12 && sim.State.Township.Politics.Conflict == 0; i++)
                {
                    sim.Execute(new CommissionWorks(sim.State.Clock.SimTime + i, work, tender: 85));
                    if (sim.State.Township.Politics.Conflict == 0) sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
                }
                if (sim.State.Township.Politics.Conflict > 0) break;
            }
            Assert.That(sim.State.Township.Politics.Conflict, Is.GreaterThan(0), "the fixture holds a conflict score");
            sim.DrainEvents();
            File.WriteAllBytes(Industry36Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
        }

        // Sprint 45: the plant, its lines, the sixth policy, the compliance line and the tender's score load as they were, and the town carries on through a close.
        [Test]
        public void Schema36_Industry()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Industry36Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Business.Business plant = sim.State.Businesses.Businesses.Single(b => b.Plant != null);
            Assert.That(plant.Plant.NextOn[3], Is.False, "the milk line is off");
            Assert.That(plant.Plant.NextOwn[0], Is.EqualTo(500_000), "your potato a day");
            Assert.That(PolicyRules.Of(sim, PolicyId.Pollution).Status, Is.EqualTo(PolicyStatus.Active));
            Assert.That(PolicyRules.Effective(sim, PolicyId.Pollution), Is.True, "working");
            Assert.That(SmokeRules.Cut(sim), Is.EqualTo(Maths.Fixed.Parse("0.5")));
            Assert.That(plant.Reports.Sum(x => x.Balance(Account.Compliance)), Is.GreaterThan(0), "a season's compliance in its books");
            Assert.That(sim.State.Township.Politics.Conflict, Is.GreaterThan(0), "the tender win's score");
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");

            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            foreach (Business.Business b in sim.State.Businesses.Businesses) Assert.That(b.Ledger.Reconcile(), Is.Null);
        }
    }
}
