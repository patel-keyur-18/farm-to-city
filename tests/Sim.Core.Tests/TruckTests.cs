using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A truck company on an estate plot of a Town: built, its drivers come by the crew rule, no head hired (spec 039 G10).</summary>
    internal static class TruckKit
    {
        internal static Business.Business Open(Simulation sim, int trucks = 1, string plot = "est2")
        {
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, plot));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "truck_company", Uses.Tile(sim, plot), 3_000_000 * Coin, false, size: trucks - 1));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        /// <summary>Every road paved and sound.</summary>
        internal static void PaveAll(Simulation sim)
        {
            for (int i = 0; i < RoadWayRules.Def(sim).Roads.Count; i++) { RoadWayRules.Of(sim, i).Status = WayStatus.Paved; RoadWayRules.Of(sim, i).Condition = (int)RoadCondition.Paved; }
        }

        /// <summary>Starts a clean season: the clock just past a close, so the next days' counters are not cut by another.</summary>
        internal static void FreshSeason(Simulation sim) { sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600); }

        /// <summary>Runs to a minute past 19:00 (the truck company's day ends at its close).</summary>
        internal static void ToEvening(Simulation sim)
        {
            long t = sim.State.Clock.SimTime, evening = t / 86_400 * 86_400 + 19 * 3600 + 60;
            sim.AdvanceTo(evening > t ? evening : evening + 86_400);
        }
    }

    /// <summary>The truck company (spec 039 §3.5, G10 to G12, AC-9).</summary>
    public class TruckTests
    {
        // G10: it runs on its drivers: no head is hired, the crew fills every post, and it works as soon as it is built.
        [Test]
        public void NoHead()
        {
            Simulation sim = Uses.Town();
            Business.Business b = TruckKit.Open(sim, 2);
            Assert.That(b.Worker, Is.EqualTo(WorkerKind.Crew));
            Assert.That(BusinessRules.Staffed(sim, b), Is.True);
            Assert.That(TruckRules.Trucks(sim, b), Is.EqualTo(2));
            Assert.That(TruckRules.Working(sim, b), Is.True);
            Assert.That(CrewRules.Paid(sim, b), Is.True);
            Assert.That(b.Crewed.Members.Count, Is.LessThanOrEqualTo(2), "a driver a truck, no head");
            Assert.That(CrewRules.SeasonWage(sim, BusinessRules.TypeOf(sim, b), 1), Is.EqualTo(2 * CrewRules.PostWage(sim, BusinessRules.TypeOf(sim, b))), "two drivers, 27,000 each");
            Assert.That(sim.Execute(new FoundBusiness(sim.State.Clock.SimTime, "truck_company", Uses.Tile(sim, "est3"), 3_000_000 * Coin, true)).Accepted, Is.False, "it cannot be run by you");
        }

        // AC-9: with no loads of yours, a truck's 12 legs go to the town's hauls (4 at the usual rate) then outside, and each costs diesel and wear by the depot's route.
        [Test]
        public void Legs()
        {
            Simulation sim = Uses.Town();
            Business.Business b = TruckKit.Open(sim);
            TruckKit.PaveAll(sim);
            TruckKit.FreshSeason(sim);
            TruckKit.ToEvening(sim);
            TruckState s = b.Trucks;
            Assert.That(s.Legs, Is.EqualTo(new long[] { 0, 4, 8 }), "4 town legs at 1,400, the rest outside");
            Assert.That(s.Earned[TruckState.Town], Is.EqualTo(4 * MarketRules.Indexed(sim, 1400 * Coin)).Within(4));
            Assert.That(s.Earned[TruckState.Outside], Is.EqualTo(8 * MarketRules.Indexed(sim, 1200 * Coin)).Within(8));
            Assert.That(s.Cost, Is.EqualTo(12 * TruckRules.LegCost(sim, b)).Within(12), "12 legs at 400 × the route's factor");
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }

        // G12: the dearer the rate, the fewer the town's legs: 5, 4, 3, 2 at 1,200, 1,400, 1,600, 1,800.
        [TestCase(0, 5), TestCase(1, 4), TestCase(2, 3), TestCase(3, 2)]
        public void Rate(int rate, int townLegs)
        {
            Simulation sim = Uses.Town();
            Business.Business b = TruckKit.Open(sim);
            TruckKit.PaveAll(sim);
            Ok(sim, new SetTruckRate(sim.State.Clock.SimTime, rate));
            TruckKit.FreshSeason(sim);
            TruckKit.ToEvening(sim);
            Assert.That(b.Trucks.Legs[TruckState.Town], Is.EqualTo(townLegs));
            Assert.That(b.Trucks.Legs[TruckState.Outside], Is.EqualTo(12 - townLegs));
            Assert.That(sim.Execute(new SetTruckRate(sim.State.Clock.SimTime, 4)).Accepted, Is.False);
        }

        // AC-9 order: your own loads take the legs first, at 0.8 of the hired price, and the town's hauls get what is left.
        [Test]
        public void Order()
        {
            Simulation sim = Uses.Town();
            Business.Business trucks = TruckKit.Open(sim);
            TruckKit.PaveAll(sim);
            HaulageDef d = HaulageRules.Def(sim);
            Business.Business mill = RiceMill.Open(sim);
            TruckKit.PaveAll(sim);
            TruckKit.FreshSeason(sim);
            long grams = 20_000_000; // a day's grain: 5 legs
            long hired = HaulageRules.HiredCost(sim, mill.TileId, grams);
            long paid = HaulageRules.Charge(sim, mill, grams);
            int legs = 5;
            Assert.That(paid, Is.EqualTo(Money.MulRate(hired, d.OwnShare)), "0.8 of the hired price");
            Assert.That(mill.Haul.Saved, Is.EqualTo(hired - paid));
            Assert.That(trucks.Trucks.LegsToday, Is.EqualTo(legs));
            Assert.That(trucks.Trucks.Earned[TruckState.Own], Is.EqualTo(paid), "the company is paid what the mill paid");
            TruckKit.ToEvening(sim);
            long own = trucks.Trucks.Legs[TruckState.Own]; // the mill's own day at 18:00 took its legs too
            Assert.That(own, Is.GreaterThanOrEqualTo(legs));
            Assert.That(trucks.Trucks.Legs[TruckState.Town], Is.EqualTo(System.Math.Min(12 - own, 4)), "the town's hauls get what your loads left, up to its 4");
            Assert.That(own + trucks.Trucks.Legs[TruckState.Town] + trucks.Trucks.Legs[TruckState.Outside], Is.EqualTo(12), "every leg of the day is used");
        }

        // AC-9 (ADR 0316): when your loads need more legs than the day has, your truck carries what fits and a hired lorry the rest; a day's legs are never over 12 a truck.
        [Test]
        public void OverTheDay()
        {
            Simulation sim = Uses.Town();
            Business.Business trucks = TruckKit.Open(sim);
            Business.Business mill = RiceMill.Open(sim);
            TruckKit.PaveAll(sim);
            Fixed share = HaulageRules.Def(sim).OwnShare;
            long Hired(long g) => HaulageRules.HiredCost(sim, mill.TileId, g);
            HaulageRules.Charge(sim, mill, 38_000_000); // 9.5 legs: the tenth is half empty
            Assert.That(trucks.Trucks.LegsToday, Is.EqualTo(10));
            long earned = trucks.Trucks.Earned[TruckState.Own], saved = mill.Haul.Saved, cash = mill.Ledger.Cash;
            long paid = HaulageRules.Charge(sim, mill, 38_000_000); // the half trip and the 2 legs left take 10,000 kg
            long own = Money.MulRate(Hired(10_000_000), share);
            Assert.That(trucks.Trucks.LegsToday, Is.EqualTo(12));
            Assert.That(trucks.Trucks.Earned[TruckState.Own] - earned, Is.EqualTo(own), "the truck is paid for what it carried only");
            Assert.That(paid, Is.EqualTo(own + Hired(38_000_000) - Hired(10_000_000)), "and the lorry for the rest, at the full price");
            Assert.That(cash - mill.Ledger.Cash, Is.EqualTo(paid));
            Assert.That(mill.Haul.Saved - saved, Is.EqualTo(Hired(10_000_000) - own));
            Assert.That(HaulageRules.Charge(sim, mill, 4_000_000), Is.EqualTo(Hired(4_000_000)), "the day's legs are gone: all hired");
            Assert.That(trucks.Trucks.LegsToday, Is.EqualTo(12));
            Assert.That((mill.Ledger.Reconcile(), trucks.Ledger.Reconcile()), Is.EqualTo(((string)null, (string)null)));
        }

        // ADR 0316: one load bigger than the whole day (a medium mill's 52.8 t is 14 legs): 12 legs by your truck, 2 by a lorry, never all by a lorry.
        [Test]
        public void BiggerThanADay()
        {
            Simulation sim = Uses.Town();
            Business.Business trucks = TruckKit.Open(sim);
            Business.Business mill = RiceMill.Open(sim);
            TruckKit.PaveAll(sim);
            long all = HaulageRules.HiredCost(sim, mill.TileId, 52_800_000), fits = HaulageRules.HiredCost(sim, mill.TileId, 48_000_000);
            long paid = HaulageRules.Charge(sim, mill, 52_800_000);
            Assert.That(trucks.Trucks.LegsToday, Is.EqualTo(12));
            Assert.That(paid, Is.EqualTo(Money.MulRate(fits, HaulageRules.Def(sim).OwnShare) + all - fits));
        }

        // A company with its drivers unpaid, or none at all, takes no loads: the business hires a lorry.
        [Test]
        public void NoTruckNoLoads()
        {
            Simulation sim = Uses.Town();
            Business.Business mill = RiceMill.Open(sim);
            TruckKit.PaveAll(sim);
            long hired = HaulageRules.HiredCost(sim, mill.TileId, 8_000_000);
            Assert.That(HaulageRules.Charge(sim, mill, 8_000_000), Is.EqualTo(hired), "no company: the hired price");
            Business.Business trucks = TruckKit.Open(sim);
            trucks.Crewed.PaidPeriod = -1; // the drivers' wage unpaid
            Assert.That(TruckRules.Working(sim, trucks), Is.False);
            Assert.That(HaulageRules.Charge(sim, mill, 8_000_000), Is.EqualTo(hired), "the drivers unpaid: the hired price");
            Assert.That(mill.Haul.Saved, Is.EqualTo(0));
        }

        // The company is one only, and a second truck doubles the day's legs.
        [Test]
        public void OneCompanyManyTrucks()
        {
            Simulation sim = Uses.Town();
            Business.Business b = TruckKit.Open(sim);
            Assert.That(sim.Execute(new FoundBusiness(sim.State.Clock.SimTime, "truck_company", Uses.Tile(sim, "est3"), 3_000_000 * Coin, false)).Accepted, Is.False, "one company");
            Assert.That(TruckRules.LegsADay(sim, b), Is.EqualTo(12));
            Ok(sim, new EnlargeBusiness(sim.State.Clock.SimTime, b.Id, 1));
            sim.AdvanceTo(sim.State.Clock.SimTime + 25 * 3600);
            Assert.That(TruckRules.Trucks(sim, b), Is.EqualTo(2));
            Assert.That(TruckRules.LegsADay(sim, b), Is.EqualTo(24));
        }

        // G11: your truck takes the farm's mandi load, up to 4,000 kg, for one leg's cost instead of the cart hire; without it a load over the cart is refused.
        [Test]
        public void MandiLoad()
        {
            Simulation sim = Uses.Town();
            int potato = sim.Config.Game.Market.IndexOf("potato");
            sim.State.Market.Stock[potato] += 6_000_000;
            Assert.That(sim.Execute(new GoToMandi(sim.State.Clock.SimTime, new[] { new MandiLoad("potato", 3_000_000) })).Accepted, Is.False, "3 t is over the hired trolley's 2 t");
            Business.Business b = TruckKit.Open(sim);
            TruckKit.PaveAll(sim);
            TruckKit.FreshSeason(sim);
            sim.AdvanceTo(sim.State.Clock.SimTime + 7 * 3600); // 8:00
            long price = TruckRules.MandiPrice(sim, 3_000_000);
            Assert.That(price, Is.EqualTo(MarketRules.Indexed(sim, 400 * Coin)).Within(1), "one leg on a paved main road: 400");
            Assert.That(TruckRules.MandiPrice(sim, 4_100_000), Is.EqualTo(-1), "over 4,000 kg");
            long cash = sim.State.Ledger.Cash, truckCash = b.Ledger.Cash;
            Ok(sim, new GoToMandi(sim.State.Clock.SimTime, new[] { new MandiLoad("potato", 3_000_000) }));
            Assert.That(sim.State.Market.Trip.CartHire, Is.EqualTo(price));
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(price), "the farm paid the leg, not the 1,000 hire");
            Assert.That(b.Ledger.Cash - truckCash, Is.EqualTo(price), "the company was paid it");
            Assert.That(b.Trucks.LegsToday, Is.EqualTo(1));
            Assert.That(b.Trucks.MandiLoads, Is.EqualTo(1));
            Assert.That(b.Trucks.MandiSaved, Is.EqualTo(MarketRules.Indexed(sim, 1000 * Coin) - price));
        }

        // G11: with the truck's drivers unpaid, or past its day, the load goes by cart or hired trolley as today.
        [Test]
        public void MandiNoTruck()
        {
            Simulation sim = Uses.Town();
            Business.Business b = TruckKit.Open(sim);
            TruckKit.FreshSeason(sim);
            sim.AdvanceTo(sim.State.Clock.SimTime + 19 * 3600); // 20:00
            Assert.That(TruckRules.MandiPrice(sim, 1_000_000), Is.EqualTo(-1), "past its day");
            sim.AdvanceTo(sim.State.Clock.SimTime + 12 * 3600); // 8:00
            b.Crewed.PaidPeriod = -1;
            Assert.That(TruckRules.MandiPrice(sim, 1_000_000), Is.EqualTo(-1), "no drivers paid");
        }
    }
}
