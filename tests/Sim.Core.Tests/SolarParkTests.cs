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

namespace Sim.Core.Tests
{
    internal static class SolarKit
    {
        public static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        /// <summary>A Town with the grid at full strength, cash in the treasury and yours, its main road paved.</summary>
        public static Simulation Town(bool grid = true, ulong seed = 42)
        {
            Simulation sim = HotelKit.Town(seed);
            if (grid) sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid;
            sim.State.Treasury.Condition[5] = Fixed.One;
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.GiftsFromFounder, -5_000_000 * Coin));
            CashTo(sim, 20_000_000 * Coin);
            sim.DrainEvents();
            return sim;
        }

        public static void Works(Simulation sim) { SolarRules.State(sim).Status = DistrictBuildStatus.Open; }

        public static Business.Business Open(Simulation sim, string type)
        {
            Ok(sim, new FoundBusiness(Now(sim), type, HardwareKit.FreeTile(sim, Zone.Commercial), 600_000 * Coin, false));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }
    }

    /// <summary>US-350 (spec 049 §3.1, §3.4; AC-1, AC-7): the district's solar park, cheaper electricity and the spare sold for the town.</summary>
    public class SolarParkTests
    {
        [Test]
        public void Build()
        {
            Simulation dark = SolarKit.Town(false);
            Assert.That(dark.Execute(new CommissionWorks(SolarKit.Now(dark), "solar_park")).Reason, Is.EqualTo(RejectReason.NoGrid));
            Simulation sim = SolarKit.Town();
            long t = SolarKit.Now(sim), cash = sim.State.Treasury.Cash;
            ElectionRules.State(sim).GrantLeft = 0;
            Ok(sim, new CommissionWorks(t, "solar_park"));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(MarketRules.Indexed(sim, 400_000 * Coin)), "40% of 10,00,000");
            Assert.That(sim.Execute(new CommissionWorks(t, "solar_park")).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            sim.AdvanceTo(t + 96 * 3600 - 1);
            Assert.That(SolarRules.IsOpen(sim), Is.False);
            sim.AdvanceTo(t + 96 * 3600);
            Assert.That(SolarRules.Working(sim), Is.True);
            Assert.That(sim.PendingEvents.OfType<SolarParkOpened>().Count(), Is.EqualTo(1));
            Assert.That(TreasuryRules.LineActive(sim, TreasuryRules.Def(sim).Lines.Single(l => l.Id == "solar_park")), Is.True, "its upkeep is due");
            sim.AdvanceTo(t + 97 * 3600);
            Assert.That(RepairRules.Of(sim, RepairRules.SolarPark).Due, Is.GreaterThan(0), "and its big repair is on the clock");
            Assert.That(RepairRules.Price(sim, RepairRules.SolarPark), Is.EqualTo(Money.MulRate(SolarRules.Share(sim), Fixed.FromRatio(1, 10))).Within(1));
        }

        /// <summary>The Town with clean water too, which the hospital needs.</summary>
        private static Simulation Ready()
        {
            Simulation sim = SolarKit.Town(false);
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Tower | 1 << UtilityDef.Grid;
            for (int i = 0; i < TreasuryState.Departments; i++) sim.State.Treasury.Condition[i] = Fixed.One;
            return sim;
        }

        // AC-1: refused before the Town; a gift, a loan, a bond and the regional grant pay for each of the City's three as for any work; the district builds it, so no firm bids.
        [Test]
        public void PaidAsAWork([Values("solar_park", "college", "hospital")] string work)
        {
            Simulation early = Ready();
            early.State.Era.Current--;
            Assert.That(early.Execute(new CommissionWorks(SolarKit.Now(early), work)).Reason, Is.EqualTo(RejectReason.EraLocked));

            Simulation gift = Ready();
            ElectionRules.State(gift).GrantLeft = 0;
            long mine = gift.State.Ledger.Cash, town = gift.State.Treasury.Cash, share = TreasuryRules.WorkCost(gift, work);
            Ok(gift, new CommissionWorks(SolarKit.Now(gift), work, 100_000 * Coin));
            Assert.That((mine - gift.State.Ledger.Cash, town - gift.State.Treasury.Cash), Is.EqualTo((100_000 * Coin, share - 100_000 * Coin)));

            foreach (bool bond in new[] { false, true })
            {
                Simulation debt = Ready();
                ElectionRules.State(debt).GrantLeft = 0;
                BorrowingTests.Books(debt, 1_000_000);
                long before = debt.State.Treasury.Cash, borrow = 50_000 * Coin;
                Assert.That(TownDebtRules.Check(debt, share, bond, borrow, 16), Is.EqualTo(RejectReason.None));
                Ok(debt, new CommissionWorks(SolarKit.Now(debt), work, 0, borrow, bond, 16));
                Assert.That(debt.State.Treasury.Debts.Single().WorkId, Is.EqualTo(work));
                Assert.That(before - debt.State.Treasury.Cash, Is.EqualTo(share - borrow));
            }

            Simulation grant = Ready();
            ElectionRules.State(grant).GrantLeft = 30_000 * Coin;
            long paid = ElectionRules.GrantFor(grant, share), cash = grant.State.Treasury.Cash;
            Assert.That(paid, Is.GreaterThan(0));
            Ok(grant, new CommissionWorks(SolarKit.Now(grant), work));
            Assert.That(cash - grant.State.Treasury.Cash, Is.EqualTo(share - paid));
            Assert.That(TenderRules.KindOf(grant, work), Is.Null);
        }

        // Spec 046 §3.4: a park short of its big repair gives less, in all three things it gives, until it is repaired.
        [TestCase(1, 0.75)]
        [TestCase(2, 0.5)]
        public void Worn(int step, double gives)
        {
            Simulation sim = SolarKit.Town();
            SolarKit.Works(sim);
            long makes = SolarRules.Makes(sim), home = SolarRules.Priced(sim, 100 * Coin);
            RepairRules.Of(sim, RepairRules.SolarPark).Step = step;
            Assert.That(100 * Coin - SolarRules.Priced(sim, 100 * Coin), Is.EqualTo((long)((100 * Coin - home) * gives)).Within(1));
            Assert.That(SolarRules.Makes(sim), Is.EqualTo((long)(makes * gives)).Within(1));
            Assert.That(SolarRules.Environment(sim), Is.EqualTo(Fixed.FromRatio(step == 1 ? 15 : 10, 4)));
        }

        // AC-7: 30% off electricity, and nothing off diesel, coal or cooking fuel; none of it while the park is closed for want of upkeep.
        [Test]
        public void Cut()
        {
            Simulation sim = SolarKit.Town();
            long home = BillRules.PowerPrice(sim);
            BusinessTypeDef flour = BusinessRules.Defs(sim).Types.Single(x => x.Id == "flour_mill"), rice = BusinessRules.Defs(sim).Types.Single(x => x.Id == "rice_oil_mill"), sweets = BusinessRules.Defs(sim).Types.Single(x => x.Id == "sweet_shop");
            System.Func<BusinessTypeDef, long> power = t => BusinessRules.Projected(sim, t, false, BusinessRules.DefaultOwnPerDay(sim, t), t.Fee).Power;
            BusinessTypeDef plant = BusinessRules.Defs(sim).Types.Single(x => x.Id == "food_plant");
            long flourWas = power(flour), riceWas = power(rice), fuelWas = power(sweets), plantWas = power(plant);
            Assert.That(plantWas, Is.GreaterThan(0));
            Assert.That(flourWas, Is.GreaterThan(0));
            SolarKit.Works(sim);
            Assert.That(BillRules.PowerPrice(sim), Is.EqualTo(Money.MulRate(home, Fixed.FromRatio(7, 10))).Within(1));
            Assert.That((double)power(flour) / flourWas, Is.EqualTo(0.7).Within(0.001));
            Assert.That((double)power(rice) / riceWas, Is.EqualTo(0.7).Within(0.001));
            Assert.That((double)power(plant) / plantWas, Is.EqualTo(0.7).Within(0.001));
            Assert.That(power(sweets), Is.EqualTo(fuelWas), "its fuel is not electricity");
            sim.State.Treasury.Condition[5] = Fixed.FromRatio(4, 10);
            Assert.That(SolarRules.Rate(sim), Is.EqualTo(Fixed.One), "closed under half its upkeep");
        }

        // AC-7: 20% of what 1,00,000 of power leaves unused; nothing once all is used.
        [Test]
        public void Spare()
        {
            Simulation sim = SolarKit.Town();
            Assert.That(SolarRules.Spare(sim), Is.Zero, "no park");
            SolarKit.Works(sim);
            long makes = SolarRules.Makes(sim);
            Assert.That(SolarRules.SpareOf(sim, 0), Is.EqualTo(Money.MulRate(makes, Fixed.FromRatio(1, 5))));
            Assert.That(SolarRules.SpareOf(sim, makes / 2), Is.EqualTo(Money.MulRate(makes, Fixed.FromRatio(1, 10))).Within(1));
            Assert.That(SolarRules.SpareOf(sim, makes), Is.Zero);
            Assert.That(SolarRules.SpareOf(sim, makes * 2), Is.Zero);
            SolarRules.Used(sim, 7_000 * Coin);
            Assert.That(sim.State.Township.PowerUsed, Is.EqualTo(10_000 * Coin).Within(1), "counted at its full price");
            long close = TreasuryTests.NextClose(sim);
            sim.AdvanceTo(close - 1);
            long spare = SolarRules.Spare(sim);
            sim.DrainEvents();
            sim.AdvanceTo(close);
            long sold = sim.State.Treasury.Ledger.Entries.Where(e => e.Reference == "solar").SelectMany(e => e.Postings).Where(p => p.Account == Account.Cash).Sum(p => p.Amount);
            Assert.That(sold, Is.EqualTo(spare).Within(Coin), "sold for the town");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Township.PowerLast, Is.GreaterThanOrEqualTo(10_000 * Coin - 1));
        }

        [Test]
        public void SavedAndCloned()
        {
            Simulation sim = SolarKit.Town();
            Ok(sim, new CommissionWorks(SolarKit.Now(sim), "solar_park"));
            sim.State.Township.PowerUsed = 5;
            Assert.That(sim.State.Clone(false).ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            sim.State.CommandLog.Checkpoint(null); // the test's own cash command has no save encoding
            LoadResult r = SaveTests.RoundTrip(sim);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }

    /// <summary>US-362 (spec 049 §3.10, AC-12): light by the hour after 20:00.</summary>
    public class EveningLightTests
    {
        private static long Hour(Simulation sim, long coins) { return MarketRules.Indexed(sim, coins * Coin); }

        [Test]
        public void ByTheHour_Once_ToTheTown()
        {
            Simulation sim = SolarKit.Town();
            Business.Business b = SolarKit.Open(sim, "kirana");
            long day = Clock(sim, 7);
            sim.AdvanceTo(day);
            b.LightDue = 0;
            sim.AdvanceTo(day + 24 * 3600);
            Assert.That(b.LightDue, Is.EqualTo(Hour(sim, 50)).Within(2), "20:00 to 21:00");
            Assert.That(LightRules.Season(sim, b), Is.EqualTo(Hour(sim, 200)).Within(8), "about 200 a season");
            Assert.That(LightRules.Season(sim, b, 8, 20), Is.Zero, "shut by 20:00 pays nothing");

            long close = TreasuryTests.NextClose(sim);
            sim.AdvanceTo(close - 1);
            long due = b.LightDue;
            sim.AdvanceTo(close);
            Assert.That(b.LightDue, Is.Zero);
            System.Func<Ledger, string, long> cash = (l, key) => l.Entries.Where(e => e.DescriptionKey == key && e.Reference == "business:" + b.Id).SelectMany(e => e.Postings).Where(p => p.Account == Account.Cash).Sum(p => p.Amount);
            Assert.That(cash(b.Ledger, "ledger.light"), Is.EqualTo(-due));
            Assert.That(cash(sim.State.Treasury.Ledger, "ledger.townLight"), Is.EqualTo(due), "the town gets it, once");
            Assert.That(b.Reports.Last().Balance(Account.EveningLight), Is.EqualTo(due), "a line of its own in the books");

            // Closing the business pays what it still owes (the sprint's review: it went unpaid).
            b.LightDue = 300 * Coin;
            Ok(sim, new CloseBusiness(SolarKit.Now(sim), b.Id));
            Assert.That(b.LightDue, Is.Zero);
            Assert.That(cash(sim.State.Treasury.Ledger, "ledger.townLight"), Is.EqualTo(due + 300 * Coin));
            Assert.That(b.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
        }

        [Test]
        public void NothingWhenShut_Unpowered_OrPaidByTheKilo()
        {
            Simulation sim = SolarKit.Town();
            Business.Business b = SolarKit.Open(sim, "kirana");
            sim.State.Township.UtilitiesBuilt &= ~(1 << UtilityDef.Grid);
            Assert.That(LightRules.Season(sim, b), Is.Zero, "oil lamps, as before");
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef.Grid;
            BusinessRules.LetWorkerGo(sim, b);
            long day = Clock(sim, 7);
            sim.AdvanceTo(day);
            b.LightDue = 0;
            sim.AdvanceTo(day + 24 * 3600);
            Assert.That(b.LightDue, Is.Zero, "nobody works there");
            foreach (string id in new[] { "flour_mill", "rice_oil_mill", "food_plant" })
                Assert.That(BusinessRules.Defs(sim).Types.Single(x => x.Id == id).EveningLight, Is.Zero, id + " pays by the kilo");
        }

        [Test]
        public void TheSpecsExamples_And_TheParksCut()
        {
            Simulation sim = SolarKit.Town();
            BusinessTypeDef[] types = BusinessRules.Defs(sim).Types.ToArray();
            System.Func<string, long> season = id => { BusinessTypeDef t = types.Single(x => x.Id == id); return LightRules.PerHour(sim, t, -1) * LightRules.DarkHours(t, t.OpenHour, t.CloseHour) * sim.Clock.DaysPerSeason; };
            Assert.That(season("kirana"), Is.EqualTo(Hour(sim, 200)).Within(8));
            Assert.That(season("restaurant"), Is.EqualTo(Hour(sim, 800)).Within(16));
            Assert.That(season("hotel"), Is.EqualTo(Hour(sim, 4_000)).Within(80));
            Assert.That(season("tea_stall"), Is.Zero);
            long was = season("hotel");
            SolarKit.Works(sim);
            Assert.That((double)season("hotel") / was, Is.EqualTo(0.7).Within(0.001));
        }

        [Test]
        public void TheHotel_AllNight()
        {
            Simulation sim = SolarKit.Town();
            Business.Business b = HotelKit.Open(sim);
            for (int tries = 0; tries < 12; tries++) // a night no fire, strike or close falls in
            {
                long day = Clock(sim, 12);
                bool shut = false;
                sim.AdvanceTo(day);
                b.LightDue = 0;
                for (int h = 1; h <= 24; h++) { sim.AdvanceTo(day + h * 3600); shut |= EventRules.Shut(sim, b); }
                if (shut) continue;
                Assert.That(b.LightDue, Is.EqualTo(Hour(sim, 1_000)).Within(40), "ten hours at 100");
                return;
            }
            Assert.Fail("shut on every night");
        }

        /// <summary>The next time the clock shows this hour, a day on (so no close or festival of the opening day is in the way).</summary>
        private static long Clock(Simulation sim, int hour)
        {
            long now = SolarKit.Now(sim), day = now / 86_400 + 1;
            if ((day + 1) * 86_400 + hour * 3600 >= TreasuryTests.NextClose(sim)) day = TreasuryTests.NextClose(sim) / 86_400 + 1;
            return day * 86_400 + hour * 3600;
        }
    }
}
