using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A food plant on an estate plot of a Town, with the grid built, staffed and open (spec 042 §3.1, §3.2).</summary>
    internal static class FoodPlant
    {
        internal static void Grid(Simulation sim, bool on)
        {
            TownshipState t = sim.State.Township;
            t.UtilitiesBuilt = on ? t.UtilitiesBuilt | (1 << UtilityDef.Grid) : t.UtilitiesBuilt & ~(1 << UtilityDef.Grid);
        }

        internal static Business.Business Open(Simulation sim, int size = 0, bool head = true)
        {
            Grid(sim, true);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.OpeningEquity, -5_000_000 * Coin));
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "food_plant", Uses.Tile(sim, "est1"), 4_000_000 * Coin, false, size: size));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (head) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        /// <summary>Runs past the next 19:00 at which the plant had worked.</summary>
        internal static void Day(Simulation sim, Business.Business b)
        {
            for (int tries = 0; tries < 8; tries++)
            {
                PlantDay before = b.Plant.Last;
                long t = sim.State.Clock.SimTime, at = t / 86_400 * 86_400 + 19 * 3600 + 60;
                sim.AdvanceTo(at > t ? at : at + 86_400);
                if (b.Plant.Last != before && (b.Plant.Last.OwnTotal + b.Plant.Last.BoughtTotal > 0 || !BusinessRules.Staffed(sim, b))) return; // a day the plant was shut settles nothing: look at the next
            }
            Assert.Fail("the plant never worked");
        }

        internal static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }
    }

    /// <summary>The food processing plant (spec 042 §3.1, §3.2, US-162; AC-1 to AC-4, AC-11).</summary>
    public class PlantTests
    {
        // Carry-in (ADR 0262 §2, spec 042 G7): your herd's milk is offered to your tea stalls, then your dairies, then the plant, whichever was founded first.
        [Test]
        public void MilkOrder()
        {
            Simulation sim = Uses.Town();
            Business.Business plant = FoodPlant.Open(sim);
            int dairyType = sim.Config.Game.Businesses.IndexOfType("dairy"), teaType = sim.Config.Game.Businesses.IndexOfType("tea_stall");
            var dairy = new Business.Business { Id = plant.Id + 1, Type = dairyType };
            var tea = new Business.Business { Id = plant.Id + 2, Type = teaType };
            sim.State.Businesses.Businesses.Add(dairy); // founded after the plant
            sim.State.Businesses.Businesses.Add(tea);
            Assert.That(BusinessRules.MilkOrder(sim).Select(b => b.Id), Is.EqualTo(new[] { tea.Id, dairy.Id, plant.Id }), "the tea stall, then the dairy, then the plant");
        }

        // AC-1: only on a ready industrial plot with the grid: the estate's plots lack nothing but the grid; a town with only the generator is refused.
        [Test]
        public void Ready()
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est1"));
            int tile = Uses.Tile(sim, "est1");
            CommandResult r = sim.Execute(new FoundBusiness(Uses.T(sim), "food_plant", tile, 4_000_000 * Coin, false, size: 0));
            Assert.That(r.Reason, Is.EqualTo(RejectReason.PlotNotReady), "no grid built: the estate does not bring the town's");
            Assert.That(LandUseRules.Missing(sim, Uses.Id(sim, "est1"), PlotNeed.Road | PlotNeed.Power | PlotNeed.Water | PlotNeed.Grid), Is.EqualTo(PlotNeed.Grid));
            FoodPlant.Grid(sim, true);
            Ok(sim, new FoundBusiness(Uses.T(sim), "food_plant", tile, 4_000_000 * Coin, false, size: 0));
            Assert.That(sim.State.Businesses.Businesses.Last().Plant, Is.Not.Null);
            Assert.That(sim.Execute(new FoundBusiness(Uses.T(sim), "food_plant", tile, 100 * Coin, false, size: 0)).Accepted, Is.False, "one plant");
        }

        // AC-2: each line buys the valley's limit and no more, makes the yield of it, and the day's capacity is never passed.
        [Test]
        public void Lines()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            for (int i = 0; i < 4; i++) Ok(sim, new SetPlantOwn(Uses.T(sim), b.Id, i, 0));
            FoodPlant.Day(sim, b); // a day on the old settings
            FoodPlant.Day(sim, b);
            PlantDay d = b.Plant.Last;
            PlantDef def = b.Plant == null ? null : BusinessRules.TypeOf(sim, b).Plant;
            for (int i = 0; i < 3; i++)
            {
                Assert.That(d.Own[i], Is.EqualTo(0));
                Assert.That(d.Bought[i], Is.EqualTo(def.Lines[i].ValleyGrams), "the valley's whole limit on line " + i);
                Assert.That(d.Made[i], Is.EqualTo(def.Lines[i].Yield.MulRatio(d.Bought[i], 1).RoundToLong()).Within(2), "the yield on line " + i);
            }
            Assert.That(d.Bought[3], Is.EqualTo(500_000), "the neighbours' milk, 500 L");
            Assert.That(d.OwnTotal + d.BoughtTotal, Is.LessThanOrEqualTo(15_000_000));
        }

        // Your own crop goes in by its setting before the valley's, and is not counted against the valley's limit.
        [Test]
        public void OwnCrop()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            int potato = FoodPlant.Good(sim, "potato");
            Ok(sim, new SetPlantOwn(Uses.T(sim), b.Id, 0, 2_000_000));
            FoodPlant.Day(sim, b);
            sim.State.Market.Stock[potato] = 10_000_000;
            FoodPlant.Day(sim, b);
            PlantDay d = b.Plant.Last;
            Assert.That(d.Own[0], Is.EqualTo(2_000_000), "your 2 t by the setting");
            Assert.That(d.Bought[0], Is.EqualTo(3_000_000), "then the valley's 3 t, whatever your own took");
        }

        // A change counts from the next settlement.
        [Test]
        public void ChangeCountsTomorrow()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            FoodPlant.Day(sim, b);
            Ok(sim, new SetPlantLine(Uses.T(sim), b.Id, 0, false));
            Assert.That(b.Plant.On[0], Is.True);
            Assert.That(b.Plant.NextOn[0], Is.False);
            PlantDay before = b.Plant.Last;
            sim.AdvanceTo((Uses.T(sim) / 86_400 + 1) * 86_400 + 19 * 3600 + 60); // the next settlement runs on the old setting, then takes the new
            Assert.That(b.Plant.Last, Is.Not.SameAs(before));
            Assert.That(b.Plant.On[0], Is.False);
            FoodPlant.Day(sim, b);
            Assert.That(b.Plant.Last.Bought[0] + b.Plant.Last.Own[0], Is.EqualTo(0));
        }

        // AC-2: the packed goods' prices follow §3.1 and every line pays before wages at today's prices.
        [Test]
        public void Prices()
        {
            Simulation sim = Uses.Town();
            Assert.That(sim.Config.Game.Market.Goods[FoodPlant.Good(sim, "chips")].BasePrice, Is.EqualTo(Fixed.FromInt(70)));
            Assert.That(sim.Config.Game.Market.Goods[FoodPlant.Good(sim, "cornflakes")].BasePrice, Is.EqualTo(Fixed.FromInt(83)));
            Assert.That(sim.Config.Game.Market.Goods[FoodPlant.Good(sim, "fruit_pulp")].BasePrice, Is.EqualTo(Fixed.FromInt(125)));
            Assert.That(sim.Config.Game.Market.Goods[FoodPlant.Good(sim, "packed_milk")].BasePrice, Is.EqualTo(Fixed.FromInt(82)));
            BusinessTypeDef t = BusinessRules.Defs(sim).Types.First(x => x.IsPlant);
            for (int i = 0; i < 4; i++)
                foreach (int g in t.Plant.Lines[i].Inputs)
                    if (!t.Plant.Lines[i].Neighbours || g == BusinessRules.NeighbourMilkGood(sim))
                        Assert.That(PlantRules.MarginPerKg(sim, t, i, g, 0), Is.GreaterThan(Fixed.Zero), "line " + i + " input " + g);
        }

        // Owner, 2026-12-20: the valley sends a fruit only in its own season; potato and the like come all year.
        [Test]
        public void FruitSeason()
        {
            Simulation sim = Uses.Town();
            int mango = FoodPlant.Good(sim, "mango"), guava = FoodPlant.Good(sim, "guava"), banana = FoodPlant.Good(sim, "banana"), potato = FoodPlant.Good(sim, "potato");
            var seen = new System.Collections.Generic.HashSet<(bool, bool)>();
            for (int i = 0; i < 4; i++)
            {
                var season = (int)Time.Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock);
                Assert.That(PlantRules.InSeason(sim, mango), Is.EqualTo(sim.Config.Game.Farm.Trees[sim.Config.Game.Farm.IndexOfTree("mango")].FruitingSeasons[season]));
                Assert.That(PlantRules.InSeason(sim, guava), Is.EqualTo(sim.Config.Game.Farm.Trees[sim.Config.Game.Farm.IndexOfTree("guava")].FruitingSeasons[season]));
                Assert.That(PlantRules.InSeason(sim, banana), Is.True, "banana all year");
                Assert.That(PlantRules.InSeason(sim, potato), Is.True, "a crop is always there");
                seen.Add((PlantRules.InSeason(sim, mango), PlantRules.InSeason(sim, guava)));
                sim.AdvanceTo(sim.State.Clock.SimTime + sim.Clock.SecondsPerSeason);
            }
            Assert.That(seen.Count, Is.GreaterThan(1), "the seasons differ");
        }

        // AC-3: with the grid stopped the plant makes nothing, the crew is still paid, an alert is raised once.
        [Test]
        public void NoPower()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            FoodPlant.Day(sim, b);
            sim.DrainEvents();
            FoodPlant.Grid(sim, false);
            long cash = b.Ledger.Cash;
            int idles = 0;
            for (int day = 0; day < 6 && idles == 0; day++)
            {
                sim.AdvanceTo((Uses.T(sim) / 86_400 + 1) * 86_400 + 20 * 3600);
                idles += sim.DrainEvents().OfType<PlantIdle>().Count();
            }
            Assert.That(idles, Is.EqualTo(1), "an alert on the first idle hour");
            sim.AdvanceTo((Uses.T(sim) / 86_400 + 1) * 86_400 + 20 * 3600);
            Assert.That(sim.DrainEvents().OfType<PlantIdle>().Count(), Is.EqualTo(0), "once, not each hour or day");
            Assert.That(b.Plant.Idle, Is.True);
            Assert.That(b.Plant.Last.OwnTotal + b.Plant.Last.BoughtTotal, Is.EqualTo(0), "nothing made");
            Assert.That(CrewRules.Paid(sim, b), Is.True, "the crew's wages stand");
            FoodPlant.Grid(sim, true);
            FoodPlant.Day(sim, b);
            Assert.That(b.Plant.Idle, Is.False);
        }

        // AC-4: your kirana and the village keep what they take; the wholesaler pays 0.95 of the market price for the rest.
        [Test]
        public void Selling()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            FoodPlant.Day(sim, b);
            FoodPlant.Day(sim, b);
            int chips = FoodPlant.Good(sim, "chips");
            long made = b.Plant.Last.Made[0];
            Assert.That(made, Is.GreaterThan(0));
            Assert.That(b.Stock[chips], Is.EqualTo(sim.Config.Game.Market.Region.DemandPerDay(chips)).Within(1), "the village's day is kept back, the rest sold");
            Assert.That(b.Plant.Last.Sales, Is.GreaterThan(0));
            // The rest goes to the wholesaler at 0.95 of the regional price: what a day sold is what came out of the stock beyond the village's day.
            long[] before = (long[])b.Stock.Clone();
            FoodPlant.Day(sim, b);
            long expected = 0;
            for (int i = 0; i < b.Plant.Last.Made.Length; i++)
            {
                int good = sim.Config.Game.Businesses.Types[b.Type].Plant.Lines[i].Output;
                long sold = before[good] + b.Plant.Last.Made[i] - b.Stock[good];
                Assert.That(sold, Is.GreaterThanOrEqualTo(0));
                if (sold > 0) expected += BusinessRules.SalePrice(sim, b, MarketRules.Value(sim, good, sold, MarketRules.RegionalPrice(sim, good) * sim.Config.Game.Businesses.Types[b.Type].Plant.WholesaleShare));
            }
            Assert.That(sim.Config.Game.Businesses.Types[b.Type].Plant.WholesaleShare, Is.EqualTo(Fixed.Parse("0.95")));
            Assert.That(b.Plant.Last.Sales, Is.EqualTo(expected).Within(expected / 20), "the day's sales are the wholesaler's 0.95 on what left the stock");
        }

        // AC-4: with your own kirana open, the plant keeps back what the kirana puts out before it sells the rest to the wholesaler.
        [Test]
        public void SellingKeepsYourShopsFirst()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            int chips = FoodPlant.Good(sim, "chips");
            long village = sim.Config.Game.Market.Region.DemandPerDay(chips);
            FoodPlant.Day(sim, b);
            Assert.That(ShopRules.YourShopsNeed(sim, chips), Is.EqualTo(0), "no shop yet");
            Assert.That(b.Stock[chips], Is.EqualTo(village).Within(1), "only the village's day is kept");
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "kirana", InvoiceTests.FreeTile(sim), 200_000 * Coin, false));
            Business.Business shop = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, shop);
            sim.AdvanceTo(shop.ReadyAt + 3600);
            for (int d = 0; d < 3; d++) FoodPlant.Day(sim, b);
            Assert.That(b.Stock[chips], Is.GreaterThanOrEqualTo(village + ShopRules.YourShopsNeed(sim, chips) - 1), "the village's day and your kirana's are kept back before the wholesaler");
        }

        // AC-11: the plant's state round-trips through a save and the hash.
        [Test]
        public void Saved()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            Ok(sim, new SetPlantOwn(Uses.T(sim), b.Id, 2, 2_000_000));
            Ok(sim, new SetPlantLine(Uses.T(sim), b.Id, 3, false));
            FoodPlant.Day(sim, b);
            var loaded = Saves.SaveCodec.Read(Saves.SaveCodec.Write(sim.State, sim.Config, TestSim.Wall0), sim.Config);
            Business.Business c = loaded.State.Businesses.Businesses.Last();
            Assert.That(c.Plant.NextOn, Is.EqualTo(b.Plant.NextOn));
            Assert.That(c.Plant.NextOwn, Is.EqualTo(b.Plant.NextOwn));
            Assert.That(c.Plant.Last.Bought, Is.EqualTo(b.Plant.Last.Bought));
            Assert.That(loaded.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
