using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-322 (spec 043 §3.7, ADR 0296): scholarships and locally trained professionals.</summary>
    public class ScholarshipTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static void Close(Simulation sim) { sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60); }
        private static long Cost(Simulation sim) { return MarketRules.Indexed(sim, sim.Config.Game.Scholarships.Cost); }

        /// <summary>A Town whose public clinic is open with its doctor, as its gate leaves it.</summary>
        internal static Simulation Town()
        {
            Simulation sim = Uses.Town();
            ClinicState s = ClinicRules.State(sim);
            typeof(ClinicState).GetProperty("Status").GetSetMethod(true).Invoke(s, new object[] { ClinicStatus.Open });
            typeof(ClinicState).GetProperty("Doctor").GetSetMethod(true).Invoke(s, new object[] { DoctorStatus.InPost });
            return sim;
        }

        /// <summary>A family with school-leavers of 17, who are 18 (and holding Secondary) at the next close; then the close that offers them.</summary>
        private static Citizen[] Graduates(Simulation sim, int n)
        {
            Household x = AddFamily(sim, 0, new[] { 45, 42 }.Concat(Enumerable.Repeat(17, n)).ToArray());
            x.Savings = 1_000_000 * Coin;
            Citizen[] g = x.Members.Skip(2).Select(id => sim.State.Citizens.Citizen(id)).ToArray();
            for (int i = 0; i < g.Length; i++) { g[i].Education = SecondarySchoolRules.Level; g[i].Crafting = Fixed.FromInt(30 + i * 10); }
            return g;
        }

        /// <summary>A Town with the named businesses open, cash in hand, and one graduate on offer.</summary>
        internal static Simulation Offered(out Citizen g, params string[] types)
        {
            Simulation sim = Town();
            var tiles = new System.Collections.Generic.List<int>();
            foreach (string t in types) tiles.Add(t == "construction_firm" ? Firm(sim).TileId : InvoiceTests.Found(sim, t, tiles.ToArray()).TileId);
            if (types.Length == 0) InvoiceTests.Found(sim, "tea_stall"); // for the cash
            g = Graduates(sim, 1)[0];
            Close(sim);
            return sim;
        }

        private static Business.Business Firm(Simulation sim)
        {
            InvoiceTests.Found(sim, "tea_stall"); // for the cash
            Ok(sim, new LeaseEstatePlot(Now(sim), "est1"));
            Ok(sim, new FoundBusiness(Now(sim), "construction_firm", Uses.Tile(sim, "est1"), 3_000_000 * Coin, false));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        private static Business.Business Of(Simulation sim, string type) { return sim.State.Businesses.Businesses.First(b => BusinessRules.TypeOf(sim, b).Id == type); }

        private static void Sponsor(Simulation sim, Citizen g, ScholarSubject s) { Ok(sim, new SponsorStudent(Now(sim), g.Id, s)); }

        /// <summary>Lets the post's holder go, so it is free when the graduate returns.</summary>
        private static void Free(Simulation sim, string type) { Ok(sim, new LetWorkerGo(Now(sim), Of(sim, type).Id)); }

        private static void Study(Simulation sim, ScholarSubject s) { for (int i = 0; i < sim.Config.Game.Scholarships.Seasons[(int)s]; i++) Close(sim); }

        private static void Reconciles(Simulation sim) { Assert.That(sim.State.Ledger.Reconcile(), Is.Null); }

        // AC-10: up to 2 of the town's 18-year-old secondary graduates at a close, the highest marks first; a subject needs its business.
        [Test]
        public void Offer()
        {
            Simulation early = Uses.Township();
            Graduates(early, 1);
            Close(early);
            Assert.That(early.State.Citizens.ScholarOffers, Is.Empty, "from the Town");

            Simulation sim = Town();
            Citizen[] g = Graduates(sim, 3);
            Close(sim);
            Assert.That(sim.State.Citizens.ScholarOffers, Is.EqualTo(new[] { g[2].Id, g[1].Id }), "two, by marks");
            Assert.That(ScholarshipRules.CanSubject(sim, ScholarSubject.Nurse), Is.EqualTo(RejectReason.None));
            foreach (ScholarSubject s in new[] { ScholarSubject.Teacher, ScholarSubject.Engineer, ScholarSubject.Doctor })
                Assert.That(sim.Execute(new SponsorStudent(Now(sim), g[2].Id, s)).Reason, Is.EqualTo(RejectReason.SubjectUnavailable), s + " without its business");
            Assert.That(sim.Execute(new SponsorStudent(Now(sim), g[0].Id, ScholarSubject.Nurse)).Reason, Is.EqualTo(RejectReason.NoScholarship));
            Ok(sim, new DeclineScholarship(Now(sim), g[1].Id));
            Assert.That(sim.State.Citizens.ScholarOffers, Is.EqualTo(new[] { g[2].Id }));
            Close(sim);
            Assert.That(sim.State.Citizens.ScholarOffers, Is.Empty, "19 now: the card lapsed");
        }

        // AC-10: paid upfront each season; the student is not a resident; stopping brings them home with nothing.
        [Test]
        public void Study()
        {
            Simulation sim = Offered(out Citizen g);
            int residents = TreasuryRules.Residents(sim);
            long cash = sim.State.Ledger.Cash;
            Sponsor(sim, g, ScholarSubject.Nurse);
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(Cost(sim)));
            Assert.That(TreasuryRules.Residents(sim), Is.EqualTo(residents - 1), "away");
            Assert.That(HouseholdRules.WorksOutside(sim, g), Is.False);
            Close(sim);
            Assert.That(sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.scholarship"), Is.EqualTo(2), "the second season");
            Assert.That(sim.State.Ledger.Entries.Where(e => e.DescriptionKey == "ledger.scholarship").SelectMany(e => e.Postings).Where(p => p.Amount > 0).Select(p => p.Account), Is.All.EqualTo(Account.GiftsToVillage), "a gift, not farm costs");
            Ok(sim, new StopScholarship(Now(sim), g.Id));
            Assert.That(ScholarshipRules.Of(sim, g.Id), Is.Null);
            Assert.That(HouseholdRules.WorksOutside(sim, g), Is.True);
            Assert.That(TreasuryRules.Residents(sim), Is.EqualTo(residents));
            Reconciles(sim);

            Simulation poor = Offered(out Citizen p);
            Sponsor(poor, p, ScholarSubject.Nurse);
            long all = poor.State.Ledger.Cash;
            poor.State.Ledger.Post(Now(poor), poor.Period, "test", "test", new Posting(Account.Cash, -all), new Posting(Account.Sales, all));
            foreach (Business.Business b in poor.State.Businesses.Businesses) b.Status = BusinessStatus.Closed;
            Close(poor);
            Assert.That(ScholarshipRules.Of(poor, p.Id), Is.Null, "can't pay: home with nothing");
        }

        // AC-10: after three seasons a nurse returns, adds 100 places to the public clinic and earns the district's wage.
        [Test]
        public void Nurse()
        {
            Simulation sim = Offered(out Citizen g);
            int places = ClinicRules.Capacity(sim);
            Sponsor(sim, g, ScholarSubject.Nurse);
            Close(sim);
            Close(sim);
            Assert.That(ScholarshipRules.Studying(sim, g), Is.True);
            Close(sim);
            Assert.That(ScholarshipRules.Studying(sim, g), Is.False);
            Assert.That(ClinicRules.Capacity(sim), Is.EqualTo(places + 100));
            Assert.That(g.Crafting, Is.GreaterThanOrEqualTo(Fixed.FromInt(50)), "trained");
            Assert.That(HouseholdRules.WorksOutside(sim, g), Is.False);
            for (int i = 0; i < 12; i++) Close(sim);
            Assert.That(ClinicRules.Capacity(sim), Is.EqualTo(places + 100), "still the nurse after the bond");
        }

        // AC-10: a teacher takes the tutor's post by the card, and the pupils gain 2 a season.
        [Test]
        public void Post()
        {
            Simulation sim = Offered(out Citizen g, "tuition");
            Business.Business t = Of(sim, "tuition");
            Sponsor(sim, g, ScholarSubject.Teacher);
            Assert.That(ScholarshipRules.CanSubject(sim, ScholarSubject.Teacher), Is.EqualTo(RejectReason.SubjectUnavailable), "one at a time");
            Study(sim, ScholarSubject.Teacher);
            Assert.That(ScholarshipRules.TuitionGain(sim, t), Is.EqualTo(1), "not in the post yet");
            Ok(sim, new AnswerScholarPost(Now(sim), g.Id, true));
            Assert.That(t.WorkerCitizen, Is.EqualTo(g.Id), "the holder was let go");
            Assert.That(ScholarshipRules.TuitionGain(sim, t), Is.EqualTo(2));
            Assert.That(sim.State.People.WorkerAt(t.Id).Wage, Is.EqualTo(HiringRules.AskedWage(sim, t.Id, g.Crafting, false)), "a hired tutor's wage");
            Reconciles(sim);
        }

        // ADR 0298: the district tops a trained teacher's family up to 30,000 (you pay the tutor's wage), and pays the nurse 30,000.
        [Test]
        public void DistrictTopsUp()
        {
            Simulation sim = Offered(out Citizen g, "tuition");
            Business.Business t = Of(sim, "tuition");
            long floor = MarketRules.Indexed(sim, 30_000 * Coin);
            Assert.That(ScholarshipRules.NurseWage(sim), Is.EqualTo(floor));
            Sponsor(sim, g, ScholarSubject.Teacher);
            Study(sim, ScholarSubject.Teacher);
            Ok(sim, new AnswerScholarPost(Now(sim), g.Id, true));
            long paid = sim.State.People.WorkerAt(t.Id).Wage, earns = MarketRules.Indexed(sim, 30_000 * Coin);
            Assert.That(paid, Is.LessThan(earns), "you pay the tutor's wage");
            Household x = sim.State.Citizens.Household(g.HouseholdId);
            long with = HouseholdRules.Income(sim, x);
            sim.State.Citizens.Scholars.Clear(); // the same family with a hired tutor's pay
            Assert.That(with - HouseholdRules.Income(sim, x), Is.EqualTo(earns - BusinessRules.Wage(sim, BusinessRules.TypeOf(sim, t))));
        }

        // AC-10: an engineer takes only the firm's foreman post, at 40% more, and the pool is 10% larger from the next season.
        [Test]
        public void Engineer()
        {
            Simulation sim = Offered(out Citizen g, "construction_firm");
            Business.Business f = Of(sim, "construction_firm");
            long days = FirmRules.SeasonDays(sim, f);
            Sponsor(sim, g, ScholarSubject.Engineer);
            Study(sim, ScholarSubject.Engineer);
            Free(sim, "construction_firm");
            Ok(sim, new PostJob(Now(sim), f.Id, false));
            Applicant a = P(sim).ApplicantsFor(f.Id).First(x => x.CitizenId == g.Id); // waiting on the board
            long asked = HiringRules.AskedWage(sim, f.Id, g.Crafting, false);
            Assert.That(HiringRules.OfferWage(sim, a, OfferLevel.Asked), Is.EqualTo(Money.RoundToCoin(Money.MulRate(asked, Fixed.Parse("1.4")))));
            Ok(sim, new OfferContract(Now(sim), a.Id, OfferLevel.Asked));
            Assert.That(FirmRules.SeasonDays(sim, f), Is.EqualTo(days + days / 10));
        }

        // AC-10: a doctor at your private clinic draws 10 points more of the visits.
        [Test]
        public void Doctor()
        {
            Simulation sim = Offered(out Citizen g, "private_clinic");
            Business.Business c = Of(sim, "private_clinic");
            var d = PrivateClinicRules.Def(sim, c);
            Fixed before = PrivateClinicRules.Share(sim, d, d.Usual, Fixed.FromInt(3));
            Sponsor(sim, g, ScholarSubject.Doctor);
            Study(sim, ScholarSubject.Doctor);
            Ok(sim, new PutCash(Now(sim), c.Id, 100_000 * Coin)); // the season's wage, upfront
            Ok(sim, new AnswerScholarPost(Now(sim), g.Id, true));
            Assert.That(PrivateClinicRules.Share(sim, d, d.Usual, Fixed.FromInt(3)), Is.GreaterThan(before));
        }

        // AC-10: unfilled for 2 closes and they leave; nothing comes back. Served out, they are an ordinary citizen.
        [Test]
        public void Bond()
        {
            Simulation sim = Offered(out Citizen g, "tuition");
            Sponsor(sim, g, ScholarSubject.Teacher);
            Study(sim, ScholarSubject.Teacher);
            Ok(sim, new AnswerScholarPost(Now(sim), g.Id, false));
            Assert.That(ScholarshipRules.Of(sim, g.Id).Answered, Is.True, "Not now: they wait");
            Close(sim);
            Assert.That(g.Living, Is.True);
            long cash = sim.State.Ledger.Cash;
            Close(sim);
            Assert.That(g.Gone, Is.EqualTo(CitizenGone.Left));
            Assert.That(ScholarshipRules.Of(sim, g.Id), Is.Null);
            Assert.That(sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.scholarship"), Is.EqualTo(3), "not refunded");

            Simulation served = Offered(out Citizen s, "tuition");
            Sponsor(served, s, ScholarSubject.Teacher);
            Study(served, ScholarSubject.Teacher);
            Ok(served, new AnswerScholarPost(Now(served), s.Id, true));
            for (int i = 0; i < 8; i++) Close(served);
            Assert.That(ScholarshipRules.Of(served, s.Id).BondLeft, Is.EqualTo(0));
            Assert.That(ScholarshipRules.TuitionGain(served, Of(served, "tuition")), Is.EqualTo(2), "still a trained teacher");
        }

        // The save keeps the students and the card.
        [Test]
        public void Saved()
        {
            Simulation sim = Offered(out Citizen g);
            Sponsor(sim, g, ScholarSubject.Nurse);
            Graduates(sim, 1);
            Close(sim);
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, 0L), sim.Config, SaveCodec.SchemaVersion);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(r.State.Citizens.Scholars.Single().StudyLeft, Is.EqualTo(2));
            Assert.That(r.State.Citizens.ScholarOffers, Is.EqualTo(sim.State.Citizens.ScholarOffers).And.Not.Empty);
        }
    }
}
