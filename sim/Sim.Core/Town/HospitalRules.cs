using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// The hospital (US-349, spec 049 §3.3): from the Town the district builds it for the town's share, where clean water and the grid reach. Its places add to the clinic's, everybody they have room for is
    /// cared for better, and an epidemic is shorter. It cares alone while the clinic has no doctor. What the care does is <see cref="ClinicRules"/>'.
    /// </summary>
    public static class HospitalRules
    {
        public const string Job = "hospital.build";

        public static HospitalDef Def(Simulation sim) { return sim.Config.Game?.Town?.Hospital; }

        public static DistrictBuildState State(Simulation sim) { return sim.State.Township?.Hospital; }

        public static bool On(Simulation sim) { return Def(sim) != null && State(sim) != null; }

        public static bool IsWork(Simulation sim, string workId) { return Def(sim) != null && Def(sim).Work == workId; }

        public static bool IsOpen(Simulation sim) { return On(sim) && State(sim).Status == DistrictBuildStatus.Open; }

        /// <summary>Open, and the town keeps Health above its floor.</summary>
        public static bool Working(Simulation sim) { return IsOpen(sim) && ClinicRules.Condition(sim) >= Def(sim).MinCondition; }

        public static long Share(Simulation sim) { return TreasuryRules.WorkCost(sim, Def(sim).Work); }

        public static long Cost(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Cost); }

        public static long Upkeep(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Upkeep); }

        /// <summary>Clean town water reaches its plot.</summary>
        public static bool HasWater(Simulation sim) { return UtilityRules.Covers(sim, UtilityDef.Tower, Def(sim).Tile) || UtilityRules.Covers(sim, UtilityDef.Treatment, Def(sim).Tile); }

        public static bool HasGrid(Simulation sim) { return UtilityRules.Built(sim, UtilityDef.Grid); }

        /// <summary>Why it can't be commissioned now (apart from the money), or None: from the Town, once, with clean water and the grid.</summary>
        public static RejectReason CanCommission(Simulation sim)
        {
            if (!On(sim)) return RejectReason.InvalidArgument;
            if (!TownshipRules.TownReached(sim)) return RejectReason.EraLocked;
            if (State(sim).Status != DistrictBuildStatus.None) return RejectReason.AlreadyBuilt;
            return !HasWater(sim) ? RejectReason.NoTownWater : HasGrid(sim) ? RejectReason.None : RejectReason.NoGrid;
        }

        internal static void OnCommissioned(Simulation sim, long share) { State(sim).Begin(sim, Job, Def(sim).BuildHours, share); }

        /// <summary>The people it has room for now: fewer while its big repair is unpaid (spec 046 §3.4), nobody while it is closed.</summary>
        public static int Places(Simulation sim) { return Working(sim) ? (int)(Fixed.FromInt(Def(sim).Places) * RepairRules.Strength(sim, RepairRules.Hospital)).FloorToLong() : 0; }

        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                if (DistrictBuildState.Finish(sim, State(sim), job)) sim.Emit(new HospitalOpened(sim.State.Clock.SimTime));
            }
        }
    }
}
