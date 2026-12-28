using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// The college (US-348, spec 049 §3.2): from the Town the district builds it for the town's share. At each close the town's own young people who finished secondary school go by themselves, the best
    /// marks first, for <c>years</c> seasons, and come out a teacher, an engineer or a doctor. From its opening no scholarship is offered (C1).
    /// </summary>
    public static class CollegeRules
    {
        public const string Job = "college.build";

        /// <summary>The education level a citizen holds after the course.</summary>
        public const int Level = 4;

        private const ulong SubjectKey = 14;

        public static CollegeDef Def(Simulation sim) { return sim.Config.Game?.Town?.College; }

        public static DistrictBuildState State(Simulation sim) { return sim.State.Township?.College; }

        public static bool On(Simulation sim) { return Def(sim) != null && State(sim) != null && sim.State.Citizens != null; }

        public static bool IsWork(Simulation sim, string workId) { return Def(sim) != null && Def(sim).Work == workId; }

        public static bool IsOpen(Simulation sim) { return On(sim) && State(sim).Status == DistrictBuildStatus.Open; }

        /// <summary>Open, and the town keeps Education above its floor: nobody starts and no season counts while it doesn't.</summary>
        public static bool Working(Simulation sim) { return IsOpen(sim) && TreasuryRules.EducationServes(sim); }

        public static long Share(Simulation sim) { return TreasuryRules.WorkCost(sim, Def(sim).Work); }

        public static long Cost(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Cost); }

        public static long Upkeep(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Upkeep); }

        /// <summary>Why it can't be commissioned now (apart from the money), or None: from the Town, once.</summary>
        public static RejectReason CanCommission(Simulation sim)
        {
            if (!On(sim)) return RejectReason.InvalidArgument;
            if (!TownshipRules.TownReached(sim)) return RejectReason.EraLocked;
            return State(sim).Status != DistrictBuildStatus.None ? RejectReason.AlreadyBuilt : RejectReason.None;
        }

        internal static void OnCommissioned(Simulation sim, long share) { State(sim).Begin(sim, Job, Def(sim).BuildHours, share); }

        // ---- the students ----

        public static bool Studying(Citizen c) { return c != null && c.CollegeLeft > 0; }

        public static bool IsGraduate(Citizen c) { return c != null && c.Education == Level; }

        /// <summary>The town's living students, in id order; your own children's seats are beyond the places (<see cref="FamilyCollegeRules.Students"/>).</summary>
        public static List<Citizen> Students(Simulation sim)
        {
            var list = new List<Citizen>();
            if (sim.State.Citizens != null) foreach (Citizen c in sim.State.Citizens.Citizens) if (c.Living && Studying(c) && !sim.State.Citizens.InFamily(c)) list.Add(c);
            return list;
        }

        /// <summary>The living graduates of the college, in id order.</summary>
        public static List<Citizen> Graduates(Simulation sim)
        {
            var list = new List<Citizen>();
            if (sim.State.Citizens != null) foreach (Citizen c in sim.State.Citizens.Citizens) if (c.Living && IsGraduate(c)) list.Add(c);
            return list;
        }

        /// <summary>Its places now: fewer while its big repair is unpaid (spec 046 §3.4). Nobody who has started is sent home.</summary>
        public static int Places(Simulation sim) { return (int)(Fixed.FromInt(Def(sim).Places) * RepairRules.Strength(sim, RepairRules.College)).FloorToLong(); }

        /// <summary>The town's young people who may enter, the best marks first, then by id: of age, through secondary school, with no job of yours and no scholarship. Your own family is asked, never taken.
        /// <paramref name="seasonsOn"/> counts them at their age that many closes from now.</summary>
        public static List<Citizen> Ready(Simulation sim, int seasonsOn = 0)
        {
            var list = new List<Citizen>();
            if (!On(sim)) return list;
            CollegeDef d = Def(sim);
            var finishing = new List<long>(); // in id order: pupils who hold Secondary at the next close, a moment before the college's intake
            if (seasonsOn == 1 && SecondarySchoolRules.IsOpen(sim)) foreach (Citizen p in SecondarySchoolRules.Enrolled(sim)) if (SecondarySchoolRules.SeasonsToFinish(sim, p) is int left && (left == 0 || left == 1)) finishing.Add(p.Id);
            finishing.Sort();
            foreach (Citizen c in sim.State.Citizens.Citizens)
            {
                if (!c.Living || (c.Education != SecondarySchoolRules.Level && finishing.BinarySearch(c.Id) < 0) || Studying(c) || c.Job != CitizenJob.None || sim.State.Citizens.InFamily(c) || ScholarshipRules.Of(sim, c.Id) != null) continue;
                int age = CitizenRules.Age(sim, c) + seasonsOn * sim.Config.Game.Population.LifeYearsPerSeason;
                if (age >= d.AgeMin && age <= d.AgeMax) list.Add(c);
            }
            list.Sort((a, b) => { int k = b.Crafting.CompareTo(a.Crafting); return k != 0 ? k : a.Id.CompareTo(b.Id); });
            return list;
        }

        /// <summary>The family can pay its food and rent without what this one earns outside (spec 049 §3.2).</summary>
        public static bool CanSpare(Simulation sim, Citizen c)
        {
            Household x = sim.State.Citizens.Household(c.HouseholdId);
            if (x == null) return false;
            long pay = HouseholdRules.WorksOutside(sim, c) ? SchoolRules.WithPremium(sim, c, HouseholdRules.OutsideSeasonPay(sim)) : 0;
            return HouseholdRules.Income(sim, x) - pay >= x.FoodNeed + x.Rent;
        }

        /// <summary>What a graduate earns outside for a literate adult's <paramref name="literate"/> pay: <c>outsideBoost</c> more, in place of Secondary's.</summary>
        internal static long WithBoost(Simulation sim, long literate) { return Def(sim) == null ? literate : literate + Money.MulRate(literate, Def(sim).OutsideBoost); }

        /// <summary>A student or a graduate lives there: the family's <em>Education</em> need is met in full.</summary>
        public static bool AtHome(Simulation sim, Household x)
        {
            foreach (long id in x.Members)
            {
                Citizen c = sim.State.Citizens.Citizen(id);
                if (Studying(c) || IsGraduate(c)) return true;
            }
            return false;
        }

        // ---- the close: a season of study, those who finish, then those who start ----

        internal static void Close(Simulation sim)
        {
            if (!Working(sim)) return;
            FamilyCollegeRules.Close(sim); // your own children first: the last season done, or the next one paid (spec 049 §3.5)
            CollegeDef d = Def(sim);
            int studying = 0;
            foreach (Citizen c in Students(sim))
            {
                if (--c.CollegeLeft > 0) { studying++; continue; }
                Graduate(sim, c);
                Rebudget(sim, c); // they earn again, and more
            }
            int room = Math.Min(d.Intake, Places(sim) - studying);
            foreach (Citizen c in Ready(sim))
            {
                if (room <= 0) break;
                if (!CanSpare(sim, c)) continue;
                room--;
                c.CollegeLeft = d.Years;
                c.Subject = Draw(sim, c.Id);
                sim.State.People?.Applicants.RemoveAll(a => a.CitizenId == c.Id); // off the hiring board
                Rebudget(sim, c); // one earner fewer at home
            }
        }

        /// <summary>The course is done: the level, and at least the trained skill.</summary>
        internal static void Graduate(Simulation sim, Citizen c)
        {
            Fixed trained = Fixed.FromInt(Def(sim).TrainedSkill);
            c.Education = Level;
            if (c.Crafting < trained) c.Crafting = trained;
        }

        private static ScholarSubject Draw(Simulation sim, long id)
        {
            CollegeDef d = Def(sim);
            int roll = (int)Rng.Below(PopulationRules.Roll(sim, RngStream.Births, id, SubjectKey, 0), 100);
            return roll < d.TeacherShare ? ScholarSubject.Teacher : roll < d.TeacherShare + d.EngineerShare ? ScholarSubject.Engineer : ScholarSubject.Doctor;
        }

        /// <summary>
        /// The household's budget for the season that begins, set again. The first one, a moment ago at this close, may have drawn savings for food: that comes back first, so it is never drawn twice.
        /// </summary>
        private static void Rebudget(Simulation sim, Citizen c)
        {
            Household x = sim.State.Citizens.Household(c.HouseholdId);
            if (x == null) return;
            x.Savings += HouseholdRules.FoodFromSavings(sim, x);
            HouseholdRules.SetBudget(sim, x, keepRent: true);
        }

        /// <summary>The district finishes: the scholarships still on offer are withdrawn (C1), and the first students start at the next close.</summary>
        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                if (!DistrictBuildState.Finish(sim, State(sim), job)) return;
                int withdrawn = ScholarshipRules.Offers(sim).Count;
                sim.State.Citizens.ScholarOffers.Clear();
                sim.Emit(new CollegeOpened(sim.State.Clock.SimTime, withdrawn));
            }
        }
    }
}
