using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>The hardware store on a commercial acre of a Town, run by a hired shopkeeper (spec 038 §3.6, ADR 0276).</summary>
    internal static class HardwareKit
    {
        internal static int FreeTile(Simulation sim, Zone zone)
        {
            foreach (Tile t in sim.State.Land.Tiles)
            {
                if (!sim.State.Land.Parcels[t.ParcelId].Owned || t.Terrain != Terrain.Farm || sim.State.Farm.CropOn(t.Id) != null) continue;
                Uses.Zoned(sim, t.Id, zone);
                if (BusinessRules.Place(sim, t.Id) == RejectReason.None) return t.Id;
            }
            Assert.Fail("no free tile");
            return -1;
        }

        internal static Business.Business Open(Simulation sim, bool staffed = true)
        {
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "hardware_store", FreeTile(sim, Zone.Commercial), 500_000 * Coin, false));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (staffed) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        internal static long Value(Simulation sim, long[] qty)
        {
            ConstructionDef d = ConstructionRules.Def(sim);
            long v = 0;
            for (int g = 0; g < ConstructionRules.Goods; g++) v += ConstructionRules.Value(d, g, qty[g]);
            return MarketRules.Indexed(sim, v);
        }
    }

    public class HardwareTests
    {
        private static BuildProject Builders(Simulation sim, int units)
        {
            int tile = HardwareKit.FreeTile(sim, Zone.Residential);
            return ConstructionRules.Start(sim, "family_house", BuildProject.Builders, tile, units, sim.State.Land.Tiles[tile].ParcelId,
                ConstructionRules.Quote(sim, "family_house", BuildProject.Builders, units), 0, 0);
        }

        private static long Sales(Business.Business b) { return -b.Ledger.Balance(Account.Sales); }
        private static long Cost(Business.Business b) { return b.Ledger.Balance(Account.CostOfGoodsSold); }

        // AC-13, G18: your build takes what the store has left today at its cost, at the start; the rest waits on the trader.
        [Test]
        public void YourBuildTakesTheStoreAtCostAtTheStart()
        {
            Simulation sim = Uses.Town();
            long dearer = ConstructionRules.Quote(sim, "pucca_upgrade", BuildProject.Yours, 1).Materials;
            HardwareKit.Open(sim);
            BuildQuote q = ConstructionRules.Quote(sim, "pucca_upgrade", BuildProject.Yours, 1);
            Assert.That(q.Store, Is.EqualTo(new long[] { 4000, 40, 16, 200_000 }), "4,000 bricks, 40 bags, all the timber and steel");
            long saved = dearer - q.Materials;
            Assert.That(saved, Is.EqualTo(HardwareKit.Value(sim, q.Store) - Money.MulRate(HardwareKit.Value(sim, q.Store), Fixed.FromRatio(87, 100))).Within(2 * Coin), "13% on the store's share");
        }

        [Test]
        public void YourBuildPaysTheStoreAndGetsItsGoodsAtOnce()
        {
            Simulation sim = Uses.Town();
            Business.Business b = HardwareKit.Open(sim);
            BuildQuote q = ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1);
            int tile = HardwareKit.FreeTile(sim, Zone.Residential);
            Ok(sim, new BuildFamilyHouse(sim.State.Clock.SimTime, tile));
            BuildProject p = ConstructionRules.OnTile(sim, tile);
            Assert.That(p.Bricks, Is.EqualTo(2400), "all from the store, so the build starts today");
            Assert.That(p.Working, Is.True);
            Assert.That(Sales(b), Is.EqualTo(q.StoreCost), "sold to you at its cost");
            Assert.That(Cost(b), Is.EqualTo(q.StoreCost));
            Assert.That(HardwareRules.Left(sim, 0), Is.EqualTo(1600));
            Assert.That(ConstructionRules.Left(sim, 0), Is.EqualTo(2000), "the trader's day untouched");
        }

        // G19: spec 017's rule with price counting four times as much; the trader is 3 stars at market price, the store starts at 2.5.
        [TestCase(95, 130, 236)]
        [TestCase(100, 100, 206)]
        [TestCase(105, 70, 176)]
        [TestCase(110, 40, 146)]
        public void Share(int price, int store, int both)
        {
            Simulation sim = Uses.Town();
            Business.Business b = HardwareKit.Open(sim);
            Ok(sim, new SetShop(sim.State.Clock.SimTime, b.Id, Fixed.FromRatio(price, 100)));
            Assert.That(HardwareRules.Share(sim, b).MulRatio(10000, 1).RoundToLong(), Is.EqualTo(Fixed.FromRatio(store, both).MulRatio(10000, 1).RoundToLong()).Within(2));
        }

        [Test]
        public void PriceLevelsAreTheStoresOwn()
        {
            Simulation sim = Uses.Town();
            Business.Business b = HardwareKit.Open(sim);
            Assert.That(sim.Execute(new SetShop(sim.State.Clock.SimTime, b.Id, Fixed.FromRatio(12, 10))).Accepted, Is.False, "20% dearer is a shop's level, not the store's");
        }

        // AC-13: builders take the store's share of a draw, the rest from the trader; the money lands in the store's books.
        [Test]
        public void BuildersTakeTheStoresShare()
        {
            Simulation sim = Uses.Town();
            Business.Business b = HardwareKit.Open(sim);
            BuildProject p = Builders(sim, 1);
            long storeBricks = 2400 * 100 / 206; // the share at market price and 2.5 stars
            Assert.That(p.Bricks, Is.EqualTo(2400));
            Assert.That(4000 - HardwareRules.Left(sim, 0), Is.EqualTo(storeBricks).Within(1));
            Assert.That(2000 - ConstructionRules.Left(sim, 0), Is.EqualTo(2400 - storeBricks).Within(1));
            Assert.That(Sales(b), Is.GreaterThan(0));
            Assert.That(Cost(b), Is.EqualTo(Money.MulRate(Sales(b), Fixed.FromRatio(87, 100))).Within(10), "the district is paid 0.87 of market");
        }

        // AC-13: what the store holds is added to the trader's day, so a big build gets more in a day.
        [Test]
        public void TheStoreAddsToTheDay()
        {
            Simulation sim = Uses.Town();
            HardwareKit.Open(sim);
            Assert.That(Builders(sim, 4).Bricks, Is.EqualTo(6000), "2,000 from the trader and 4,000 from the store");
        }

        // ADR 0226 §13: the council never buys from your store.
        [Test]
        public void TheCouncilBuysFromTheTraderOnly()
        {
            Simulation sim = Uses.Town();
            Business.Business b = HardwareKit.Open(sim);
            int tile = HardwareKit.FreeTile(sim, Zone.Residential);
            ConstructionRules.Start(sim, "playground", BuildProject.Town, tile, 1, -1, ConstructionRules.Quote(sim, "playground", BuildProject.Town, 1), 0, 0);
            Assert.That(HardwareRules.Left(sim, 0), Is.EqualTo(4000));
            Assert.That(Sales(b), Is.Zero);
        }

        // G20: the villages buy 40,000 a game day at market price and 2.5 stars, settled when the store shuts.
        [Test]
        public void VillagesBuyAtTheClose()
        {
            Simulation sim = Uses.Town();
            Business.Business b = HardwareKit.Open(sim);
            long day = sim.State.Clock.SimTime / 86400 + 1;
            sim.AdvanceTo(day * 86400 + (b.CloseHour - 1) * 3600);
            long before = Sales(b);
            long village = MarketRules.Indexed(sim, 40_000 * Coin);
            sim.AdvanceTo(day * 86400 + b.CloseHour * 3600 + 60);
            Assert.That(Sales(b) - before, Is.EqualTo(village).Within(village / 33), "its stars have crept up since it opened");
            Assert.That(Cost(b), Is.EqualTo(Money.MulRate(Sales(b), Fixed.FromRatio(87, 100))).Within(10));
        }

        // G21: the kiln's leftover bricks (after the trader's morning) go to the store at 0.87, first.
        [Test]
        public void KilnLeftoversGoFirst()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "brick_kiln", Uses.Tile(sim, "est1"), 1_000_000 * Coin, false));
            Business.Business kiln = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, kiln);
            Business.Business b = HardwareKit.Open(sim);
            sim.AdvanceTo(System.Math.Max(kiln.ReadyAt, b.ReadyAt) + 3600);
            kiln.Yard = 9000;
            kiln.YardCost = 9000 * 300;
            long day = sim.State.Clock.SimTime / 86400 + 1;
            sim.AdvanceTo(day * 86400 + 6 * 3600 + 60); // 6:00: the trader takes 5,000, the rest is left over
            long left = b.Hardware.KilnLeft, yard = kiln.Yard, kilnSales = Sales(kiln);
            Assert.That(left, Is.EqualTo(yard));
            Assert.That(left, Is.GreaterThan(0));
            Builders(sim, 1);
            long taken = 4000 - HardwareRules.Left(sim, 0);
            Assert.That(kiln.Yard, Is.EqualTo(yard - taken), "the store's bricks came out of the kiln's yard");
            Assert.That(Sales(kiln) - kilnSales, Is.EqualTo(Money.MulRate(MarketRules.Indexed(sim, ConstructionRules.Value(ConstructionRules.Def(sim), 0, taken)), Fixed.FromRatio(87, 100))).Within(2), "at the district's price");
        }

        // Sprint review: your build's kiln bricks left the yard twice (the store's leftover share first), so some came from nowhere.
        [Test]
        public void YourBuild_TakesEachKilnBrickOnce()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "brick_kiln", Uses.Tile(sim, "est1"), 1_000_000 * Coin, false));
            Business.Business kiln = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, kiln);
            Business.Business b = HardwareKit.Open(sim);
            sim.AdvanceTo(System.Math.Max(kiln.ReadyAt, b.ReadyAt) + 3600);
            kiln.Yard = 6000;
            kiln.YardCost = 6000 * 300;
            long day = sim.State.Clock.SimTime / 86400 + 1;
            sim.AdvanceTo(day * 86400 + 6 * 3600 + 60); // 6:00: the trader takes his, the rest is left over
            long yard = kiln.Yard, ours = kiln.KilnToBuilds, sales = Sales(kiln);
            BuildQuote q = ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1);
            Assert.That(q.Bricks, Is.GreaterThan(yard), "the build needs more than the yard");
            Ok(sim, new BuildFamilyHouse(sim.State.Clock.SimTime, HardwareKit.FreeTile(sim, Zone.Residential)));
            Assert.That(kiln.Yard, Is.Zero);
            Assert.That(kiln.KilnToBuilds - ours, Is.EqualTo(yard), "your build took the yard's bricks");
            Assert.That(Sales(kiln) - sales, Is.EqualTo(q.KilnCost), "and your kiln was paid for them once");
            Assert.That(b.Hardware.KilnLeft, Is.Zero);
        }

        [Test]
        public void OnlyOne()
        {
            Simulation sim = Uses.Town();
            HardwareKit.Open(sim);
            CommandResult r = sim.Execute(new FoundBusiness(sim.State.Clock.SimTime, "hardware_store", HardwareKit.FreeTile(sim, Zone.Commercial), 500_000 * Coin, false));
            Assert.That(r.Reason, Is.EqualTo(RejectReason.AlreadyHaveOne));
        }

        [Test]
        public void SavesAndLoads()
        {
            Simulation sim = Uses.Town();
            HardwareKit.Open(sim);
            Builders(sim, 4);
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
