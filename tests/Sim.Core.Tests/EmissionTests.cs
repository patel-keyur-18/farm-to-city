using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>Smoke and noise from every source (spec 042 §3.3, §3.4, US-312; AC-5, AC-7): bands, caps, the pollution limits and what they cost.</summary>
    public class EmissionTests
    {
        private static int At(Simulation sim, int from, int metres)
        {
            return sim.State.Land.Tiles.First(t => t.Terrain != Terrain.River && CoverageRules.Metres(sim, t.Id, from) == metres).Id;
        }

        private static void Limits(Simulation sim, bool on)
        {
            PolicyState s = PolicyRules.Of(sim, PolicyId.Pollution);
            s.Status = on ? PolicyStatus.Active : PolicyStatus.None;
            s.PaidCloses = on ? 5 : 0;
            s.EnactedPeriod = on ? sim.Period : -1;
        }

        // AC-5: an effect is full within a third of the reach, 0.6 to two thirds, 0.3 to the edge, none beyond; smoke and noise alike.
        [Test]
        public void Bands()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            Assert.That(SmokeRules.Sources(sim).Count, Is.EqualTo(1), "the plant and nothing else (the grid has replaced the generator)");
            Assert.That(SmokeRules.Def(sim).Source("food_plant").Reach, Is.EqualTo(300));
            (int metres, string smoke, string noise)[] cases = { (0, "0.06", "0.04"), (100, "0.06", "0.04"), (200, "0.036", "0.024"), (300, "0.018", "0.012"), (400, "0", "0") };
            foreach ((int m, string smoke, string noise) in cases)
            {
                int tile = At(sim, b.TileId, m);
                Assert.That(SmokeRules.LandValue(sim, tile, out _), Is.EqualTo(Fixed.Parse(smoke)), m + " m: smoke");
                Assert.That(SmokeRules.NoiseLandValue(sim, tile, out _), Is.EqualTo(Fixed.Parse(noise)), m + " m: noise");
            }
            Assert.That(LandValueRules.Parts(sim, At(sim, b.TileId, 200)).Select(p => p.Key), Does.Contain("smoke").And.Contain("noise"), "both are parts of the land value");
            Assert.That(SmokeRules.Step(sim, b.TileId), Is.EqualTo(4), "the centre: smoke is 0.6 of its cap, noise 0.8 of its own, and the worse is a step 4 of 5");
            Assert.That(SmokeRules.Step(sim, At(sim, b.TileId, 400)), Is.EqualTo(0), "clean");
        }

        // AC-5: an acre never loses more than the cap in smoke or in noise, a home never more than the health and happiness caps; the caps are one number each.
        [Test]
        public void Caps()
        {
            Simulation sim = Uses.Town();
            TownshipTests.Families(sim, 1);
            Business.Business b = FoodPlant.Open(sim);
            SmokeDef d = SmokeRules.Def(sim);
            Household home = sim.State.Citizens.Households[0];
            var house = new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = b.TileId };
            sim.State.Land.Buildings.Add(house);
            home.HomeId = house.Id;
            Assert.That(SmokeRules.Health(sim, home), Is.EqualTo(Fixed.Parse("0.04")));
            Assert.That(SmokeRules.Happiness(sim, home), Is.EqualTo(Fixed.One));
            d.LandValueCap = Fixed.Parse("0.03"); d.NoiseLandValueCap = Fixed.Parse("0.01"); d.HealthCap = Fixed.Parse("0.02"); d.HappinessCap = Fixed.Parse("0.5");
            Assert.That(SmokeRules.LandValue(sim, b.TileId, out _), Is.EqualTo(Fixed.Parse("0.03")), "smoke is held to its cap");
            Assert.That(SmokeRules.NoiseLandValue(sim, b.TileId, out _), Is.EqualTo(Fixed.Parse("0.01")), "noise to its own");
            Assert.That(SmokeRules.Health(sim, home), Is.EqualTo(Fixed.Parse("0.02")));
            Assert.That(SmokeRules.Happiness(sim, home), Is.EqualTo(Fixed.Parse("0.5")));
        }

        // G15: a source pollutes while it stands open: not while it is being built, not once it is closed.
        [Test]
        public void OnlyWhileOpen()
        {
            Simulation sim = Uses.Town();
            FoodPlant.Grid(sim, true);
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new Commands.LeaseEstatePlot(Uses.T(sim), "est1"));
            Ok(sim, new Commands.FoundBusiness(Uses.T(sim), "food_plant", Uses.Tile(sim, "est1"), 4_000_000 * Coin, false, size: 0));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Building));
            Assert.That(SmokeRules.Sources(sim), Is.Empty, "going up: nothing yet");
            Assert.That(SmokeRules.LandValue(sim, b.TileId, out _), Is.EqualTo(Fixed.Zero));
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            Assert.That(SmokeRules.Sources(sim).Count, Is.EqualTo(1));
            b.Status = BusinessStatus.Closed;
            Assert.That(SmokeRules.Sources(sim), Is.Empty, "closed: the acres are clean again");
        }

        // AC-5, AC-7: the limits cut every source to half (the caps are not halved); with no policy or while it is paused nothing changes.
        [Test]
        public void LimitsHalveEverySource()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            int tile = At(sim, b.TileId, 200);
            Assert.That(SmokeRules.Cut(sim), Is.EqualTo(Fixed.One));
            Fixed smoke = SmokeRules.LandValue(sim, tile, out _), noise = SmokeRules.NoiseLandValue(sim, tile, out _);
            Limits(sim, true);
            Assert.That(SmokeRules.Cut(sim), Is.EqualTo(Fixed.Parse("0.5")));
            Assert.That(SmokeRules.LandValue(sim, tile, out _), Is.EqualTo(smoke / Fixed.FromInt(2)));
            Assert.That(SmokeRules.NoiseLandValue(sim, tile, out _), Is.EqualTo(noise / Fixed.FromInt(2)));
            PolicyRules.Of(sim, PolicyId.Pollution).Status = PolicyStatus.Paused;
            Assert.That(SmokeRules.Cut(sim), Is.EqualTo(Fixed.One), "paused: no effect");
            var e = SmokeRules.Limits(sim);
            Assert.That((e.Sources, e.Inspector), Is.EqualTo((1, MarketRulesIndexed(sim, 2_000 * Coin))), "the inspector, the town's cost");
        }

        private static long MarketRulesIndexed(Simulation sim, long amount) { return Market.MarketRules.Indexed(sim, amount); }

        // AC-7: each polluting business of yours pays 5% of its season's sales at the close from its own cash, as Compliance in its books, and is never closed by it.
        [Test]
        public void ComplianceAtTheClose()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            Limits(sim, true);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 50_000_000 * Coin), new Posting(Account.GiftsFromFounder, -50_000_000 * Coin));
            long sales = 400_000 * Coin;
            b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, sales), new Posting(Account.Sales, -sales));
            Assert.That(SmokeRules.Compliance(sim, b), Is.GreaterThanOrEqualTo(Money.MulRate(sales, Fixed.Parse("0.05"))), "at least 5% of what it sold");
            Assert.That(SmokeRules.ComplianceEstimate(sim, b), Is.GreaterThan(0));
            int reports = b.Reports.Count;
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(b.Reports.Count, Is.EqualTo(reports + 1));
            BusinessReport r = b.Reports.Last();
            long soldIn = -(r.Balance(Account.Sales) + r.Balance(Account.ServiceIncome));
            Assert.That(r.Balance(Account.Compliance), Is.EqualTo(Money.MulRate(soldIn, Fixed.Parse("0.05"))), "5% of the season's sales, on its own books");
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Open), "a cost never closes a firm");
            Limits(sim, false);
            Assert.That(SmokeRules.Compliance(sim, b), Is.EqualTo(0), "no policy, no compliance");
        }

        // AC-7: a business that sold nothing pays nothing.
        [Test]
        public void NoSalesNoCompliance()
        {
            Simulation sim = Uses.Town();
            Business.Business b = FoodPlant.Open(sim);
            Limits(sim, true);
            Assert.That(-(b.Ledger.Balance(Account.Sales) + b.Ledger.Balance(Account.ServiceIncome)), Is.LessThanOrEqualTo(0), "a plant just opened has sold nothing");
            Assert.That(SmokeRules.Compliance(sim, b), Is.EqualTo(0));
        }
    }
}
