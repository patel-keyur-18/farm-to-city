using System;
using NUnit.Framework;
using Sim.Core.Market;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>Paddy (the harvest) and Rice (milled), spec 038 §3.2 (G4, G8, G11).</summary>
    public class PaddyTests
    {
        private static Simulation Farm()
        {
            Simulation sim = TestSim.NewFarm(7, game: TestContent.Game());
            Array.Clear(sim.State.Market.Stock, 0, sim.State.Market.Stock.Length);
            return sim;
        }

        private static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }

        // AC-3: with no Rice in store the kitchen husks your paddy by itself: 0.67 kg of Rice a kg, worth Rice's price.
        [Test]
        public void KitchenHusks()
        {
            Simulation sim = Farm();
            int paddy = Good(sim, "rice"), rice = Good(sim, "rice_milled");
            sim.State.Market.Stock[paddy] = 10_000;

            sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);

            Assert.That(sim.State.Market.Stock[paddy], Is.EqualTo(0), "a day's food takes all 10 kg");
            long asRice = MarketRules.Value(sim, rice, 6_667, MarketRules.Floor(sim, rice)); // 9.95 kg left after the day's spoilage, × 0.67
            Assert.That(sim.State.Farm.Founder.HomeUseSeason, Is.EqualTo(asRice).Within(5).Percent);
        }

        // AC-3: stored Rice is eaten before any paddy is husked.
        [Test]
        public void RiceBeforePaddy()
        {
            Simulation sim = Farm();
            int paddy = Good(sim, "rice"), rice = Good(sim, "rice_milled");
            sim.State.Market.Stock[paddy] = 10_000;
            sim.State.Market.Stock[rice] = 500_000;

            sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);

            Assert.That(sim.State.Market.Stock[rice], Is.LessThan(497_000), "eaten");
            Assert.That(sim.State.Market.Stock[paddy], Is.GreaterThan(9_900), "only the day's spoilage");
        }

        // AC-3: with neither Rice nor paddy in store nothing is eaten from it (the living cost buys the food, as before).
        [Test]
        public void NeitherEatsNothing()
        {
            Simulation sim = Farm();

            sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);

            Assert.That(sim.State.Farm.Founder.HomeUseSeason, Is.Zero, "no home use with an empty store");
            Assert.That(sim.State.Market.Stock[Good(sim, "rice")] + sim.State.Market.Stock[Good(sim, "rice_milled")], Is.Zero);
        }

        // G11: Rice follows paddy's season and mustard oil follows mustard's; bran and oil cake stay flat.
        [Test]
        public void MilledPricesFollowTheirCrop()
        {
            var region = TestContent.Game().Market.Region;
            var market = TestContent.Game().Market;
            for (int s = 0; s < 4; s++)
            {
                Assert.That(region.SeasonalFactor(market.IndexOf("rice_milled"), s), Is.EqualTo(region.SeasonalFactor(market.IndexOf("rice"), s)), "season " + s);
                Assert.That(region.SeasonalFactor(market.IndexOf("mustard_oil"), s), Is.EqualTo(region.SeasonalFactor(market.IndexOf("mustard"), s)), "season " + s);
                Assert.That(region.SeasonalFactor(market.IndexOf("oil_cake"), s), Is.EqualTo(Maths.Fixed.One), "season " + s);
            }
        }
    }
}
