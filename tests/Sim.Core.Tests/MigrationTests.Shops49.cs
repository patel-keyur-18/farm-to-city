using System.IO;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        /// <summary>Written while schema 49 was current: a tea stall and a vegetable stall on one acre, two helpers at the tea stall, one of them going (FTC_UPDATE_SAVES=1).</summary>
        private static string Shops49Fixture { get { return Path.Combine(Dir, "schema49-shops.ftc"); } }

        private static void WriteShops49()
        {
            Assert.That(SaveCodec.SchemaVersion, Is.EqualTo(49), "this fixture is the schema-49 one");
            Simulation sim = SmallShopTests.TwoWithHelpers();
            File.WriteAllBytes(Shops49Fixture, SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0));
        }

        [Test]
        public void Shops49()
        {
            SimConfig config = SmallShopTests.TwoWithHelpers().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(Shops49Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Business.Business tea = r.State.Businesses.Businesses.Find(b => b.Helpers != null);
            Assert.That((tea.Helpers.Count, tea.Helpers.Leaving, tea.Spot), Is.EqualTo((2, 1, 0)));
            Assert.That(r.State.Businesses.AllOn(tea.TileId).ConvertAll(b => b.Spot), Is.EqualTo(new[] { 0, 1 }));
        }

        // A town from before with a shop: its history would put out other goods under the new rule, so it is its own replay base, and it plays on.
        [Test]
        public void Older_Shops_Play_On()
        {
            Simulation sim = SmallShopTests.TwoWithHelpers(helpers: false);
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, schema: 48), sim.Config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That((r.State.CommandLog.Base != null, r.State.CommandLog.Entries.Count), Is.EqualTo((true, 0)));
            Simulation now = Simulation.FromState(sim.Config, r.State);
            now.AdvanceTo(now.State.Clock.SimTime + 2 * 86_400);
            Assert.That(now.State.Businesses.Businesses.TrueForAll(b => b.Status == BusinessStatus.Open), Is.True);
        }
    }
}
