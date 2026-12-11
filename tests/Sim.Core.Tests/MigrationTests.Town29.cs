using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Saves;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town29Fixture { get { return Path.Combine(Dir, "schema29-town.ftc"); } }

        /// <summary>
        /// Sprint 40 (spec 036 §3.1, US-301): a Township town on the 32 × 24 map, the Town ring closed. Written while schema 29 is current:
        /// <c>FTC_UPDATE_SCHEMA29=1</c>. Once schema 30 exists it is frozen.
        /// </summary>
        private static void WriteTown29Fixture()
        {
            Assert.That(SaveCodec.SchemaVersion, Is.EqualTo(29), "this fixture is the schema-29 one");
            Simulation sim = TownshipTests.Start(cohort: true);
            TreasuryTests.Era(sim, "village");
            TreasuryTests.Township(sim);
            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * Day);
            sim.DrainEvents();
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Town29Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
            var pin = new Pinned { Schema = 29, Hash = "0x" + sim.State.ComputeHash().ToString("X16"), Facts = Facts(sim.State) };
            File.WriteAllText(Path.ChangeExtension(Town29Fixture, ".json"), JsonSerializer.Serialize(pin, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        }

        // AC-1: the schema-29 Township town loads with all 768 tiles and the Town ring closed, keeps its hash, round-trips and carries on through two closes.
        [Test]
        public void Schema29_Town()
        {
            if (Environment.GetEnvironmentVariable("FTC_UPDATE_SCHEMA29") == "1") WriteTown29Fixture();
            Assert.That(File.Exists(Town29Fixture), Is.True, "run once with FTC_UPDATE_SCHEMA29=1");
            SimConfig config = SaveTests.Config();
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town29Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.Header.Schema, Is.EqualTo(29));
            Assert.That(r.State.Land.Tiles.Count, Is.EqualTo(768));
            Assert.That(r.State.Land.Parcels.Count, Is.EqualTo(config.Game.Map.Parcels.Count));
            Assert.That(r.State.Land.Parcels.Skip(99).Any(p => p.Owned), Is.False);
            Pinned pin = JsonSerializer.Deserialize<Pinned>(File.ReadAllText(Path.ChangeExtension(Town29Fixture, ".json")));
            Assert.That("0x" + r.State.ComputeHash().ToString("X16"), Is.EqualTo(pin.Hash));
            LoadResult again = SaveCodec.Read(SaveCodec.Write(r.State, config, Wall0), config, MinSchema);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(r.State.ComputeHash()), "round-trips");
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That(LandRules.LockedParcels(sim).Skip(99).All(x => x), Is.True, "the Town ring is closed");
            Assert.That(LandRules.Locked(sim, config.Game.Map.IndexOfParcel("rw1a")), Is.False, "the Township's ring is open");
            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * sim.Clock.SecondsPerSeason);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null, "the town carries on through two closes");
        }
    }
}
