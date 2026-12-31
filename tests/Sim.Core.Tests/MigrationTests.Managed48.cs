using System.IO;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.People;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        /// <summary>Written while schema 48 was current: a bakery whose manager has reported one season, its day at the start and the end kept (FTC_UPDATE_SAVES=1).</summary>
        private static string Managed48Fixture { get { return Path.Combine(Dir, "schema48-managed.ftc"); } }

        private static void WriteManaged48()
        {
            Assert.That(SaveCodec.SchemaVersion, Is.EqualTo(48), "this fixture is the schema-48 one");
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "bakery");
            Ok(sim, new SetMix(sim.State.Clock.SimTime, b.Id, "pav", 1000));
            ManagerTests.Manage(sim, b);
            sim.AdvanceTo(BusinessTests.NextClose(sim) + 3600);
            File.WriteAllBytes(Managed48Fixture, SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0));
            Simulation posts = WatchPostTests.WithSecond();
            File.WriteAllBytes(Posts48Fixture, SaveCodec.Write(posts.State.Clone(), posts.Config, Wall0, maxLogEntries: 0));
            Simulation police = TrafficPoliceTests.Jam();
            Ok(police, new PostTrafficPolice(police.State.Clock.SimTime, 1));
            police.AdvanceTo(Town.TrafficPoliceRules.Starts(police));
            File.WriteAllBytes(Police48Fixture, SaveCodec.Write(police.State.Clone(), police.Config, Wall0, maxLogEntries: 0));
        }

        /// <summary>Written with it: a Township with two watchman's posts, each with its watchman (ADR 0380).</summary>
        private static string Posts48Fixture { get { return Path.Combine(Dir, "schema48-posts.ftc"); } }

        [Test]
        public void Posts48()
        {
            SimConfig config = WatchPostTests.WithSecond().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Posts48Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That((Town.WatchPostRules.Built(sim), Town.WatchPostRules.Staffed(sim)), Is.EqualTo((2, 2)));
            Assert.That(sim.State.Township.Posts[0].Post.StaffName.Family, Is.Not.Zero);
        }

        /// <summary>Written with it: a City with traffic police at work on the village lane (ADR 0381).</summary>
        private static string Police48Fixture { get { return Path.Combine(Dir, "schema48-police.ftc"); } }

        [Test]
        public void Police48()
        {
            SimConfig config = TrafficPoliceTests.Jam().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Police48Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Assert.That((Town.TrafficPoliceRules.Working(sim, 1), Town.TrafficPoliceRules.Worked(sim, 1), Town.TrafficRules.JammedFrom(sim, 1)), Is.EqualTo((true, 1, 75)));
        }

        // ADR 0378: the report still knows what the manager found and what he left.
        [Test]
        public void Managed48()
        {
            SimConfig config = ManagerTests.Township().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Managed48Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            int pav = config.Game.Market.IndexOf("pav");
            ManagerRecord m = r.State.People.Workers.Find(w => w.Mgr != null).Mgr;
            Assert.That((m.ReportWas.Goods[pav], m.ReportDay.Goods[pav] > 1000, m.Began != null), Is.EqualTo((1000L, true, true)));
        }

        // A town from before keeps its manager; its history can't replay under the new rule, so it is its own replay base.
        [Test]
        public void Older_Managers_Set_The_Whole_Day()
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "bakery");
            Ok(sim, new SetMix(sim.State.Clock.SimTime, b.Id, "pav", 1000));
            ManagerTests.Manage(sim, b);
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, schema: 47), sim.Config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That((r.State.CommandLog.Base != null, r.State.CommandLog.Entries.Count), Is.EqualTo((true, 0)));
            Simulation now = Simulation.FromState(sim.Config, r.State);
            InvoiceTests.ToHour(now, 7, 1);
            Assert.That(now.State.Businesses.Find(b.Id).Mix[sim.Config.Game.Market.IndexOf("pav")], Is.GreaterThan(1000));
        }
    }
}
