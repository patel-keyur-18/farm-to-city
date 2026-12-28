using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town43Fixture { get { return Path.Combine(Dir, "schema43-town.ftc"); } }

        /// <summary>US-345 (spec 047 §3.3): a Town with one big building let and another going up, its families away. Written while schema 43 is current (<c>FTC_UPDATE_SAVES=1</c>).</summary>
        private static void WriteTown43Fixture()
        {
            Simulation sim = BigBuildingTests.TwoOfThem();
            sim.DrainEvents();
            File.WriteAllBytes(Town43Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        // Spec 047 AC-10: the building, its 16 flats and the one going up load as they were, and the work finishes.
        [Test]
        public void BigBuilding43()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = PoliceTests.Start().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town43Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Building up = sim.State.Land.Buildings.Single(b => b.Layout == HouseLayout.BigBuilding);
            Assert.That(sim.State.Citizens.Households.Where(x => x.HomeId == up.Id).Select(x => x.Flat), Does.Contain(16));
            BuildProject p = sim.State.Township.Projects.Single(x => x.Kind == UpgradeDef.Big);
            Assert.That((p.Working, p.Cleared, p.Reused), Is.EqualTo((true, 2, 2)));
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()), "round trip");
            sim.AdvanceTo(p.ReadyAt + 60);
            Assert.That(sim.State.Land.Buildings.Count(b => b.Layout == HouseLayout.BigBuilding), Is.EqualTo(2));
            Assert.That(sim.State.Citizens.Households.Any(x => x.Away), Is.False);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // A schema 42 town's builds were never a big building's.
        [Test]
        public void Schema42_NoneCleared()
        {
            SimConfig config = PoliceTests.Start().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town42Fixture), config, MinSchema);
            Assert.That(r.State.Township.Projects.All(p => p.Cleared == 0 && p.Reused == 0), Is.True);
            Assert.That(r.State.Land.Buildings.Any(b => b.Layout == HouseLayout.BigBuilding), Is.False);
        }
    }
}
