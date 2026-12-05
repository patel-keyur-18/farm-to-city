using System;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Home27Fixture { get { return Path.Combine(Dir, "schema27-home.ftc"); } }

        /// <summary>Sprint 36 (spec 034, US-290): a khaprail home with the pucca house being built. Written while schema 27 is current: <c>FTC_UPDATE_SCHEMA27=1</c>.</summary>
        private static void WriteHome27Fixture()
        {
            Assert.That(SaveCodec.SchemaVersion, Is.EqualTo(27), "this fixture is the schema-27 one");
            Simulation sim = Start();
            long t = sim.State.Clock.SimTime;
            Ok(sim, new NameTown(t, "Ravi", "Kesarpur"));
            CreditKit.AddCash(sim, 5_00_000);
            EquipmentTests.Era(sim, "village");
            Ok(sim, new UpgradeHome(t));
            sim.AdvanceTo(t + 25 * 3600L);
            Ok(sim, new UpgradeHome(sim.State.Clock.SimTime));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600L);
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Home27Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
            var pin = new Pinned { Schema = 27, Hash = "0x" + sim.State.ComputeHash().ToString("X16"), Facts = Facts(sim.State) };
            File.WriteAllText(Path.ChangeExtension(Home27Fixture, ".json"), JsonSerializer.Serialize(pin, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        }

        // AC-13: schema 27's home step and its build in progress load in every later build, round-trip, and finish after the load.
        [Test]
        public void Schema27_Home()
        {
            if (Environment.GetEnvironmentVariable("FTC_UPDATE_SCHEMA27") == "1") WriteHome27Fixture();
            Assert.That(File.Exists(Home27Fixture), Is.True, "run once with FTC_UPDATE_SCHEMA27=1");
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Home27Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.Header.Schema, Is.EqualTo(27));
            FounderState f = r.State.Farm.Founder;
            Assert.That(f.HomeStep, Is.EqualTo(1), "the khaprail");
            Assert.That(f.HomeBuildReadyAt, Is.GreaterThan(r.State.Clock.SimTime), "the pucca house is being built");
            Assert.That(r.State.Ledger.Reconcile(), Is.Null);
            Pinned pin = JsonSerializer.Deserialize<Pinned>(File.ReadAllText(Path.ChangeExtension(Home27Fixture, ".json")));
            Assert.That("0x" + r.State.ComputeHash().ToString("X16"), Is.EqualTo(pin.Hash));
            LoadResult again = SaveCodec.Read(SaveCodec.Write(r.State, config, Wall0), config, MinSchema);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(r.State.ComputeHash()), "round-trips");
            Simulation sim = Simulation.FromState(config, r.State);
            sim.AdvanceTo(f.HomeBuildReadyAt + 60);
            Assert.That((sim.State.Farm.Founder.HomeStep, sim.State.Farm.Founder.HomeBuildReadyAt), Is.EqualTo((2, 0L)), "the job came back with the save and finished it");
        }
    }
}
