using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>ADR 0378 (spec 028 §3.2, AC-6): a manager sets the whole day of any business by your goal, within his style's prices, never at a loss, and leaves what is yours alone.</summary>
    public class ManagerChoiceTests
    {
        private const long Day = 86_400;
        private const ManagerTarget Profit = ManagerTarget.Profit, Growth = ManagerTarget.Growth;

        private static ManagerStyleDef Style(Simulation sim, string id) { return sim.Config.Game.Managers.Styles.First(s => s.Id == id); }

        private static void Set(Simulation sim, Business.Business b, ManagerTarget goal, string style = "cost_cutter") { ManagerChoices.Set(sim, b, Style(sim, style), goal); }

        private static Fixed F(string s) { return Fixed.Parse(s); }

        private static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }

        private static void Rich(Simulation sim, Business.Business b) { b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.OwnersCapital, -5_000_000 * Coin)); }

        // The goal itself: Profit takes what leaves most; Growth the larger sales while they leave something, and never a loss it can avoid.
        [Test]
        public void Goal_Decides()
        {
            var big = new ManagerChoices.Outcome(1000, 10);
            var rich = new ManagerChoices.Outcome(500, 90);
            var loss = new ManagerChoices.Outcome(2000, -1);
            Assert.That((rich.Beats(big, Profit), big.Beats(rich, Profit)), Is.EqualTo((true, false)));
            Assert.That((rich.Beats(big, Growth), big.Beats(rich, Growth)), Is.EqualTo((false, true)));
            Assert.That((loss.Beats(big, Growth), big.Beats(loss, Growth), loss.Beats(big, Profit)), Is.EqualTo((false, true, false)), "never at a loss");
            var dear = new ManagerChoices.Outcome(1030, 20);
            var first = new ManagerChoices.Outcome(1000, 90);
            Assert.That((dear.Beats(first, Growth), first.Beats(dear, Growth)), Is.EqualTo((false, true)), "30 more sales for 70 less profit are sold at a loss");
        }

        // A shop: the price inside the style's range, dearer for Profit than for Growth, two days of what keeps, one of what doesn't, open while customers come.
        [Test]
        public void Shops()
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = ManagerTests.Stall(sim, "veg_stall");
            int potato = Good(sim, "potato"), radish = Good(sim, "radish");
            Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, 8, 14, b.Fee, b.OwnPerDay, false));
            Set(sim, b, Profit);
            Fixed profit = b.PriceFactor;
            Assert.That((b.OpenHour, b.CloseHour, b.BuyFromMarket), Is.EqualTo((sim.Config.Game.Shops.OpenHour, sim.Config.Game.Shops.CloseHour, true)));
            Assert.That(b.PutOut[potato], Is.EqualTo(2 * ShopRules.ExpectedAt(sim, b, potato, b.PriceFactor, 1)).And.GreaterThan(0), "potatoes keep: two days");
            Assert.That(b.PutOut[radish], Is.EqualTo(ShopRules.ExpectedAt(sim, b, radish, b.PriceFactor, 1)).And.GreaterThan(0), "radish doesn't: one day");
            Set(sim, b, Growth);
            Assert.That(b.PriceFactor, Is.LessThanOrEqualTo(profit), "Growth is never the dearer one");
            foreach (ManagerStyleDef s in sim.Config.Game.Managers.Styles)
                foreach (ManagerTarget goal in new[] { Profit, Growth })
                {
                    ManagerChoices.Set(sim, b, s, goal);
                    Assert.That(b.PriceFactor, Is.InRange(s.PriceFactor - F("0.051"), s.PriceFactor + F("0.051")), s.Id + " " + goal);
                    Assert.That(b.Quality, Is.EqualTo(s.Quality));
                    ManagerChoices.Outcome At(Fixed f) { return ManagerChoices.ShopDay(sim, b, BusinessRules.TypeOf(sim, b), f, s.Quality, new long[sim.Config.Game.Market.Goods.Count], out long _); }
                    foreach (Fixed f in ManagerChoices.Prices(sim, s)) Assert.That(At(f).Beats(At(b.PriceFactor), goal), Is.False, s.Id + " " + goal + ": no price he may take is better");
                    if (s.Quality == 2) Assert.That(b.PutOut[potato], Is.EqualTo(ShopRules.ExpectedAt(sim, b, potato, b.PriceFactor, 2)), "good vegetables: the shelf is cleared each night");
                }
        }

        // A bakery whose mix was set for a smaller town: the manager makes what the town buys now, the best first, as far as the day goes.
        [Test]
        public void Makers_Follow_The_Town()
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "bakery");
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            int pav = Good(sim, "pav"), rusk = Good(sim, "rusk");
            foreach (string id in new[] { "pav", "rusk" }) Ok(sim, new SetMix(sim.State.Clock.SimTime, b.Id, id, 1000));
            Set(sim, b, Profit);
            Assert.That(b.Mix[pav], Is.EqualTo(BusinessRules.DefaultMix(sim, t)[pav]).Within(1), "what the shops buy, not the pav baked into rusk");
            Assert.That(b.Mix[rusk], Is.EqualTo(BusinessRules.DefaultMix(sim, t)[rusk]).Within(1));
            Assert.That((b.OpenHour, b.CloseHour), Is.EqualTo((t.OpenHour, t.CloseHour)), "the day is long enough: no evening");
            // Ten times the people: the day is full, the evening pays, and pav, which leaves the most for the work, comes first.
            sim.State.Township.Cohort = null;
            BusinessRules.Defs(sim).CatchmentPeople *= 10;
            try
            {
                Set(sim, b, Profit);
                Assert.That(b.CloseHour, Is.EqualTo(t.CloseHour + sim.Config.Game.People.Work.LongDayHours));
                Assert.That(ManagerChoices.Worth(sim, t, pav, Profit), Is.GreaterThan(ManagerChoices.Worth(sim, t, rusk, Profit)));
                Assert.That(b.Mix[pav], Is.GreaterThan(b.Mix[rusk]));
                Assert.That(b.Mix[rusk], Is.LessThan(BusinessRules.DefaultMix(sim, t)[rusk]), "rusk gets the time left");
            }
            finally { BusinessRules.Defs(sim).CatchmentPeople /= 10; }
        }

        // A dairy: the milk follows what is made, so none goes sour, on a day he got wrong too.
        [Test]
        public void Dairy_Buys_What_It_Makes()
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "dairy");
            Rich(sim, b);
            Worker m = ManagerTests.Manage(sim, b);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, 8, 18, b.Fee, 9_000_000, true));
            InvoiceTests.ToHour(sim, 7, 1);
            Assert.That(b.OwnPerDay, Is.EqualTo(BusinessRules.MilkFor(t, b.Mix)).And.GreaterThan(0));
            Assert.That(b.OwnPerDay, Is.LessThanOrEqualTo(BusinessRules.DayWork(sim, b) + 1000));
            long milk = sim.Config.Game.Livestock.Animals.Where(k => !k.Draught).Select(k => b.Stock[Good(sim, "milk_" + k.Id)]).Sum();
            Assert.That(milk, Is.LessThanOrEqualTo(b.OwnPerDay), "this morning's milk is for this morning's plan");
            m.Mgr.MisToday = true;
            Assert.That(BusinessRules.MilkADay(sim, b), Is.LessThanOrEqualTo(BusinessRules.DayWork(sim, b) / 2 + 1), "half a day's work, half its milk");
        }

        // A good that costs more to make than it sells for is not made, whatever the goal (ghee from whole milk).
        [TestCase(ManagerTarget.Profit)]
        [TestCase(ManagerTarget.Growth)]
        public void Never_At_A_Loss(ManagerTarget goal)
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "dairy");
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            Assert.That(BusinessRules.Pays(sim, t, Good(sim, "ghee")), Is.False);
            Ok(sim, new SetMix(sim.State.Clock.SimTime, b.Id, "ghee", 20_000));
            Set(sim, b, goal);
            Assert.That(b.Mix[Good(sim, "ghee")], Is.Zero);
            foreach (int p in t.Products) if (b.Mix[p] > 0) Assert.That(BusinessRules.Pays(sim, t, p), Is.True);
        }

        // The flour mill: the fee inside the style's range, market wheat only while it pays, and your own wheat a day as you left it.
        [Test]
        public void Flour_Mill()
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "flour_mill");
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, 8, 14, Fixed.FromInt(3), 123_000, false));
            Fixed margin = Fixed.Zero - BusinessRules.ImportPrice(sim, b, t.Input) - t.PowerPerKg * sim.State.Market.PriceIndex * BusinessRules.CostFactor(sim, b);
            foreach (BusinessOutput o in t.Outputs) margin += o.Yield * MarketRules.Floor(sim, o.Good);
            foreach (ManagerTarget goal in new[] { Profit, Growth })
            {
                Set(sim, b, goal);
                Assert.That(b.Fee / t.Fee, Is.InRange(F("0.949"), F("1.051")));
                Assert.That(b.BuyFromMarket, Is.EqualTo(margin > Fixed.Zero));
                Assert.That(b.OwnPerDay, Is.EqualTo(123_000), "your own harvest's share is yours");
                Assert.That(b.CloseHour, Is.GreaterThanOrEqualTo(t.CloseHour));
            }
        }

        // The rice and oil mill: the day goes to the grain that leaves (or sells for) the most, but your own grain and a city's contract keep their part.
        [Test]
        public void Rice_And_Oil_Mill()
        {
            Simulation sim = MillKit.City();
            Business.Business b = RiceMill.Open(sim);
            Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, b.OpenHour, b.CloseHour, b.Fee, 0, false));
            Set(sim, b, Profit);
            Fixed paddy = MillTradeRules.MarginPerKg(sim, b, 0), mustard = MillTradeRules.MarginPerKg(sim, b, 1);
            Assert.That(System.Math.Max(paddy.Raw, mustard.Raw), Is.GreaterThan(0));
            Assert.That(b.Crewed.Share, Is.EqualTo(paddy >= mustard ? 100 : 0));
            Assert.That(b.Crewed.BuyOnlyIfPays, Is.True);
            Assert.That(MillTradeRules.VillagersCome(sim, b), Is.True, "a fee they still come for");
            string other = b.Crewed.Share == 100 ? "mustard_oil" : "rice_milled";
            int share = b.Crewed.Share;
            ExportKit.Sign(sim, other, 400_000);
            Set(sim, b, Profit);
            Assert.That(b.Crewed.Share, Is.EqualTo(share == 100 ? 75 : 25), "a city waits for the other line's good");
            Assert.That(b.OwnPerDay, Is.Zero, "your own grain a day stays as you set it");
        }

        // A plant: the lines that pay run, those that don't stop, and a line you send your own crop to stays on.
        [Test]
        public void Plant_Lines()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            for (int i = 0; i < b.Plant.NextOn.Length; i++) b.Plant.NextOn[i] = false;
            foreach (ManagerTarget goal in new[] { Profit, Growth })
            {
                Set(sim, b, goal);
                Assert.That(b.Plant.NextOn.Any(on => on), Is.True);
                for (int i = 0; i < b.Plant.NextOn.Length; i++)
                    if (b.Plant.NextOn[i]) Assert.That(PlantRules.BestMargin(sim, t, i, b.Id), Is.GreaterThan(Fixed.Zero), "line " + i);
            }
            int off = System.Array.IndexOf(b.Plant.NextOn, false);
            if (off < 0) { b.Plant.NextOn[0] = false; off = 0; }
            Assert.That(PlantRules.SetOwn(sim, b.Id, off, 50_000), Is.EqualTo(RejectReason.None));
            Set(sim, b, Growth);
            Assert.That(b.Plant.NextOn[off], Is.True, "you send your own crop to it");
            Assert.That(b.Plant.NextOwn[off], Is.EqualTo(50_000));
        }

        // A price that comes in steps: growth-chaser never over the usual, quality-first never under it, cost-cutter any.
        [Test]
        public void Steps_By_Style()
        {
            Simulation sim = HotelKit.Town();
            Business.Business hotel = HotelKit.Open(sim), store = HardwareKit.Open(sim);
            HotelDef d = BusinessRules.TypeOf(sim, hotel).Hotel;
            foreach (ManagerTarget goal in new[] { Profit, Growth })
            {
                Set(sim, hotel, goal, "growth_chaser");
                Assert.That(HotelRules.Preset(hotel), Is.LessThanOrEqualTo(d.Usual));
                Set(sim, hotel, goal, "quality_first");
                Assert.That(HotelRules.Preset(hotel), Is.GreaterThanOrEqualTo(d.Usual));
                Set(sim, store, goal, "growth_chaser");
                Assert.That(store.PriceFactor, Is.LessThanOrEqualTo(Fixed.One));
                Set(sim, store, goal, "quality_first");
                Assert.That(store.PriceFactor, Is.GreaterThanOrEqualTo(Fixed.One));
            }
            // The rate for Profit leaves no less than any other he may take.
            Set(sim, hotel, Profit);
            long Left(int i) { long n = HotelRules.Nights(sim, d, HotelRules.Rooms(sim, hotel), i, HotelRules.Target(sim, hotel, i)); return n * (HotelRules.Rate(sim, d, i) - HotelRules.Supplies(sim, d)); }
            Assert.That(Left(HotelRules.Preset(hotel)), Is.EqualTo(Enumerable.Range(0, d.Rates.Count).Max(Left)));

            Simulation town = ManagerTests.Township();
            Business.Business centre = InvoiceTests.Found(town, "tuition");
            Set(town, centre, Growth, "growth_chaser");
            Assert.That(centre.PriceFactor, Is.LessThanOrEqualTo(Fixed.One));
            Set(town, centre, Profit, "quality_first");
            Assert.That(centre.PriceFactor, Is.GreaterThanOrEqualTo(Fixed.One));
        }

        // The IT firm: projects while they are worth their risk; steady work in a recession, when two clients in five leave.
        [Test]
        public void It_Desks()
        {
            Simulation sim = ItKit.City(4);
            Business.Business b = ItKit.Open(sim);
            Set(sim, b, Profit);
            Assert.That(b.It.NextProjects, Is.EqualTo(ItFirmRules.Desks(sim, b)));
            bool bring = b.It.Bring;
            BusinessTypeDef t = ItKit.Def(sim);
            Assert.That(Finance.Money.MulRate(t.It.ProjectPay, Fixed.One - t.It.RecessionChance), Is.LessThan(t.It.SteadyPay), "a recession turns it round");
            Assert.That(b.It.Bring, Is.EqualTo(bring), "whom to hire is yours");
        }

        // Every kind a manager can run, each goal and style: it sets something it may set, and never touches cash, size, a cap or your people.
        [Test]
        public void Every_Business_The_Same_Way()
        {
            foreach (string id in new[] { "flour_mill", "bakery", "dairy", "sweet_shop", "tea_stall", "veg_stall", "kirana", "tuition", "restaurant", "tailor", "carpenter", "brick_kiln" })
            {
                Simulation sim = id == "brick_kiln" ? KilnTests.Township() : Uses.Town();
                Business.Business b = id == "brick_kiln" ? KilnTests.Kiln(sim) : InvoiceTests.Found(sim, id);
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                foreach (ManagerStyleDef s in sim.Config.Game.Managers.Styles)
                    foreach (ManagerTarget goal in new[] { Profit, Growth })
                    {
                        var before = (b.Ledger.Cash, b.SupplyManual, b.Worker, sim.State.Ledger.Cash, b.Status);
                        ManagerChoices.Set(sim, b, s, goal);
                        Assert.That((b.Ledger.Cash, b.SupplyManual, b.Worker, sim.State.Ledger.Cash, b.Status), Is.EqualTo(before), t.Id);
                        Assert.That(b.OpenHour < b.CloseHour && b.CloseHour <= 24, Is.True, t.Id);
                        Assert.That(b.Mix.All(x => x >= 0) && b.PutOut.All(x => x >= 0) && b.OwnPerDay >= 0, Is.True, t.Id);
                        if (t.ByRecipe) Assert.That(b.Mix.Sum(), Is.GreaterThan(0), t.Id + " makes something");
                        if (ShopRules.Stocked(t) && t.Kind != ShopKind.Chai) Assert.That(b.PutOut.Sum(), Is.GreaterThan(0), t.Id + " puts something out");
                        if (t.Kind == ShopKind.Chai) Assert.That(b.OwnPerDay, Is.GreaterThan(0), "milk for its cups");
                        if (t.IsMeals) Assert.That(MealsRules.DishesOn(t.Meals, b.DishesOff), Is.GreaterThan(0));
                    }
            }
        }

        // The same morning twice is the same day: the choices draw nothing and are set once a day, before the milk comes in.
        [Test]
        public void Same_Day_Same_Choices()
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "dairy");
            Rich(sim, b);
            ManagerTests.Manage(sim, b);
            Simulation twin = Simulation.FromState(sim.Config, sim.State.Clone());
            sim.AdvanceTo(sim.State.Clock.SimTime + 3 * Day);
            for (int h = 0; h < 72; h++) twin.AdvanceTo(twin.State.Clock.SimTime + 3600);
            Assert.That(twin.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }

        // Your general manager sets a business's day as its own manager would, by the goal you gave him.
        [Test]
        public void General_Manager_Too()
        {
            Simulation sim = Uses.Town();
            Business.Business[] b = HoldingTests.Open(sim, "bakery", "dairy");
            Ok(sim, new HireGeneralManager(sim.State.Clock.SimTime, HoldingTests.Posted(sim).Id, OfferLevel.High));
            foreach (Business.Business x in b) Ok(sim, new JoinHolding(sim.State.Clock.SimTime, x.Id));
            Ok(sim, new SetMix(sim.State.Clock.SimTime, b[0].Id, "pav", 1000));
            InvoiceTests.ToHour(sim, 7, 1);
            Assert.That(b[0].Mix[Good(sim, "pav")], Is.GreaterThan(1000));
            Assert.That(b[1].OwnPerDay, Is.EqualTo(BusinessRules.MilkFor(BusinessRules.TypeOf(sim, b[1]), b[1].Mix)));
        }

        // The report compares the season's end with its start: what you had set when he came, then what he left at the last close. It is saved.
        [Test]
        public void Report_Knows_What_Changed()
        {
            Simulation sim = ManagerTests.Township();
            Business.Business b = InvoiceTests.Found(sim, "bakery");
            Rich(sim, b);
            int pav = Good(sim, "pav");
            Ok(sim, new SetMix(sim.State.Clock.SimTime, b.Id, "pav", 1000));
            Worker m = ManagerTests.Manage(sim, b);
            Assert.That(m.Mgr.Began.Goods[pav], Is.EqualTo(1000));
            sim.AdvanceTo(BusinessTests.NextClose(sim) + 3600);
            Assert.That((m.Mgr.ReportWas.Goods[pav], m.Mgr.ReportDay.Goods[pav] > 1000, m.Mgr.Began), Is.EqualTo((1000L, true, m.Mgr.ReportDay)));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, 0, maxLogEntries: 0), sim.Config, SaveCodec.SchemaVersion);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(r.State.People.ManagerAt(b.Id).Mgr.ReportWas.Goods[pav], Is.EqualTo(1000));
            // A town saved before has no start to compare with: the report says what is set, without a "was".
            LoadResult old = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, 0, maxLogEntries: 0, schema: 47), sim.Config, 1);
            Assert.That(old.Error, Is.EqualTo(SaveError.None), old.Detail);
            Assert.That(old.State.People.ManagerAt(b.Id).Mgr.Began, Is.Null);
        }

        // What it is for: a bakery left as it was set for a smaller town earns more under a manager, his pay and mistakes counted.
        [Test]
        public void Worth_Having()
        {
            long Season(bool managed)
            {
                Simulation sim = ManagerTests.Township();
                Business.Business b = InvoiceTests.Found(sim, "bakery");
                Rich(sim, b);
                foreach (string id in new[] { "pav", "rusk" }) Ok(sim, new SetMix(sim.State.Clock.SimTime, b.Id, id, 20_000));
                if (managed) ManagerTests.Manage(sim, b);
                for (int i = 0; i < 2; i++) sim.AdvanceTo(BusinessTests.NextClose(sim) + 60);
                return BusinessBooks.NetProfit(b.Reports.Last());
            }
            Assert.That(Season(true), Is.GreaterThan(Season(false)));
        }
    }
}
