using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        /// <summary>Written while schema 47 was current: a City with shares of three companies, one of them in trouble and one replaced, and a choice of two titles (FTC_UPDATE_SAVES=1).</summary>
        private static string City47Fixture { get { return Path.Combine(Dir, "schema47-city.ftc"); } }

        private static void WriteCity47()
        {
            Assert.That(SaveCodec.SchemaVersion, Is.EqualTo(47), "this fixture is the schema-47 one");
            Simulation sim = ShareKit.City();
            foreach (string id in new[] { "salt", "foods", "cement" }) Assert.That(sim.Execute(new BuyShares(Uses.T(sim), id, 500)).Accepted, Is.True);
            ShareKit.Of(sim, "computers").Name = 1;
            ShareKit.Close(sim);
            ShareKit.Trouble(sim, "cement");
            Assert.That(sim.Execute(new BuyShares(Uses.T(sim), "salt", 100)).Accepted, Is.True);
            TitleKit.Old(sim);
            TitleKit.Hold(sim, "green");
            TitleKit.State(sim).Choice.Add(new TitleEarned { Id = "green", Got = 85, Percent = 106 });
            TitleKit.State(sim).Choice.Add(new TitleEarned { Id = "weavers", Got = 306_000, Percent = 102 });
            ExportRules.Made(sim, MillKit.Good(sim, "cloth"), 1_200);
            sim.State.Township.Exit.HasSold("bakery", Uses.T(sim));
            ShareKit.To(sim, 1, 12);
            File.WriteAllBytes(City47Fixture, SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0));
        }

        // Spec 053 AC-11: what you hold, its trouble and the last days' prices load as they were, and go on.
        [Test]
        public void City47()
        {
            SimConfig config = SolarKit.Town().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(City47Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            CompanyState salt = ShareRules.Of(sim, "salt"), cement = ShareRules.Of(sim, "cement");
            Assert.That((salt.Shares, salt.Held, cement.Status, ShareRules.NameOf(sim, ShareRules.Of(sim, "computers"))), Is.EqualTo((600L, 500L, CompanyStatus.Trouble, "computers2")));
            Assert.That((salt.Past.Count > 2, salt.Paid + cement.Paid + ShareRules.Of(sim, "foods").Paid), Is.EqualTo((true, sim.State.Ledger.Balance(Account.SharesHeld))));
            Assert.That(ExitRules.WaitLeft(sim, "bakery"), Is.GreaterThan(0), "a bakery sold a day before: no other for a year");
            TitleState title = TitleKit.State(sim);
            Assert.That((title.Held, title.Choice.Count, title.Choice[1].Id, title.Choice[1].Got, title.Cloth, title.Closes > 0), Is.EqualTo(("green", 2, "weavers", 306_000L, 1_200L, true)));
            ShareKit.Close(sim);
            Assert.That((title.Held, title.Choice.Count), Is.EqualTo(("green", 0)), "not chosen: the one it held");
            Assert.That((salt.Held, sim.State.Finance.Shares.Season), Is.EqualTo((600L, sim.Period)), "this close made its rolls");
            CompanyState now = ShareRules.Of(sim, "cement");
            Assert.That((now.Status, now.Shares), Is.EqualTo((CompanyStatus.Gone, 0L)).Or.EqualTo((CompanyStatus.Trading, 500L)), "it failed and the shares with it, or it recovered and they are there");
        }

        // A City saved before the market opens one within the hour, at 100 coins a share.
        [Test]
        public void City46OpensTheMarket()
        {
            SimConfig config = SolarKit.Town().Config;
            Simulation sim = Simulation.FromState(config, SaveCodec.Read(File.ReadAllBytes(City46Fixture), config, MinSchema).State);
            Assert.That((sim.State.Finance.Shares, ShareRules.On(sim)), Is.EqualTo(((SharesState)null, true)));
            sim.AdvanceTo(Uses.T(sim) + 3600);
            Assert.That(sim.State.Finance.Shares.Companies.Count, Is.EqualTo(6));
            Assert.That(sim.State.Finance.Shares.Season, Is.EqualTo(sim.Period), "no company is in trouble before its first close");
        }
    }
}
