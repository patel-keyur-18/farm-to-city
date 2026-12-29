using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A City of a size, with the grid and the solar park, and a mall on two commercial acres of yours by a road.</summary>
    internal static class MallKit
    {
        public static Simulation City(int people = 1500, ulong seed = 42)
        {
            Simulation sim = MillKit.City(seed);
            BigTown.Fill(sim, people);
            sim.DrainEvents();
            return sim;
        }

        public static BusinessTypeDef Def(Simulation sim) { return BusinessRules.Defs(sim).Types.Single(t => t.IsMall); }

        public static MallTradeDef Trade(Simulation sim, string id) { MallDef d = Def(sim).Mall; return d.Trades[d.IndexOf(id)]; }

        /// <summary>The first free acre of yours whose plot is ready for a mall once it is commercial, with another beside it.</summary>
        public static int Site(Simulation sim)
        {
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Parcel p = sim.State.Land.Parcels[t.ParcelId];
                if (p.Protected || p.BuilderOwned || t.Terrain != Terrain.Farm || sim.Config.Game.Map.Parcels[p.Id].Tiles.Count < 2) continue;
                bool owned = p.Owned, plan = p.InPlan;
                int zone = p.Zone;
                p.Owned = true;
                Uses.Zoned(sim, t.Id, Zone.Commercial);
                if (BusinessRules.Place(sim, t.Id) == RejectReason.None && LandUseRules.CanFound(sim, Def(sim), t.Id) == RejectReason.None && BusinessRules.Beside(sim, t.Id, Def(sim)) >= 0) return t.Id;
                p.Owned = owned;
                p.InPlan = plan;
                p.Zone = zone;
            }
            Assert.Fail("no site for a mall");
            return -1;
        }

        public static CommandResult Found(Simulation sim, int tile, int size = 0) { return sim.Execute(new FoundBusiness(Uses.T(sim), "mall", tile, 2_000_000 * Coin, false, size: size)); }

        public static Business.Business Open(Simulation sim, int size = 0)
        {
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Tower;
            Assert.That(Found(sim, Site(sim), size).Reason, Is.EqualTo(RejectReason.None));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 3600);
            sim.DrainEvents();
            return b;
        }

        /// <summary>A name of a trade on the list, whoever asked.</summary>
        public static long Ask(Simulation sim, Business.Business b, string trade, int nth = 0)
        {
            var n = new MallName { Id = b.Mall.NextId++, Trade = trade, Name = Trade(sim, trade).Names[nth] };
            b.Mall.Asking.Add(n);
            return n.Id;
        }

        public static MallTenant Let(Simulation sim, Business.Business b, string trade, int nth = 0)
        {
            Ok(sim, new LetUnit(Uses.T(sim), b.Id, Ask(sim, b, trade, nth)));
            return b.Mall.Tenants.Last();
        }

        /// <summary>Lets the units to the tenants the plan reckons on, and waits until they are in.</summary>
        public static void Fill(Simulation sim, Business.Business b)
        {
            var seen = new Dictionary<string, int>();
            foreach (MallTradeDef t in MallRules.Best(sim, MallRules.Def(sim, b), MallRules.Units(sim, b)))
            {
                seen.TryGetValue(t.Id, out int n);
                seen[t.Id] = n + 1;
                Let(sim, b, t.Id, n);
            }
            sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
        }

        public static void Close(Simulation sim)
        {
            sim.State.Township.Events.Waiting.Clear();
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
        }
    }

    /// <summary>US-354 (spec 051 §3.1 to §3.4; AC-1 to AC-7, AC-10): the mall, its tenants, their rent and your own shops.</summary>
    public class MallTests
    {
        // AC-1
        [Test]
        public void Ready()
        {
            Simulation early = SolarKit.Town();
            Assert.That(MallKit.Found(early, 0).Reason, Is.EqualTo(RejectReason.EraLocked));
            Simulation sim = MallKit.City(0);
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Tower;
            int tile = MallKit.Site(sim), second = BusinessRules.Beside(sim, tile, MallKit.Def(sim));
            Parcel p = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            p.Zone = (int)Zone.Residential;
            Assert.That(MallKit.Found(sim, tile).Reason, Is.EqualTo(RejectReason.WrongUse));
            p.Zone = (int)Zone.Commercial;
            sim.State.Township.UtilitiesBuilt &= ~(1 << UtilityDef.Grid);
            Assert.That(MallKit.Found(sim, tile).Reason, Is.EqualTo(RejectReason.PlotNotReady));
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid;
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "mall", tile, 2_000_000 * Coin, true)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "nobody runs it");
            Assert.That(MallKit.Found(sim, tile, 1).Reason, Is.EqualTo(RejectReason.BuildFirst), "the second floor comes later");
            Assert.That(MallKit.Found(sim, tile).Reason, Is.EqualTo(RejectReason.None));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            Assert.That((b.TileId, b.SecondTile), Is.EqualTo((tile, second)));
            Assert.That(BusinessRules.Cost(sim, MallKit.Def(sim)), Is.EqualTo(Market.MarketRules.Indexed(sim, 1_000_000 * Coin)).Within(Coin));
            Assert.That(MallKit.Found(sim, second).Reason, Is.EqualTo(RejectReason.AlreadyHaveOne));
            Assert.That(b.ReadyAt - b.FoundedAt, Is.EqualTo(96 * 3600));
            Assert.That(BusinessRules.RunByYou(sim), Is.Empty, "never the one you run");
        }

        // AC-1: its second acre may be the plot next to it, and then neither plot changes use under it.
        [Test]
        public void TwoPlots()
        {
            Simulation sim = MallKit.City(0);
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Tower;
            LandState land = sim.State.Land;
            foreach (Tile t in land.Tiles)
            {
                Parcel p = land.Parcels[t.ParcelId];
                if (p.Protected || p.BuilderOwned || t.Terrain != Terrain.Farm) continue;
                foreach (int n in LandSystem.Neighbours(sim.Config.Game.Map, t.Id))
                {
                    Parcel q = land.Parcels[land.Tiles[n].ParcelId];
                    if (q == p || q.Protected || q.BuilderOwned || land.Tiles[n].Terrain != Terrain.Farm) continue;
                    if (p.Owned || q.Owned) continue;
                    p.Owned = q.Owned = true;
                    Uses.Zoned(sim, t.Id, Zone.Commercial);
                    if (LandUseRules.CanFound(sim, MallKit.Def(sim), t.Id) != RejectReason.None || BusinessRules.Place(sim, t.Id) != RejectReason.None || BusinessRules.Place(sim, n) != RejectReason.None || LandUseRules.UseOf(sim, q.Id) == Zone.Commercial) { p.Owned = q.Owned = false; p.Zone = (int)Zone.Agricultural; continue; }
                    foreach (int other in sim.Config.Game.Map.Parcels[p.Id].Tiles) if (other != t.Id) sim.State.Farm.Crops.Add(new Farm.Crop { TileId = other });
                    Assert.That(MallKit.Found(sim, t.Id).Reason, Is.EqualTo(RejectReason.NeedsTwoAcres), "the next plot is not commercial");
                    Uses.Zoned(sim, n, Zone.Commercial);
                    Assert.That(BusinessRules.Beside(sim, t.Id), Is.EqualTo(-1), "a mill keeps to one plot");
                    Assert.That(MallKit.Found(sim, t.Id).Reason, Is.EqualTo(RejectReason.None));
                    Assert.That(sim.State.Businesses.Businesses.Last().SecondTile, Is.EqualTo(n));
                    Assert.That(LandUseRules.StandsOfAnotherUse(sim, q.Id, Zone.Agricultural), Is.True);
                    return;
                }
            }
            Assert.Fail("no two plots side by side");
        }

        // AC-2
        [Test]
        public void Letting()
        {
            Simulation sim = MallKit.City();
            Business.Business b = MallKit.Open(sim);
            MallState s = b.Mall;
            Assert.That(s.Asking, Has.Count.EqualTo(8), "the day it opens");
            Assert.That(s.Asking.Select(n => n.Trade).Distinct().Count(), Is.EqualTo(8), "each trade once");
            Assert.That(s.Asking.Take(2).Select(n => n.Trade), Is.EquivalentTo(new[] { "supermarket", "food_court" }));
            long id = s.Asking[0].Id, t = Uses.T(sim);
            Ok(sim, new LetUnit(t, b.Id, id));
            MallTenant first = s.Tenants.Single();
            Assert.That((s.Asking.Count, first.Open, MallRules.Jobs(sim)), Is.EqualTo((7, false, 0)));
            Assert.That(sim.Execute(new LetUnit(t, b.Id, id)).Reason, Is.EqualTo(RejectReason.UnknownApplicant), "that name is gone");
            sim.AdvanceTo(t + 23 * 3600);
            Assert.That(first.Open, Is.False);
            sim.AdvanceTo(t + 25 * 3600);
            Assert.That((first.Open, first.LeaseTo), Is.EqualTo((true, sim.Period + 4)));
            Assert.That(sim.DrainEvents().OfType<TenantMovedIn>().Single().Name, Is.EqualTo(first.Name));
            Assert.That(MallRules.Jobs(sim), Is.EqualTo(3 * MallRules.LetUnits(sim, b)));
            Assert.That(JobsInTownRules.Count(sim).Shops, Is.GreaterThanOrEqualTo(MallRules.Jobs(sim)));

            // A supermarket needs four units on the ground floor.
            foreach (MallTenant x in s.Tenants.ToArray()) s.Tenants.Remove(x);
            for (int i = 0; i < 5; i++) { MallKit.Let(sim, b, "clothes", i); if (i < 4) MallKit.Let(sim, b, "phones", i); }
            Assert.That(sim.Execute(new LetUnit(Uses.T(sim), b.Id, MallKit.Ask(sim, b, "supermarket"))).Reason, Is.EqualTo(RejectReason.NoRoom), "three are left");
            Ok(sim, new LetUnit(Uses.T(sim), b.Id, MallKit.Ask(sim, b, "food_court")));

            // Names stay until the next close; then up to three, none who is here already.
            var before = s.Asking.Select(n => n.Id).ToList();
            sim.AdvanceTo(TreasuryTests.NextClose(sim) - 60);
            Assert.That(s.Asking.Select(n => n.Id), Is.EqualTo(before));
            MallKit.Close(sim);
            Assert.That(s.Asking, Has.Count.LessThanOrEqualTo(3));
            Assert.That(s.Asking.Select(n => n.Id).Intersect(before), Is.Empty);
            Assert.That(s.Asking.Select(n => n.Name).Intersect(s.Tenants.Select(x => x.Name)), Is.Empty);
        }

        // AC-3
        [Test]
        public void Sales()
        {
            Simulation sim = MallKit.City();
            MallDef d = MallKit.Def(sim).Mall;
            long money = MallRules.MoneyFor(sim, d, 0), all = sim.State.Citizens.Households.Sum(x => x.Clothing + x.Leisure);
            if (CohortRules.Joined(sim)) all += (CohortRules.BudgetOf(sim).Clothing + CohortRules.BudgetOf(sim).Leisure) * CohortRules.Households(sim);
            Assert.That(money, Is.GreaterThan(0).And.LessThan(all), "never money a family doesn't have");
            Assert.That(MallRules.MoneyFor(sim, d, 10) - money, Is.EqualTo(10 * Market.MarketRules.Indexed(sim, 100 * Coin)), "a hotel night");
            MallTradeDef clothes = MallKit.Trade(sim, "clothes"), super = MallKit.Trade(sim, "supermarket"), food = MallKit.Trade(sim, "food_court");
            List<long> two = MallRules.Sales(d, new List<MallTradeDef> { clothes, clothes, clothes, clothes, clothes }, money, false);
            Assert.That((double)two[0], Is.EqualTo(money * 1.4 / 12).Within(money * 1e-5));
            Assert.That(two.Skip(1).Select(x => (double)x / two[0]), Is.EqualTo(new[] { 0.7, 0.4, 0.2, 0.2 }).Within(1e-4), "the second sells less, and so on");
            Assert.That((double)MallRules.Sales(d, new List<MallTradeDef> { super, food, clothes }, money, false)[2], Is.EqualTo(two[0] * 1.48).Within(two[0] * 1e-4), "the crowd they bring");
            Assert.That((double)MallRules.Sales(d, new List<MallTradeDef> { clothes }, money, true)[0], Is.EqualTo(two[0] * 1.3).Within(two[0] * 1e-4), "a festival season");
            List<MallTradeDef> many = d.Trades.SelectMany(t => Enumerable.Repeat(t, 5)).Where(t => !t.Anchor).ToList();
            Assert.That(MallRules.Sales(d, many, money, false).Sum(), Is.LessThanOrEqualTo(money + many.Count), "more shops share the same money");
        }

        // AC-4
        [Test]
        public void Rent()
        {
            Simulation sim = MallKit.City();
            Business.Business b = MallKit.Open(sim);
            MallTenant super = MallKit.Let(sim, b, "supermarket"), shop = MallKit.Let(sim, b, "clothes");
            sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
            long expected = MallRules.Expected(sim, b, shop);
            Assert.That((double)shop.Minimum, Is.EqualTo(expected * 0.12 * 0.9).Within(expected * 0.001));
            MallKit.Close(sim); // the part season
            long income = -b.Ledger.Balance(Account.Sales);
            MallKit.Close(sim);
            MallDef d = MallRules.Def(sim, b);
            Assert.That(super.Rent, Is.EqualTo(Market.MarketRules.Indexed(sim, 16_000 * Coin)).Within(1000 * Coin), "fixed");
            Assert.That(shop.Sales, Is.GreaterThan(0));
            Assert.That(shop.Rent, Is.EqualTo(System.Math.Max(shop.Minimum, Money.MulRate(shop.Sales, d.RentShare))), "the more of the two");
            Assert.That(ManagerRules.Sales(b.Reports.Last()), Is.EqualTo(super.Rent + shop.Rent), "in its own books");
            Assert.That(income, Is.EqualTo(0), "each season starts again");
        }

        // AC-4: two seasons of a rent it can't carry, and it leaves when the lease ends, warned; a new lease is set on what it sells now.
        [Test]
        public void Trouble()
        {
            Simulation sim = MallKit.City();
            Business.Business b = MallKit.Open(sim);
            MallTenant bad = MallKit.Let(sim, b, "clothes"), good = MallKit.Let(sim, b, "phones"), gone = MallKit.Let(sim, b, "shoes");
            sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
            bad.Minimum *= 3;
            Assert.That(sim.Execute(new AnswerLease(Uses.T(sim), b.Id, gone.Id, false)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "not its last season yet");
            for (int i = 0; i < 4; i++) MallKit.Close(sim);
            Assert.That(sim.DrainEvents().OfType<LeaseEnding>().Count(), Is.EqualTo(3));
            Assert.That((MallRules.LastSeason(sim, bad), MallRules.Leaving(sim, b, bad), MallRules.Leaving(sim, b, good)), Is.EqualTo((true, true, false)));
            Assert.That(sim.Execute(new AnswerLease(Uses.T(sim), b.Id, bad.Id, true)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "it can't stay");
            Ok(sim, new AnswerLease(Uses.T(sim), b.Id, gone.Id, false));
            long minimum = good.Minimum, to = good.LeaseTo;
            MallKit.Close(sim);
            Assert.That(b.Mall.Tenants, Is.EqualTo(new[] { good }), "unanswered, it renews");
            Assert.That(good.LeaseTo, Is.EqualTo(to + 4));
            Assert.That(good.Minimum, Is.Not.EqualTo(minimum));
            Assert.That(sim.DrainEvents().OfType<TenantLeft>().Select(e => (e.TenantId, e.CouldNotPay)), Is.EquivalentTo(new[] { (bad.Id, true), (gone.Id, false) }));
        }

        // AC-5
        [Test]
        public void Rivals()
        {
            long Served(bool super, out Fixed told, out long taken)
            {
                Simulation sim = MallKit.City(600);
                Business.Business mall = MallKit.Open(sim);
                Business.Business shop = KiranaTests.Open(sim, pitch: ShopRules.FreePitch(sim));
                told = MallRules.Takes(sim, ShopKind.Grocery, true);
                MallKit.Let(sim, mall, super ? "supermarket" : "clothes");
                sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
                long day = Uses.T(sim) / 86400 * 86400 + 86400;
                sim.AdvanceTo(day);
                long before = shop.SeasonCustomers;
                Assert.That(sim.State.Shops.InMall.Count, Is.EqualTo(super ? 2 : 0), "the kirana's and the stall's customers");
                sim.AdvanceTo(day + 23 * 3600);
                taken = sim.State.Shops.InMall.Sum(r => r.CustomersToday);
                return shop.SeasonCustomers - before;
            }
            long with = Served(true, out Fixed told, out long taken), without = Served(false, out _, out _);
            double lost = 1 - (double)with / without, said = (double)told.Raw / (1L << Fixed.FractionBits);
            TestContext.WriteLine("told " + said + ", lost " + lost);
            Assert.That(taken, Is.GreaterThan(0));
            Assert.That(said, Is.InRange(0.10, 0.20), "about 15%");
            Assert.That(lost, Is.EqualTo(said).Within(said * 0.1), "what the offer said");
        }

        // AC-6
        [Test]
        public void SecondFloor()
        {
            Simulation sim = MallKit.City();
            Business.Business b = MallKit.Open(sim);
            MallKit.Fill(sim, b);
            Assert.That(MallRules.LetUnits(sim, b), Is.EqualTo(12), "full with two big tenants and six shops");
            long t = Uses.T(sim), cash = sim.State.Ledger.Cash;
            Ok(sim, new EnlargeBusiness(t, b.Id, 1));
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(Market.MarketRules.Indexed(sim, 600_000 * Coin)).Within(10 * Coin));
            sim.AdvanceTo(t + 71 * 3600);
            Assert.That(MallRules.Units(sim, b), Is.EqualTo(12));
            Assert.That(b.Mall.Tenants.All(x => x.Open), Is.True, "the ground floor stays open");
            sim.AdvanceTo(t + 73 * 3600);
            Assert.That((MallRules.Units(sim, b), MallRules.FreeOn(sim, b, true), MallRules.FreeOn(sim, b, false)), Is.EqualTo((20, 8, 0)));
            MallDef d = MallRules.Def(sim, b);
            int small = MallRules.Best(sim, d, 20).Sum(x => x.Units);
            Simulation big = MallKit.City(2300);
            int full = MallRules.Best(big, d, 20).Sum(x => x.Units);
            TestContext.WriteLine("1,500 people fill " + small + ", 2,300 " + full + "; money " + MallRules.MoneyAhead(sim, d) / Coin + " and " + MallRules.MoneyAhead(big, d) / Coin);
            Assert.That(small, Is.InRange(13, 19), "some stay empty");
            Assert.That(full, Is.EqualTo(20));
        }

        // AC-7
        [Test]
        public void Away()
        {
            Simulation sim = MallKit.City();
            Business.Business b = MallKit.Open(sim);
            MallTenant bad = MallKit.Let(sim, b, "clothes");
            sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
            for (int i = 0; i < 4; i++) MallKit.Close(sim);
            bad.Trouble = 5;
            var asking = b.Mall.Asking.Select(n => n.Id).ToList();
            Assert.That(asking, Is.Not.Empty);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) - 3600);
            Assert.That(MallRules.LastSeason(sim, bad), Is.True);
            sim.AdvanceAway(72 * 3600, 72 * 3600, false);
            Assert.That(b.Mall.Tenants, Is.EqualTo(new[] { bad }), "a lease that ends while you are away renews");
            Assert.That(b.Mall.Asking.Select(n => n.Id), Is.EqualTo(asking), "nobody is refused by your absence");
        }

        // AC-10
        [Test]
        public void NoPower()
        {
            Simulation sim = MallKit.City();
            Business.Business b = MallKit.Open(sim);
            MallTenant shop = MallKit.Let(sim, b, "clothes");
            sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
            MallKit.Close(sim);
            long noon = Uses.T(sim) / 86400 * 86400 + 12 * 3600;
            sim.AdvanceTo(noon + 60);
            long hours = shop.Hours;
            Assert.That(hours, Is.EqualTo(2), "10:00 to 12:00");
            SolarRules.State(sim).Status = DistrictBuildStatus.None;
            sim.DrainEvents();
            sim.AdvanceTo(noon + 3 * 3600);
            Assert.That((b.Mall.Dark, shop.Hours), Is.EqualTo((true, hours)));
            Assert.That(sim.DrainEvents().OfType<PlantIdle>().Count(), Is.EqualTo(1));
            SolarKit.Works(sim);
            sim.AdvanceTo(noon + 5 * 3600);
            Assert.That((b.Mall.Dark, shop.Hours), Is.EqualTo((false, hours + 2)));
            long whole = MallRules.Expected(sim, b, shop);
            MallKit.Close(sim);
            Assert.That((double)shop.Sales, Is.EqualTo(whole * 41.0 / 44).Within(whole * 0.35), "three hours of forty-four sold nothing");
        }

        // AC-11: a clone and a save hold it, and closing the mall frees both acres and its shops' customers.
        [Test]
        public void SaveAndClose()
        {
            Simulation sim = MallKit.City(300);
            Business.Business b = MallKit.Open(sim);
            MallKit.Let(sim, b, "supermarket");
            MallKit.Let(sim, b, "clothes");
            sim.AdvanceTo(Uses.T(sim) + 25 * 3600);
            Saves.LoadResult r = Saves.SaveCodec.Read(Saves.SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(Saves.SaveError.None), r.Detail);
            Simulation again = Simulation.FromState(sim.Config, r.State);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            sim.AdvanceTo(Uses.T(sim) + 5 * 86400);
            again.AdvanceTo(Uses.T(sim));
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            int first = b.TileId, second = b.SecondTile;
            Ok(sim, new CloseBusiness(Uses.T(sim), b.Id));
            Assert.That((sim.State.Land.Tiles[first].Occupied, sim.State.Land.Tiles[second].Occupied, sim.State.Shops.InMall.Count, MallRules.Jobs(sim)), Is.EqualTo((false, false, 0, 0)));
        }
    }
}
