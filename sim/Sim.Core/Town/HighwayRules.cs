using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// The highway junction (spec 040 §3.5, US-309): from the Town, while the main road is paved, the treasury commissions the junction (cash, a loan or a bond, or your gift in
    /// the council's share); the district builds it in <c>days</c>. Once it stands the trader's transport cost falls from the road tier to the highway tier (still × the main road's
    /// condition), and the town earns terminal fees each close.
    /// </summary>
    public static class HighwayRules
    {
        public const string Job = "highway.build";

        public static HighwayDef Def(Simulation sim) { return sim.Config.Game?.Township?.Highway; }

        public static PoliticsState State(Simulation sim) { return sim.State.Township?.Politics; }

        public static bool IsWork(Simulation sim, string workId) { return Def(sim) != null && Def(sim).Work == workId; }

        public static JunctionStatus Status(Simulation sim) { return State(sim)?.Junction ?? JunctionStatus.None; }

        public static bool IsBuilt(Simulation sim) { return Status(sim) == JunctionStatus.Built; }

        /// <summary>The council's price for the junction at today's prices.</summary>
        public static long Cost(Simulation sim)
        {
            foreach (TownWorkDef w in TreasuryRules.Def(sim).Works) if (w.Id == Def(sim).Work) return MarketRules.Indexed(sim, w.Cost);
            return 0;
        }

        /// <summary>The terminal fees the town earns each close once it stands, at today's prices.</summary>
        public static long Fee(Simulation sim) { return Def(sim) == null ? 0 : MarketRules.Indexed(sim, Def(sim).TerminalFee); }

        /// <summary>Why the junction can't be commissioned now, or None.</summary>
        public static RejectReason CanCommission(Simulation sim)
        {
            if (Def(sim) == null || State(sim) == null) return RejectReason.InvalidArgument;
            if (!TownshipRules.TownReached(sim)) return RejectReason.EraLocked;
            if (Status(sim) != JunctionStatus.None) return RejectReason.AlreadyBuilt;
            if (!RoadRules.IsBuilt(sim) || !RoadWayRules.Paved(sim, 0)) return RejectReason.MainRoadNotPaved;
            return RejectReason.None;
        }

        /// <summary>The treasury has paid: the district starts building.</summary>
        internal static void OnCommissioned(Simulation sim, long cost)
        {
            PoliticsState s = State(sim);
            long now = sim.State.Clock.SimTime;
            s.Junction = JunctionStatus.Building;
            s.JunctionStartedAt = now;
            s.JunctionReadyAt = now + Def(sim).Days * 86400L;
            s.JunctionCost = cost;
            s.JunctionJobId = sim.ScheduleJob(Job, 0, s.JunctionReadyAt).Id;
        }

        /// <summary>The district finishes: the tier changes for every trader price (the next call to <see cref="RoadRules.TransportPerKg"/>).</summary>
        internal sealed class Build : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Job job)
            {
                PoliticsState s = State(sim);
                sim.CompleteJob(job);
                if (s == null || s.Junction != JunctionStatus.Building) return;
                s.Junction = JunctionStatus.Built;
                s.JunctionJobId = 0;
                sim.Emit(new HighwayOpened(sim.State.Clock.SimTime));
            }
        }

        /// <summary>At the close: the junction's terminal fees reach the treasury (spec 040 §3.5).</summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            if (!IsBuilt(sim)) return;
            long fee = Fee(sim);
            if (fee > 0) TreasuryRules.State(sim).Ledger.Post(sim.State.Clock.SimTime, closing, "ledger.townTerminalFees", "highway", new Posting(Account.Cash, fee), new Posting(Account.TerminalFees, -fee));
        }

        /// <summary>
        /// What the junction would add to your trader sales a season (spec 040 §3.5): last season's earning from the link road, scaled by what the junction saves a kg over
        /// what the link road saves now. 0 before there is a season to read, or once it stands.
        /// </summary>
        public static long Gain(Simulation sim)
        {
            if (Def(sim) == null || !RoadRules.IsBuilt(sim) || IsBuilt(sim)) return 0;
            Fixed? tier = sim.Config.Game.Market.Region.CostOfTier(Def(sim).Tier);
            Fixed saving = RoadRules.SavingPerKg(sim);
            if (tier == null || saving <= Fixed.Zero) return 0;
            Fixed extra = RoadRules.TransportPerKg(sim) - tier.Value * RoadWayRules.TraderFactor(sim);
            if (extra <= Fixed.Zero) return 0;
            return Money.MulRate(RoadRules.State(sim).EarnedLast, extra / saving);
        }
    }
}
