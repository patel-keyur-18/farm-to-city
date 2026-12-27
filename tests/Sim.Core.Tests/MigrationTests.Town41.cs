using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town41Fixture { get { return Path.Combine(Dir, "schema41-town.ftc"); } }

        /// <summary>
        /// US-341 and US-342 (specs 045, 046): families with their electricity and water set aside, a close's bills in the town's books, a worn grid with a held step and a tower's
        /// repair under way. Written while schema 41 is current (<c>FTC_UPDATE_SAVES=1</c>).
        /// </summary>
        private static void WriteTown41Fixture()
        {
            Simulation sim = BillTests.Start();
            LadderTests.Build(sim, "grid_connection");
            LadderTests.Build(sim, "water_tower");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            foreach (Household x in sim.State.Citizens.Households) BillRules.SetAside(sim, x, 1_000_00);
            RepairRules.Of(sim, RepairRules.Grid).Step = 1;
            RepairRules.Of(sim, RepairRules.Grid).Held = true;
            RepairRules.Of(sim, RepairRules.Grid).Due = sim.Period;
            RepairRules.Of(sim, RepairRules.Tower).Due = sim.Period;
            Ok(sim, new Commands.RepairBuilding(sim.State.Clock.SimTime, RepairRules.Tower, false));
            sim.DrainEvents();
            File.WriteAllBytes(Town41Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        // Spec 045 AC-7, spec 046 AC-7: everything loads as it was and the town carries on.
        [Test]
        public void Bills41_Repairs41()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = PoliceTests.Start().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town41Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(sim.State.Citizens.Households.Any(x => x.PowerBill > 0 && x.WaterBill > 0), Is.True);
            RepairState grid = RepairRules.Of(sim, RepairRules.Grid);
            Assert.That((grid.Step, grid.Held, RepairRules.Of(sim, RepairRules.Tower).ReadyAt > 0), Is.EqualTo((1, true, true)));
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(-sim.State.Treasury.Reports.Last().Balance(Account.WaterBills), Is.GreaterThan(0));
        }

        // Spec 045 §4: a schema 40 town has nothing set aside; its families set their first bills aside at the next close. Spec 046 §3.6: its buildings' clocks run.
        [Test]
        public void Schema40_Starts_Bills_And_Clocks()
        {
            SimConfig config = PoliceTests.Start().Config;
            Simulation sim = Simulation.FromState(config, SaveCodec.Read(File.ReadAllBytes(Town40Fixture), config, MinSchema).State);
            Assert.That(sim.State.Citizens.Households.All(x => x.PowerBill == 0 && x.WaterBill == 0), Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            Assert.That(RepairRules.SeasonsLeft(sim, RepairRules.Collection), Is.InRange(2, 20));
        }
    }
}
