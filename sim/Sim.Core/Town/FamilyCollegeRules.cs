using System;
using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.People;

namespace Sim.Core.Town
{
    /// <summary>
    /// Your own children and grandchildren at the college (spec 049 §3.5, US-351, ADR 0359): you choose the subject and pay each season; a graduate works outside for more, or takes the post of their trade in
    /// a business of yours. The business pays the post's usual wage and it comes into your wallet as <see cref="Account.FamilyWages"/>.
    /// </summary>
    public static class FamilyCollegeRules
    {
        private static CollegeDef Def(Simulation sim) { return CollegeRules.Def(sim); }

        /// <summary>A season's fee at today's prices.</summary>
        public static long Fee(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).FamilyFee); }

        /// <summary>A grown child or grandchild of yours at home: not your wife, nor a son's.</summary>
        public static bool Mine(Simulation sim, Citizen c) { return FamilyRules.On(sim) && FamilyRules.Grown(sim, c) && FamilyRules.Kin(c); }

        /// <summary>Your children studying now, in id order.</summary>
        public static List<Citizen> Students(Simulation sim)
        {
            var list = new List<Citizen>();
            if (FamilyRules.On(sim)) foreach (Citizen c in FamilyRules.Members(sim)) if (c.Living && CollegeRules.Studying(c)) list.Add(c);
            return list;
        }

        /// <summary>The fees the next close takes: one for each child who studies on after it, and none while the college is closed for want of Education.</summary>
        public static long NextFees(Simulation sim)
        {
            if (!CollegeRules.Working(sim)) return 0;
            int n = 0;
            foreach (Citizen c in Students(sim)) if (c.CollegeLeft > 1) n++;
            return n == 0 ? 0 : n * Fee(sim);
        }

        /// <summary>Why a child can't be sent now, or None; the money last.</summary>
        public static RejectReason CanSend(Simulation sim, Citizen c)
        {
            if (!CollegeRules.On(sim) || !CollegeRules.IsOpen(sim)) return RejectReason.NoCollege;
            if (!Mine(sim, c)) return RejectReason.NotFamily;
            if (CollegeRules.Studying(c)) return RejectReason.AtCollege;
            if (c.Education != SecondarySchoolRules.Level) return c.Education > SecondarySchoolRules.Level ? RejectReason.AlreadyGraduate : RejectReason.NeedsSecondary;
            int age = CitizenRules.Age(sim, c);
            if (age < Def(sim).AgeMin || age > Def(sim).FamilyAgeMax) return RejectReason.NotCollegeAge;
            if (!CollegeRules.Working(sim)) return RejectReason.CollegeUnpaid;
            return sim.State.Ledger.CanAfford(Fee(sim)) ? RejectReason.None : RejectReason.InsufficientFunds;
        }

        internal static RejectReason Send(Simulation sim, long citizenId, ScholarSubject subject)
        {
            if (subject != ScholarSubject.Teacher && subject != ScholarSubject.Engineer && subject != ScholarSubject.Doctor) return RejectReason.InvalidArgument;
            Citizen c = sim.State.Citizens?.Citizen(citizenId);
            RejectReason r = CanSend(sim, c);
            if (r != RejectReason.None) return r;
            Pay(sim, c);
            Farm.FarmSystem.Accrue(sim); // their hours leave the fields from now
            c.CollegeLeft = Def(sim).Years;
            c.Subject = subject;
            c.Match = -1; // no match while they study
            Farm.FarmSystem.Refresh(sim);
            return RejectReason.None;
        }

        internal static RejectReason Leave(Simulation sim, long citizenId)
        {
            Citizen c = sim.State.Citizens?.Citizen(citizenId);
            if (c == null || !Mine(sim, c) || !CollegeRules.Studying(c)) return RejectReason.NotFamily;
            Home(sim, c);
            return RejectReason.None;
        }

        private static void Home(Simulation sim, Citizen c)
        {
            Farm.FarmSystem.Accrue(sim);
            c.CollegeLeft = 0;
            Farm.FarmSystem.Refresh(sim);
        }

        private static bool Pay(Simulation sim, Citizen c)
        {
            long fee = Fee(sim);
            if (!sim.State.Ledger.CanAfford(fee)) return false;
            if (fee > 0) sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.collegeFee", "citizen:" + c.Id, new Posting(Account.LivingCosts, fee), new Posting(Account.Cash, -fee));
            return true;
        }

        /// <summary>At the college's close: a season of study is over, then the next one's fee, or home with nothing finished. Their seats are beyond the town's places.</summary>
        internal static void Close(Simulation sim)
        {
            long t = sim.State.Clock.SimTime;
            foreach (Citizen c in Students(sim))
            {
                if (c.CollegeLeft > 1)
                {
                    if (Pay(sim, c)) c.CollegeLeft--;
                    else
                    {
                        Home(sim, c);
                        sim.Emit(new ChildCameHome(t, c.Id));
                    }
                    continue;
                }
                Home(sim, c);
                CollegeRules.Graduate(sim, c);
                sim.Emit(new ChildGraduated(t, c.Id, c.Subject));
            }
        }

        // ---- a post in your business ----

        /// <summary>The business whose worker they are now, or null.</summary>
        public static Business.Business PostOf(Simulation sim, Citizen c)
        {
            return c != null && c.Job == CitizenJob.Business && sim.State.Citizens.InFamily(c) ? sim.State.Businesses?.Find(c.Employer) : null;
        }

        /// <summary>A hired worker who is your own child: no raise, no offer from elsewhere, no notice, no staff card, no severance.</summary>
        public static bool IsFamily(Simulation sim, IStaff w)
        {
            return w is Worker k && k.CitizenId != 0 && sim.State.Citizens?.Family != null && sim.State.Citizens.Citizen(k.CitizenId) is Citizen c && sim.State.Citizens.InFamily(c);
        }

        /// <summary>Your open businesses with the post of their trade, in id order.</summary>
        public static List<Business.Business> Posts(Simulation sim, Citizen c)
        {
            var list = new List<Business.Business>();
            if (!Mine(sim, c) || HouseholdRules.IsElder(sim, c) || !(ScholarshipRules.Trade(sim, c.Id) is ScholarSubject s) || sim.State.Businesses == null) return list;
            foreach (Business.Business b in sim.State.Businesses.Businesses)
                if (b.Status == BusinessStatus.Open && ScholarshipRules.Fits(sim, BusinessRules.TypeOf(sim, b), s)) list.Add(b);
            return list;
        }

        /// <summary>The post's usual wage a season for somebody of this trade: the engineer's is more (spec 043 §3.7). The same whatever their skill.</summary>
        public static long Wage(Simulation sim, Business.Business b, Citizen c)
        {
            return UsualWage(sim, HiringRules.MarketWage(sim, b.Id), ScholarshipRules.Trade(sim, c.Id));
        }

        /// <summary>A post's wage from its first-year figure, for a trade.</summary>
        public static long UsualWage(Simulation sim, long market, ScholarSubject? trade)
        {
            long usual = MarketRules.Indexed(sim, market);
            if (trade == ScholarSubject.Engineer) usual = Money.RoundToCoin(usual + Money.MulRate(usual, ScholarshipRules.Def(sim).EngineerWageBoost));
            return PolicyRules.WageFloor(sim, usual, market); // the minimum wage holds for your own child too (spec 022 §3.5)
        }

        /// <summary>What the district adds to a graduate teacher's wage.</summary>
        public static long TopUp(Simulation sim, Citizen c, long wage)
        {
            return wage > 0 && ScholarshipRules.Trade(sim, c.Id) == ScholarSubject.Teacher ? Math.Max(0, MarketRules.Indexed(sim, ScholarshipRules.Def(sim).TeacherFamilyPay) - wage) : 0;
        }

        /// <summary>The severance whoever holds the post is owed; your own child is owed none.</summary>
        public static long Severance(Simulation sim, Business.Business b)
        {
            Worker old = sim.State.People.StaffAt(b.Id);
            return old == null || old.SeasonsWorked == 0 || IsFamily(sim, old) ? 0 : Money.MulRate(old.Wage, sim.Config.Game.People.Hand.SeveranceShare);
        }

        public static RejectReason CanGive(Simulation sim, Citizen c, long businessId)
        {
            if (!Mine(sim, c)) return RejectReason.NotFamily;
            Business.Business b = Posts(sim, c).Find(x => x.Id == businessId);
            if (b == null) return RejectReason.UnknownBusiness;
            if (PostOf(sim, c) == b) return RejectReason.AlreadyStaffed;
            if (!CanGiveBack(sim, PostedWorker(sim, c), sim.State.People.WorkerAt(b.Id))) return RejectReason.InsufficientFunds;
            return BusinessBooks.CanSpend(sim, b) < PeopleRules.RestOfSeason(sim, Wage(sim, b, c)) + Severance(sim, b) ? RejectReason.BusinessShort : RejectReason.None;
        }

        /// <summary>They take the post: whoever holds it goes by the usual rules (or you stop running it), and the rest of the season's wage comes into your wallet.</summary>
        internal static RejectReason Give(Simulation sim, long citizenId, long businessId)
        {
            Citizen c = sim.State.Citizens?.Citizen(citizenId);
            RejectReason r = CanGive(sim, c, businessId);
            if (r != RejectReason.None) return r;
            Business.Business b = sim.State.Businesses.Find(businessId);
            Release(sim, c); // from another post of theirs
            if (sim.State.People.ManagerAt(b.Id) != null) ManagerRules.Dismiss(sim, b.Id);
            if (b.Worker != WorkerKind.None) BusinessRules.LetWorkerGo(sim, b);
            HiringRules.HireWorker(sim, HiringRules.TownApplicant(sim, c, b.Id), Wage(sim, b, c), 0);
            Receive(sim, b, PeopleRules.RestOfSeason(sim, Wage(sim, b, c)), PeopleRules.RestOfSeason(sim, TopUp(sim, c, Wage(sim, b, c))));
            return RejectReason.None;
        }

        /// <summary>What the business has just paid them, and the district's part, comes into your wallet.</summary>
        internal static void Receive(Simulation sim, Business.Business b, long paid, long district)
        {
            long total = paid + district;
            if (total > 0) sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.familyWage", "business:" + b.Id, new Posting(Account.Cash, total), new Posting(Account.FamilyWages, -total));
        }

        /// <summary>
        /// The new season at the close: the post's usual wage at today's prices, on the overdraft if need be. A business that can't pay it owes them nothing and they stay, unpaid for the season.
        /// </summary>
        internal static void Renew(Simulation sim, Business.Business b, Worker w)
        {
            Citizen c = sim.State.Citizens.Citizen(w.CitizenId);
            long wage = Wage(sim, b, c);
            w.Wage = BusinessBooks.CanSpend(sim, b) >= wage ? wage : 0;
            if (w.Wage > 0)
            {
                BusinessBooks.Draw(sim, b, wage);
                BusinessRules.PayWage(sim, b, wage);
                Receive(sim, b, wage, TopUp(sim, c, wage));
            }
            HiringRules.Renewed(sim, w);
        }

        /// <summary>
        /// They leave their post before the season is out (other work, a wedding, let go): the days they won't work go back from your wallet to the business, so a wage is never drawn twice.
        /// </summary>
        internal static void Release(Simulation sim, Citizen c)
        {
            Business.Business b = PostOf(sim, c);
            Worker w = b == null ? null : sim.State.People.WorkerAt(b.Id);
            if (w == null || w.CitizenId != c.Id) return;
            GiveBack(sim, b, w);
            Farm.FarmSystem.Accrue(sim);
            BusinessRules.LoseWorker(sim, b);
            Farm.FarmSystem.Refresh(sim);
            sim.Emit(new WorkerLeft(sim.State.Clock.SimTime, b.Id, w.Id, 0));
        }

        /// <summary>The worker record of the post they hold, or null.</summary>
        private static Worker PostedWorker(Simulation sim, Citizen c)
        {
            Business.Business b = PostOf(sim, c);
            Worker w = b == null ? null : sim.State.People.WorkerAt(b.Id);
            return w != null && w.CitizenId == c.Id ? w : null;
        }

        /// <summary>What goes back from your wallet if this child of yours leaves the post now: the wage, and the district's part, for the days not worked. Nothing for anybody else.</summary>
        public static long DaysNotWorked(Simulation sim, Worker w)
        {
            return w == null || !IsFamily(sim, w) ? 0 : PeopleRules.RestOfSeason(sim, w.Wage) + PeopleRules.RestOfSeason(sim, TopUp(sim, sim.State.Citizens.Citizen(w.CitizenId), w.Wage));
        }

        /// <summary>The same for the post this child holds.</summary>
        public static long DaysNotWorked(Simulation sim, Citizen c) { return DaysNotWorked(sim, PostedWorker(sim, c)); }

        /// <summary>Your wallet can return it all: a post is left only then, or the same wage could be drawn again and again.</summary>
        internal static bool CanGiveBack(Simulation sim, params Worker[] leaving)
        {
            long due = 0;
            foreach (Worker w in leaving) due += DaysNotWorked(sim, w);
            return due == 0 || sim.State.Ledger.CanAfford(due);
        }

        /// <summary>The wage for the days not worked goes back: all of it when they leave by your choice (<see cref="CanGiveBack"/>), what your wallet holds when the business closes or is sold.</summary>
        internal static void GiveBack(Simulation sim, Business.Business b, Worker w)
        {
            Citizen c = sim.State.Citizens.Citizen(w.CitizenId);
            long wage = PeopleRules.RestOfSeason(sim, w.Wage), district = PeopleRules.RestOfSeason(sim, TopUp(sim, c, w.Wage)), cash = Math.Max(0, sim.State.Ledger.Cash);
            w.Wage = 0; // once
            wage = Math.Min(wage, cash);
            district = Math.Min(district, cash - wage);
            if (wage + district <= 0) return;
            long now = sim.State.Clock.SimTime;
            sim.State.Ledger.Post(now, sim.Period, "ledger.familyWageBack", "business:" + b.Id, new Posting(Account.FamilyWages, wage + district), new Posting(Account.Cash, -wage - district));
            if (wage > 0) b.Ledger.Post(now, sim.Period, "ledger.familyWageBack", "business:" + b.Id, new Posting(Account.Cash, wage), new Posting(Account.HiredLabour, -wage));
            BusinessBooks.Sweep(sim, b); // the overdraft first, as any cash that comes in
        }
    }
}
