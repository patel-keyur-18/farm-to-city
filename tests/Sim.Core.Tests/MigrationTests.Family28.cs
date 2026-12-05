using System;
using System.IO;
using System.Text.Json;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.People;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Family28Fixture { get { return Path.Combine(Dir, "schema28-family.ftc"); } }

        /// <summary>Sprint 37 (spec 035, US-292): a married founder, his wife on the fields. Written while schema 28 is current: <c>FTC_UPDATE_SCHEMA28=1</c>.</summary>
        private static void WriteFamily28Fixture()
        {
            Assert.That(SaveCodec.SchemaVersion, Is.EqualTo(28), "this fixture is the schema-28 one");
            Simulation sim = Start();
            long t = sim.State.Clock.SimTime;
            Ok(sim, new NameTown(t, "Ravi", "Kesarpur"));
            EquipmentTests.Era(sim, "hamlet");
            Ok(sim, new Marry(t, "Sita"));
            sim.AdvanceTo(t + 3600L);
            Directory.CreateDirectory(Dir);
            File.WriteAllBytes(Family28Fixture, SaveCodec.Write(sim.State, SaveTests.Config(), Wall0, 0, 0));
            var pin = new Pinned { Schema = 28, Hash = "0x" + sim.State.ComputeHash().ToString("X16"), Facts = Facts(sim.State) };
            File.WriteAllText(Path.ChangeExtension(Family28Fixture, ".json"), JsonSerializer.Serialize(pin, new JsonSerializerOptions { WriteIndented = true }) + "\n");
        }

        // AC-11: a schema 27 town loads unmarried with the match due from its first season; schema 28's wife and household load, round-trip
        // and keep their hash.
        [Test]
        public void Schema28_Family()
        {
            if (Environment.GetEnvironmentVariable("FTC_UPDATE_SCHEMA28") == "1") WriteFamily28Fixture();
            SimConfig config = SaveTests.Config();

            LoadResult old = SaveCodec.Read(File.ReadAllBytes(Home27Fixture), config, MinSchema);
            Assert.That(old.Error, Is.EqualTo(SaveError.None), old.Detail);
            Assert.That((old.State.Citizens.Family, old.State.Farm.Founder.WifeId, old.State.Farm.Founder.MatchAgainSeason), Is.EqualTo(((Household)null, 0L, 0L)),
                "an older town: unmarried, the match due at once");
            Assert.That(FamilyRules.MatchDue(Simulation.FromState(config, old.State)), Is.True, "a Village town gets Dadi's page and the card once");

            Assert.That(File.Exists(Family28Fixture), Is.True, "run once with FTC_UPDATE_SCHEMA28=1");
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Family28Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.Header.Schema, Is.EqualTo(28));
            Simulation sim = Simulation.FromState(config, r.State);
            Citizen wife = FamilyRules.Wife(sim);
            Assert.That((wife.GivenName, wife.Ageless, wife.FamilyWork), Is.EqualTo(("Sita", true, FamilyWork.Fields)));
            Assert.That(r.State.Citizens.Family.Members, Is.EqualTo(new[] { wife.Id }));
            Assert.That(r.State.Citizens.InFamily(wife), Is.True);
            Assert.That(r.State.Ledger.Reconcile(), Is.Null);
            Pinned pin = JsonSerializer.Deserialize<Pinned>(File.ReadAllText(Path.ChangeExtension(Family28Fixture, ".json")));
            Assert.That("0x" + r.State.ComputeHash().ToString("X16"), Is.EqualTo(pin.Hash));
            LoadResult again = SaveCodec.Read(SaveCodec.Write(r.State, config, Wall0), config, MinSchema);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(r.State.ComputeHash()), "round-trips");
        }
    }
}
