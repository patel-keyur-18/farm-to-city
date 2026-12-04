using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Names26Fixture { get { return Path.Combine(Dir, "schema26-names.ftc"); } }

        /// <summary>Sprint 36 (spec 034, US-288): a named town whose founder was renamed once. Written while schema 26 is current: <c>FTC_UPDATE_SCHEMA26=1</c>.</summary>
        private static void WriteNames26Fixture()
        {
            Assert.That(SaveCodec.SchemaVersion, Is.EqualTo(26), "this fixture is the schema-26 one");
            Simulation sim = Start();
            long t = sim.State.Clock.SimTime;
            Ok(sim, new NameTown(t, "Ravi", "Kesarpur"));
            Ok(sim, new Rename(t, false, "Mohan"));
            sim.AdvanceTo(t + 86_400);
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Names26Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
            var pin = new Pinned { Schema = 26, Hash = "0x" + sim.State.ComputeHash().ToString("X16"), Facts = Facts(sim.State) };
            File.WriteAllText(Path.ChangeExtension(Names26Fixture, ".json"), JsonSerializer.Serialize(pin, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        }

        // AC-5: schema 26's names load in every later build and round-trip to the same hash.
        [Test]
        public void Schema26_Names()
        {
            if (Environment.GetEnvironmentVariable("FTC_UPDATE_SCHEMA26") == "1") WriteNames26Fixture();
            Assert.That(File.Exists(Names26Fixture), Is.True, "run once with FTC_UPDATE_SCHEMA26=1");
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Names26Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.Header.Schema, Is.EqualTo(26));
            Farm.FounderState f = r.State.Farm.Founder;
            Assert.That((f.Name, f.TownName, f.RenameUsed, f.TownRenameUsed), Is.EqualTo(("Mohan", "Kesarpur", true, false)));
            Assert.That(r.State.Ledger.Balance(Account.NameChanges), Is.GreaterThan(0));
            Assert.That(r.State.Ledger.Reconcile(), Is.Null);
            Pinned pin = JsonSerializer.Deserialize<Pinned>(File.ReadAllText(Path.ChangeExtension(Names26Fixture, ".json")));
            Assert.That("0x" + r.State.ComputeHash().ToString("X16"), Is.EqualTo(pin.Hash));
            LoadResult again = SaveCodec.Read(SaveCodec.Write(r.State, config, Wall0), config, MinSchema);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(r.State.ComputeHash()), "round-trips");
        }

        // AC-5: an older save loads with no names (the card comes once at load) and hashes exactly as it was pinned.
        [Test]
        public void Schema25_LoadsUnnamed()
        {
            SimConfig config = SaveTests.Config();
            foreach (string file in Directory.GetFiles(Dir, "schema25*.ftc").Concat(Directory.GetFiles(Dir, "schema24*.ftc")))
            {
                LoadResult r = SaveCodec.Read(File.ReadAllBytes(file), config, MinSchema);
                Assert.That(r.Error, Is.EqualTo(SaveError.None), file + ": " + r.Detail);
                Assert.That((r.State.Farm.Founder.Name, r.State.Farm.Founder.TownName), Is.EqualTo(((string)null, (string)null)), file);
                string json = Path.ChangeExtension(file, ".json");
                if (File.Exists(json))
                    Assert.That("0x" + r.State.ComputeHash().ToString("X16"), Is.EqualTo(JsonSerializer.Deserialize<Pinned>(File.ReadAllText(json)).Hash), file + ": the old hash");
                Simulation sim = Simulation.FromState(config, r.State);
                Ok(sim, new NameTown(sim.State.Clock.SimTime, "Ravi", "Kesarpur"));
                Assert.That(sim.State.Farm.Founder.TownName, Is.EqualTo("Kesarpur"), file + ": named at its next load");
            }
        }
    }
}
