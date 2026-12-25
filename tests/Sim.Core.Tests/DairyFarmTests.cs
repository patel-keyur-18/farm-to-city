using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    internal static class DairyFarmKit
    {
        public static int Buffalo(Simulation sim) { return sim.Config.Game.Livestock.Animals.ToList().FindIndex(a => a.Id == "buffalo"); }
        public static int Cow(Simulation sim) { return sim.Config.Game.Livestock.Animals.ToList().FindIndex(a => a.Id == "cow"); }

        public static Business.Business Open(Simulation sim, bool staffed = true, int size = 0)
        {
            CashTo(sim, 20_000_000 * Coin);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "dairy_farm", HardwareKit.FreeTile(sim, Zone.Agricultural), 4_000_000 * Coin, false, size: size, animal: Cow(sim)));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (staffed) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        /// <summary>To just after the next morning's feeding and milking.</summary>
        public static void NextMorning(Simulation sim)
        {
            long day = sim.State.Clock.SimTime / 86_400, at = day * 86_400 + 6 * 3600;
            while (at <= sim.State.Clock.SimTime) at += 86_400;
            sim.AdvanceTo(at + 3600);
        }
    }

    /// <summary>The dairy farm (spec 043 §3.5, US-320, ADR 0280; AC-8).</summary>
    public class DairyFarmTests
    {
        private static long Price(Simulation sim, int animal) { return MarketRules.Indexed(sim, sim.Config.Game.Livestock.Animals[animal].Price); }

        // Plan vs actual and a manager's first goal read the plan kept at founding: it must be for the animals chosen.
        [Test]
        public void ThePlanKept_IsForTheAnimalsChosen()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 20_000_000 * Coin);
            var t = sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType("dairy_farm")];
            var cows = DairyFarmRules.Projected(sim, t, false, 0, 0, DairyFarmKit.Cow(sim));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "dairy_farm", HardwareKit.FreeTile(sim, Zone.Agricultural), 4_000_000 * Coin, false, size: 0, animal: DairyFarmKit.Cow(sim)));
            BusinessPlan plan = sim.State.Businesses.Businesses.Last().Plan;
            Assert.That((plan.Sales, plan.Revenue, plan.Profit), Is.EqualTo((cows.Sales, cows.Revenue, cows.Profit)));
        }

        // A shed arrives full: 8 of the chosen animal, kept at cost in the farm's books; the next shed can be the other kind.
        [Test]
        public void ArrivesFull_AndEnlargesByKind()
        {
            Simulation sim = Uses.Town();
            Business.Business b = DairyFarmKit.Open(sim);
            int cow = DairyFarmKit.Cow(sim), buffalo = DairyFarmKit.Buffalo(sim);
            Assert.That(b.Dairy.Sheds, Is.EqualTo(new[] { cow }));
            Assert.That(b.Ledger.Balance(Account.Livestock), Is.EqualTo(8 * Price(sim, cow)));
            long before = sim.State.Ledger.Cash, held = b.Ledger.Balance(Account.Livestock);
            Ok(sim, new EnlargeBusiness(sim.State.Clock.SimTime, b.Id, 1, buffalo));
            Assert.That(b.Ledger.Balance(Account.Livestock) - held, Is.EqualTo(8 * Price(sim, buffalo)));
            Assert.That(before - sim.State.Ledger.Cash, Is.GreaterThan(8 * Price(sim, buffalo)), "the shed and its animals");
            sim.AdvanceTo(sim.State.Clock.SimTime + 3 * 86_400);
            Assert.That(b.Dairy.Sheds, Is.EqualTo(new[] { cow, buffalo }));
        }

        [Test]
        public void OnlyMilkAnimals()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 20_000_000 * Coin);
            int bullock = sim.Config.Game.Livestock.Animals.ToList().FindIndex(a => a.Id == "bullock");
            var c = new FoundBusiness(sim.State.Clock.SimTime, "dairy_farm", HardwareKit.FreeTile(sim, Zone.Agricultural), 4_000_000 * Coin, false, size: 0, animal: bullock);
            Assert.That(sim.Execute(c).Accepted, Is.False);
        }

        // A steady average: a cow about 200 litres a game day, a buffalo about 140, the same every day.
        [Test]
        public void MilkIsASteadyAverage()
        {
            Simulation sim = Uses.Town();
            Assert.That(DairyFarmRules.MilkPerAnimal(sim, DairyFarmKit.Cow(sim), Time.Season.Spring), Is.InRange(190_000, 215_000));
            Assert.That(DairyFarmRules.MilkPerAnimal(sim, DairyFarmKit.Buffalo(sim), Time.Season.Spring), Is.InRange(130_000, 150_000));
        }

        // ADR 0318: a real choice at every size, whatever season you look: buffaloes earn more a season, cows cost less and pay back sooner. The plan is the year's average, so Summer's
        // heat on the cows is in it always and never the whole of it.
        [Test]
        public void CowsOrBuffaloesIsAChoice()
        {
            Simulation sim = Uses.Town();
            Definitions.BusinessTypeDef t = sim.Config.Game.Businesses.Types[sim.Config.Game.Businesses.IndexOfType("dairy_farm")];
            var seen = new System.Collections.Generic.HashSet<Time.Season>();
            for (int season = 0; season < 4; season++)
            {
                seen.Add(Time.Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock));
                for (int size = 0; size < t.Crew.Sizes.Count; size++)
                {
                    BusinessRules.Projection cows = DairyFarmRules.Projected(sim, t, false, 0, size, DairyFarmKit.Cow(sim)), buffaloes = DairyFarmRules.Projected(sim, t, false, 0, size, DairyFarmKit.Buffalo(sim));
                    Assert.That(buffaloes.Profit, Is.GreaterThan(cows.Profit), size + 1 + " sheds");
                    Assert.That(cows.Cost, Is.LessThan(buffaloes.Cost));
                    Assert.That((double)cows.Cost / cows.Profit, Is.LessThan((double)buffaloes.Cost / buffaloes.Profit), size + 1 + " sheds: the cows pay back sooner");
                }
                sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            }
            Assert.That(seen, Has.Count.EqualTo(4));
        }

        // A morning: feed bought, milk sold to the co-op at its price, dung sold to the neighbours.
        [Test]
        public void AMorning()
        {
            Simulation sim = Uses.Town();
            Business.Business b = DairyFarmKit.Open(sim);
            DairyFarmKit.NextMorning(sim);
            long milk = -b.Ledger.Balance(Account.MilkSales), dung = -b.Ledger.Balance(Account.Sales), feed = b.Ledger.Balance(Account.AnimalFeed);
            DairyFarmKit.NextMorning(sim);
            milk = -b.Ledger.Balance(Account.MilkSales) - milk;
            dung = -b.Ledger.Balance(Account.Sales) - dung;
            feed = b.Ledger.Balance(Account.AnimalFeed) - feed;
            long ml = b.Dairy.MilkMl;
            Assert.That(ml, Is.EqualTo(8 * DairyFarmRules.MilkPerAnimal(sim, DairyFarmKit.Cow(sim), Time.Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock))));
            Assert.That(milk, Is.EqualTo(Money.Value(ml, Livestock.LivestockRules.MilkPrice(sim, DairyFarmKit.Cow(sim)), 1000)).Within(Coin));
            Assert.That(dung, Is.InRange(1_400 * Coin, 8_000 * Coin), "about 1.7 tonnes of compost at 2 a kg");
            Assert.That(feed, Is.InRange(3_000 * 8 * Coin, 7_000 * 8 * Coin), "green fodder, straw and feed for 8 cows");
        }

        // The herd's rule: your tea stall takes the milk first; the co-op the rest.
        [Test]
        public void YourTeaStallTakesMilkFirst()
        {
            Simulation sim = Uses.Town();
            Business.Business farm = DairyFarmKit.Open(sim);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "tea_stall", 0, 500_000 * Coin, false, pitch: 0));
            Business.Business stall = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, stall);
            sim.AdvanceTo(stall.ReadyAt + 60);
            DairyFarmKit.NextMorning(sim);
            DairyFarmKit.NextMorning(sim);
            int milk = sim.Config.Game.Market.IndexOf("milk_cow");
            Assert.That(stall.Stock[milk], Is.GreaterThan(0), "the stall holds the farm's cow milk, not neighbours' buffalo milk");
            Assert.That(farm.Dairy.MilkMl, Is.GreaterThan(stall.OwnPerDay), "the rest goes to the co-op");
        }

        // One vet and vaccine line a season, at your own herd's average cost.
        [Test]
        public void VetOnceASeason()
        {
            Simulation sim = Uses.Town();
            Business.Business b = DairyFarmKit.Open(sim);
            long before = b.Ledger.Balance(Account.VetAndBreeding);
            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + 2 * 86_400);
            Assert.That(b.Ledger.Balance(Account.VetAndBreeding) - before, Is.EqualTo(8 * DairyFarmRules.VetPerAnimal(sim)));
            Assert.That(DairyFarmRules.VetPerAnimal(sim), Is.InRange(MarketRules.Indexed(sim, 340 * Coin), MarketRules.Indexed(sim, 380 * Coin)));
        }

        // Nobody hired: the animals graze, no feed bought and no milk.
        [Test]
        public void Unstaffed_NothingMoves()
        {
            Simulation sim = Uses.Town();
            Business.Business b = DairyFarmKit.Open(sim, staffed: false);
            DairyFarmKit.NextMorning(sim);
            DairyFarmKit.NextMorning(sim);
            Assert.That(b.Ledger.Balance(Account.MilkSales), Is.Zero);
            Assert.That(b.Ledger.Balance(Account.AnimalFeed), Is.Zero);
        }

        // A farm has no customers to please: it is never scored like a shop.
        [Test]
        public void EarnsNoShopStars()
        {
            Simulation sim = Uses.Town();
            Business.Business b = DairyFarmKit.Open(sim);
            var stars = b.Stars;
            DairyFarmKit.NextMorning(sim);
            DairyFarmKit.NextMorning(sim);
            Assert.That(b.Stars, Is.EqualTo(stars));
        }

        // Closing sells the animals at their sell share.
        [Test]
        public void CloseSellsTheAnimals()
        {
            Simulation sim = Uses.Town();
            Business.Business b = DairyFarmKit.Open(sim);
            long held = b.Ledger.Balance(Account.Livestock);
            Ok(sim, new CloseBusiness(sim.State.Clock.SimTime, b.Id));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            Assert.That(b.Ledger.Balance(Account.Livestock), Is.Zero);
            Assert.That(b.Ledger.Balance(Account.LossOnAssetSales), Is.GreaterThanOrEqualTo(held / 5), "a fifth of the animals' cost lost");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void SavesAndLoads()
        {
            Simulation sim = Uses.Town();
            DairyFarmKit.Open(sim);
            DairyFarmKit.NextMorning(sim);
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
