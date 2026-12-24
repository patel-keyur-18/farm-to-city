using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Livestock;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>The faults Sprint 48's independent review found, each kept from coming back.</summary>
    public class Sprint48ReviewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static void Close(Simulation sim) { sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60); }

        private static Simulation Town()
        {
            Simulation sim = Uses.Town();
            ClinicState s = ClinicRules.State(sim);
            typeof(ClinicState).GetProperty("Status").GetSetMethod(true).Invoke(s, new object[] { ClinicStatus.Open });
            typeof(ClinicState).GetProperty("Doctor").GetSetMethod(true).Invoke(s, new object[] { DoctorStatus.InPost });
            return sim;
        }

        private static Citizen Graduate(Simulation sim)
        {
            Household x = AddFamily(sim, 0, 45, 42, 17);
            x.Savings = 1_000_000 * Coin;
            Citizen g = sim.State.Citizens.Citizen(x.Members[2]);
            g.Education = SecondarySchoolRules.Level;
            g.Crafting = Fixed.FromInt(60);
            return g;
        }

        private static Citizen Offered(Simulation sim)
        {
            InvoiceTests.Found(sim, "tea_stall");
            Citizen g = Graduate(sim);
            Close(sim);
            Assert.That(sim.State.Citizens.ScholarOffers, Does.Contain(g.Id));
            return g;
        }

        // 1: one hired while on the card can't be sponsored away from the job.
        [Test]
        public void HiredSinceTheCard()
        {
            Simulation sim = Town();
            Citizen g = Offered(sim);
            g.Job = CitizenJob.Business;
            Assert.That(sim.Execute(new SponsorStudent(Now(sim), g.Id, ScholarSubject.Nurse)).Reason, Is.EqualTo(RejectReason.NoScholarship));
        }

        // 2: the next season of study is shown among what the close takes, so the savings cover pays it.
        [Test]
        public void NextSeasonIsDue()
        {
            Simulation sim = Town();
            Citizen g = Offered(sim);
            Ok(sim, new SponsorStudent(Now(sim), g.Id, ScholarSubject.Nurse));
            Assert.That(CloseDues.Next(sim).Where(d => d.Kind == DueKind.Scholarship).Select(d => (d.Id, d.Amount > 0)), Is.EqualTo(new[] { (g.Id, true) }));
            Close(sim);
            Close(sim);
            Assert.That(CloseDues.Next(sim).Any(d => d.Kind == DueKind.Scholarship), Is.False, "the last season is paid: nothing at the close they return");
        }

        // 3: with the herd sold the round stops: no hours, no milk.
        [Test]
        public void RoundStopsWithNoHerd()
        {
            Simulation sim = LivestockKit.WithShed();
            for (int i = 0; i < 3; i++) LivestockKit.Buy(sim);
            Ok(sim, new Buy(Now(sim), "straw", 500_000));
            Ok(sim, new Buy(Now(sim), "cattle_feed", 500_000));
            LivestockKit.ToMorning(sim);
            for (int i = 0; i < 40; i++) AddFamily(sim, 0, 30, 30).FoodMet = Fixed.One;
            Ok(sim, new SetMilkRound(Now(sim), true));
            LivestockKit.ToMorning(sim);
            Assert.That(sim.State.Livestock.RoundMl, Is.GreaterThan(0));
            foreach (var a in sim.State.Livestock.Animals.ToArray()) Ok(sim, new SellAnimal(Now(sim), a.Id));
            LivestockKit.ToMorning(sim);
            Assert.That((sim.State.Livestock.RoundMl, sim.State.Livestock.RoundHours, sim.State.Livestock.RoundHouseholds), Is.EqualTo((0L, Fixed.Zero, 0)));
        }

        // 4: your engineer's family gets the wage you pay them, the 40% and all.
        [Test]
        public void EngineersFamilyGetsTheWage()
        {
            Simulation sim = Town();
            InvoiceTests.Found(sim, "tea_stall");
            CashTo(sim, 20_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(Now(sim), "est1"));
            Ok(sim, new FoundBusiness(Now(sim), "construction_firm", Uses.Tile(sim, "est1"), 3_000_000 * Coin, false));
            Business.Business firm = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(firm.ReadyAt + 60);
            Citizen g = Graduate(sim);
            Close(sim);
            Ok(sim, new SponsorStudent(Now(sim), g.Id, ScholarSubject.Engineer));
            for (int i = 0; i < 4; i++) Close(sim);
            Ok(sim, new AnswerScholarPost(Now(sim), g.Id, true));
            Household x = sim.State.Citizens.Household(g.HouseholdId);
            long with = HouseholdRules.Income(sim, x), wage = sim.State.People.WorkerAt(firm.Id).Wage, plain = BusinessRules.Wage(sim, BusinessRules.TypeOf(sim, firm));
            sim.State.Citizens.Scholars.Clear(); // the same household with a hired foreman of the same pay grade
            Assert.That(wage, Is.GreaterThan(plain), "40% more");
            Assert.That(with - HouseholdRules.Income(sim, x), Is.EqualTo(wage - plain));
        }

        // 6 and 7: a shop-house being made into flats takes no tenant; on a shop street it stays a shop-house.
        [Test]
        public void ShopHouseRefusals()
        {
            Simulation sim = UpgradeTests.Township();
            sim.State.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 20_000_000 * Coin), new Posting(Account.OpeningEquity, -20_000_000 * Coin));
            Building converting = ShopHouse(sim, Zone.Residential), street = ShopHouse(sim, Zone.Commercial);
            Ok(sim, new SetHouseLayout(Now(sim), converting.Id, HouseLayout.Flats));
            Assert.That(sim.Execute(new LetShop(Now(sim), converting.Id)).Accepted, Is.False, "being made into flats");
            Assert.That(sim.Execute(new SetHouseLayout(Now(sim), street.Id, HouseLayout.Flats)).Reason, Is.EqualTo(RejectReason.WrongUse));
        }

        private static Building ShopHouse(Simulation sim, Zone zone)
        {
            foreach (Tile t in sim.State.Land.Tiles)
                if (sim.State.Land.Parcels[t.ParcelId].Zone == 0 && !sim.State.Land.Buildings.Exists(h => sim.State.Land.Tiles[h.TileId].ParcelId == t.ParcelId) && t.Terrain == Definitions.Terrain.Farm && ShopHouseRules.RoadFront(sim, t.Id) && sim.State.Farm.CropOn(t.Id) == null && BusinessRules.On(sim, t.Id) == null && HouseRules.HousesOn(sim, t.Id) == 0)
                {
                    sim.State.Land.Parcels[t.ParcelId].Owned = true;
                    sim.State.Land.Parcels[t.ParcelId].Zone = (int)zone;
                    sim.State.Township.LandValues[t.Id] = Fixed.Parse("1.20");
                    Building b = UpgradeTests.House(sim, t.Id);
                    b.Pucca = true;
                    b.Layout = HouseLayout.ShopHouse;
                    return b;
                }
            Assert.Fail("no road-front acre");
            return null;
        }

        // 8: moving a shop onto a pitch pays that season's pitch rent, as founding on one does.
        [Test]
        public void MovingToAPitchPaysRent()
        {
            Simulation sim = UpgradeTests.Township();
            sim.State.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 20_000_000 * Coin), new Posting(Account.OpeningEquity, -20_000_000 * Coin));
            Building house = ShopHouse(sim, Zone.Residential);
            Ok(sim, new FoundBusiness(Now(sim), "veg_stall", 0, 100_000_00, false, null, -1, house: house.Id));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + Hour);
            Ok(sim, new MoveShop(Now(sim), b.Id, 0, 1));
            Assert.That(b.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.pitchRent"), Is.EqualTo(1));
        }

        // 9 and 16: a nurse marries and retires as anyone does; after the bond no one is held back from marriage.
        [Test]
        public void ANurseHasALife()
        {
            Simulation sim = Town();
            Citizen g = Offered(sim);
            Ok(sim, new SponsorStudent(Now(sim), g.Id, ScholarSubject.Nurse));
            Assert.That(ScholarshipRules.HeldFromMarriage(sim, g), Is.True, "studying");
            for (int i = 0; i < 12; i++) Close(sim);
            Assert.That(ScholarshipRules.HeldFromMarriage(sim, g), Is.False, "bond served");
            int places = ScholarshipRules.NurseCapacity(sim);
            Assert.That(places, Is.EqualTo(100));
            g.BornSeason -= 60; // an elder
            Assert.That((ScholarshipRules.NurseCapacity(sim), ScholarshipRules.IsNurse(sim, g)), Is.EqualTo((0, false)));
        }

        // 10: a student whose family leaves is told of, not forgotten.
        [Test]
        public void TheFamilyLeaves()
        {
            Simulation sim = Town();
            Citizen g = Offered(sim);
            Ok(sim, new SponsorStudent(Now(sim), g.Id, ScholarSubject.Nurse));
            sim.DrainEvents();
            HouseRules.Evict(sim, sim.State.Citizens.Household(g.HouseholdId), LeaveReason.Unhappy);
            Assert.That(sim.DrainEvents().OfType<ScholarGone>().Select(e => e.CitizenId).ToArray(), Is.EqualTo(new long[] { g.Id }));
        }

        // 13: a student away is not in the labour force; the district's nurse has a job.
        [Test]
        public void JobsInTown()
        {
            Simulation sim = Town();
            Citizen g = Offered(sim);
            var before = JobsInTownRules.Count(sim);
            Ok(sim, new SponsorStudent(Now(sim), g.Id, ScholarSubject.Nurse));
            var studying = JobsInTownRules.Count(sim);
            Assert.That((studying.Force, studying.Jobs), Is.EqualTo((before.Force - 1, before.Jobs)));
            ScholarshipRules.Of(sim, g.Id).StudyLeft = 0;
            var back = JobsInTownRules.Count(sim);
            Assert.That((back.Force, back.Jobs), Is.EqualTo((before.Force, before.Jobs + 1)));
        }
    }
}
