using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-349 (spec 049 §3.3; AC-1, AC-5, AC-6): the district's hospital beside the clinic, what its care does, and the private clinic after it.</summary>
    public class HospitalTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Open(Simulation sim)
        {
            HospitalRules.State(sim).Status = DistrictBuildStatus.Open;
            sim.State.Treasury.Condition[1] = Fixed.One;
        }

        private static Household Home(Simulation sim) { return sim.State.Citizens.Households[0]; }

        // AC-1: from the Town, with clean water and the grid; 40% of 9,00,000; 96 hours; its upkeep, repair and places.
        [Test]
        public void Build()
        {
            Simulation sim = SolarKit.Town(false);
            ElectionRules.State(sim).GrantLeft = 0;
            RejectReason Ask() { return sim.Execute(new CommissionWorks(Now(sim), "hospital")).Reason; }
            sim.State.Township.UtilitiesBuilt = 0;
            Assert.That(Ask(), Is.EqualTo(RejectReason.NoTownWater));
            sim.State.Township.UtilitiesBuilt = 1 << UtilityDef(sim, "tower");
            Assert.That(Ask(), Is.EqualTo(RejectReason.NoGrid));
            sim.State.Township.UtilitiesBuilt |= 1 << UtilityDef(sim, "grid");
            sim.State.Era.Current--;
            Assert.That(Ask(), Is.EqualTo(RejectReason.EraLocked));
            sim.State.Era.Current++;
            long t = Now(sim), cash = sim.State.Treasury.Cash;
            Assert.That(Ask(), Is.EqualTo(RejectReason.None));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(MarketRules.Indexed(sim, 360_000 * Coin)), "40% of 9,00,000");
            Assert.That(Ask(), Is.EqualTo(RejectReason.AlreadyBuilt));
            sim.AdvanceTo(t + 96 * 3600 - 1);
            Assert.That(HospitalRules.IsOpen(sim), Is.False);
            sim.AdvanceTo(t + 97 * 3600);
            Assert.That(sim.PendingEvents.OfType<HospitalOpened>().Count(), Is.EqualTo(1));
            Assert.That(TreasuryRules.LineActive(sim, TreasuryRules.Def(sim).Lines.Single(l => l.Id == "hospital")), Is.True);
            Assert.That(RepairRules.Of(sim, RepairRules.Hospital).Due, Is.GreaterThan(0));
        }

        private static int UtilityDef(Simulation sim, string id) { return id == "grid" ? Definitions.UtilityDef.Grid : Definitions.UtilityDef.Tower; }

        // AC-5: the two buildings' places add up, everywhere on the map, and the four effects are stronger; alone when the clinic has no doctor.
        [Test]
        public void Cover()
        {
            Simulation sim = PrivateClinicKit.Town(140);
            sim.State.Treasury.Condition[1] = Fixed.One;
            int people = ClinicRules.Served(sim);
            Assert.That(people, Is.GreaterThan(400));
            Assert.That(ClinicRules.Scale(sim), Is.LessThan(Fixed.One));
            Fixed chance = Fixed.FromRatio(1, 10);
            Assert.That(ClinicRules.SickChance(sim, chance, Fixed.One), Is.EqualTo(chance * Fixed.FromRatio(1, 2)));

            Open(sim);
            Assert.That(ClinicRules.PublicCapacity(sim), Is.EqualTo(2100), "1,700 and the clinic's 400");
            Assert.That(ClinicRules.Effect(sim, Home(sim)), Is.EqualTo(Fixed.One), "room for everybody");
            Assert.That(sim.State.Land.Tiles.All(x => ClinicRules.Covered(sim, x.Id)), Is.True, "the whole map");
            Assert.That(((double)(ClinicRules.SickChance(sim, chance, Fixed.One) / chance).MulRatio(100, 1).RoundToLong(), ClinicRules.LossCut(sim), ClinicRules.GainBoost(sim), ClinicRules.DeathCut(sim)),
                Is.EqualTo((35.0, Fixed.Parse("0.65"), Fixed.Parse("0.75"), Fixed.Parse("0.40"))));

            RepairRules.Of(sim, RepairRules.Clinic).Step = 2;
            Assert.That(ClinicRules.PublicCapacity(sim), Is.EqualTo(1900), "a worn clinic has half its places");
            Assert.That(ClinicRules.Effect(sim, Home(sim)), Is.EqualTo(Fixed.One), "and nobody is cared for worse while there is room");
            RepairRules.Of(sim, RepairRules.Hospital).Step = 2;
            Assert.That(ClinicRules.PublicCapacity(sim), Is.EqualTo(1050));

            RepairRules.Of(sim, RepairRules.Clinic).Step = RepairRules.Of(sim, RepairRules.Hospital).Step = 0;
            ClinicRules.State(sim).Doctor = DoctorStatus.None;
            Assert.That((ClinicRules.PublicCapacity(sim), ClinicRules.Effect(sim, Home(sim))), Is.EqualTo((1700, Fixed.One)), "it cares alone");
            sim.State.Treasury.Condition[1] = Fixed.FromRatio(4, 10);
            Assert.That((HospitalRules.Working(sim), ClinicRules.Effect(sim, Home(sim))), Is.EqualTo((false, Fixed.Zero)), "closed under half its upkeep");
        }

        // AC-5: four days, and a covered home is sick 35% as often.
        [Test]
        public void Epidemic()
        {
            Simulation sim = SolarKit.Town();
            Open(sim);
            EventEngineTests.Force(sim, "epidemic");
            long strike = EventRules.State(sim).DisasterStrikeAt;
            sim.AdvanceTo(strike + 1);
            sim.State.Treasury.Condition[1] = Fixed.One;
            Assert.That(EventRules.EpidemicOn(sim), Is.True);
            Assert.That(EventRules.EpidemicFactor(sim, true), Is.EqualTo(Fixed.FromRatio(5, 2) * Fixed.Parse("0.35")));
            Assert.That(EventRules.EpidemicFactor(sim, false), Is.EqualTo(Fixed.FromRatio(5, 2)));
            sim.AdvanceTo(strike + 4 * 86_400 + 2 * 3600);
            Assert.That(EventRules.EpidemicOn(sim), Is.False, "four days");
        }

        // AC-6: the plan says what the hospital leaves before it opens; then the visits fall by the overflow only.
        [Test]
        public void PrivateClinic()
        {
            Simulation sim = PrivateClinicKit.Town(140);
            Business.Business b = PrivateClinicKit.Open(sim);
            b.Stars = Fixed.FromInt(3);
            Definitions.ClinicBusinessDef d = PrivateClinicRules.Def(sim, b);
            Fixed now = PrivateClinicRules.Share(sim, d, 1, b.Stars), told = PrivateClinicRules.Share(sim, d, 1, b.Stars, asWithHospital: true);
            long toldVisits = PrivateClinicRules.Visits(sim, d, 1, b.Stars, asWithHospital: true);
            Assert.That(told, Is.EqualTo(d.Share).And.LessThan(now), "half the town, and nobody turned away");
            Open(sim);
            Assert.That(PrivateClinicRules.Share(sim, d, 1, b.Stars), Is.EqualTo(told));
            Assert.That(PrivateClinicRules.SeasonVisits(sim, b), Is.EqualTo(toldVisits));
            Assert.That(toldVisits * PrivateClinicRules.FeeNow(sim, b), Is.GreaterThan(BusinessWage(sim)), "still above its doctor's wage");
        }

        private static long BusinessWage(Simulation sim) { return MarketRules.Indexed(sim, 48_000 * Coin); }

        [Test]
        public void SavedAndCloned()
        {
            Simulation sim = SolarKit.Town();
            sim.State.Township.UtilitiesBuilt |= 1 << Definitions.UtilityDef.Tower;
            Ok(sim, new CommissionWorks(Now(sim), "hospital"));
            Assert.That(sim.State.Clone(false).ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            sim.State.CommandLog.Checkpoint(null);
            LoadResult r = SaveTests.RoundTrip(sim);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
