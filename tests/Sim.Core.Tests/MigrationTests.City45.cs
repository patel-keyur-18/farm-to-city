using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Saves;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        /// <summary>Written while schema 45 was current: a City with a textile mill on two acres and its cleaning plant, and a mall on the town's plot with a supermarket, a shop and names asking.</summary>
        private static string City45Fixture { get { return Path.Combine(Dir, "schema45-city.ftc"); } }

        private static void WriteCity45()
        {
            Simulation sim = MallKit.City(300);
            Business.Business mill = MillKit.Open(sim);
            Assert.That(sim.Execute(new BuildCleaningPlant(Uses.T(sim), mill.Id)).Reason, Is.EqualTo(RejectReason.None));
            Business.Business mall = MallKit.Open(sim);
            MallKit.Let(sim, mall, "supermarket");
            MallKit.Let(sim, mall, "clothes");
            sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
            MallKit.Close(sim);
            File.WriteAllBytes(City45Fixture, SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0));
        }

        // Spec 050 AC-11 and spec 051 AC-11: the mill, its second acre and its cleaning plant, the mall, its tenants, its names and its supermarket load as they were, and go on.
        [Test]
        public void City45()
        {
            SimConfig config = SolarKit.Town().Config;
            LoadResult r = SaveCodec.Read(File.ReadAllBytes(City45Fixture), config, MinSchema);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation sim = Simulation.FromState(config, r.State);
            Business.Business mill = sim.State.Businesses.Businesses.Single(b => b.Plant != null), mall = MallRules.Of(sim);
            Assert.That((mill.SecondTile >= 0, mill.Plant.CleaningPlant), Is.EqualTo((true, true)));
            Assert.That(new[] { mall.TileId, mall.SecondTile }, Is.EqualTo(MallRules.Plot(sim)));
            Assert.That(mall.Mall.Tenants.Select(t => (t.Trade, t.Open, t.Rent > 0)), Is.EqualTo(new[] { ("supermarket", true, true), ("clothes", true, true) }));
            Assert.That(mall.Mall.Asking, Is.Not.Empty);
            Assert.That(sim.State.Shops.InMall.Select(x => (x.Mall, x.Kind)), Is.EquivalentTo(new[] { (true, ShopKind.Grocery), (true, ShopKind.Veg) }));
            int reports = mall.Reports.Count;
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            Assert.That((mall.Reports.Count, mall.Mall.Tenants.Count), Is.EqualTo((System.Math.Min(reports + 1, BusinessBooks.KeptReports), 2)));
        }
    }
}
