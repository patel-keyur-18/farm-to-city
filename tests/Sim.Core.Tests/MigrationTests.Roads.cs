using System.IO;
using NUnit.Framework;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        // AC-12 (spec 039): a Township saved before schema 33 loads with its roads as they were: the link road built, so the main road is paved with its renewal clock starting at the load; every other road is as it was.
        [Test]
        public void Roads()
        {
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Township20Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.Township.Roads.Ways, Is.Empty, "nothing of the roads in an old save");
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(RoadWayRules.Of(sim, 0).Status, Is.EqualTo(WayStatus.Paved), "the link road was built");
            Assert.That(RoadWayRules.Of(sim, 0).RenewalDue, Is.EqualTo(sim.Period + 8), "its clock starts at the load");
            for (int i = 1; i < RoadWayRules.Count(sim); i++) Assert.That(RoadWayRules.Of(sim, i).Status, Is.EqualTo(WayStatus.Unpaved), "road " + i + " as it was");
            LoadResult again = SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0), config, MinSchema);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()), "round-trips at schema 33");
        }
    }
}
