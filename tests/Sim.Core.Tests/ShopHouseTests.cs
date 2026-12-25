using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-324 (spec 037 §3.5, ADR 0289): the shop below and two flats above, on an acre that fronts a road.</summary>
    public class ShopHouseTests
    {
        internal static Simulation Town()
        {
            Simulation sim = UpgradeTests.Township();
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 20_000_000 * Coin), new Posting(Account.OpeningEquity, -20_000_000 * Coin));
            return sim;
        }

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        /// <summary>A farm acre of yours, fronting a road or not, with no business or house on it.</summary>
        private static int Acre(Simulation sim, bool front)
        {
            foreach (Tile t in sim.State.Land.Tiles)
                if (t.Terrain == Terrain.Farm && ShopHouseRules.RoadFront(sim, t.Id) == front && sim.State.Farm.CropOn(t.Id) == null && BusinessRules.On(sim, t.Id) == null
                    && HouseRules.HousesOn(sim, t.Id) == 0)
                {
                    sim.State.Land.Parcels[t.ParcelId].Owned = true;
                    sim.State.Land.Parcels[t.ParcelId].Zone = (int)Zone.Residential;
                    sim.State.Township.LandValues[t.Id] = Fixed.Parse("1.20");
                    return t.Id;
                }
            Assert.Fail("no such acre");
            return -1;
        }

        internal static Building ShopHouse(Simulation sim)
        {
            Building b = UpgradeTests.House(sim, Acre(sim, true));
            b.Pucca = true;
            b.Layout = HouseLayout.ShopHouse;
            return b;
        }

        internal static Business.Business Stall(Simulation sim, long house = 0, int pitch = -1)
        {
            Ok(sim, new FoundBusiness(Now(sim), "veg_stall", 0, 100_000_00, false, null, pitch, house: house));
            return sim.State.Businesses.Businesses.Last();
        }

        // AC-9: only an acre that fronts a road takes a shop-house.
        [Test]
        public void RoadFront()
        {
            Simulation sim = Town();
            Building away = UpgradeTests.House(sim, Acre(sim, false)), beside = UpgradeTests.House(sim, Acre(sim, true));
            away.Pucca = beside.Pucca = true;
            Assert.That(sim.Execute(new SetHouseLayout(Now(sim), away.Id, HouseLayout.ShopHouse)).Reason, Is.EqualTo(RejectReason.NotRoadFront));
            Assert.That(sim.Execute(new SetHouseLayout(Now(sim), beside.Id, HouseLayout.ShopHouse)).Accepted, Is.True);
            int off = Acre(sim, false);
            Assert.That(sim.Execute(new BuildFamilyHouse(Now(sim), off, null, pucca: true, layout: HouseLayout.ShopHouse)).Reason, Is.EqualTo(RejectReason.NotRoadFront));
        }

        // AC-9: your stall there pays no pitch rent, fits out for a third of the building, and draws 0.10 more for the road front.
        [Test]
        public void YourShop()
        {
            Simulation sim = Town();
            Building h = ShopHouse(sim);
            Business.Business b = Stall(sim, h.Id);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            Assert.That((b.House, b.Pitch, b.TileId), Is.EqualTo((h.Id, -1, h.TileId)));
            Assert.That(b.Ledger.Balance(Account.Buildings), Is.EqualTo(Money.MulRate(MarketRules.Indexed(sim, t.BuildingValue), sim.Config.Game.Town.Homes.ShopFitOutShare)));
            Assert.That(b.Ledger.Balance(Account.Rent), Is.Zero, "your own premises");
            Assert.That(ShopRules.Attract(sim, b, ShopGroup.Town).Front, Is.EqualTo(Fixed.Parse("0.10")));
            Assert.That(sim.Execute(new FoundBusiness(Now(sim), "tea_stall", 0, 100_000_00, false, null, -1, house: h.Id)).Reason, Is.EqualTo(RejectReason.NoRoom), "one shop a house");
            Assert.That(sim.Execute(new SetHouseLayout(Now(sim), h.Id, HouseLayout.Flats)).Reason, Is.EqualTo(RejectReason.ShopThere));
        }

        // AC-10: a let shop pays 8,250 × place × prices a season, adds 2 town jobs, and never trades in what you do.
        [Test]
        public void Let()
        {
            Simulation sim = Town();
            Building h = ShopHouse(sim);
            int jobs = JobsInTownRules.Count(sim).Jobs;
            Ok(sim, new LetShop(Now(sim), h.Id));
            for (int i = 0; i < 12 && !ShopHouseRules.IsLet(h); i++) sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(ShopHouseRules.IsLet(h), Is.True, "a tenant comes within a few closes");
            Assert.That(h.ShopRent, Is.EqualTo(ShopHouseRules.MarketRent(sim, h.TileId)));
            string trade = sim.Config.Game.Town.Homes.ShopTrades[h.ShopTrade];
            Assert.That(sim.Config.Game.Businesses.IndexOfType(trade), Is.LessThan(0), "never one of your kinds");
            Assert.That(JobsInTownRules.Count(sim).Jobs, Is.EqualTo(jobs + 2));
            long received = sim.State.Ledger.Balance(Account.RentReceived);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(received - sim.State.Ledger.Balance(Account.RentReceived), Is.GreaterThanOrEqualTo(h.ShopRent), "the season's rent came in");
        }

        // Spec 037 §3.6: a let shop's lease is renewed only in its last season, at the rent kept or the market's.
        [Test]
        public void Renew()
        {
            Simulation sim = Town();
            Building h = ShopHouse(sim);
            Ok(sim, new LetShop(Now(sim), h.Id));
            for (int i = 0; i < 12 && !ShopHouseRules.IsLet(h); i++) sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(sim.Execute(new RenewShopLease(Now(sim), h.Id, LeaseChoice.Keep)).Reason, Is.EqualTo(RejectReason.LeaseNotDue));
            for (int i = 0; i < 12 && !ShopHouseRules.InLastSeason(sim, h); i++) sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            long rent = h.ShopRent, cash = sim.State.Ledger.Cash, worth = Reporting.NetWorth(sim).Total;
            Ok(sim, new RenewShopLease(Now(sim), h.Id, LeaseChoice.Keep));
            Assert.That(sim.State.Ledger.Cash, Is.EqualTo(cash), "renewing moves no money");
            Assert.That(Reporting.NetWorth(sim).Total, Is.EqualTo(worth));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + Hour);
            Assert.That(h.ShopRent, Is.LessThanOrEqualTo(rent), "kept, or lower if the market fell");
        }

        // ADR 0289: three bills of a third each, the shop's too.
        [Test]
        public void ThreeTaxBills()
        {
            Simulation sim = Town();
            Building h = ShopHouse(sim);
            Fixed rate = Fixed.Parse("0.016");
            long third = Money.MulRate(MarketRules.Indexed(sim, sim.Config.Game.Town.Homes.PuccaValue / 3), LandValueRules.Of(sim, h.TileId));
            Assert.That(TaxRules.HouseTax(sim, h, rate), Is.EqualTo(3 * (Money.MulRate(third, rate) / 4)));
        }

        // ADR 0289: moving a shop keeps it the same business: its stars, record and stock go with it.
        [Test]
        public void MoveKeepsTheBusiness()
        {
            Simulation sim = Town();
            Building h = ShopHouse(sim);
            Business.Business b = Stall(sim, pitch: 0);
            sim.AdvanceTo(b.ReadyAt + Hour);
            b.Stars = Fixed.Parse("4.1");
            b.ProfitableSeasons = 3;
            long id = b.Id;
            Ok(sim, new MoveShop(Now(sim), b.Id, h.Id));
            Assert.That((b.Id, b.House, b.Pitch, b.TileId), Is.EqualTo((id, h.Id, -1, h.TileId)));
            Assert.That((b.Stars, b.ProfitableSeasons), Is.EqualTo((Fixed.Parse("4.1"), 3)));
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Building), "shut while it is fitted out");
            Assert.That(b.Ledger.Reconcile(), Is.Null);
            Assert.That(LandUseRules.BeforePlan(sim, b), Is.False, "a shop-house's shop is at home on residential land");
            sim.AdvanceTo(b.ReadyAt + Hour);
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Open));
            Ok(sim, new MoveShop(Now(sim), b.Id, 0, 1));
            Assert.That((b.House, b.Pitch), Is.EqualTo((0L, 1)));
        }
    }
}
