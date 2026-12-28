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

        /// <summary>US-345 and US-346 (spec 047 §3.3, §3.5) and US-350 (spec 049 §3.4): a Town with one big building let and another going up, its families away, the hall enlarged once and the clinic being enlarged. Written while schema 43 is current (<c>FTC_UPDATE_SAVES=1</c>).</summary>
        private static void WriteTown43Fixture()
        {
            Simulation sim = BigBuildingTests.TwoOfThem();
            CivicRules.Post(sim, CivicDef.Hall).Built = true; // US-346: the hall enlarged once, the clinic's step under way at the district
            EnlargeRules.State(sim, RepairRules.Hall).Step = 1;
            ClinicRules.State(sim).Status = ClinicStatus.Open;
            EnlargeRules.State(sim, RepairRules.Clinic).ReadyAt = sim.State.Clock.SimTime + 50 * Hour;
            sim.State.Township.Solar.Status = DistrictBuildStatus.Open; // US-350: the solar park, some of its power used, its repair on the clock
            sim.State.Township.PowerUsed = 12_345_00;
            sim.State.Township.Repairs[RepairRules.SolarPark].Due = 90;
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
            Assert.That(CivicRules.Capacity(sim, CivicDef.Hall), Is.EqualTo(1500), "the hall as it was enlarged");
            Assert.That((SolarRules.IsOpen(sim), sim.State.Township.PowerUsed, sim.State.Township.Repairs[RepairRules.SolarPark].Due), Is.EqualTo((true, 12_345_00, 90L)), "the solar park as it was");
            long clinic = EnlargeRules.State(sim, RepairRules.Clinic).ReadyAt;
            Assert.That(clinic, Is.GreaterThan(0));
            sim.AdvanceTo(System.Math.Max(p.ReadyAt + 60, clinic + Hour));
            Assert.That(ClinicRules.Places(sim), Is.EqualTo(800));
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
            Assert.That(r.State.Township.Enlarged.All(e => e.Step == 0 && e.ReadyAt == 0), Is.True, "nor any public building enlarged");
            Assert.That(r.State.Township.Solar.Status, Is.EqualTo(DistrictBuildStatus.None), "nor the solar park built");
            foreach (int tile in config.Game.Town.SolarPark.Tiles) Assert.That(r.State.Land.Tiles[tile].Terrain, Is.EqualTo(Terrain.Village), "its three acres are open (AC-10)");
        }
    }
}
