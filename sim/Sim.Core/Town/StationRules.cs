using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// The police station and the fire station (spec 043 §3.1, US-314, ADR 0270): from the Town the treasury pays its share of the district's build, the district builds in
    /// <c>buildHours</c> and posts and pays the staff. Open, the police station sends the watchmen home, keeps their posts as its outposts (ADR 0380) and takes its gain off crime in its reach; a fire on a
    /// building within the fire station's reach does less harm. Both work at the Safety department's condition.
    /// </summary>
    public static class StationRules
    {
        public const int Police = 0, Fire = 1, Count = 2;
        public const string Job = "station.build";

        public static StationDef Def(Simulation sim, int i) { return sim.Config.Game.Town.Stations[i]; }

        public static bool On(Simulation sim) { return sim.Config.Game?.Town?.Stations != null && sim.State.Township != null; }

        public static DistrictBuildState State(Simulation sim, int i) { return sim.State.Township.Stations[i]; }

        public static DistrictBuildStatus Status(Simulation sim, int i) { return On(sim) ? State(sim, i).Status : DistrictBuildStatus.None; }

        public static bool IsOpen(Simulation sim, int i) { return Status(sim, i) == DistrictBuildStatus.Open; }

        /// <summary>The station commissioned as this work, or -1.</summary>
        public static int OfWork(Simulation sim, string workId)
        {
            if (On(sim)) for (int i = 0; i < Count; i++) if (Def(sim, i).Work == workId) return i;
            return -1;
        }

        public static long Share(Simulation sim, int i) { return TreasuryRules.WorkCost(sim, Def(sim, i).Work); }

        public static long Cost(Simulation sim, int i) { return MarketRules.Indexed(sim, Def(sim, i).Cost); }

        public static long Upkeep(Simulation sim, int i) { return EnlargeRules.Grown(sim, i == Police ? RepairRules.Police : RepairRules.Fire, MarketRules.Indexed(sim, Def(sim, i).Upkeep)); }

        /// <summary>Why it can't be commissioned now (apart from the money), or None.</summary>
        public static RejectReason CanCommission(Simulation sim, int i)
        {
            if (!TownshipRules.TownReached(sim)) return RejectReason.EraLocked;
            return Status(sim, i) != DistrictBuildStatus.None ? RejectReason.AlreadyBuilt : RejectReason.None;
        }

        internal static void OnCommissioned(Simulation sim, int i, long share)
        {
            DistrictBuildState s = State(sim, i);
            long now = sim.State.Clock.SimTime;
            s.Status = DistrictBuildStatus.Building;
            s.StartedAt = now;
            s.ReadyAt = now + Def(sim, i).BuildHours * 3600L;
            s.Share = share;
            s.JobId = sim.ScheduleJob(Job, i, s.ReadyAt).Id;
        }

        // ---- what they do ----

        /// <summary>The people the police station serves at full strength, with its steps (spec 047 §3.5).</summary>
        public static int Capacity(Simulation sim, int i) { return i == Police ? EnlargeRules.Places(sim, RepairRules.Police, Def(sim, i).Capacity) : Def(sim, i).Capacity; }

        /// <summary><c>min(1, capacity ÷ people served)</c> for the police station (spec 023 §3.6's rule).</summary>
        public static Fixed Scale(Simulation sim, int i)
        {
            int served = ClinicRules.Served(sim), capacity = Capacity(sim, i);
            return served <= capacity ? Fixed.One : Fixed.FromRatio(capacity, served);
        }

        /// <summary>What the station gives for its wear (spec 046 §3.4).</summary>
        public static Fixed Worn(Simulation sim, int i) { return RepairRules.Strength(sim, i == Police ? RepairRules.Police : RepairRules.Fire); }

        /// <summary>Within the station's reach; the police station's goes on around every watchman's post that stands, its outposts once it is open (ADR 0380).</summary>
        public static bool Covered(Simulation sim, int i, int tile) { return Within(sim, i, tile) || (i == Police && IsOpen(sim, i) && WatchPostRules.Covers(sim, tile)); }

        /// <summary>Within the station's own reach.</summary>
        public static bool Within(Simulation sim, int i, int tile) { return CoverageRules.Within(sim, tile, Def(sim, i).Tile, Def(sim, i).Reach); }

        /// <summary>A fire's damage as a share of book value for a building on <paramref name="tile"/>: the content's, less what the fire station in reach saves at its condition.</summary>
        public static Fixed FireDamage(Simulation sim, int tile, Fixed damage)
        {
            if (!IsOpen(sim, Fire) || !Covered(sim, Fire, tile)) return damage;
            return damage - (damage - Def(sim, Fire).DamageShare) * CivicRules.Condition(sim) * Worn(sim, Fire);
        }

        /// <summary>The district finishes: its staff are posted (spec 043 §3.1).</summary>
        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                int i = (int)job.TargetId;
                DistrictBuildState s = State(sim, i);
                sim.CompleteJob(job);
                if (s.Status != DistrictBuildStatus.Building) return;
                s.Status = DistrictBuildStatus.Open;
                s.JobId = 0;
                sim.Emit(new StationOpened(sim.State.Clock.SimTime, i));
            }
        }
    }
}
