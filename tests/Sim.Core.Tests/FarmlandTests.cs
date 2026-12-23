using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Farm;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    internal static class FarmlandKit
    {
        public static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }

        /// <summary>One household of <paramref name="adults"/> fed adults.</summary>
        public static void Town(Simulation sim, int adults)
        {
            var ages = new int[adults];
            for (int i = 0; i < adults; i++) ages[i] = 30;
            AddFamily(sim, 0, ages).FoodMet = Fixed.One;
        }

        public static long NextAt(Simulation sim, int hour) { return (sim.State.Clock.SimTime / Day + 1) * Day + hour * Hour; }
    }

    // Spec 037 §3.6 (US-325): the town's supermarket orders.
    public class OrdersTests
    {
        [TestCase(0, 4, 1)]
        [TestCase(300, 7, 2)]
        [TestCase(900, 8, 2)] // more orders than crops in season: a second round (ADR 0287)
        public void GrowWithTown(int residents, int regular, int greens)
        {
            Simulation sim = Start();
            Ok(sim, new SkipFirstSession(sim.State.Clock.SimTime)); // orders start after the first session
            if (residents > 0) FarmlandKit.Town(sim, residents);
            sim.AdvanceTo(FarmlandKit.NextAt(sim, sim.Config.Game.Market.Truck.ArriveHour));
            var crops = sim.Config.Game.Farm.Crops.Select(c => c.OutputGood).ToHashSet();
            var orders = sim.State.Market.Orders;
            Assert.That(orders.Count(o => crops.Contains(o.Good)), Is.EqualTo(regular));
            Assert.That(orders.Count(o => !crops.Contains(o.Good)), Is.EqualTo(greens));
        }
    }

    // Spec 037 §3.6 (US-325): the town's vegetables are every green vegetable in season (ADR 0287).
    public class BasketTests
    {
        [Test]
        public void InSeasonVegetables()
        {
            Simulation sim = NewFarm(game: Quiet(NoTruck));
            FarmlandKit.Town(sim, 100);
            long Kg(string id) { return HouseholdRules.TownDemandPerDay(sim, FarmlandKit.Good(sim, id)); }
            string[] all = { "radish", "spinach", "coriander", "methi", "amaranth", "okra", "peas" };

            // Spring: radish 0.08, spinach 0.08, coriander 0.02, methi 0.05, okra 0.10 of 0.33; the total stays 0.15 × 22.8 × 100 kg.
            Assert.That(Kg("amaranth"), Is.EqualTo(0));
            Assert.That(Kg("peas"), Is.EqualTo(0));
            Assert.That(Kg("okra"), Is.EqualTo(103_636).Within(2));
            Assert.That(Kg("methi"), Is.EqualTo(51_818).Within(2));
            Assert.That(all.Sum(Kg), Is.EqualTo(342_000).Within(7));

            sim.AdvanceTo(3 * sim.Clock.SecondsPerSeason + Hour); // Winter
            Assert.That(Kg("okra"), Is.EqualTo(0));
            Assert.That(Kg("peas"), Is.GreaterThan(0));
            Assert.That(all.Sum(Kg), Is.EqualTo(342_000).Within(7));
            Assert.That(Kg("potato"), Is.GreaterThan(0), "potato keeps its own row");
        }
    }

    // Spec 037 §3.6 (US-325): the stall's evening round.
    public class StallEveningTests
    {
        private static Business.Business Stall(Simulation sim)
        {
            Business.Business b = ShopTests.Shop(sim, "veg_stall");
            sim.AdvanceTo(FarmlandKit.NextAt(sim, sim.Config.Game.Shops.EveningRoundHour));
            sim.DrainEvents();
            return b;
        }

        // 40 kg of okra put out, 10 left at 16:00: 30 sold in 8 hours, so 15 more will be asked for before 20:00 and 5 are lacking.
        private static void ShortOfOkra(Simulation sim, Business.Business b, int okra, long inStore)
        {
            foreach (int g in BusinessRules.TypeOf(sim, b).Goods) { b.Round.Filled[g] = 0; b.Stock[g] = 0; b.PutOut[g] = 0; }
            b.PutOut[okra] = 50_000;
            b.Round.Filled[okra] = 40_000;
            b.Stock[okra] = 10_000;
            sim.State.Market.Stock[okra] = inStore;
            sim.State.Market.Offered[okra] = 0;
        }

        [Test]
        public void StoreFirst()
        {
            Simulation sim = Start();
            Business.Business b = Stall(sim);
            int okra = FarmlandKit.Good(sim, "okra");
            ShortOfOkra(sim, b, okra, 100_000);
            ShopRules.Evening(sim);
            StallEveningBuy buy = sim.DrainEvents().OfType<StallEveningBuy>().Single(e => e.Good == "okra");
            Assert.That((buy.FromStore, buy.FromMarket), Is.EqualTo((5_000L, 0L)));
            Assert.That((b.Round.Sold[okra], b.Round.Had[okra]), Is.EqualTo((30_000L, 10_000L)), "what it had to go on, for the Why?");
            Assert.That(b.Stock[okra], Is.EqualTo(15_000));
            Assert.That(sim.State.Market.Stock[okra], Is.EqualTo(95_000));
        }

        [Test]
        public void LivePriceAndCap()
        {
            Simulation sim = Start();
            Business.Business b = Stall(sim);
            int okra = FarmlandKit.Good(sim, "okra");
            ShortOfOkra(sim, b, okra, 2_000);
            sim.State.Market.Price[okra] = sim.State.Market.Price[okra] * Fixed.Parse("1.2"); // the hourly market has raised it
            ShopRules.Evening(sim);
            StallEveningBuy buy = sim.DrainEvents().OfType<StallEveningBuy>().Single(e => e.Good == "okra");
            Assert.That((buy.FromStore, buy.FromMarket), Is.EqualTo((2_000L, 3_000L)));
            Assert.That(buy.Price, Is.EqualTo(MarketRules.Uncut(sim, sim.State.Market.Price[okra], okra)), "the price of that hour");

            // A Manual cap counts both rounds (what comes from you): with all but 1 kg used in the morning, the store gives 1 kg and the market the rest.
            ShortOfOkra(sim, b, okra, 100_000);
            b.SupplyManual = true;
            b.CapGrams[okra] = SupplyRules.FromYouTodayOf(sim, b, okra) + 1_000;
            sim.DrainEvents();
            ShopRules.Evening(sim);
            buy = sim.DrainEvents().OfType<StallEveningBuy>().Single(e => e.Good == "okra");
            Assert.That((buy.FromStore, buy.FromMarket), Is.EqualTo((1_000L, 4_000L)));
        }
    }

    // Spec 037 §3.6 (US-325): the milk round.
    public class MilkRoundTests
    {
        private static Simulation Round(int animals)
        {
            Simulation sim = LivestockKit.WithShed();
            for (int i = 0; i < animals; i++) LivestockKit.Buy(sim);
            Ok(sim, new Buy(sim.State.Clock.SimTime, "straw", 500_000));
            Ok(sim, new Buy(sim.State.Clock.SimTime, "cattle_feed", 500_000));
            LivestockKit.ToMorning(sim); // their first full day
            for (int i = 0; i < 40; i++) AddFamily(sim, 0, 30, 30).FoodMet = Fixed.One;
            for (int i = 0; i < 20; i++) AddFamily(sim, 0, 30).FoodMet = Fixed.One;
            return sim;
        }

        [Test]
        public void Sells()
        {
            Simulation sim = Round(4);
            Assert.That(HouseholdRules.Eaters(sim), Is.EqualTo(Fixed.FromInt(100)));
            Ok(sim, new SetMilkRound(sim.State.Clock.SimTime, true));
            LivestockKit.ToMorning(sim);
            var s = sim.State.Livestock;
            Assert.That(s.LastMilkMl - s.LastHomeMl, Is.GreaterThan(570_000), "the herd has more than the town drinks");
            Assert.That(s.RoundMl, Is.EqualTo(570_000), "0.25 L × 22.8 × 100");
            Assert.That(s.RoundHouseholds, Is.EqualTo(60));
            Assert.That(s.RoundHours, Is.EqualTo(Fixed.FromInt(2)));
            long coop = Money.Value(570_000, Livestock.LivestockRules.MilkPrice(sim, s.Animals[0].Kind), 1000);
            Assert.That(s.RoundAmount, Is.EqualTo(coop + Money.MulRate(coop, Fixed.Parse("0.3"))).Within(2), "1.30 × the co-op's price");
            Assert.That(s.RoundExtra, Is.EqualTo(Money.MulRate(coop, Fixed.Parse("0.3"))).Within(2));
            long all = Money.Value(s.LastMilkMl - s.LastHomeMl, Livestock.LivestockRules.MilkPrice(sim, s.Animals[0].Kind), 1000);
            Assert.That(s.LastMilkAmount, Is.EqualTo(all - coop).Within(4), "the co-op's figure is what the co-op bought: not the round's litres");
        }

        [Test]
        public void SmallHerd_CountsHouseholdsItReaches()
        {
            Simulation sim = Round(1);
            Fixed before = Livestock.LivestockRules.LabourDemand(sim);
            Ok(sim, new SetMilkRound(sim.State.Clock.SimTime, true));
            LivestockKit.ToMorning(sim);
            var s = sim.State.Livestock;
            Assert.That(s.RoundMl, Is.GreaterThan(0).And.LessThan(285_000));
            Assert.That(s.RoundHouseholds, Is.LessThanOrEqualTo(30));
            Assert.That(s.RoundHours, Is.EqualTo(Fixed.One));
            Assert.That(Livestock.LivestockRules.LabourDemand(sim), Is.EqualTo(before + Fixed.One), "the hour comes out of the same work as the animals'");
            Ok(sim, new SetMilkRound(sim.State.Clock.SimTime, false));
            Assert.That(Livestock.LivestockRules.LabourDemand(sim), Is.EqualTo(before));
        }
    }

    // Spec 037 §3.6 (US-325, AC-15): what each field earned after its seed and fertiliser (ADR 0287).
    public class FieldIncomeTests
    {
        [Test]
        public void HarvestLessSeedAndFertiliser()
        {
            Simulation sim = TownshipTests.Start(true);
            TreasuryTests.Township(sim); // land has a value from here
            int tile = HomeTile;
            Assert.That(FieldIncome.LastSeason(sim, tile), Is.Null);
            long spent = sim.State.Ledger.Balance(Account.SeedsAndPlanting);
            Ok(sim, new Sow(sim.State.Clock.SimTime, tile, "radish", SeedSource.Certified, "none"));
            spent = sim.State.Ledger.Balance(Account.SeedsAndPlanting) - spent;
            sim.AdvanceTo(sim.State.Farm.CropOn(tile).ReadyAt);
            int radish = FarmlandKit.Good(sim, "radish");
            long grams = sim.State.Farm.CropOn(tile).HarvestGrams;
            long value = MarketRules.Value(sim, radish, grams, MarketRules.Floor(sim, radish));
            Ok(sim, new Harvest(sim.State.Clock.SimTime, tile, Overflow.SellRestToTrader));
            Assert.That(FieldIncome.ThisSeason(sim, tile), Is.EqualTo(value - spent));

            sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason + Hour);
            Assert.That(FieldIncome.LastSeason(sim, tile), Is.EqualTo(value - spent));
            Assert.That(FieldIncome.ThisSeason(sim, tile), Is.Null);
        }
    }
}
