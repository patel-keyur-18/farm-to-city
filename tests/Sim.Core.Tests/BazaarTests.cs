using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.People;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-329, spec 043 §3.8, ADR 0302: the tailor and the carpenter.</summary>
    public class BazaarTests
    {
        private static int Cloth(Simulation sim) { return sim.Config.Game.Market.IndexOf("cloth"); }

        /// <summary>A shop with four days' trading behind it, and what it sold.</summary>
        private static Business.Business Traded(Simulation sim, string type, out long customers, out long served)
        {
            Business.Business b = ShopTests.Shop(sim, type);
            sim.DrainEvents();
            sim.AdvanceTo(sim.State.Clock.SimTime + 4 * Day);
            var sales = sim.DrainEvents().OfType<ShopSales>().Where(e => e.BusinessId == b.Id).ToList();
            customers = sales.Sum(e => (long)e.Customers);
            served = sales.Sum(e => (long)e.Served);
            return b;
        }

        /// <summary>A family with working adults in a Village that has its carpenter.</summary>
        private static Household Family(Simulation sim)
        {
            Household x = HiringTests.Townsfolk(sim);
            ShopTests.Shop(sim, "carpenter");
            HouseholdRules.SetBudget(sim, x);
            Assert.That(x.Income, Is.GreaterThan(0));
            return x;
        }

        [Test]
        public void Tailor()
        {
            Simulation sim = Start();
            Business.Business b = Traded(sim, "tailor", out long customers, out long served);
            Assert.That(customers, Is.GreaterThan(5), "the town and the village come");
            Assert.That(served, Is.GreaterThan(0));
            Assert.That(b.Ledger.Entries.Any(e => e.DescriptionKey == "ledger.cloth"), Is.True, "cloth bought before it is sold");
            Assert.That(b.Stock[Cloth(sim)], Is.GreaterThanOrEqualTo(0));
            long price = Sim.Core.Finance.Money.Value(1, ShopRules.Price(sim, b, -1), 1);
            Assert.That(price, Is.InRange(300 * Coin, 600 * Coin), "stitching and 3 m of cloth");
            Assert.That(price, Is.GreaterThan(BazaarRules.PieceCost(sim, ShopKind.Tailor)));
            Assert.That(sim.State.Shops.Rivals.Any(r => r.Id == "village_tailor" && r.SeasonServed > 0), Is.True, "the village tailor sells too");
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void Carpenter()
        {
            Simulation sim = Start();
            Business.Business b = Traded(sim, "carpenter", out long customers, out long served);
            Assert.That(served, Is.GreaterThan(0));
            long cost = BazaarRules.PieceCost(sim, ShopKind.Carpenter);
            long timber = b.Ledger.Entries.Where(e => e.DescriptionKey == "ledger.timber").SelectMany(e => e.Postings).Where(p => p.Account == Account.CostOfGoodsSold).Sum(p => p.Amount);
            Assert.That(timber, Is.EqualTo(served * cost).Within(served * Coin), "timber for each piece made");
            Assert.That(b.Ledger.Balance(Account.BusinessStock), Is.EqualTo(0), "timber is paid as it is used");
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void HouseholdGoods_ComeOutOfWhatIsLeft()
        {
            Simulation sim = Start();
            Household x = Family(sim);
            long with = BazaarRules.GoodsBudget(sim, x.Income);
            Assert.That(with, Is.EqualTo(x.Income * 3 / 100).Within(Coin));
            Assert.That(BazaarRules.GoodsBudget(Start(), x.Income), Is.EqualTo(0), "no carpenter before the Village");
        }

        [Test]
        public void NewFamily_OrdersOnceItHasSaved()
        {
            Simulation sim = Start();
            Household x = Family(sim);
            x.WantsFurniture = true;
            x.Savings = 0;
            BazaarRules.Orders(sim);
            Assert.That((x.WantsFurniture, sim.State.Shops.MoveInPieces), Is.EqualTo((true, 0L)), "nothing saved yet: it waits");
            x.Savings = 1_00_000 * Coin;
            BazaarRules.Orders(sim);
            long pieces = sim.State.Shops.MoveInPieces;
            Assert.That(x.WantsFurniture, Is.False);
            Assert.That(pieces, Is.GreaterThanOrEqualTo(1));
            Assert.That(1_00_000 * Coin - x.Savings, Is.EqualTo(pieces * Sim.Core.Finance.Money.Value(1, BazaarRules.Reference(sim, ShopKind.Carpenter), 1)));
            BazaarRules.Orders(sim);
            Assert.That(sim.State.Shops.MoveInPieces, Is.EqualTo(pieces), "once only");

            LoadResult read = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, 0, 0, 0), sim.Config, 3);
            Assert.That(read.State.Shops.MoveInPieces, Is.EqualTo(pieces));
        }

        [Test]
        public void NoQuality_AndAShopHouseIsFine()
        {
            Simulation sim = Start();
            Business.Business b = ShopTests.Shop(sim, "tailor");
            Assert.That(sim.Execute(new SetShop(sim.State.Clock.SimTime, b.Id, b.PriceFactor, 2)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "one quality");
        }
    }
}
