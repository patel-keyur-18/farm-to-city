using NUnit.Framework;
using Sim.Core.Saves;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    public partial class MigrationTests
    {
        // Spec 038 AC-3: before schema 31 a kirana or a restaurant stocked what is now Paddy to sell or cook; it becomes Rice. Your store keeps its Paddy.
        [Test]
        public void Schema31_Mill()
        {
            Simulation sim = KiranaTests.Town(0, out Business.Business shop);
            int paddy = sim.Config.Game.Market.IndexOf("rice"), rice = sim.Config.Game.Market.IndexOf("rice_milled");
            shop.Stock[paddy] = 40_000;
            shop.StockCost[paddy] = 900_00;
            shop.Stock[rice] = shop.StockCost[rice] = 0;
            shop.PutOut[paddy] = 50_000;
            shop.PutOut[rice] = 0;
            sim.State.Market.Stock[paddy] = 12_000;
            SimConfig config = sim.Config;

            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, config, Wall0, schema: 30), config, MinSchema);

            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Business.Business loaded = r.State.Businesses.Find(shop.Id);
            Assert.That((loaded.Stock[paddy], loaded.Stock[rice], loaded.StockCost[rice], loaded.PutOut[paddy], loaded.PutOut[rice]),
                Is.EqualTo((0L, 40_000L, 900_00L, 0L, 50_000L)));
            Assert.That(r.State.Market.Stock[paddy], Is.EqualTo(12_000), "your store's harvest stays, now called Paddy");
        }
    }
}
