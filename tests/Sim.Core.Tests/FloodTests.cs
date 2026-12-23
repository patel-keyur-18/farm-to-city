using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Time;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>River floods and the embankment (spec 043 §3.3, US-318, ADR 0278; AC-4).</summary>
    public class FloodTests
    {
        private const long Day = 86_400;

        private static int Def(Simulation sim, string id) { return EventRules.Def(sim).IndexOf(id); }

        private static PendingEvent Warn(Simulation sim)
        {
            EventRules.Raise(sim, EventRules.State(sim), Def(sim, "flood"), 0, 0, 0, sim.State.Clock.SimTime, true);
            return EventRules.State(sim).Waiting.Last();
        }

        private static void Strike(Simulation sim, bool prepare = false)
        {
            PendingEvent p = Warn(sim);
            if (prepare) { CashTo(sim, 5_000_000 * Coin); Ok(sim, new AnswerEvent(sim.State.Clock.SimTime, p.Id, 1)); }
            sim.AdvanceTo(p.ExpiresAt + 60);
        }

        // G15: the low ground within 3 acres of the river, never hills or forest; your inherited land stays dry.
        [Test]
        public void Plain()
        {
            Simulation sim = Uses.Town();
            Assert.That(FloodRules.OnPlain(sim, 279), Is.True, "the treatment plot, on the bank");
            Assert.That(FloodRules.OnPlain(sim, 84), Is.False, "your home field");
            foreach (Tile t in sim.State.Land.Tiles)
                if (t.Terrain == Terrain.Hill || t.Terrain == Terrain.Forest || t.Terrain == Terrain.River) Assert.That(FloodRules.OnPlain(sim, t.Id), Is.False, t.Id.ToString());
        }

        private static Household FamilyOn(Simulation sim, int tile, int flat, HouseLayout layout)
        {
            var b = new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = tile, Cost = 1, Layout = layout };
            sim.State.Land.Buildings.Add(b);
            var x = new Household { Id = sim.State.Citizens.NextHouseholdId++, HomeId = b.Id, Flat = flat, Savings = 100_000 };
            sim.State.Citizens.Households.Add(x);
            return x;
        }

        private static int PlainTile(Simulation sim) { return sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Farm && FloodRules.OnPlain(sim, t.Id)).Id; }

        // Ground-floor families lose a tenth of their savings (half with Prepare); upstairs and dry land lose nothing.
        [TestCase(false, 90_000)]
        [TestCase(true, 95_000)]
        public void GroundFloorFamilies(bool prepare, long left)
        {
            Simulation sim = Uses.Town();
            int plain = PlainTile(sim);
            Household ground = FamilyOn(sim, plain, 0, HouseLayout.OneFamily);
            Household up = FamilyOn(sim, plain, 3, HouseLayout.Flats);
            Household dry = FamilyOn(sim, 84, 0, HouseLayout.OneFamily);
            Strike(sim, prepare);
            Assert.That(ground.Savings, Is.EqualTo(left));
            Assert.That(up.Savings, Is.EqualTo(100_000));
            Assert.That(dry.Savings, Is.EqualTo(100_000));
        }

        // A business on the plain (the square's stall among them) loses half its stock and shuts 2 days; with Prepare, half of each (ADR 0279).
        [TestCase(false, 48_500, 2)] // the morning's spoilage (3% of potato) comes first, then half
        [TestCase(true, 72_750, 1)] // prepared: a quarter
        public void BusinessesShutAndLoseStock(bool prepare, long stockLeft, int days)
        {
            Simulation sim = Uses.Town();
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "veg_stall", 0, 500_000 * Coin, false, pitch: 0));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            Assert.That(FloodRules.OnPlain(sim, b.TileId), Is.True, "the square");
            int potato = sim.Config.Game.Market.IndexOf("potato");
            PendingEvent p = Warn(sim);
            if (prepare) Ok(sim, new AnswerEvent(sim.State.Clock.SimTime, p.Id, 1));
            sim.AdvanceTo(p.ExpiresAt - 60);
            b.Stock[potato] = 100_000; b.StockCost[potato] = 1000;
            sim.AdvanceTo(p.ExpiresAt + 60);
            Assert.That(b.Stock[potato], Is.EqualTo(stockLeft));
            Assert.That(EventRules.Shut(sim, b), Is.True);
            sim.State.Township.Events.Effects.RemoveAll(e => e.Def != Def(sim, "flood")); // another card may also pause it: only the flood's counts
            sim.AdvanceTo(p.ExpiresAt + days * Day + 3600);
            Assert.That(sim.State.Township.Events.Effects.Any(e => e.Def == Def(sim, "flood") && e.Kind == EventEffect.Shut && e.Until > sim.State.Clock.SimTime), Is.False);
        }

        // Sown fields on the plain lose 20% of the standing crop; off it nothing.
        [TestCase(false, 80)]
        [TestCase(true, 90)]
        public void SownFields(bool prepare, int health)
        {
            Simulation sim = Uses.Town();
            Uses.Own(sim, "ee1");
            int wet = sim.Config.Game.Map.Parcels[Uses.Id(sim, "ee1")].Tiles.First(t => FloodRules.OnPlain(sim, t));
            CashTo(sim, 5_000_000 * Coin);
            PendingEvent p = Warn(sim);
            if (prepare) Ok(sim, new AnswerEvent(sim.State.Clock.SimTime, p.Id, 1));
            sim.AdvanceTo(p.ExpiresAt - 3600); // sown an hour before: radish takes two
            Ok(sim, new Sow(sim.State.Clock.SimTime, wet, "radish", Farm.SeedSource.Certified, "none"));
            Ok(sim, new Sow(sim.State.Clock.SimTime, 84, "radish", Farm.SeedSource.Certified, "none"));
            sim.AdvanceTo(p.ExpiresAt + 60);
            Assert.That(sim.State.Farm.CropOn(wet).EventHealth.MulRatio(100, 1).RoundToLong(), Is.EqualTo(health));
            Assert.That(sim.State.Farm.CropOn(84).EventHealth, Is.EqualTo(Fixed.One));
        }

        // G18: the district builds the embankment, your town pays 40%; with it each loss is a quarter and the plants keep working.
        [Test]
        public void Embankment()
        {
            Simulation sim = Uses.Town();
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 1_000_000 * Coin), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.GiftsFromFounder, -1_000_000 * Coin));
            long before = sim.State.Treasury.Cash;
            Ok(sim, new CommissionWorks(sim.State.Clock.SimTime, "embankment"));
            Assert.That(before - sim.State.Treasury.Cash, Is.EqualTo(MarketRules.Indexed(sim, 200_000 * Coin)).Within(Coin), "the town's 40%");
            sim.AdvanceTo(sim.State.Clock.SimTime + 4 * Day + 60);
            Assert.That(FloodRules.Protects(sim), Is.True);
            Household ground = FamilyOn(sim, PlainTile(sim), 0, HouseLayout.OneFamily);
            Strike(sim);
            Assert.That(ground.Savings, Is.EqualTo(97_500), "a quarter of 10%");
        }

        // G16: without the embankment the treatment and sewage plants stop for 2 days; public buildings are unharmed.
        [Test]
        public void PlantsStop()
        {
            Simulation sim = Uses.Town();
            typeof(TownshipState).GetProperty("UtilitiesBuilt").GetSetMethod(true).Invoke(sim.State.Township,
                new object[] { (1 << UtilityDef.Grid) | (1 << UtilityDef.Sewage) | (1 << UtilityDef.Drains) });
            Assert.That(UtilityRules.Working(sim, UtilityDef.Sewage), Is.True);
            Assert.That(UtilityRules.StandingBy(sim, UtilityDef.Drains), Is.True);
            PendingEvent p = Warn(sim);
            sim.AdvanceTo(p.ExpiresAt + 60);
            Assert.That(UtilityRules.Working(sim, UtilityDef.Sewage), Is.False);
            Assert.That(UtilityRules.StandingBy(sim, UtilityDef.Drains), Is.False, "the drains take over (ADR 0275)");
            sim.AdvanceTo(p.ExpiresAt + 2 * Day + 3600);
            Assert.That(UtilityRules.Working(sim, UtilityDef.Sewage), Is.True);
        }

        /// <summary>A Town where a flood comes every Monsoon morning and a recession every other morning they may.</summary>
        internal static Simulation Certain()
        {
            Simulation sim = EventEngineTests.Town(minor: "0", major: "0", edit: (f, j) => f == "events.json" ? j.Replace("\"chance\": 0.10", "\"chance\": 1").Replace("\"chance\": 0.03", "\"chance\": 1") : j);
            Ok(sim, new DebugNextEra());
            sim.DrainEvents();
            return sim;
        }

        private static bool River(Simulation sim, SimEvent e)
        {
            return e is DisasterWarned w && w.Def == Def(sim, "flood") || e is EventRaised r && r.Def == Def(sim, "recession");
        }

        // AC-4: never while you are away; the roll comes on your return (ADR 0154).
        [Test]
        public void NeverWhileAway()
        {
            Simulation sim = Certain();
            var backs = new System.Collections.Generic.List<long>();
            int came = 0;
            for (int i = 0; i < 20; i++)
            {
                long back = sim.State.Clock.SimTime + 2 * Day + 5 * 3600;
                Ok(sim, new AdvanceTo(back, AdvanceMode.Away));
                backs.Add(back);
                foreach (SimEvent e in sim.DrainEvents())
                    if (River(sim, e)) { came++; Assert.That(backs, Does.Contain(e.SimTime), "only at a return"); }
            }
            Assert.That(came, Is.GreaterThan(0));
        }

        // AC-5, the mercy rules: one major a season, and no flood while another disaster is warned.
        [Test]
        public void MercyRules()
        {
            Simulation sim = Certain();
            var seasons = new System.Collections.Generic.List<long>();
            for (int day = 0; day < 48; day++)
            {
                sim.AdvanceTo(sim.State.Clock.SimTime + Day);
                seasons.AddRange(sim.DrainEvents().Where(e => River(sim, e)).Select(e => e.SimTime / sim.Clock.SecondsPerSeason));
            }
            Assert.That(seasons, Is.Not.Empty);
            Assert.That(seasons, Is.Unique, "one a season");

            Simulation busy = Certain();
            EventRules.State(busy).DisasterDef = Def(busy, "fire");
            EventRules.State(busy).DisasterStrikeAt = long.MaxValue;
            for (int day = 0; day < 32; day++) busy.AdvanceTo(busy.State.Clock.SimTime + Day);
            Assert.That(busy.DrainEvents().OfType<DisasterWarned>().Where(w => w.Def == Def(busy, "flood")), Is.Empty, "one disaster at a time");
        }

        // G19: floods come only in the Monsoon, warned 48 hours ahead; some come over ten years.
        [Test]
        public void OnlyInTheMonsoon()
        {
            Simulation sim = Uses.Town();
            int floods = 0;
            for (int day = 0; day < 160; day++)
            {
                sim.AdvanceTo(sim.State.Clock.SimTime + Day);
                foreach (SimEvent e in sim.DrainEvents())
                    if (e is DisasterWarned w && w.Def == Def(sim, "flood"))
                    {
                        floods++;
                        Assert.That(Calendar.SeasonAt(w.SimTime, sim.Clock), Is.EqualTo(Season.Monsoon));
                        Assert.That(w.StrikeAt - w.SimTime, Is.GreaterThan(30 * 3600L), "warned");
                    }
            }
            Assert.That(floods, Is.GreaterThan(0), "10% a Monsoon morning over ten years");
        }
    }

    /// <summary>A recession (spec 043 §3.3, ADR 0278 G17; AC-5): only what you sell falls, 8%, for 2 seasons.</summary>
    public class RecessionTests
    {
        [Test]
        public void Effect()
        {
            Simulation sim = Uses.Town();
            int wheat = sim.Config.Game.Market.IndexOf("wheat"), seed = sim.Config.Game.Market.IndexOf("seed_wheat");
            Fixed sell = MarketRules.RegionalPrice(sim, wheat), buy = MarketRules.RegionalPrice(sim, seed);
            EventRules.StartRecession(sim, EventRules.State(sim), sim.State.Clock.SimTime);
            Assert.That(MarketRules.RegionalPrice(sim, wheat), Is.EqualTo(sell * Fixed.FromRatio(92, 100)));
            Assert.That(MarketRules.RegionalPrice(sim, seed), Is.EqualTo(buy), "seed costs the same");
            Assert.That(EventRules.ShopRise(sim), Is.EqualTo(Fixed.FromRatio(-8, 100)));
            long ends = sim.State.Clock.SimTime + 2 * sim.Clock.SecondsPerSeason;
            sim.AdvanceTo(ends + 3600);
            Assert.That(EventRules.RecessionOn(sim), Is.False);
        }

        // "Only what you sell falls, costs stay the same" (the owner, ADR 0278 G17): your own businesses' buying is a cost.
        [Test]
        public void YourBusinessesBuyAtTheUsualPrices()
        {
            Simulation usual = Uses.Town(), slump = Uses.Town();
            int wheat = usual.Config.Game.Market.IndexOf("wheat"), potato = usual.Config.Game.Market.IndexOf("potato");
            EventRules.StartRecession(slump, EventRules.State(slump), slump.State.Clock.SimTime);
            long next = (usual.State.Clock.SimTime / 86_400 + 1) * 86_400 + 7 * 3600;
            usual.AdvanceTo(next);
            slump.AdvanceTo(next);
            Assert.That(MarketRules.Floor(slump, wheat), Is.LessThan(MarketRules.Floor(usual, wheat)), "what you sell falls");
            Assert.That(MarketRules.Ceiling(slump, wheat).MulRatio(1000, 1).RoundToLong(), Is.EqualTo(MarketRules.Ceiling(usual, wheat).MulRatio(1000, 1).RoundToLong()).Within(1), "what your mill pays");
            Assert.That(MarketRules.Uncut(slump, slump.State.Market.Price[potato], potato).MulRatio(1000, 1).RoundToLong(),
                Is.EqualTo(usual.State.Market.Price[potato].MulRatio(1000, 1).RoundToLong()).Within(2), "what your stall pays at the mandi");
            Assert.That(ShopRules.Reference(slump, ShopKind.Veg, potato).MulRatio(1000, 1).RoundToLong(),
                Is.EqualTo(ShopRules.Reference(usual, ShopKind.Veg, potato).MulRatio(1000, 1).RoundToLong()).Within(2), "shoppers spend less; the price on your stall holds");
        }

        [Test]
        public void NeverTwoAtOnce_AndItComesNowAndThen()
        {
            Simulation sim = Uses.Town();
            int n = 0;
            for (int day = 0; day < 320; day++)
            {
                sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);
                n += sim.DrainEvents().OfType<EventRaised>().Count(e => e.Def == EventRules.Def(sim).IndexOf("recession"));
                Assert.That(sim.State.Township.Events.Effects.Count(x => x.Kind == EventEffect.Recession), Is.LessThanOrEqualTo(1));
            }
            Assert.That(n, Is.InRange(1, 12), "about one in three years over twenty");
        }
    }
}
