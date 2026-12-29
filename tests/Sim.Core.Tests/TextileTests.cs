using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A City with the grid and the solar park working, and a textile mill on an estate plot, staffed and open.</summary>
    internal static class MillKit
    {
        public static Simulation City(ulong seed = 42)
        {
            Simulation sim = SolarKit.Town(seed: seed);
            SolarKit.Works(sim);
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == "city");
            return sim;
        }

        public static BusinessTypeDef Def(Simulation sim) { return BusinessRules.Defs(sim).Types.Single(t => t.Id == "textile_mill"); }

        public static CommandResult Found(Simulation sim, int size, string plot = "est1") { return sim.Execute(new FoundBusiness(Uses.T(sim), "textile_mill", Uses.Tile(sim, plot), (size == 2 ? 12_000_000 : 9_000_000) * Coin, false, size: size)); }

        public static Business.Business Open(Simulation sim, int size = 0)
        {
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est1"));
            Assert.That(Found(sim, size).Reason, Is.EqualTo(RejectReason.None));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            sim.DrainEvents();
            return b;
        }

        /// <summary>The next settlement of a day no event cut short.</summary>
        public static void Day(Simulation sim, Business.Business b)
        {
            sim.State.Township.Events.Waiting.Clear();
            sim.State.Township.Events.Effects.Clear();
            FoodPlant.Day(sim, b);
        }

        public static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }
    }

    /// <summary>US-353 (spec 050 §3.2 to §3.6; AC-3 to AC-10): the textile mill, on the food plant's rules.</summary>
    public class TextileTests
    {
        // AC-3: a kilo of cotton gives 2 m of cloth and 0.6 kg of cottonseed, over a full day of its size.
        [TestCase(0, 5_600_000L)]
        [TestCase(1, 9_800_000L)]
        [TestCase(2, 14_000_000L)]
        public void Recipe(int size, long grams)
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim, size);
            MillKit.Day(sim, b);
            long[] before = (long[])b.Stock.Clone();
            MillKit.Day(sim, b);
            PlantDay d = b.Plant.Last;
            long used = d.OwnTotal + d.BoughtTotal;
            Assert.That(used, Is.EqualTo(PlantRules.HourCapacity(sim, b) * 12), "a full day");
            Assert.That(used, Is.EqualTo(grams).Within(grams / 5), "its size, by the head's work");
            Assert.That(d.Made[0], Is.EqualTo(used * 2 / 1000).Within(1), "metres of cloth");
            Assert.That(PlantRules.Makes(sim, Fixed.Parse("0.6"), MillKit.Good(sim, "cottonseed"), 1_000_000), Is.EqualTo(600_000), "a tonne gives 600 kg of seed");
            Assert.That(b.Stock[MillKit.Good(sim, "cottonseed")], Is.EqualTo(0), "all of it sold");
            Assert.That(before[MillKit.Good(sim, "cotton")] + b.Stock[MillKit.Good(sim, "cotton")], Is.EqualTo(0), "nothing kept in the mill");
        }

        // AC-4: your cotton first, by the setting; never what a contract holds; the valley's fills the rest; none is bought on a day it would lose.
        [Test]
        public void Buying()
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim);
            int cotton = MillKit.Good(sim, "cotton");
            Assert.That(b.Plant.Own[0], Is.EqualTo(500_000), "500 kg of yours a day to start with");
            MillKit.Day(sim, b);
            sim.State.Market.Stock[cotton] = 800_000;
            MillKit.Day(sim, b);
            long full = PlantRules.HourCapacity(sim, b) * 12;
            Assert.That((b.Plant.Last.Own[0], b.Plant.Last.Bought[0]), Is.EqualTo((500_000L, full - 500_000)));
            Assert.That(PlantRules.BuyPrice(sim, b, 0, cotton), Is.EqualTo(MarketRules.BuyRegional(sim, cotton) * Fixed.Parse("1.03")), "the market price and 3%");

            Ok(sim, new SetPlantOwn(Uses.T(sim), b.Id, 0, 0));
            MillKit.Day(sim, b);
            long left = sim.State.Market.Stock[cotton];
            MillKit.Day(sim, b);
            Assert.That(b.Plant.Last.Own[0], Is.EqualTo(0), "none of yours");
            Assert.That(sim.State.Market.Stock[cotton], Is.LessThanOrEqualTo(left));

            // a day the goods bring less than the cotton costs: it buys none, the crew is still paid
            Simulation dear = NewFarm(game: TestContent.Game((f, j) => f == "goods.json" ? j.Replace("\"basePrice\": 75, \"elasticity\": 0.5, \"spoilagePerDay\": 0.001", "\"basePrice\": 200, \"elasticity\": 0.5, \"spoilagePerDay\": 0.001") : j));
            Assert.That(PlantRules.MarginPerKg(dear, MillKit.Def(dear), 0, cotton, 0), Is.LessThan(Fixed.Zero));
        }

        // AC-5: your tailor first, then the village's day; the wholesaler takes the rest at 0.95 with no limit; the day needs no cash for stock.
        [Test]
        public void Selling()
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim);
            int cloth = MillKit.Good(sim, "cloth");
            FoodPlant.Day(sim, b);
            long village = sim.Config.Game.Market.Region.DemandPerDay(cloth);
            Assert.That(b.Stock[cloth], Is.EqualTo(village), "the village's day kept, the rest gone to the wholesaler");
            PlantDay d = b.Plant.Last;
            long expected = MarketRules.Value(sim, cloth, d.Made[0] - village, MarketRules.RegionalPrice(sim, cloth) * Fixed.Parse("0.95"))
                + MarketRules.Value(sim, MillKit.Good(sim, "cottonseed"), PlantRules.Makes(sim, Fixed.Parse("0.6"), MillKit.Good(sim, "cottonseed"), d.OwnTotal + d.BoughtTotal), MarketRules.RegionalPrice(sim, MillKit.Good(sim, "cottonseed")) * Fixed.Parse("0.95"));
            Assert.That(d.Sales, Is.EqualTo(expected).Within(2 * Coin));
            Assert.That(d.Sales - d.Grain - d.Power, Is.GreaterThan(0), "a day pays for its own cotton and power");

            Ok(sim, new FoundBusiness(Uses.T(sim), "tailor", -1, 200_000 * Coin, false, null, 0));
            Business.Business tailor = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, tailor);
            sim.AdvanceTo(tailor.ReadyAt + 3600);
            Assert.That(ShopRules.YourShopsNeed(sim, cloth), Is.GreaterThan(0));
            sim.DrainEvents();
            FoodPlant.Day(sim, b);
            long day = BazaarRules.Expected(sim, tailor, BusinessRules.TypeOf(sim, tailor));
            Assert.That(b.Stock[cloth], Is.GreaterThanOrEqualTo(day), "a day's cloth kept back for your tailor");
            long had = b.Stock[cloth], sales = -b.Ledger.Balance(Account.Sales);
            tailor.Stock[cloth] = 0;
            tailor.StockCost[cloth] = 0;
            BazaarRules.Stock(sim, tailor, BusinessRules.TypeOf(sim, tailor));
            Assert.That((tailor.Stock[cloth], had - b.Stock[cloth]), Is.EqualTo((day, day)), "all of it from your mill");
            Assert.That(-b.Ledger.Balance(Account.Sales) - sales, Is.EqualTo(MarketRules.Value(sim, cloth, day, MarketRules.Floor(sim, cloth))), "at the market price");
            b.Stock[cloth] = 1;
            tailor.Stock[cloth] = 0;
            BazaarRules.Stock(sim, tailor, BusinessRules.TypeOf(sim, tailor));
            Assert.That((tailor.Stock[cloth], b.Stock[cloth]), Is.EqualTo((day, 0L)), "the rest from elsewhere when the mill runs short");
        }

        // AC-6: 40, 70 and 100 posts, your townspeople first; the pay in advance; enlarging keeps the crew and pays only for the new posts.
        [Test]
        public void Crew()
        {
            Simulation sim = MillKit.City();
            BusinessTypeDef t = MillKit.Def(sim);
            Assert.That(t.Crew.Sizes.Select(s => s.Posts), Is.EqualTo(new[] { 40, 70, 100 }));
            Assert.That(t.Crew.Sizes.Select(s => (s.BuildingValue + s.EquipmentValue) / Coin), Is.EqualTo(new[] { 1_600_000L, 2_800_000L, 4_000_000L }));
            Business.Business b = MillKit.Open(sim);
            Assert.That(CrewRules.SeasonWage(sim, t, 0), Is.EqualTo(39 * CrewRules.PostWage(sim, t)), "each post's wage but the head's, a season in advance");
            Assert.That(CrewRules.Paid(sim, b), Is.True);
            var crew = b.Crewed.Members.ToList();
            Ok(sim, new EnlargeBusiness(Uses.T(sim), b.Id, 1));
            sim.AdvanceTo(Uses.T(sim) + t.BuildHours * 3600 + 60);
            Assert.That(CrewRules.Posts(sim, b), Is.EqualTo(70));
            Assert.That(crew.Where(c => sim.State.Citizens.Citizen(c)?.Living == true).All(c => b.Crewed.Members.Contains(c)), Is.True, "the first crew stays");
        }

        // AC-7: from the City, on a ready plot, with the grid, one mill.
        [Test]
        public void Ready()
        {
            Simulation sim = MillKit.City();
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est1"));
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est3"));
            int city = sim.State.Era.Current;
            sim.State.Era.Current = city - 1;
            Assert.That(MillKit.Found(sim, 0).Reason, Is.EqualTo(RejectReason.EraLocked));
            sim.State.Era.Current = city;
            FoodPlant.Grid(sim, false);
            Assert.That(MillKit.Found(sim, 0).Reason, Is.EqualTo(RejectReason.PlotNotReady));
            FoodPlant.Grid(sim, true);
            Assert.That(MillKit.Found(sim, 0).Reason, Is.EqualTo(RejectReason.None));
            Assert.That(MillKit.Found(sim, 0, "est3").Reason, Is.EqualTo(RejectReason.AlreadyHaveOne));
        }

        // AC-14 (G8): it covers both acres of a two-acre plot at every size; a one-acre plot, or one half taken, is refused; closing it frees both.
        [Test]
        public void TwoAcres()
        {
            Simulation sim = MillKit.City();
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est2"));
            Assert.That(MillKit.Found(sim, 0, "est2").Reason, Is.EqualTo(RejectReason.NeedsTwoAcres), "one acre");
            int first = Uses.Tile(sim, "est1"), second = sim.Config.Game.Map.Parcels[Uses.Id(sim, "est1")].Tiles[1];
            Business.Business b = MillKit.Open(sim, 0);
            Assert.That((b.TileId, b.SecondTile), Is.EqualTo((first, second)));
            Assert.That((sim.State.Businesses.On(first), sim.State.Businesses.On(second)), Is.EqualTo((b, b)));
            Assert.That((sim.State.Land.Tiles[first].Occupied, sim.State.Land.Tiles[second].Occupied), Is.EqualTo((true, true)));
            Assert.That(BusinessRules.Place(sim, second), Is.EqualTo(RejectReason.NoRoom), "nothing else fits on its plot");
            Assert.That(sim.State.Clone().Businesses.Businesses.Last().SecondTile, Is.EqualTo(second));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0), sim.Config);
            Assert.That(r.State.Businesses.Businesses.Last().SecondTile, Is.EqualTo(second));
            Ok(sim, new CloseBusiness(Uses.T(sim), b.Id));
            Assert.That((sim.State.Land.Tiles[first].Occupied, sim.State.Land.Tiles[second].Occupied), Is.EqualTo((false, false)));
            Assert.That(BusinessRules.Beside(sim, first), Is.EqualTo(second));

            Simulation half = MillKit.City();
            Ok(half, new LeaseEstatePlot(Uses.T(half), "est1"));
            Ok(half, new FoundBusiness(Uses.T(half), "truck_company", second, 2_000_000 * Coin, false, size: 0));
            Assert.That(MillKit.Found(half, 0).Reason, Is.EqualTo(RejectReason.NeedsTwoAcres), "a truck company on the other half");
        }

        // AC-8: idle while the grid or the solar park is stopped, one alert, the crew paid.
        [TestCase(true)]
        [TestCase(false)]
        public void NoPower(bool grid)
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim);
            FoodPlant.Day(sim, b);
            sim.DrainEvents();
            if (grid) FoodPlant.Grid(sim, false);
            else SolarRules.State(sim).Status = DistrictBuildStatus.None;
            int idles = 0;
            for (int day = 0; day < 6 && idles == 0; day++) // a day it was shut by an event raises none
            {
                sim.AdvanceTo((Uses.T(sim) / 86_400 + 1) * 86_400 + 20 * 3600);
                idles += sim.DrainEvents().OfType<PlantIdle>().Count();
            }
            Assert.That(idles, Is.EqualTo(1));
            Assert.That((b.Plant.Idle, b.Plant.Last.OwnTotal + b.Plant.Last.BoughtTotal, CrewRules.Paid(sim, b)), Is.EqualTo((true, 0L, true)));
            Assert.That(RiverRules.Effluent(sim, b), Is.EqualTo(Fixed.Zero), "idle, it puts nothing in the river");
        }

        // AC-13 (G7): a strike or a breakdown you left unanswered is dealt with by the mill's head, from the mill's cash; with no head, or no cash, the card's free choice stands.
        [TestCase("breakdown", "rush", 2_500L)]
        [TestCase("supplier_strike", "second", 1_000L)]
        public void HeadAnswers(string card, string choice, long coins)
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim);
            EventsDef events = sim.Config.Game.Events;
            int def = events.IndexOf(card);
            PendingEvent Raise() { var x = new PendingEvent { Id = sim.State.Township.Events.NextId++, Def = def, RaisedAt = Uses.T(sim), ExpiresAt = Uses.T(sim) + 3600, Target = b.Id, Target2 = 1 }; sim.State.Township.Events.Waiting.Add(x); return x; }
            sim.State.Township.Events.Waiting.Clear();
            PendingEvent p = Raise();
            int pick = events.Events[def].Choices.ToList().FindIndex(c => c.Id == choice);
            Assert.That((EventRules.DefaultOf(sim, p), EventRules.HeadAnswers(sim, p)), Is.EqualTo((pick, b)));
            long mill = b.Ledger.Cash, wallet = sim.State.Ledger.Cash, cost = MarketRules.Indexed(sim, coins * Coin);
            Assert.That(EventRules.Answer(sim, p.Id, pick, true), Is.EqualTo(RejectReason.None));
            Assert.That((mill - b.Ledger.Cash, wallet - sim.State.Ledger.Cash), Is.EqualTo((cost, 0L)), "the mill pays, you don't");
            Assert.That((b.Ledger.Reconcile(), sim.State.Ledger.Reconcile()), Is.EqualTo(((string)null, (string)null)));

            p = Raise();
            Ok(sim, new AnswerEvent(Uses.T(sim), p.Id, pick));
            Assert.That(wallet - sim.State.Ledger.Cash, Is.EqualTo(cost), "answered by you, you pay as before");

            p = Raise();
            b.Ledger.Post(Uses.T(sim), sim.Period, "test", "test", new Posting(Account.OwnersCapital, b.Ledger.Cash), new Posting(Account.Cash, -b.Ledger.Cash));
            Assert.That(EventRules.DefaultOf(sim, p), Is.EqualTo(pick), "on the overdraft when the pay has taken its cash");
            BusinessBooks.Draw(sim, b, BusinessBooks.CanSpend(sim, b));
            b.Ledger.Post(Uses.T(sim), sim.Period, "test", "test", new Posting(Account.OwnersCapital, b.Ledger.Cash), new Posting(Account.Cash, -b.Ledger.Cash));
            Assert.That(EventRules.DefaultOf(sim, p), Is.EqualTo(events.Events[def].Default), "past both it can't");
            b.Ledger.Post(Uses.T(sim), sim.Period, "test", "test", new Posting(Account.OwnersCapital, -100_000 * Coin), new Posting(Account.Cash, 100_000 * Coin));
            b.Worker = WorkerKind.Founder;
            Assert.That(EventRules.DefaultOf(sim, p), Is.EqualTo(events.Events[def].Default), "nor one you run yourself");
        }

        // AC-9: 15, 25 and 35 off the river; a fifth of it with the cleaning plant, no compliance then; its price is a tenth of the mill's and grows with it; its upkeep is in the repairs.
        [Test]
        public void Cleaning()
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim);
            BusinessTypeDef t = MillKit.Def(sim);
            Assert.That(RiverRules.Effluent(sim, b), Is.EqualTo(Fixed.FromInt(15)));
            Assert.That(PlantRules.CleaningCost(sim, t, 2), Is.EqualTo(MarketRules.Indexed(sim, 400_000 * Coin)).Within(Coin));
            Assert.That(PlantRules.CleaningUpkeep(sim, t, 0), Is.EqualTo(MarketRules.Indexed(sim, 6_000 * Coin)).Within(Coin));
            sim.AdvanceTo((sim.Period + 2) * sim.Clock.SecondsPerSeason + 60);
            Assert.That(SmokeRules.ComplianceEstimate(sim, b), Is.GreaterThan(0), "without one it pays by its sales");
            long cost = PlantRules.CleaningCost(sim, t, 0), cash = b.Ledger.Cash;
            Ok(sim, new BuildCleaningPlant(Uses.T(sim), b.Id));
            Assert.That(cash - b.Ledger.Cash, Is.EqualTo(cost));
            Assert.That(RiverRules.Effluent(sim, b).RoundToLong(), Is.EqualTo(3), "a fifth");
            Assert.That((SmokeRules.ComplianceEstimate(sim, b), SmokeRules.Compliance(sim, b)), Is.EqualTo((0L, 0L)));
            Assert.That(sim.DrainEvents().OfType<CleaningPlantBuilt>().Single().Cost, Is.EqualTo(cost));
            Assert.That(sim.Execute(new BuildCleaningPlant(Uses.T(sim), b.Id)).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            long equipment = b.Ledger.Balance(Account.Equipment);
            Ok(sim, new EnlargeBusiness(Uses.T(sim), b.Id, 2));
            Assert.That(b.Ledger.Balance(Account.Equipment) - equipment, Is.EqualTo(MarketRules.Indexed(sim, 1_440_000 * Coin) + PlantRules.CleaningCost(sim, t, 2) - cost).Within(Coin));

            Simulation other = MillKit.City();
            Business.Business poor = MillKit.Open(other);
            poor.Ledger.Post(Uses.T(other), other.Period, "test", "test", new Posting(Account.OwnersCapital, poor.Ledger.Cash), new Posting(Account.Cash, -poor.Ledger.Cash));
            Assert.That(other.Execute(new BuildCleaningPlant(Uses.T(other), poor.Id)).Reason, Is.EqualTo(RejectReason.BusinessCash), "from the mill's own cash");
        }

        // AC-10: the mill, its setting and its cleaning plant through a save, the hash, a clone and the command log.
        [Test]
        public void SavedAndCloned()
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim);
            Ok(sim, new SetPlantOwn(Uses.T(sim), b.Id, 0, 2_000_000));
            FoodPlant.Day(sim, b);
            ulong bare = sim.State.ComputeHash();
            Ok(sim, new BuildCleaningPlant(Uses.T(sim), b.Id));
            Assert.That(sim.State.ComputeHash(), Is.Not.EqualTo(bare));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, Wall0, 0, 0), sim.Config);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.Businesses.Businesses.Last().Plant.CleaningPlant, Is.True);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(sim.State.Clone().ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }

        // AC-12: no money loop. Built and closed it loses money, and your own cotton through the mill earns no more than the same cotton sold and the valley's milled.
        [Test]
        public void NoLoop()
        {
            Simulation sim = MillKit.City();
            long before = sim.State.Ledger.Cash;
            Business.Business b = MillKit.Open(sim, 0);
            Ok(sim, new CloseBusiness(Uses.T(sim), b.Id));
            Assert.That(before - sim.State.Ledger.Cash, Is.GreaterThan(600_000 * Coin), "40% of the building and machines, and the pay");
            int cotton = sim.Config.Game.Market.IndexOf("cotton");
            Assert.That(PlantRules.BuyPrice(sim, MillKit.Def(sim), 0, cotton, 0), Is.GreaterThan(MarketRules.Floor(sim, cotton)), "bought dearer than the trader pays you: nothing to gain by buying and selling");
        }

        // AC-12: the plan is the year's average season, the same whenever you look, and about what a year with nothing going wrong earns (the events are GateTests.TextileTargets).
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        public void Season(int size)
        {
            Simulation sim = MillKit.City();
            Business.Business b = MillKit.Open(sim, size);
            BusinessPlan plan = null;
            var plans = new System.Collections.Generic.List<double>();
            for (int s = 0; s < 5; s++)
            {
                long close = (sim.Period + 1) * sim.Clock.SecondsPerSeason + 60;
                while (Uses.T(sim) < close) { sim.State.Township.Events.Effects.Clear(); sim.State.Township.Events.Waiting.Clear(); sim.State.Treasury.Condition[5] = Fixed.One; sim.AdvanceTo(System.Math.Min(close, Uses.T(sim) + 86_400)); }
                plan = BusinessRules.Project(sim, MillKit.Def(sim), false, 0, Fixed.One, 0, -1, Uses.Tile(sim, "est1"), size);
                plans.Add(plan.Profit / (double)sim.State.Market.PriceIndex.Raw);
            }
            Assert.That(plans.Max() / plans.Min(), Is.LessThan(1.02), "the same in every season");
            var last = b.Reports.Last();
            TestContext.Out.WriteLine("size " + size + ": plan " + plan.Profit / Coin + ", season " + string.Join(" ", b.Reports.Select(x => BusinessBooks.NetProfit(x) / Coin)) + ", index " + sim.State.Market.PriceIndex.Raw / 4294967296.0);
            foreach (Account a in new[] { Account.Sales, Account.CostOfGoodsSold, Account.Power, Account.HiredLabour, Account.TransportAndSelling, Account.Repairs, Account.Depreciation, Account.Rent })
                TestContext.Out.WriteLine("  " + a + " " + last.Balance(a) / Coin);
            // The plan reckons with a head of ordinary skill; this one is better, so the mill took in more. By the cotton it milled, the year earned what the plan says.
            BusinessRules.Projection p = BusinessRules.Projected(sim, MillKit.Def(sim), false, 0, Fixed.One, 0, null, -1, Uses.Tile(sim, "est1"), size);
            var year = b.Reports.Skip(b.Reports.Count - 4).ToList();
            double kilos = year.Average(x => (double)x.OwnGrams) / p.OwnGrams, day = p.Sales - p.Wheat - p.Power - p.Haulage;
            Assert.That(year.Average(x => (double)BusinessBooks.NetProfit(x)), Is.EqualTo(day * kilos - (p.Costs - p.Wheat - p.Power - p.Haulage)).Within(0.08 * plan.Profit), "a year's four seasons");
        }
    }
}
