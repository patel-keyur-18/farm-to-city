using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town37Fixture { get { return Path.Combine(Dir, "schema37-town.ftc"); } }

        /// <summary>
        /// Sprint 46 (US-313, US-104, US-314, US-315): what schema 37 added, in one Town: the secondary school open with a pupil part-way, the police and fire stations,
        /// the grid and both plants with the river read, and the Town's gate state. Written while schema 37 is current (<c>FTC_UPDATE_SAVES=1</c>).
        /// </summary>
        private static void WriteTown37Fixture()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_000 * Coin), new Posting(Account.GiftsFromFounder, -50_000_000 * Coin));
            foreach (string work in new[] { "secondary_school", "police_station", "fire_station", "grid_connection", "drains", "water_treatment", "sewage_plant" })
            {
                CommandResult r = sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, work));
                while (r.Reason == RejectReason.CodeOfConduct) { sim.AdvanceTo(sim.State.Clock.SimTime + 24 * Hour); r = sim.Execute(new CommissionWorks(sim.State.Clock.SimTime, work)); }
                Assert.That(r.Accepted, Is.True, work + " " + r.Reason);
            }
            for (int i = 0; i < 40 && !(UtilityRules.Built(sim, UtilityDef.Treatment) && UtilityRules.Built(sim, UtilityDef.Sewage)); i++)
            {
                sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
                sim.State.Township.Events.Effects.Clear();
            }
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            People.Citizen pupil = sim.State.Citizens.Citizens.First(c => c.Living);
            pupil.SecondaryYears = 2;
            Assert.That(UtilityRules.Built(sim, UtilityDef.Sewage) && RiverRules.Known(sim), Is.True, "the plants and the river");
            sim.DrainEvents();
            File.WriteAllBytes(Town37Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
        }

        // Sprint 46: the school, the stations, the plants, the river and the gate load as they were, and the town carries on through a close.
        [Test]
        public void Schema37_Town()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town37Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(SecondarySchoolRules.IsOpen(sim), Is.True);
            Assert.That(sim.State.Citizens.Citizens.Any(c => c.SecondaryYears == 2), Is.True, "the pupil's years");
            Assert.That(StationRules.IsOpen(sim, StationRules.Police) && StationRules.IsOpen(sim, StationRules.Fire), Is.True);
            Assert.That(UtilityRules.Built(sim, UtilityDef.Treatment) && UtilityRules.Built(sim, UtilityDef.Sewage), Is.True);
            Assert.That(RiverRules.Known(sim), Is.True);
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");

            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }
    }
}
