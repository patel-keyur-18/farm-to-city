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
    /// The secondary school (spec 036 §3.6, US-313, ADR 0262): from the Township the council pays its share of the district's build (the treasury's work, or your gift), the
    /// district builds it in <c>buildHours</c> and posts at least two teachers. Teenagers aged 14 to 17 who can read attend free, nearest first up to its places; the old
    /// village's teenagers are a count that takes places and teachers. After <c>years</c> seasons a pupil holds <i>Secondary</i> (education 3).
    /// </summary>
    public static class SecondarySchoolRules
    {
        public const string Job = "secondary.build";

        /// <summary>The education level a citizen holds after the course.</summary>
        public const int Level = 3;

        public static SecondaryDef Def(Simulation sim) { return sim.Config.Game?.Town?.Secondary; }

        public static DistrictBuildState State(Simulation sim) { return sim.State.Township?.Secondary; }

        public static bool On(Simulation sim) { return Def(sim) != null && State(sim) != null && sim.State.Citizens != null; }

        public static bool IsWork(Simulation sim, string workId) { return Def(sim) != null && Def(sim).Work == workId; }

        public static bool IsOpen(Simulation sim) { return On(sim) && State(sim).Status == DistrictBuildStatus.Open; }

        public static DistrictBuildStatus Status(Simulation sim) { return State(sim)?.Status ?? DistrictBuildStatus.None; }

        /// <summary>The council's share at today's prices (the treasury's work, or your gift).</summary>
        public static long Share(Simulation sim) { return TreasuryRules.WorkCost(sim, Def(sim).Work); }

        /// <summary>What the district builds it for at today's prices.</summary>
        public static long Cost(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Cost); }

        public static long Upkeep(Simulation sim) { return EnlargeRules.Grown(sim, RepairRules.Secondary, MarketRules.Indexed(sim, Def(sim).Upkeep)); }

        /// <summary>Why it can't be commissioned now (apart from the money), or None.</summary>
        public static RejectReason CanCommission(Simulation sim)
        {
            if (!On(sim)) return RejectReason.InvalidArgument;
            if (!TownshipRules.Reached(sim)) return RejectReason.EraLocked;
            return Status(sim) != DistrictBuildStatus.None ? RejectReason.AlreadyBuilt : RejectReason.None;
        }

        /// <summary>The share is paid (by the treasury or as your gift): the district starts building.</summary>
        internal static void OnCommissioned(Simulation sim, long share, bool gifted)
        {
            DistrictBuildState s = State(sim);
            long now = sim.State.Clock.SimTime;
            s.Status = DistrictBuildStatus.Building;
            s.StartedAt = now;
            s.ReadyAt = now + Def(sim).BuildHours * 3600L;
            s.Share = share;
            s.Gifted = gifted;
            s.JobId = sim.ScheduleJob(Job, 0, s.ReadyAt).Id;
        }

        // ---- who goes (spec 036 §3.6, ADR 0262 G9, G10) ----

        /// <summary>A teenager of school age who can read and hasn't the course yet, at an age (the season's, not today's).</summary>
        private static bool Eligible(SecondaryDef d, Citizen c, int age) { return c.Living && c.Education > 0 && c.Education < Level && age >= d.AgeMin && age <= d.AgeMax; }

        /// <summary>The old village's teenagers: a count that takes places and teachers (no certificate is kept for them).</summary>
        public static int CohortTeens(Simulation sim)
        {
            return (int)(Fixed.FromInt(CohortRules.People(sim)) * sim.Config.Game.Township.Cohort.TeenShare).FloorToLong();
        }

        /// <summary>A citizen's home is within the school's reach, a bus road counting as near (one rule with the clinic, spec 023 §3.6).</summary>
        public static bool HomeCovered(Simulation sim, Household x)
        {
            Land.Building home = x == null ? null : sim.State.Land.FindBuilding(x.HomeId);
            return home == null || CoverageRules.Within(sim, home.TileId, Def(sim).Tile, Def(sim).Reach) || Business.BusRules.Near(sim, home.TileId);
        }

        public static bool Covered(Simulation sim, Citizen c) { return HomeCovered(sim, sim.State.Citizens.Household(c.HouseholdId)); }

        private static int Distance(Simulation sim, Citizen c)
        {
            Household x = sim.State.Citizens.Household(c.HouseholdId);
            Land.Building home = x == null ? null : sim.State.Land.FindBuilding(x.HomeId);
            return home == null ? 0 : CoverageRules.Metres(sim, home.TileId, Def(sim).Tile);
        }

        /// <summary>The school's places, with its steps (spec 047 §3.5).</summary>
        public static int Capacity(Simulation sim) { return EnlargeRules.Places(sim, RepairRules.Secondary, Def(sim).Capacity); }

        /// <summary>Places for your citizens: the school's, less the old village's teenagers.</summary>
        public static int Places(Simulation sim) { return Math.Max(0, (int)(Fixed.FromInt(Capacity(sim)) * RepairRules.Strength(sim, RepairRules.Secondary)).FloorToLong() - CohortTeens(sim)); }

        /// <summary>Who is at the school in <paramref name="season"/>: every eligible teenager in reach, nearest first then by id, up to the places.</summary>
        public static List<Citizen> Enrolled(Simulation sim, long season)
        {
            var all = Wanting(sim, season);
            int places = Places(sim);
            return all.Count <= places ? all : all.GetRange(0, places);
        }

        /// <summary>Everyone who would go, in the order of the places (nearest, then id).</summary>
        public static List<Citizen> Wanting(Simulation sim, long season)
        {
            var list = new List<Citizen>();
            if (!IsOpen(sim)) return list;
            SecondaryDef d = Def(sim);
            int perSeason = sim.Config.Game.Population.LifeYearsPerSeason;
            foreach (Citizen c in sim.State.Citizens.Citizens)
            {
                int age = c.Ageless ? sim.Config.Game.Family.WifeAge : (int)((season - c.BornSeason) * perSeason);
                if (Eligible(d, c, age) && Covered(sim, c)) list.Add(c);
            }
            list.Sort((a, b) => { int k = Distance(sim, a).CompareTo(Distance(sim, b)); return k != 0 ? k : a.Id.CompareTo(b.Id); });
            return list;
        }

        public static List<Citizen> Enrolled(Simulation sim) { return Enrolled(sim, CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime)); }

        public static bool IsPupil(Simulation sim, Citizen c) { return Enrolled(sim).Contains(c); }

        /// <summary>The district's teachers: one for every <c>pupilsPerTeacher</c>, at least <c>minTeachers</c> once it is open.</summary>
        public static int Teachers(Simulation sim)
        {
            if (!IsOpen(sim)) return 0;
            SecondaryDef d = Def(sim);
            int n = Enrolled(sim).Count + CohortTeens(sim);
            return Math.Max(d.MinTeachers, (n + d.PupilsPerTeacher - 1) / d.PupilsPerTeacher);
        }

        /// <summary>
        /// Season closes until a pupil holds Secondary, counted as the primary school's are: −1 when they would turn too old first (they still attend; ADR 0262 G9).
        /// </summary>
        public static int SeasonsToFinish(Simulation sim, Citizen c)
        {
            SecondaryDef d = Def(sim);
            long season = CitizenRules.SeasonOf(sim, sim.State.Clock.SimTime);
            int need = d.Years - c.SecondaryYears, k = State(sim).ReadyAt <= season * sim.Clock.SecondsPerSeason ? 0 : 1;
            int perSeason = sim.Config.Game.Population.LifeYearsPerSeason;
            for (; need > 0; k++)
            {
                if ((season + k - c.BornSeason) * perSeason > d.AgeMax) return -1;
                need--;
            }
            return k;
        }

        /// <summary>Pupils who would finish this close if they stay (one season left).</summary>
        public static int FinishingThisSeason(Simulation sim)
        {
            int n = 0;
            foreach (Citizen c in Enrolled(sim)) if (SeasonsToFinish(sim, c) == 1 || SeasonsToFinish(sim, c) == 0) n++;
            return n;
        }

        // ---- what Secondary gives (spec 036 §3.6) ----

        /// <summary>A Secondary graduate's outside pay gains <c>outsideBoost</c> on top of the literate pay (ADR 0262 G8).</summary>
        public static long WithBoost(Simulation sim, Citizen c, long pay)
        {
            SecondaryDef d = Def(sim);
            if (CollegeRules.IsGraduate(c)) return CollegeRules.WithBoost(sim, pay); // a graduate's, in place of Secondary's (spec 049 §3.2)
            return c != null && d != null && c.Education >= Level ? pay + Money.MulRate(pay, d.OutsideBoost) : pay;
        }

        /// <summary>People of your households (and the family) who hold Secondary.</summary>
        public static int Graduates(Simulation sim)
        {
            int n = 0;
            if (sim.State.Citizens != null) foreach (Citizen c in sim.State.Citizens.Citizens) if (c.Living && c.Education >= Level) n++;
            return n;
        }

        // ---- the close: the pupils' year ----

        /// <summary>At the close: a pupil through a whole season the school was open and funded counts a year; after <c>years</c> they hold Secondary.</summary>
        internal static void Close(Simulation sim)
        {
            if (!IsOpen(sim)) return;
            long t = sim.State.Clock.SimTime, closing = CitizenRules.SeasonOf(sim, t) - 1;
            if (State(sim).ReadyAt > t - sim.Clock.SecondsPerSeason) return; // opened part-way through the season: years count from the next
            if (!TreasuryRules.EducationServes(sim)) return; // spec 021 §3.5: a school the treasury let decay teaches nothing that year
            foreach (Citizen c in Enrolled(sim, closing))
            {
                if (++c.SecondaryYears < Def(sim).Years) continue;
                c.Education = Level;
                sim.Emit(new PupilFinishedSecondary(t, c.Id, c.Name));
            }
        }

        /// <summary>The district finishes: its teachers are posted and the pupils start (spec 036 §3.6).</summary>
        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                DistrictBuildState s = State(sim);
                sim.CompleteJob(job);
                if (s == null || s.Status != DistrictBuildStatus.Building) return;
                s.Status = DistrictBuildStatus.Open;
                s.JobId = 0;
                sim.Emit(new SecondarySchoolOpened(sim.State.Clock.SimTime));
                Progress.EraRules.OnTown(sim); // the Town's school goal (spec 036 §3.8)
            }
        }
    }
}
