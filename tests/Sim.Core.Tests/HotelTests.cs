using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    internal static class HotelKit
    {
        /// <summary>A Town with its main road paved and in good order.</summary>
        public static Simulation Town(ulong seed = 42)
        {
            Simulation sim = Uses.Town(seed);
            Paved(sim, RoadCondition.Paved);
            return sim;
        }

        public static void Paved(Simulation sim, RoadCondition c)
        {
            RoadWayRules.Mend(sim); // the roads' states, before the first close
            RoadWayState main = RoadWayRules.Of(sim, TravellerRules.MainRoad(sim));
            main.Status = WayStatus.Paved;
            main.Condition = (int)c;
        }

        public static Business.Business Open(Simulation sim, int size = 0, bool staffed = true)
        {
            CashTo(sim, 20_000_000 * Coin);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "hotel", HardwareKit.FreeTile(sim, Zone.Commercial), 4_000_000 * Coin, false, size: size));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (staffed) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            b.Stars = Fixed.FromInt(3);
            return b;
        }
    }

    /// <summary>The hotel and its travellers (spec 043 §3.4, US-319, ADR 0284; AC-6).</summary>
    public class HotelTests
    {
        // About 40 travellers a night stop, 22.8 nights a game day, only on a paved main road, fewer on a bad one.
        [Test]
        public void Travellers_ComeByThePavedRoad()
        {
            Simulation sim = Uses.Town();
            Assert.That(TravellerRules.PerGameDay(sim), Is.Zero, "no paved main road, nobody stops");
            HotelKit.Paved(sim, RoadCondition.Paved);
            Assert.That(TravellerRules.PerGameDay(sim), Is.EqualTo(912));
            HotelKit.Paved(sim, RoadCondition.Worn);
            Assert.That(TravellerRules.PerGameDay(sim), Is.EqualTo(775), "× 0.85");
        }

        // Every size fills about the same share; a cheaper rate fills more, a dearer one less.
        [Test]
        public void Rooms_FillByRateAndStars()
        {
            Simulation sim = HotelKit.Town();
            Business.Business b = HotelKit.Open(sim);
            Assert.That(HotelRules.Occupancy(sim, b).MulRatio(100, 1).RoundToLong(), Is.EqualTo(45));
            Assert.That(HotelRules.NightsPerDay(sim, b), Is.EqualTo(81), "8 rooms × 22.5 nights × 45%");
            Ok(sim, new SetFeePreset(sim.State.Clock.SimTime, b.Id, 0));
            Assert.That(HotelRules.Occupancy(sim, b).MulRatio(100, 1).RoundToLong(), Is.EqualTo(60));
            Ok(sim, new SetFeePreset(sim.State.Clock.SimTime, b.Id, 2));
            Assert.That(HotelRules.Occupancy(sim, b).MulRatio(100, 1).RoundToLong(), Is.EqualTo(25));
        }

        [Test]
        public void ADaysNightsArePaid_AndCounted()
        {
            Simulation sim = HotelKit.Town();
            Business.Business b = HotelKit.Open(sim);
            do sim.AdvanceTo(sim.State.Clock.SimTime + 3600); while (sim.State.Clock.SimTime % 86_400 / 3600 != 12); // just after checkout
            Assert.That(b.Hotel.NightsYesterday, Is.GreaterThan(0));
            Assert.That(-b.Ledger.Balance(Account.Sales), Is.GreaterThanOrEqualTo(b.Hotel.NightsYesterday * HotelRules.RateNow(sim, b)));
            Assert.That(b.Ledger.Balance(Account.Power), Is.GreaterThan(0), "linen, water and power");
            Assert.That(b.Hotel.TakingsYesterday, Is.EqualTo(b.Hotel.NightsYesterday * HotelRules.RateNow(sim, b)));
        }

        // A day with the head away sells nothing, and the sheet must not repeat yesterday's figures.
        [Test]
        public void ADayShut_ShowsNoNights()
        {
            Simulation sim = HotelKit.Town();
            Business.Business b = HotelKit.Open(sim);
            ToAfternoon(sim);
            Assert.That(b.Hotel.NightsYesterday, Is.GreaterThan(0));
            Ok(sim, new SendOnCourse(sim.State.Clock.SimTime, b.Id, sim.State.People.StaffAt(b.Id).Id));
            ToAfternoon(sim);
            Assert.That(b.Hotel.NightsYesterday, Is.Zero);
            Assert.That(b.Hotel.TakingsYesterday, Is.Zero);
        }

        // The stars follow the rate the night was sold at, not one set for a moment before the morning.
        [Test]
        public void StarsFollowTheRateCharged()
        {
            Simulation played = HotelKit.Town(), honest = HotelKit.Town();
            Business.Business a = HotelKit.Open(played), h = HotelKit.Open(honest);
            long five = (played.State.Clock.SimTime / 86_400 + 1) * 86_400 + 5 * 3600;
            played.AdvanceTo(five);
            Ok(played, new SetFeePreset(five, a.Id, 0));
            played.AdvanceTo(five + 2 * 3600);
            Ok(played, new SetFeePreset(five + 2 * 3600, a.Id, 1));
            ToAfternoon(played);
            honest.AdvanceTo(played.State.Clock.SimTime);
            Assert.That(a.Stars, Is.EqualTo(h.Stars));
        }

        private static void ToAfternoon(Simulation sim)
        {
            do sim.AdvanceTo(sim.State.Clock.SimTime + 3600); while (sim.State.Clock.SimTime % 86_400 / 3600 != 13);
        }

        // Every traveller eats one meal and drinks one tea, shared as townspeople are (ADR 0284).
        [Test]
        public void TravellersEatAndDrinkInTown()
        {
            Simulation sim = Uses.Town();
            long meals = ShopRules.DemandPerDay(sim, ShopKind.Meals, -1, ShopGroup.Village);
            long chai = ShopRules.DemandPerDay(sim, ShopKind.Chai, -1, ShopGroup.Village);
            HotelKit.Paved(sim, RoadCondition.Paved);
            Assert.That(ShopRules.DemandPerDay(sim, ShopKind.Meals, -1, ShopGroup.Village), Is.EqualTo(meals + 912));
            Assert.That(ShopRules.DemandPerDay(sim, ShopKind.Chai, -1, ShopGroup.Village), Is.EqualTo(chai + 912));
        }

        [Test]
        public void SavesAndLoads()
        {
            Simulation sim = HotelKit.Town();
            HotelKit.Open(sim);
            sim.AdvanceTo(sim.State.Clock.SimTime + 86_400);
            var r = Saves.SaveCodec.Read(Saves.SaveCodec.Write(sim.State.Clone(), sim.Config, TestSim.Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(Saves.SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }

    /// <summary>Tourism promotion (spec 043 §3.4, ADR 0284; AC-7).</summary>
    public class TourismTests
    {
        // Enacted by command, paid at the close, working a season later; repealed, the travellers stop coming.
        [Test]
        public void Policy_PaidThenRepealed()
        {
            Simulation sim = HotelKit.Town();
            Ok(sim, new EnactPolicy(sim.State.Clock.SimTime, PolicyId.Tourism));
            Assert.That(TravellerRules.PerGameDay(sim), Is.EqualTo(912), "setting up");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            Assert.That(sim.State.Treasury.Reports.Last().Rows[(int)Dept.Policies].Paid, Is.GreaterThanOrEqualTo(PolicyRules.Cost(sim, PolicyId.Tourism)), "the town pays it");
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            HotelKit.Paved(sim, RoadCondition.Paved);
            Assert.That(TravellerRules.PerGameDay(sim), Is.EqualTo(1459));
            Ok(sim, new RepealPolicy(sim.State.Clock.SimTime, PolicyId.Tourism));
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 3600);
            HotelKit.Paved(sim, RoadCondition.Paved);
            Assert.That(TravellerRules.PerGameDay(sim), Is.EqualTo(912));
        }

        [Test]
        public void Policy_BringsTravellersAndCrowdsTheCentre()
        {
            Simulation sim = HotelKit.Town();
            PolicyState s = PolicyRules.Of(sim, PolicyId.Tourism);
            Assert.That(PolicyRules.Cost(sim, PolicyId.Tourism), Is.EqualTo(Market.MarketRules.Indexed(sim, 8_000 * Coin)));
            s.Status = PolicyStatus.Active;
            s.PaidCloses = 2;
            Assert.That(TravellerRules.PerGameDay(sim), Is.EqualTo(1459), "60% more");
            Assert.That(TravellerRules.Crowding(sim, sim.Config.Game.Shops.SquareTile), Is.EqualTo(2));
            Assert.That(TravellerRules.Crowding(sim, 0), Is.Zero, "far from the square");
        }
    }
}
