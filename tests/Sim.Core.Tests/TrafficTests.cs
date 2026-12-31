using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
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
    /// <summary>US-328 (spec 053 §3.5, §3.6; AC-8 to AC-10): the six roads clear, busy or jammed, what a jam costs, and an avenue.</summary>
    public class TrafficTests
    {
        private const int Main = 0, Lane = 1, Farm = 2;

        internal static Simulation City(long treasury = 3_000_000)
        {
            Simulation sim = MillKit.City();
            sim.State.Township.Politics.NextPoll = long.MaxValue / 2;
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, treasury * Coin), new Posting(Account.GiftsFromFounder, -treasury * Coin));
            sim.AdvanceTo(Uses.T(sim) + 3600);
            for (int i = 0; i < RoadWayRules.Count(sim); i++) if (RoadWayRules.Of(sim, i).Status != WayStatus.Paved) RoadWayRules.SetPaved(sim, i, false);
            sim.DrainEvents();
            return sim;
        }

        /// <summary>The next close with the lane this full by lorries alone, over what its people fill.</summary>
        internal static void Close(Simulation sim, int anAcre, bool away = false)
        {
            TrafficDef d = TrafficRules.Def(sim);
            RoadWayState w = RoadWayRules.Of(sim, Lane);
            long people = System.Math.Max(0, anAcre * 8L - TrafficRules.People(sim)[Lane] + 4);
            w.Hauled = people * d.LoadGrams * sim.Clock.DaysPerSeason / d.LoadPeople;
            sim.State.Township.Events.Waiting.Clear();
            long to = TreasuryTests.NextClose(sim) + 60 - Uses.T(sim);
            if (away) sim.AdvanceAway(to, to, false); else sim.AdvanceTo(Uses.T(sim) + to);
        }

        // AC-8: every person counts on the nearest road, a lorry load a day as ten; 465 people over the village lane's 8 acres are 58 an acre, and 29 with your buses on it.
        [Test]
        public void Load()
        {
            Simulation sim = City();
            TrafficDef d = TrafficRules.Def(sim);
            Assert.That(TrafficRules.Of(sim, Lane, 465, 0, false).AnAcre, Is.EqualTo(58));
            Assert.That(TrafficRules.Of(sim, Lane, 465, 0, true).AnAcre, Is.EqualTo(29));
            TrafficRules.Load farm = TrafficRules.Of(sim, Farm, 180, d.LoadGrams * 4, false);
            Assert.That((farm.AnAcre, farm.LorryPeople, farm.Lorries), Is.EqualTo((63, 10L, Fixed.One)), "a load a day takes the room of ten");

            int before = TrafficRules.People(sim)[Lane], all = TrafficRules.People(sim).Sum();
            var house = new Building { Id = sim.State.Land.NextBuildingId++, Def = sim.Config.Game.Population.House, TileId = RoadWayRules.Def(sim).Roads[Lane].Tiles[2] };
            sim.State.Land.Buildings.Add(house);
            Household home = AddFamily(sim, house.Id, 30, 28, 4);
            Assert.That((TrafficRules.People(sim)[Lane] - before, TrafficRules.People(sim).Sum() - all), Is.EqualTo((home.Members.Count, home.Members.Count)), "on its nearest road and no other");

            Simulation town = SolarKit.Town();
            Assert.That((TrafficRules.On(town), TrafficRules.Step(town, Lane)), Is.EqualTo((false, 0)), "from the City");
        }

        // A business's load counts on each named road between it and the highway, once.
        [Test]
        public void Lorries()
        {
            Simulation sim = City();
            Business.Business mill = MillKit.Open(sim);
            var route = HaulageRules.Route(sim, mill.TileId);
            int[] used = route.Select(t => RoadWayRules.OfTile(sim, t)).Where(r => r >= 0).Distinct().ToArray();
            Assert.That(used, Is.Not.Empty);
            long[] before = Enumerable.Range(0, 6).Select(i => RoadWayRules.Of(sim, i).Hauled).ToArray();
            HaulageRules.Charge(sim, mill, 8_000_000);
            for (int i = 0; i < 6; i++) Assert.That(RoadWayRules.Of(sim, i).Hauled - before[i], Is.EqualTo(used.Contains(i) ? 8_000_000L : 0L), "road " + i);
        }

        // AC-8: a step a season; a road that jams was busy for a season first; a worse step waits while you are away and lands when you are back; a better one doesn't wait.
        [Test]
        public void Steps()
        {
            Simulation sim = City();
            Close(sim, 90);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Busy), "never straight to a jam");
            TrafficChanged e = sim.DrainEvents().OfType<TrafficChanged>().Single(x => x.Road == Lane);
            Assert.That((e.Step, e.Worse), Is.EqualTo((1, true)));
            Close(sim, 59);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Busy));
            Close(sim, 60);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Jammed));
            Close(sim, 0);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Busy), "and a step back at a time");
            Close(sim, 0);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Clear));

            RoadWayRules.Of(sim, Lane).Traffic = TrafficRules.Busy;
            sim.DrainEvents();
            Close(sim, 80, away: true);
            var told = sim.DrainEvents();
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Jammed), "it lands when you are back");
            Assert.That(told.FindIndex(x => x is TrafficChanged t && t.Road == Lane), Is.InRange(0, told.FindIndex(x => x is AwayAdvanceCompleted)), "before the away report");
            Assert.That(told.OfType<TrafficChanged>().Single(x => x.Road == Lane).SimTime, Is.EqualTo(sim.State.Clock.SimTime), "not while you were away");
            Close(sim, 0, away: true);
            Assert.That(TrafficRules.Step(sim, Lane), Is.EqualTo(TrafficRules.Busy), "a better step doesn't wait");
        }

        // AC-8: your buses halve the people of the roads they serve.
        [Test]
        public void Buses()
        {
            Simulation sim = City();
            Business.Business b = BusKit.Open(sim);
            Assert.That(TrafficRules.Served(sim, Lane), Is.EqualTo(BusRules.Working(sim, b) && BusRules.Has(b.Bus.Roads, Lane)));
            Assert.That(TrafficRules.Served(sim, Lane), Is.True, "they start on the old village's lane");
            int people = TrafficRules.People(sim)[Lane];
            Assert.That(TrafficRules.Today(sim, Lane).AnAcre, Is.EqualTo(TrafficRules.Of(sim, Lane, people, RoadWayRules.Of(sim, Lane).HauledLast, true).AnAcre));
        }

        // AC-9: a jam makes haulage a quarter dearer and bus trips a quarter fewer; the trader, the travellers and the land beside it are as they were.
        [Test]
        public void Jammed()
        {
            Simulation sim = City();
            Business.Business b = BusKit.Open(sim);
            Fixed haul = RoadWayRules.HaulageFactor(sim, Main), trader = RoadWayRules.TraderFactor(sim), land = RoadWayRules.LandValueGain(sim, Main);
            long travellers = TravellerRules.PerGameDay(sim), trips = BusRules.Trips(sim, 1, 1 << Lane), cash = sim.State.Treasury.Cash;
            RoadWayRules.Of(sim, Main).Traffic = RoadWayRules.Of(sim, Lane).Traffic = TrafficRules.Busy;
            Assert.That((RoadWayRules.HaulageFactor(sim, Main), BusRules.Trips(sim, 1, 1 << Lane)), Is.EqualTo((haul, trips)), "busy costs nothing");
            RoadWayRules.Of(sim, Main).Traffic = RoadWayRules.Of(sim, Lane).Traffic = TrafficRules.Jammed;
            Assert.That(RoadWayRules.HaulageFactor(sim, Main), Is.EqualTo(haul * Fixed.Parse("1.25")));
            Assert.That(BusRules.Trips(sim, 1, 1 << Lane), Is.EqualTo((trips * 3) / 4).Within(1L));
            Assert.That((RoadWayRules.TraderFactor(sim), RoadWayRules.LandValueGain(sim, Main), TravellerRules.PerGameDay(sim)), Is.EqualTo((trader, land, travellers)));
            Assert.That(b.Status, Is.EqualTo(BusinessStatus.Open));
        }

        // AC-10: 15,000 an acre; the town's 30% and four days, or all of it at once; six hours an acre; twice the room, the upkeep and the renewal.
        [Test]
        public void Avenue()
        {
            Simulation sim = City();
            long price = MarketRules.Indexed(sim, 120_000 * Coin), cash = sim.State.Treasury.Cash, upkeep = RoadWayRules.Upkeep(sim, Lane), renewal = RoadWayRules.RenewalCost(sim, Lane);
            RoadWayRules.Of(sim, Lane).Traffic = TrafficRules.Busy;
            Ok(sim, new WidenRoad(Uses.T(sim), Lane, false));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(Money.MulRate(price, Fixed.Parse("0.30"))));
            Assert.That(sim.Execute(new WidenRoad(Uses.T(sim), Lane, true)).Reason, Is.EqualTo(RejectReason.RoadBusy));
            long asked = Uses.T(sim);
            sim.AdvanceTo(asked + 4 * 86400 - 60);
            Assert.That(RoadWayRules.Of(sim, Lane).Widening, Is.EqualTo(TrafficRules.Waiting));
            sim.AdvanceTo(asked + 4 * 86400 + 47 * 3600);
            Assert.That((RoadWayRules.Of(sim, Lane).Widening, RoadWayRules.Paved(sim, Lane)), Is.EqualTo((TrafficRules.Building, true)), "8 acres: 48 hours, and it stays open");
            sim.DrainEvents();
            sim.AdvanceTo(asked + 4 * 86400 + 48 * 3600 + 60);
            Assert.That(sim.DrainEvents().OfType<AvenueOpened>().Single().Road, Is.EqualTo(Lane));
            RoadWayState w = RoadWayRules.Of(sim, Lane);
            Assert.That((w.Avenue, w.Widening, w.Traffic), Is.EqualTo((true, 0, TrafficRules.Clear)), "it has room for what was busy");
            Assert.That((TrafficRules.BusyFrom(sim, Lane), TrafficRules.JammedFrom(sim, Lane)), Is.EqualTo((80, 120)));
            double now = (double)MarketRules.Indexed(sim, 1_000 * Coin);
            Assert.That(RoadWayRules.Upkeep(sim, Lane) / now, Is.EqualTo(0.8).Within(0.001));
            Assert.That(RoadWayRules.RenewalCost(sim, Lane) / now, Is.EqualTo(12.8).Within(0.001));
            Assert.That((upkeep > 0, renewal > 0), Is.EqualTo((true, true)));
            Assert.That(sim.Execute(new WidenRoad(Uses.T(sim), Lane, true)).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));

            cash = sim.State.Treasury.Cash;
            price = MarketRules.Indexed(sim, 45_000 * Coin);
            Ok(sim, new WidenRoad(Uses.T(sim), Farm, true));
            Assert.That((cash - sim.State.Treasury.Cash, RoadWayRules.Of(sim, Farm).Widening, RoadWayRules.Of(sim, Farm).WidenAt - Uses.T(sim)), Is.EqualTo((price, TrafficRules.Building, 24 * 3600L)), "in full: at once, a day at least");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);

            long main = RoadWayRules.Upkeep(sim, Main);
            RoadWayRules.Of(sim, Main).Avenue = true;
            Assert.That(RoadWayRules.Upkeep(sim, Main), Is.EqualTo(main * 2), "the main road's own line too");
        }

        [Test]
        public void WhyNoAvenue()
        {
            Simulation sim = City(0);
            RoadWayState w = RoadWayRules.Of(sim, Lane);
            long cash = sim.State.Treasury.Cash;
            if (cash > 0) sim.State.Treasury.Ledger.Post(Uses.T(sim), sim.Period, "test", "test", new Posting(Account.Depreciation, cash), new Posting(Account.Cash, -cash));
            Assert.That(sim.Execute(new WidenRoad(Uses.T(sim), Lane, false)).Reason, Is.EqualTo(RejectReason.InsufficientFunds));
            CashTo(sim, 1_000_000 * Coin);
            w.Condition = (int)RoadCondition.Worn;
            Assert.That(sim.Execute(new WidenRoad(Uses.T(sim), Lane, false, TrafficRules.Charge(sim, Lane, false))).Reason, Is.EqualTo(RejectReason.RepairFirst));
            w.Condition = 0;
            w.Status = WayStatus.Unpaved;
            Assert.That(sim.Execute(new WidenRoad(Uses.T(sim), Lane, false)).Reason, Is.EqualTo(RejectReason.PaveFirst));
            w.Status = WayStatus.Paved;
            Ok(sim, new WidenRoad(Uses.T(sim), Lane, false, TrafficRules.Charge(sim, Lane, false))); // your gift, in the same tap
            Assert.That(w.Widening, Is.EqualTo(TrafficRules.Waiting));
        }
    }
}
