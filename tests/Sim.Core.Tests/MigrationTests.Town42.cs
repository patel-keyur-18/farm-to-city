using System.IO;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        private static string Town42Fixture { get { return Path.Combine(Dir, "schema42-town.ftc"); } }

        /// <summary>US-344 (spec 047): a Town that has had its morning's reading. Written while schema 42 is current (<c>FTC_UPDATE_SAVES=1</c>).</summary>
        private static void WriteTown42Fixture()
        {
            Simulation sim = Uses.City(800);
            sim.AdvanceTo(sim.State.Clock.SimTime + 86400);
            sim.DrainEvents();
            File.WriteAllBytes(Town42Fixture, SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0));
        }

        // Spec 047 AC-6: the day's reading loads as it was, and the town carries on.
        [Test]
        public void Growth42()
        {
            if (Update) WriteCurrentFixtures();
            SimConfig config = PoliceTests.Start().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Town42Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            int people = GrowthRules.People(sim);
            Assert.That(people, Is.GreaterThan(800));
            Assert.That(GrowthRules.Factor(sim), Is.GreaterThan(Maths.Fixed.One));
            ulong hash = sim.State.ComputeHash();
            Assert.That(SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, 0, 0), config, MinSchema).State.ComputeHash(), Is.EqualTo(hash), "round trip");
            sim.AdvanceTo(sim.State.Clock.SimTime + 86400);
            Assert.That(GrowthRules.People(sim), Is.InRange(people - 50, people + 100));
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        // A schema 41 town has no reading: it grows as the Township did until 6:00, then by its residents once it is a Town.
        [Test]
        public void Schema41_ReadsAtSix()
        {
            SimConfig config = PoliceTests.Start().Config;
            Simulation sim = Simulation.FromState(config, SaveCodec.Read(File.ReadAllBytes(Town41Fixture), config, MinSchema).State);
            Assert.That(GrowthRules.People(sim), Is.Zero);
            Assert.That(GrowthRules.Factor(sim), Is.EqualTo(Maths.Fixed.One));
            sim.AdvanceTo(sim.State.Clock.SimTime + 86400);
            Assert.That(GrowthRules.People(sim), GrowthRules.On(sim) ? Is.GreaterThan(0) : Is.Zero);
        }
    }
}
