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
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>US-351 (spec 049 §3.5, AC-8): your own child at the college, and in the post of their trade in your business.</summary>
    public class FamilyCollegeTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Close(Simulation sim)
        {
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            sim.State.Township.Events.Effects.Clear(); // no festival, fire or recession in the sums
        }

        private static long Cash(Simulation sim) { return sim.State.Ledger.Cash; }

        private static RejectReason Ask(Simulation sim, Command c) { return sim.Execute(c).Reason; }

        /// <summary>A Town with the college open, the founder married, and a child of this age through secondary school who works outside.</summary>
        internal static Simulation Town(out Citizen child, bool female = false, int age = 19)
        {
            Simulation sim = PrivateClinicKit.Town();
            CashTo(sim, 5_000_000 * Coin);
            CollegeRules.State(sim).Status = DistrictBuildStatus.Open;
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 50_000_000 * Coin), new Posting(Account.GiftsFromFounder, -50_000_000 * Coin));
            sim.State.Treasury.Condition[2] = Fixed.One;
            Ok(sim, new Marry(Now(sim), "Sita"));
            child = Child(sim, female, age);
            sim.DrainEvents();
            return sim;
        }

        private static Citizen Child(Simulation sim, bool female, int age)
        {
            CitizensState s = sim.State.Citizens;
            var c = new Citizen
            {
                Id = s.NextCitizenId++, Female = female, BornSeason = CitizenRules.BornFor(sim, age), Health = Fixed.One, Father = Citizen.FounderId, Mother = FamilyRules.Wife(sim).Id,
                HouseholdId = s.Family.Id, Village = -1, GivenName = female ? "Asha" : "Arjun", Education = SecondarySchoolRules.Level, FamilyWork = FamilyWork.Outside,
            };
            s.Citizens.Add(c);
            s.Family.Members.Add(c.Id);
            return c;
        }

        private static void Graduate(Citizen c, ScholarSubject s)
        {
            c.Education = CollegeRules.Level;
            c.Subject = s;
            c.Crafting = Fixed.FromInt(50);
        }

        private static long Fees(Simulation sim) { return sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.collegeFee"); }

        // Four fees, the first now; home but nowhere at work, no match; then the level and the pay. The town's 60 places don't change.
        [Test]
        public void FourSeasons_ThenAGraduate()
        {
            Simulation sim = Town(out Citizen c);
            long fee = MarketRules.Indexed(sim, 6_000 * Coin), cash = Cash(sim), literate = SchoolRules.WithPremium(sim, c, 1000);
            Assert.That(FamilyRules.WorksOutside(sim, c), Is.True);
            c.Match = 3;
            Ok(sim, new SendToCollege(Now(sim), c.Id, ScholarSubject.Doctor));
            Assert.That(cash - Cash(sim), Is.EqualTo(fee), "the first season now");
            Assert.That((FamilyRules.WorksOutside(sim, c), FamilyRules.MemberHours(sim, c), c.Match), Is.EqualTo((false, Fixed.Zero, -1L)));
            Assert.That((CollegeRules.Students(sim).Count, FamilyCollegeRules.Students(sim).Count), Is.EqualTo((0, 1)), "a seat beyond the town's places");
            Assert.That(Ask(sim, new SetFamilyWork(Now(sim), c.Id, FamilyWork.Fields)), Is.EqualTo(RejectReason.AtCollege));
            Assert.That(Ask(sim, new SendToCollege(Now(sim), c.Id, ScholarSubject.Teacher)), Is.EqualTo(RejectReason.AtCollege));
            for (int i = 3; i >= 1; i--)
            {
                Assert.That(CloseDues.Next(sim).Single(d => d.Kind == DueKind.College).Amount, Is.GreaterThanOrEqualTo(fee), "shown before the close");
                Close(sim);
                Assert.That((c.CollegeLeft, Fees(sim), c.Match), Is.EqualTo((i, 5L - i, -1L)));
            }
            Assert.That(CloseDues.Next(sim).Any(d => d.Kind == DueKind.College), Is.False, "nothing more to pay");
            Close(sim);
            Assert.That((c.CollegeLeft, c.Education, c.Subject, Fees(sim)), Is.EqualTo((0, CollegeRules.Level, ScholarSubject.Doctor, 4L)));
            Assert.That(sim.PendingEvents.OfType<ChildGraduated>().Single().CitizenId, Is.EqualTo(c.Id));
            Assert.That(sim.State.Chronicle.Entries.Single(e => e.Kind == ChronicleKind.FamilyGraduate).B, Is.EqualTo(c.Id));
            Assert.That(FamilyRules.WorksOutside(sim, c), Is.True, "back to what they did");
            Assert.That(SchoolRules.WithPremium(sim, c, 1000), Is.GreaterThan(literate));
            Assert.That(Ask(sim, new SendToCollege(Now(sim), c.Id, ScholarSubject.Teacher)), Is.EqualTo(RejectReason.AlreadyGraduate));
        }

        [Test]
        public void WhoMayGo()
        {
            Simulation sim = Town(out Citizen c);
            RejectReason Send(long id) { return sim.Preview(new SendToCollege(Now(sim), id, ScholarSubject.Engineer)).Reason; }
            Assert.That(Send(c.Id), Is.EqualTo(RejectReason.None));
            Assert.That(Send(FamilyRules.Wife(sim).Id), Is.EqualTo(RejectReason.NotFamily), "not your wife");
            Assert.That(Send(Child(sim, true, 26).Id), Is.EqualTo(RejectReason.NotCollegeAge));
            Assert.That(Send(Child(sim, true, 25).Id), Is.EqualTo(RejectReason.None));
            Assert.That(sim.Preview(new SendToCollege(Now(sim), c.Id, ScholarSubject.Nurse)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "the college teaches three subjects");
            c.Education = 1;
            Assert.That(Send(c.Id), Is.EqualTo(RejectReason.NeedsSecondary));
            c.Education = SecondarySchoolRules.Level;
            CashTo(sim, 100 * Coin);
            Assert.That(Send(c.Id), Is.EqualTo(RejectReason.InsufficientFunds));
            CashTo(sim, 100_000 * Coin);
            sim.State.Treasury.Condition[2] = Fixed.Zero;
            Assert.That(Send(c.Id), Is.EqualTo(RejectReason.CollegeUnpaid));
            CollegeRules.State(sim).Status = DistrictBuildStatus.None;
            Assert.That(Send(c.Id), Is.EqualTo(RejectReason.NoCollege));
        }

        // Unpaid at a close they come home with nothing finished, as when you bring them home; no fee is taken while Education keeps the college closed.
        [Test]
        public void Home_Unpaid_OrByYou()
        {
            Simulation sim = Town(out Citizen c);
            Ok(sim, new SendToCollege(Now(sim), c.Id, ScholarSubject.Engineer));
            Close(sim);
            sim.State.Treasury.Condition[2] = Fixed.Zero;
            Assert.That(FamilyCollegeRules.NextFees(sim), Is.Zero);
            sim.State.Treasury.Condition[2] = Fixed.One;
            FamilyCollegeRules.Close(sim);
            Assert.That(c.CollegeLeft, Is.EqualTo(2));
            CashTo(sim, 10 * Coin);
            FamilyCollegeRules.Close(sim);
            Assert.That((c.CollegeLeft, c.Education, Cash(sim)), Is.EqualTo((0, SecondarySchoolRules.Level, 10 * Coin)));
            Assert.That(sim.PendingEvents.OfType<ChildCameHome>().Single().CitizenId, Is.EqualTo(c.Id));
            CashTo(sim, 100_000 * Coin);
            Ok(sim, new SendToCollege(Now(sim), c.Id, ScholarSubject.Engineer));
            Ok(sim, new LeaveCollege(Now(sim), c.Id));
            Assert.That((c.CollegeLeft, c.Education, FamilyRules.WorksOutside(sim, c)), Is.EqualTo((0, SecondarySchoolRules.Level, true)));
        }

        // The post: whoever holds it goes, the usual wage moves from the clinic to your wallet to the coin, and net worth doesn't change by it.
        [Test]
        public void ThePost_PaysYourWallet()
        {
            Simulation sim = Town(out Citizen c);
            Business.Business b = PrivateClinicKit.Open(sim);
            Assert.That(Ask(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id)), Is.EqualTo(RejectReason.UnknownBusiness), "not a doctor yet");
            Graduate(c, ScholarSubject.Engineer);
            Assert.That(Ask(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id)), Is.EqualTo(RejectReason.UnknownBusiness), "an engineer isn't one either");
            Graduate(c, ScholarSubject.Doctor);
            long wage = MarketRules.Indexed(sim, 48_000 * Coin), rest = PeopleRules.RestOfSeason(sim, wage), mine = Cash(sim), its = b.Ledger.Cash, worth = Reporting.NetWorth(sim).Total;
            Ok(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id));
            Assert.That((Cash(sim) - mine, its - b.Ledger.Cash), Is.EqualTo((rest, rest)), "the old doctor had not finished a season: no severance");
            Assert.That(Reporting.NetWorth(sim).Total, Is.EqualTo(worth));
            Assert.That((b.WorkerCitizen, sim.State.People.WorkerAt(b.Id).Wage, FamilyRules.WorksOutside(sim, c)), Is.EqualTo((c.Id, wage, false)));
            Assert.That(ScholarshipRules.DoctorShare(sim, b), Is.GreaterThan(Fixed.Zero), "what any trained doctor does");
            Assert.That(Ask(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id)), Is.EqualTo(RejectReason.AlreadyStaffed));
            for (int i = 0; i < 6; i++)
            {
                Close(sim);
                long paid = sim.State.Ledger.Entries.Last(e => e.DescriptionKey == "ledger.familyWage").Postings.Single(l => l.Account == Account.Cash).Amount;
                Assert.That(paid, Is.EqualTo(MarketRules.Indexed(sim, 48_000 * Coin)), "each close, at today's prices");
                Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
                Assert.That(b.Ledger.Reconcile(), Is.Null);
            }
            Assert.That(sim.State.People.WorkerAt(b.Id)?.CitizenId, Is.EqualTo(c.Id));
            Assert.That(sim.State.People.HrEvents.Any(e => e.Place == b.Id), Is.False);
            Assert.That(sim.PendingEvents.OfType<HrEventRaised>().Any(e => e.Place == b.Id), Is.False, "no raise, no offer, no sick note from your own child");
        }

        // The days not worked go back, so giving and taking the post again draws no wage twice.
        [Test]
        public void OtherWork_GivesTheRestBack()
        {
            Simulation sim = Town(out Citizen c);
            Business.Business b = PrivateClinicKit.Open(sim, staffed: false);
            Graduate(c, ScholarSubject.Doctor);
            long mine = Cash(sim), its = b.Ledger.Cash, cost = b.Ledger.Balance(Account.HiredLabour);
            for (int i = 0; i < 5; i++)
            {
                Ok(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id));
                Ok(sim, new SetFamilyWork(Now(sim), c.Id, FamilyWork.Outside));
            }
            Assert.That((Cash(sim), b.Ledger.Cash, b.Ledger.Balance(Account.HiredLabour)), Is.EqualTo((mine, its, cost)));
            Assert.That((b.Worker, FamilyRules.WorksOutside(sim, c)), Is.EqualTo((WorkerKind.None, true)));
            Ok(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id));
            Close(sim);
            mine = Cash(sim);
            int name = sim.State.People.Reputation;
            Ok(sim, new LetWorkerGo(Now(sim), b.Id));
            Assert.That((b.Worker, c.Job, sim.State.People.Reputation), Is.EqualTo((WorkerKind.None, CitizenJob.None, name)), "let go from the business's page: no severance and nothing said of you as an employer");
            Assert.That(mine - Cash(sim), Is.GreaterThan(0));
        }

        // The review's money pump: with an empty wallet nothing could go back, and the same wage was drawn again. Now a post is left only when the wallet can return the days not worked.
        [Test]
        public void AnEmptyWallet_KeepsThePost()
        {
            Simulation sim = Town(out Citizen c, female: true);
            Business.Business b = PrivateClinicKit.Open(sim, staffed: false);
            Graduate(c, ScholarSubject.Doctor);
            Ok(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id));
            long due = FamilyCollegeRules.DaysNotWorked(sim, c), wedding = FamilyRules.WeddingCost(sim);
            Assert.That(due, Is.EqualTo(PeopleRules.RestOfSeason(sim, FamilyCollegeRules.Wage(sim, b, c))));
            CashTo(sim, due - 1);
            Assert.That(Ask(sim, new SetFamilyWork(Now(sim), c.Id, FamilyWork.Outside)), Is.EqualTo(RejectReason.InsufficientFunds));
            Assert.That(Ask(sim, new LetWorkerGo(Now(sim), b.Id)), Is.EqualTo(RejectReason.InsufficientFunds));
            Assert.That((b.WorkerCitizen, Cash(sim)), Is.EqualTo((c.Id, due - 1)), "nothing moved");
            c.Match = 1;
            CashTo(sim, wedding + due - 1);
            Assert.That(Ask(sim, new AnswerMatch(Now(sim), c.Id, true)), Is.EqualTo(RejectReason.InsufficientFunds), "the wedding and the days not worked");
            CashTo(sim, wedding + due);
            Ok(sim, new AnswerMatch(Now(sim), c.Id, true));
            Assert.That((Cash(sim), b.Worker), Is.EqualTo((0L, WorkerKind.None)));
        }

        // A business that closes gets the days not worked back first, as far as your wallet goes, and pays no severance; a waiting match is left alone by a post.
        [Test]
        public void Closing_AndAMatchKept()
        {
            Simulation sim = Town(out Citizen c);
            Business.Business b = PrivateClinicKit.Open(sim, staffed: false);
            Graduate(c, ScholarSubject.Doctor);
            c.Match = 1;
            Ok(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id));
            Assert.That(c.Match, Is.EqualTo(1));
            long wages = -sim.State.Ledger.Balance(Account.FamilyWages);
            Assert.That(wages, Is.GreaterThan(0));
            Ok(sim, new CloseBusiness(Now(sim), b.Id));
            Assert.That((sim.State.Ledger.Balance(Account.FamilyWages), c.Job), Is.EqualTo((0L, CitizenJob.None)), "every coin of it went back");
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // Overtime is theirs like the wage, and the minimum wage holds for them.
        [Test]
        public void Overtime_AndTheHomeNobodyCounts()
        {
            Simulation sim = Town(out Citizen c);
            Business.Business b = PrivateClinicKit.Open(sim, staffed: false);
            Graduate(c, ScholarSubject.Doctor);
            Ok(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id));
            Worker w = sim.State.People.WorkerAt(b.Id);
            long mine = Cash(sim);
            Assert.That(WorkRules.Pay(sim, w, 500 * Coin, "ledger.overtime"), Is.True);
            Assert.That(Cash(sim) - mine, Is.EqualTo(500 * Coin));
            Assert.That(WorkRules.Home(sim, w), Is.EqualTo(Fixed.Zero), "your own family has no happiness of its own to read");
        }

        // An engineer's wage is 40% more, and the district adds to a teacher's.
        [Test]
        public void EngineerAndTeacher()
        {
            Simulation sim = Town(out Citizen c);
            Business.Business tuition = InvoiceTests.Found(sim, "tuition");
            Graduate(c, ScholarSubject.Teacher);
            long wage = MarketRules.Indexed(sim, 20_000 * Coin), all = MarketRules.Indexed(sim, 30_000 * Coin), mine = Cash(sim), its = tuition.Ledger.Cash;
            long severance = FamilyCollegeRules.Severance(sim, tuition);
            Ok(sim, new GiveFamilyPost(Now(sim), c.Id, tuition.Id));
            Assert.That(its - tuition.Ledger.Cash, Is.EqualTo(PeopleRules.RestOfSeason(sim, wage) + severance));
            Assert.That(Cash(sim) - mine, Is.EqualTo(PeopleRules.RestOfSeason(sim, wage) + PeopleRules.RestOfSeason(sim, all - wage)), "10,000 a season from the district");
            Assert.That(ScholarshipRules.TuitionGain(sim, tuition), Is.EqualTo(ScholarshipRules.Def(sim).TuitionGain));
            Ok(sim, new SetFamilyWork(Now(sim), c.Id, FamilyWork.Fields));
            Assert.That(Cash(sim), Is.EqualTo(mine), "the district's part goes back too");
            Graduate(c, ScholarSubject.Engineer);
            int firm = sim.Config.Game.Businesses.Types.ToList().FindIndex(x => x.Id == "construction_firm");
            int type = tuition.Type;
            tuition.Type = firm;
            Assert.That(FamilyCollegeRules.Wage(sim, tuition, c), Is.EqualTo(MarketRules.Indexed(sim, 50_400 * Coin)));
            tuition.Type = type;
        }

        // A business that can't pay: they stay, unpaid; a daughter who marries leaves the post, and Not yet keeps her; an elder stops.
        [Test]
        public void Unpaid_Married_AndOld()
        {
            Simulation sim = Town(out Citizen c, female: true);
            Business.Business b = PrivateClinicKit.Open(sim, staffed: false);
            Graduate(c, ScholarSubject.Doctor);
            Ok(sim, new GiveFamilyPost(Now(sim), c.Id, b.Id));
            Worker w = sim.State.People.WorkerAt(b.Id);
            long drain = BusinessBooks.CanSpend(sim, b) - 100 * Coin, mine = Cash(sim);
            Assert.That(BusinessBooks.Draw(sim, b, drain), Is.True); // its cash, then its overdraft
            b.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Repairs, drain), new Posting(Account.Cash, -drain));
            FamilyCollegeRules.Renew(sim, b, w);
            Assert.That((Cash(sim), w.Wage, b.WorkerCitizen), Is.EqualTo((mine, 0L, c.Id)), "unpaid this season, and still there");

            CashTo(sim, 1_000_000 * Coin);
            c.Match = 1;
            Ok(sim, new AnswerMatch(Now(sim), c.Id, false));
            Assert.That(b.WorkerCitizen, Is.EqualTo(c.Id));
            c.Match = 1;
            Ok(sim, new AnswerMatch(Now(sim), c.Id, true));
            Assert.That((b.Worker, sim.State.People.WorkerAt(b.Id), c.Gone), Is.EqualTo((WorkerKind.None, (Worker)null, CitizenGone.MarriedAway)));

            Citizen old = Child(sim, false, 40);
            Graduate(old, ScholarSubject.Doctor);
            b.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 500_000 * Coin), new Posting(Account.OwnersCapital, -500_000 * Coin));
            Ok(sim, new GiveFamilyPost(Now(sim), old.Id, b.Id));
            old.BornSeason = CitizenRules.BornFor(sim, 60);
            sim.AdvanceTo(Now(sim) + 2 * 3600);
            Assert.That((b.Worker, old.Job), Is.EqualTo((WorkerKind.None, CitizenJob.Retired)));
        }

        [Test]
        public void SavedAndCloned()
        {
            Simulation sim = Town(out Citizen c);
            Ok(sim, new SendToCollege(Now(sim), c.Id, ScholarSubject.Teacher));
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone());
            Assert.That(copy.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(copy.State.Citizens.Citizen(c.Id).Subject, Is.EqualTo(ScholarSubject.Teacher));

            // Through a save: one child studying, one in a post; both towns go on alike.
            Business.Business b = PrivateClinicKit.Open(sim, staffed: false);
            Citizen doctor = Child(sim, true, 23);
            Graduate(doctor, ScholarSubject.Doctor);
            Ok(sim, new GiveFamilyPost(Now(sim), doctor.Id, b.Id));
            sim.State.CommandLog.Checkpoint(null); // the test's own cash commands have no save encoding
            sim.DrainEvents();
            Saves.LoadResult r = Saves.SaveCodec.Read(Saves.SaveCodec.Write(sim.State, sim.Config, 0, 0, 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(Saves.SaveError.None), r.Detail);
            Simulation loaded = Simulation.FromState(sim.Config, r.State);
            long close = TreasuryTests.NextClose(sim) + 60;
            foreach (Simulation x in new[] { sim, loaded }) x.AdvanceTo(close);
            Assert.That(loaded.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That((loaded.State.Citizens.Citizen(c.Id).CollegeLeft, loaded.State.People.WorkerAt(b.Id).CitizenId), Is.EqualTo((sim.State.Citizens.Citizen(c.Id).CollegeLeft, doctor.Id)));
        }
    }
}
