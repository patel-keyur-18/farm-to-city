using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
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
    /// <summary>US-348 (spec 049 §3.2; AC-1 to AC-4): the district's college, who goes, what a graduate earns and can do, and the scholarships' end.</summary>
    public class CollegeTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Close(Simulation sim) { sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60); }

        /// <summary>A Town whose college has just opened.</summary>
        internal static Simulation Town(System.Func<string, string, string> edit = null)
        {
            Simulation sim = SolarKit.Town();
            CollegeRules.State(sim).Status = DistrictBuildStatus.Open;
            sim.State.Treasury.Condition[2] = Fixed.One;
            return sim;
        }

        /// <summary>A family with savings, two parents in work outside and young people through secondary school at these ages, their marks rising.</summary>
        internal static Citizen[] Young(Simulation sim, params int[] ages)
        {
            Household x = AddFamily(sim, 0, new[] { 45, 42 }.Concat(ages).ToArray());
            x.Savings = 1_000_000 * Coin;
            Citizen[] g = x.Members.Skip(2).Select(id => sim.State.Citizens.Citizen(id)).ToArray();
            for (int i = 0; i < g.Length; i++) { g[i].Education = SecondarySchoolRules.Level; g[i].Crafting = Fixed.FromInt(20 + i); }
            HouseholdRules.SetBudget(sim, x);
            return g;
        }

        // The page's "can start at the next close" counts the pupils who hold Secondary at that same close (the independent review): they are most of every intake.
        [Test]
        public void ReadyNextClose_CountsThePupilsWhoFinish()
        {
            Simulation sim = Town();
            SecondarySchoolRules.State(sim).Status = DistrictBuildStatus.Open;
            Citizen[] g = Young(sim, 17, 17, 16);
            foreach (Citizen c in g) { c.Education = 1; c.SecondaryYears = SecondarySchoolRules.Def(sim).Years - 1; }
            Assert.That(CollegeRules.Ready(sim), Is.Empty, "nobody holds Secondary today");
            List<Citizen> next = CollegeRules.Ready(sim, 1);
            Close(sim);
            Assert.That(CollegeRules.Students(sim).Select(c => c.Id).OrderBy(i => i), Is.EqualTo(next.Select(c => c.Id).OrderBy(i => i)), "those it named are those who started");
            Assert.That(next.Count, Is.EqualTo(2), "the 16-year-old is too young");
        }

        // AC-1: from the Town, 40% of 8,00,000; a gift, a loan, a bond and the grant pay for it as for any work; 96 hours; its upkeep and big repair.
        [Test]
        public void Build()
        {
            Simulation early = SolarKit.Town();
            early.State.Era.Current--;
            Assert.That(early.Execute(new CommissionWorks(Now(early), "college")).Reason, Is.EqualTo(RejectReason.EraLocked));

            Simulation sim = SolarKit.Town();
            ElectionRules.State(sim).GrantLeft = 0;
            long t = Now(sim), cash = sim.State.Treasury.Cash, share = MarketRules.Indexed(sim, 320_000 * Coin);
            Ok(sim, new CommissionWorks(t, "college", 20_000 * Coin));
            Assert.That(cash - sim.State.Treasury.Cash, Is.EqualTo(share - 20_000 * Coin), "40% of 8,00,000, less your gift");
            Assert.That(sim.Execute(new CommissionWorks(t, "college")).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            sim.AdvanceTo(t + 96 * 3600 - 1);
            Assert.That(CollegeRules.IsOpen(sim), Is.False);
            sim.AdvanceTo(t + 97 * 3600);
            Assert.That(CollegeRules.IsOpen(sim), Is.True);
            Assert.That(sim.PendingEvents.OfType<CollegeOpened>().Count(), Is.EqualTo(1));
            Assert.That(TreasuryRules.LineActive(sim, TreasuryRules.Def(sim).Lines.Single(l => l.Id == "college")), Is.True);
            Assert.That(RepairRules.Of(sim, RepairRules.College).Due, Is.GreaterThan(0));
            Assert.That(LandValueRules.Parts(sim, CollegeRules.Def(sim).Tile).Any(p => p.Key == "college"), Is.True);

            foreach (bool bond in new[] { false, true })
            {
                Simulation debt = SolarKit.Town();
                ElectionRules.State(debt).GrantLeft = 0;
                BorrowingTests.Books(debt, 1_000_000);
                Ok(debt, new CommissionWorks(Now(debt), "college", 0, 50_000 * Coin, bond, 16));
                Assert.That(debt.State.Treasury.Debts.Single().WorkId, Is.EqualTo("college"));
            }
        }

        // AC-2: the best marks first, only who may, up to 15 a close and 60 in all, and never a family that couldn't live without the pay.
        [Test]
        public void Intake()
        {
            Simulation sim = Town();
            Citizen[] g = Young(sim, 17, 19, 20, 21, 16); // everybody is a year older at the close
            Citizen reads = g[1];
            reads.Education = 1;
            Citizen poor = Young(sim, 19)[0];
            Household needy = sim.State.Citizens.Household(poor.HouseholdId);
            foreach (long id in needy.Members.Where(id => id != poor.Id)) sim.State.Citizens.Citizen(id).BornSeason = CitizenRules.BornFor(sim, 70);
            Close(sim);
            Assert.That(CollegeRules.Studying(g[0]) && CollegeRules.Studying(g[2]), Is.True);
            Assert.That(new[] { g[1], g[3], g[4] }.Any(CollegeRules.Studying), Is.False, "one who only reads, one too old, one too young");
            Assert.That(CollegeRules.Studying(poor), Is.False, "two elders live on their pay");
            Assert.That(g[0].CollegeLeft, Is.EqualTo(4));
            Assert.That(HouseholdRules.WorksOutside(sim, g[0]), Is.False, "earns nothing meanwhile");
            Assert.That(sim.State.Citizens.Household(g[0].HouseholdId).Members, Does.Contain(g[0].Id), "at home");
            Assert.That(SchoolRules.Met(sim, sim.State.Citizens.Household(g[0].HouseholdId)) || CollegeRules.AtHome(sim, sim.State.Citizens.Household(g[0].HouseholdId)), Is.True);

            Simulation full = Town();
            var all = new List<Citizen>();
            for (int i = 0; i < 10; i++) all.AddRange(Young(full, 18, 18, 18));
            foreach (Citizen c in all) c.Crafting = Fixed.FromInt((int)(c.Id % 40));
            var best = CollegeRules.Ready(full).Where(c => CitizenRules.Age(full, c) >= 18).Take(15).Select(c => c.Id).ToList();
            Close(full);
            Assert.That(CollegeRules.Students(full).Select(c => c.Id), Is.EquivalentTo(best), "fifteen, by marks");
            for (int i = 0; i < 3; i++) Close(full);
            Assert.That(CollegeRules.Students(full).Count, Is.LessThanOrEqualTo(60));
        }

        // A family's savings pay for food once a close, not again when one of them starts.
        [Test]
        public void SavingsDrawnOnce()
        {
            long After(bool college)
            {
                Simulation sim = Town();
                if (!college) CollegeRules.State(sim).Status = DistrictBuildStatus.None;
                Citizen g = Young(sim, 19)[0];
                Close(sim);
                Household x = sim.State.Citizens.Household(g.HouseholdId);
                Assert.That(CollegeRules.Studying(g), Is.EqualTo(college));
                return x.Savings + System.Math.Max(0, HouseholdRules.FoodFromSavings(sim, x));
            }
            Assert.That(After(true), Is.EqualTo(After(false)).Within(2), "savings before food are the same either way");
        }

        // AC-2: four seasons, then a graduate: half as much again as one who can only read, at least 50 skill, and a trade.
        [Test]
        public void Finish()
        {
            Simulation sim = Town();
            Citizen g = Young(sim, 18)[0];
            for (int i = 0; i < 4; i++) { Close(sim); Assert.That(CollegeRules.Studying(g), Is.True, "season " + (i + 1)); Assert.That(g.Spouse, Is.Zero); }
            Close(sim);
            Assert.That(CollegeRules.IsGraduate(g), Is.True);
            Assert.That(g.Crafting, Is.GreaterThanOrEqualTo(Fixed.FromInt(50)));
            Assert.That(new[] { ScholarSubject.Teacher, ScholarSubject.Engineer, ScholarSubject.Doctor }, Does.Contain(g.Subject));
            Assert.That(HouseholdRules.WorksOutside(sim, g), Is.True);
            var reader = new Citizen { Education = 1 };
            long pay = 1_000 * Coin;
            Assert.That((double)SchoolRules.WithPremium(sim, g, pay) / SchoolRules.WithPremium(sim, reader, pay), Is.EqualTo(1.5).Within(0.001));
        }

        [Test]
        public void Subjects_TwoInFive_TwoInFive_OneInFive()
        {
            Simulation sim = Town();
            for (int i = 0; i < 100; i++) Young(sim, 17, 17, 17);
            foreach (Citizen c in sim.State.Citizens.Citizens) c.Crafting = Fixed.FromInt(20);
            int[] n = new int[4];
            for (int i = 0; i < 4; i++) Close(sim);
            foreach (Citizen c in CollegeRules.Students(sim)) n[(int)c.Subject]++;
            Assert.That(n.Sum(), Is.EqualTo(60));
            Assert.That(n[(int)ScholarSubject.Nurse], Is.Zero);
            Assert.That(n[(int)ScholarSubject.Doctor], Is.InRange(5, 20));
            Assert.That(n[(int)ScholarSubject.Teacher], Is.InRange(14, 34));
        }

        // A college the town doesn't fund teaches nobody that season; worn, it takes fewer but sends nobody home.
        [Test]
        public void Unfunded_And_Worn()
        {
            Simulation sim = Town();
            Citizen g = Young(sim, 18)[0];
            Close(sim);
            Assert.That(g.CollegeLeft, Is.EqualTo(4));
            sim.State.Treasury.Condition[2] = Fixed.FromRatio(1, 10);
            Assert.That(CollegeRules.Working(sim), Is.False);
            CollegeRules.Close(sim);
            Assert.That(g.CollegeLeft, Is.EqualTo(4), "no season counts");
            RepairRules.Of(sim, RepairRules.College).Step = 2;
            Assert.That(CollegeRules.Places(sim), Is.EqualTo(30));
        }

        // AC-3: a graduate in the post does what a scholarship's does, at the same pay.
        [Test]
        public void Trades()
        {
            Simulation sim = ScholarshipTests.Offered(out Citizen g, "tuition", "construction_firm", "private_clinic");
            CitizensState s = sim.State.Citizens;
            Business.Business Of(string type) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == type); }
            var posts = new Dictionary<ScholarSubject, Business.Business> { [ScholarSubject.Teacher] = Of("tuition"), [ScholarSubject.Engineer] = Of("construction_firm"), [ScholarSubject.Doctor] = Of("private_clinic") };
            g.Education = CollegeRules.Level;
            foreach (var kv in posts)
            {
                g.Subject = kv.Key;
                foreach (var other in posts) Assert.That(ScholarshipRules.CanTake(sim, g, other.Value.Id), Is.EqualTo(other.Key == kv.Key), kv.Key + " at " + other.Key);
                long asked = HiringRules.OfferWage(sim, HiringRules.TownApplicant(sim, g, kv.Value.Id), OfferLevel.Asked);
                Business.Business b = kv.Value;
                BusinessRules.LetWorkerGo(sim, b);
                CashTo(sim, 1_000_000 * Coin);
                Ok(sim, new PutCash(Now(sim), b.Id, 200_000 * Coin));
                HiringRules.HireWorker(sim, HiringRules.TownApplicant(sim, g, b.Id), asked, 0);
                if (kv.Key == ScholarSubject.Teacher)
                {
                    Assert.That(ScholarshipRules.TuitionGain(sim, b), Is.EqualTo(2));
                    Assert.That(ScholarshipRules.ScholarPay(sim, g, b), Is.EqualTo(System.Math.Max(asked, MarketRules.Indexed(sim, 30_000 * Coin))), "the district tops it up");
                }
                if (kv.Key == ScholarSubject.Engineer)
                {
                    Assert.That(ScholarshipRules.WithEngineer(sim, b, 1000), Is.EqualTo(1100));
                    Assert.That(ScholarshipRules.ScholarPay(sim, g, b), Is.EqualTo(asked));
                }
                if (kv.Key == ScholarSubject.Doctor) Assert.That(ScholarshipRules.DoctorShare(sim, b), Is.EqualTo(Fixed.FromRatio(1, 10)));
                BusinessRules.LetWorkerGo(sim, b);
                g.Job = CitizenJob.None;
            }
            g.Education = SecondarySchoolRules.Level;
            Assert.That(posts.Values.Any(b => ScholarshipRules.CanTake(sim, g, b.Id)), Is.False, "not without the degree");
        }

        // AC-4: from its opening no scholarship is offered and a waiting one is gone; a student you pay for finishes as promised.
        [Test]
        public void Scholarships()
        {
            Simulation sim = ScholarshipTests.Offered(out Citizen g);
            Ok(sim, new SponsorStudent(Now(sim), g.Id, ScholarSubject.Nurse));
            Citizen waiting = Young(sim, 18)[0];
            sim.State.Citizens.ScholarOffers.Add(waiting.Id);
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.GiftsFromFounder, -5_000_000 * Coin));
            Ok(sim, new CommissionWorks(Now(sim), "college"));
            sim.DrainEvents();
            sim.State.Citizens.ScholarOffers.Clear();
            CollegeRules.State(sim).ReadyAt = Now(sim);
            sim.State.Citizens.ScholarOffers.Add(waiting.Id);
            while (!CollegeRules.IsOpen(sim)) sim.AdvanceTo(Now(sim) + 3600);
            Assert.That(sim.State.Citizens.ScholarOffers, Is.Empty);
            Assert.That(sim.Execute(new SponsorStudent(Now(sim), waiting.Id, ScholarSubject.Nurse)).Reason, Is.EqualTo(RejectReason.NoScholarship));
            for (int i = 0; i < 4 && ScholarshipRules.Of(sim, g.Id)?.StudyLeft > 0; i++) Close(sim);
            Assert.That(ScholarshipRules.IsNurse(sim, g), Is.True, "yours came back");
            Assert.That(sim.State.Citizens.ScholarOffers, Is.Empty, "none offered at any close");
        }

        [Test]
        public void SavedAndCloned()
        {
            Simulation sim = Town();
            Young(sim, 18, 19, 20);
            Close(sim);
            Assert.That(CollegeRules.Students(sim), Is.Not.Empty);
            Assert.That(sim.State.Clone(false).ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            sim.State.CommandLog.Checkpoint(null);
            LoadResult r = SaveTests.RoundTrip(sim);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
        }
    }
}
