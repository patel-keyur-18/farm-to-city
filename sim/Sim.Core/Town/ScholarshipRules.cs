using System;
using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>What a student studies to be (spec 043 §3.7). Saved by number: add new ones last.</summary>
    public enum ScholarSubject
    {
        Teacher = 0,
        Nurse = 1,
        Engineer = 2,
        Doctor = 3,
    }

    /// <summary>A student you sponsor, then the professional they come back as (spec 043 §3.7, schema 39).</summary>
    public sealed class Scholarship
    {
        public long CitizenId { get; internal set; }
        public ScholarSubject Subject { get; internal set; }

        /// <summary>Seasons of study left; 0 once they are back.</summary>
        public int StudyLeft { get; internal set; }

        /// <summary>Seasons of the work bond left; 0 once served (or before they are back).</summary>
        public int BondLeft { get; internal set; }

        /// <summary>Closes in a row without their post.</summary>
        public int Unfilled { get; internal set; }

        /// <summary>The card asking to give them the job has had its answer.</summary>
        public bool Answered { get; internal set; }

        internal Scholarship Clone() { return (Scholarship)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(CitizenId);
            h.WriteInt((int)Subject);
            h.WriteInt(StudyLeft);
            h.WriteInt(BondLeft);
            h.WriteInt(Unfilled);
            h.WriteBool(Answered);
        }

        internal static Scholarship ReadFrom(SaveReader r)
        {
            return new Scholarship
            {
                CitizenId = r.ReadLong(), Subject = (ScholarSubject)r.ReadInt(), StudyLeft = r.ReadInt(), BondLeft = r.ReadInt(), Unfilled = r.ReadInt(), Answered = r.ReadBool(),
            };
        }
    }

    /// <summary>
    /// Scholarships (spec 043 §3.7, ADR 0296): at each close from the Town up to two of the town's secondary graduates are offered. You pay each
    /// season of study upfront; they come back bonded to a post: your tuition centre's tutor, the public clinic's nurse, your construction firm's
    /// foreman or your private clinic's doctor. Unfilled for two closes, they leave.
    /// </summary>
    public static class ScholarshipRules
    {
        public static ScholarshipDef Def(Simulation sim) { return sim.Config.Game?.Scholarships; }

        public static bool On(Simulation sim) { return Def(sim) != null && sim.State.Citizens != null && sim.State.Businesses != null && TownshipRules.TownReached(sim); }

        /// <summary>New ones are offered: from its opening the college takes over (spec 049 C1); a student you already pay for finishes as promised.</summary>
        public static bool Offering(Simulation sim) { return On(sim) && !CollegeRules.IsOpen(sim); }

        /// <summary>The trade somebody learned: your scholar's, once back, or a graduate of the college's; null for anyone else.</summary>
        public static ScholarSubject? Trade(Simulation sim, long citizenId)
        {
            Scholarship x = Of(sim, citizenId);
            if (x != null) return x.StudyLeft == 0 ? x.Subject : (ScholarSubject?)null;
            Citizen c = sim.State.Citizens?.Citizen(citizenId);
            return CollegeRules.IsGraduate(c) ? c.Subject : (ScholarSubject?)null;
        }

        public static Scholarship Of(Simulation sim, long citizenId) { return sim.State.Citizens?.Scholars.Find(x => x.CitizenId == citizenId); }

        public static bool Studying(Simulation sim, Citizen c) { return Of(sim, c.Id)?.StudyLeft > 0; }

        /// <summary>A trained nurse back from study: at the public clinic for good (the district's post).</summary>
        public static bool IsNurse(Simulation sim, Citizen c)
        {
            Scholarship x = Of(sim, c.Id);
            return c.Living && x != null && x.Subject == ScholarSubject.Nurse && x.StudyLeft == 0 && !HouseholdRules.IsElder(sim, c);
        }

        /// <summary>Away studying, still bonded, or the clinic's nurse: not free for other work.</summary>
        public static bool Bound(Simulation sim, Citizen c)
        {
            Scholarship x = Of(sim, c.Id);
            return x != null && (x.StudyLeft > 0 || x.BondLeft > 0 || x.Subject == ScholarSubject.Nurse);
        }

        /// <summary>Away or still bonded: no marriage until the bond is served, then as anyone (spec 043 §3.7).</summary>
        public static bool HeldFromMarriage(Simulation sim, Citizen c)
        {
            Scholarship x = Of(sim, c.Id);
            return x != null && (x.StudyLeft > 0 || x.BondLeft > 0);
        }

        public static int StudyingNow(Simulation sim)
        {
            int n = 0;
            if (sim.State.Citizens != null) foreach (Scholarship x in sim.State.Citizens.Scholars) if (x.StudyLeft > 0) n++;
            return n;
        }

        /// <summary>What a season of study costs at today's prices.</summary>
        public static long Cost(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Cost); }

        internal static bool Fits(Simulation sim, BusinessTypeDef t, ScholarSubject s)
        {
            return s == ScholarSubject.Teacher ? t.IsTuition : s == ScholarSubject.Engineer ? t.IsFirm : s == ScholarSubject.Doctor && t.IsClinic;
        }

        /// <summary>Your open business whose post the subject takes (null for a nurse, or with none).</summary>
        public static Business.Business PostBusiness(Simulation sim, ScholarSubject s)
        {
            return sim.State.Businesses?.Businesses.Find(b => b.Status == BusinessStatus.Open && Fits(sim, BusinessRules.TypeOf(sim, b), s));
        }

        /// <summary>Whether a subject can be taken up now: its business (or the public clinic) and, but for nurses, nobody else on the way to it.</summary>
        public static RejectReason CanSubject(Simulation sim, ScholarSubject s)
        {
            if (s == ScholarSubject.Nurse) return ClinicRules.State(sim)?.Status == ClinicStatus.Open ? RejectReason.None : RejectReason.SubjectUnavailable;
            if (PostBusiness(sim, s) == null) return RejectReason.SubjectUnavailable;
            foreach (Scholarship x in sim.State.Citizens.Scholars)
                if (x.Subject == s && (x.StudyLeft > 0 || x.BondLeft > 0)) return RejectReason.SubjectUnavailable;
            return RejectReason.None;
        }

        /// <summary>A trained professional who can take the post at <paramref name="place"/> and isn't in one yet.</summary>
        public static bool CanTake(Simulation sim, Citizen c, long place)
        {
            if (c == null || !c.Living || c.Job != CitizenJob.None || place <= 0 || sim.State.Citizens.InFamily(c)) return false;
            ScholarSubject? trade = Trade(sim, c.Id);
            Business.Business b = trade == null ? null : sim.State.Businesses.Find(place);
            return b != null && Fits(sim, BusinessRules.TypeOf(sim, b), trade.Value);
        }

        /// <summary>In the post they studied for (a nurse is always at the clinic).</summary>
        public static bool InPost(Simulation sim, Scholarship x)
        {
            if (x.StudyLeft > 0) return false;
            if (x.Subject == ScholarSubject.Nurse) return true;
            foreach (Business.Business b in sim.State.Businesses.Businesses)
                if (b.Status == BusinessStatus.Open && b.Worker == WorkerKind.Citizen && b.WorkerCitizen == x.CitizenId && Fits(sim, BusinessRules.TypeOf(sim, b), x.Subject)) return true;
            return false;
        }

        private static bool Holds(Simulation sim, Business.Business b, ScholarSubject s)
        {
            return Def(sim) != null && b.Worker == WorkerKind.Citizen && Trade(sim, b.WorkerCitizen) == s;
        }

        /// <summary>The points a season at a tuition centre gives: more under a trained teacher.</summary>
        public static int TuitionGain(Simulation sim, Business.Business b) { return Holds(sim, b, ScholarSubject.Teacher) ? Def(sim).TuitionGain : TuitionRules.Def(sim, b).GainPerSeason; }

        /// <summary>The firm's mason-days with a trained engineer as foreman.</summary>
        public static long WithEngineer(Simulation sim, Business.Business b, long masonDays)
        {
            return Holds(sim, b, ScholarSubject.Engineer) ? masonDays + Money.MulRate(masonDays, Def(sim).MasonDaysBoost) : masonDays;
        }

        /// <summary>
        /// What <paramref name="c"/>'s family takes home from your <paramref name="b"/> as your scholar, or 0 for the trade's usual wage: an engineer what
        /// you pay them, a teacher at least what the district tops them up to (ADR 0298).
        /// </summary>
        public static long ScholarPay(Simulation sim, Citizen c, Business.Business b)
        {
            if (c.Id != b.WorkerCitizen) return 0;
            long paid = sim.State.People?.WorkerAt(b.Id)?.Wage ?? 0;
            if (Holds(sim, b, ScholarSubject.Engineer)) return paid;
            return Holds(sim, b, ScholarSubject.Teacher) ? Math.Max(paid, MarketRules.Indexed(sim, Def(sim).TeacherFamilyPay)) : 0;
        }

        /// <summary>The district's part of that for a trained teacher: what tops your wage up.</summary>
        public static long TopUp(Simulation sim, Citizen c, Business.Business b)
        {
            long pay = ScholarPay(sim, c, b), paid = sim.State.People?.WorkerAt(b.Id)?.Wage ?? 0;
            return pay > paid ? pay - paid : 0;
        }

        /// <summary>The visits' share a trained doctor adds at your clinic.</summary>
        public static Fixed DoctorShare(Simulation sim, Business.Business b) { return b != null && Holds(sim, b, ScholarSubject.Doctor) ? Def(sim).DoctorShareBoost : Fixed.Zero; }

        /// <summary>The wage a trained engineer asks as your firm's foreman: more than a hired one.</summary>
        public static long WithWageBoost(Simulation sim, long citizenId, long place, long asked)
        {
            if (Def(sim) == null || citizenId == 0 || place <= 0) return asked;
            Citizen c = sim.State.Citizens?.Citizen(citizenId);
            return CanTake(sim, c, place) && Trade(sim, citizenId) == ScholarSubject.Engineer ? Money.RoundToCoin(asked + Money.MulRate(asked, Def(sim).EngineerWageBoost)) : asked;
        }

        /// <summary>The places trained nurses add to the public clinic.</summary>
        public static int NurseCapacity(Simulation sim)
        {
            if (Def(sim) == null || sim.State.Citizens == null) return 0;
            int n = 0;
            foreach (Scholarship x in sim.State.Citizens.Scholars)
                if (sim.State.Citizens.Citizen(x.CitizenId) is Citizen c && IsNurse(sim, c)) n++;
            return n * Def(sim).NurseCapacity;
        }

        public static long NurseWage(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).NurseWage); }

        /// <summary>Still free to go: one hired since the card was drawn is not (they may answer the board or a crew's call all season).</summary>
        private static bool Free(Citizen c) { return c != null && c.Living && c.Job == CitizenJob.None; }

        /// <summary>The graduates on this close's card who are still free.</summary>
        public static List<long> Offers(Simulation sim)
        {
            var list = new List<long>();
            if (sim.State.Citizens != null) foreach (long id in sim.State.Citizens.ScholarOffers) if (Free(sim.State.Citizens.Citizen(id))) list.Add(id);
            return list;
        }

        /// <summary>The town's secondary graduates of the offer age with no job of yours and no scholarship, the highest marks first (the founder's family is not asked).</summary>
        private static List<Citizen> Graduates(Simulation sim)
        {
            var list = new List<Citizen>();
            foreach (Citizen c in sim.State.Citizens.Citizens)
                if (c.Living && !sim.State.Citizens.InFamily(c) && c.Education >= SecondarySchoolRules.Level && c.Job == CitizenJob.None
                    && CitizenRules.Age(sim, c) == Def(sim).Age && Of(sim, c.Id) == null) list.Add(c);
            list.Sort((a, b) => { int k = b.Crafting.CompareTo(a.Crafting); return k != 0 ? k : a.Id.CompareTo(b.Id); });
            return list;
        }

        // ---- the commands ----

        private static void Rebudget(Simulation sim, Citizen c)
        {
            Household x = sim.State.Citizens.Household(c.HouseholdId);
            if (x != null) HouseholdRules.SetBudget(sim, x, keepRent: true);
        }

        private static bool Pay(Simulation sim, Citizen c)
        {
            long cost = Cost(sim);
            if (!sim.State.Ledger.CanAfford(cost)) return false;
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.scholarship", "citizen:" + c.Id, new Posting(Account.GiftsToVillage, cost), new Posting(Account.Cash, -cost));
            return true;
        }

        internal static RejectReason Sponsor(Simulation sim, long citizenId, ScholarSubject subject)
        {
            if (!On(sim)) return RejectReason.EraLocked;
            if (!Offering(sim)) return RejectReason.NoScholarship;
            CitizensState s = sim.State.Citizens;
            Citizen c = s.Citizen(citizenId);
            if (!Free(c) || !s.ScholarOffers.Contains(citizenId)) return RejectReason.NoScholarship;
            if (subject < ScholarSubject.Teacher || subject > ScholarSubject.Doctor) return RejectReason.InvalidArgument;
            RejectReason r = CanSubject(sim, subject);
            if (r != RejectReason.None) return r;
            if (!Pay(sim, c)) return RejectReason.InsufficientFunds;
            s.ScholarOffers.Remove(citizenId);
            s.Scholars.Add(new Scholarship { CitizenId = citizenId, Subject = subject, StudyLeft = Def(sim).Seasons[(int)subject] });
            Rebudget(sim, c); // one earner fewer at home
            sim.Emit(new ScholarshipStarted(sim.State.Clock.SimTime, c.Id, c.Name, subject));
            return RejectReason.None;
        }

        internal static RejectReason Decline(Simulation sim, long citizenId)
        {
            return sim.State.Citizens != null && sim.State.Citizens.ScholarOffers.Remove(citizenId) ? RejectReason.None : RejectReason.NoScholarship;
        }

        internal static RejectReason Stop(Simulation sim, long citizenId)
        {
            Scholarship x = Of(sim, citizenId);
            if (x == null || x.StudyLeft <= 0) return RejectReason.NoScholarship;
            Home(sim, x, couldNotPay: false);
            return RejectReason.None;
        }

        /// <summary>The student comes home with nothing finished.</summary>
        private static void Home(Simulation sim, Scholarship x, bool couldNotPay)
        {
            sim.State.Citizens.Scholars.Remove(x);
            Citizen c = sim.State.Citizens.Citizen(x.CitizenId);
            Rebudget(sim, c);
            sim.Emit(new ScholarshipStopped(sim.State.Clock.SimTime, c.Id, c.Name, couldNotPay));
        }

        /// <summary>The answer to the card: they take the post (whoever holds it goes, or you stop running it), or they wait on the board.</summary>
        internal static RejectReason Answer(Simulation sim, long citizenId, bool give)
        {
            Scholarship x = Of(sim, citizenId);
            if (x == null || x.StudyLeft > 0 || x.Subject == ScholarSubject.Nurse) return RejectReason.NoScholarship;
            if (!give)
            {
                x.Answered = true;
                return RejectReason.None;
            }
            if (InPost(sim, x)) return RejectReason.AlreadyStaffed;
            Citizen c = sim.State.Citizens.Citizen(citizenId);
            Business.Business b = PostBusiness(sim, x.Subject);
            if (b == null || c == null || c.Job != CitizenJob.None) return RejectReason.UnknownBusiness;
            Applicant a = HiringRules.TownApplicant(sim, c, b.Id);
            long wage = HiringRules.OfferWage(sim, a, OfferLevel.Asked);
            Worker old = sim.State.People.ManagerAt(b.Id) ?? sim.State.People.WorkerAt(b.Id);
            if (!FamilyCollegeRules.CanGiveBack(sim, old)) return RejectReason.InsufficientFunds;
            long severance = old == null || old.SeasonsWorked == 0 || FamilyCollegeRules.IsFamily(sim, old) ? 0 : Money.MulRate(old.Wage, sim.Config.Game.People.Hand.SeveranceShare);
            if (BusinessBooks.CanSpend(sim, b) < PeopleRules.RestOfSeason(sim, wage) + severance) return RejectReason.InsufficientFunds;
            if (sim.State.People.ManagerAt(b.Id) != null) ManagerRules.Dismiss(sim, b.Id);
            if (b.Worker != WorkerKind.None) BusinessRules.LetWorkerGo(sim, b);
            x.Answered = true;
            HiringRules.HireWorker(sim, a, wage, 0);
            return RejectReason.None;
        }

        /// <summary>A student or bonded professional whose family moves away goes with them: what was paid is gone, and you are told.</summary>
        internal static void FamilyLeft(Simulation sim, Citizen c)
        {
            Scholarship x = Of(sim, c.Id);
            if (x == null) return;
            sim.State.Citizens.Scholars.Remove(x);
            if (x.StudyLeft > 0 || x.BondLeft > 0) sim.Emit(new ScholarGone(sim.State.Clock.SimTime, c.Id, c.Name, x.Subject));
        }

        // ---- the close ----

        /// <summary>At each close: a season of study is over (and the next one paid), the bonded are checked for their post, and new graduates are offered.</summary>
        internal static void Close(Simulation sim)
        {
            CitizensState s = sim.State.Citizens;
            if (s == null || Def(sim) == null) return;
            long t = sim.State.Clock.SimTime;
            foreach (Scholarship x in new List<Scholarship>(s.Scholars))
            {
                Citizen c = s.Citizen(x.CitizenId);
                if (c == null || !c.Living)
                {
                    s.Scholars.Remove(x);
                    if (c != null && (x.StudyLeft > 0 || x.BondLeft > 0)) sim.Emit(new ScholarGone(t, c.Id, c.Name, x.Subject)); // the family left or they died: what was paid is gone
                    continue;
                }
                if (x.StudyLeft > 0)
                {
                    if (--x.StudyLeft > 0)
                    {
                        if (!Pay(sim, c)) Home(sim, x, couldNotPay: true);
                        continue;
                    }
                    x.BondLeft = Def(sim).BondSeasons;
                    Fixed trained = Fixed.FromInt(Def(sim).TrainedSkill);
                    if (c.Crafting < trained) c.Crafting = trained;
                    Rebudget(sim, c);
                    sim.Emit(new ScholarReturned(t, c.Id, c.Name, x.Subject));
                    continue;
                }
                if (x.BondLeft <= 0) continue;
                x.Unfilled = InPost(sim, x) ? 0 : x.Unfilled + 1;
                x.BondLeft--;
                if (x.Unfilled < Def(sim).UnfilledCloses) continue;
                s.Scholars.Remove(x);
                Leave(sim, c);
                sim.Emit(new ScholarLeft(t, c.Id, c.Name, x.Subject));
            }
            s.ScholarOffers.Clear();
            if (!Offering(sim)) return;
            List<Citizen> found = Graduates(sim);
            for (int i = 0; i < found.Count && i < Def(sim).Offers; i++) s.ScholarOffers.Add(found[i].Id);
            if (s.ScholarOffers.Count > 0) sim.Emit(new ScholarshipsOffered(t, s.ScholarOffers.Count));
        }

        private static void Leave(Simulation sim, Citizen c)
        {
            CitizensState s = sim.State.Citizens;
            Household x = s.Household(c.HouseholdId);
            s.Depart(c, CitizenGone.Left);
            c.GoneAt = sim.State.Clock.SimTime;
            c.Job = CitizenJob.None;
            c.Story.Add(new StoryLine(StoryKind.Left, c.GoneAt, 0));
            if (x == null) return;
            x.Members.Remove(c.Id);
            if (x.Members.Count == 0) s.Households.Remove(x);
            else HouseholdRules.SetBudget(sim, x, keepRent: true); // one mouth fewer for the season
        }
    }
}
