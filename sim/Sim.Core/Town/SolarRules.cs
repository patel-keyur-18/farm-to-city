using System.Collections.Generic;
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
    /// The solar park (US-350, spec 049 §3.4): from the Town the district builds it for the town's share, beside the grid station. While it works electricity costs <c>powerCut</c> less for the mills,
    /// the food plant, the pumps, the evening's light and every home, and what it makes and nobody used is sold for the town at each close. Diesel, coal and cooking fuel are not electricity.
    /// </summary>
    public static class SolarRules
    {
        public const string Job = "solar.build";

        public static SolarParkDef Def(Simulation sim) { return sim.Config.Game?.Town?.SolarPark; }

        public static DistrictBuildState State(Simulation sim) { return sim.State.Township?.Solar; }

        public static bool On(Simulation sim) { return Def(sim) != null && State(sim) != null; }

        public static bool IsWork(Simulation sim, string workId) { return Def(sim) != null && Def(sim).Work == workId; }

        public static bool IsOpen(Simulation sim) { return On(sim) && State(sim).Status == DistrictBuildStatus.Open; }

        /// <summary>Open, its upkeep paid (the utilities' floor), and the grid it feeds working.</summary>
        public static bool Working(Simulation sim)
        {
            return IsOpen(sim) && UtilityRules.Condition(sim) >= UtilityRules.Defs(sim).MinCondition && UtilityRules.Working(sim, UtilityDef.Grid);
        }

        public static long Share(Simulation sim) { return TreasuryRules.WorkCost(sim, Def(sim).Work); }

        public static long Cost(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Cost); }

        public static long Upkeep(Simulation sim) { return MarketRules.Indexed(sim, Def(sim).Upkeep); }

        /// <summary>Why it can't be commissioned now (apart from the money), or None: from the Town, once, with the grid to feed.</summary>
        public static RejectReason CanCommission(Simulation sim)
        {
            if (!On(sim)) return RejectReason.InvalidArgument;
            if (!TownshipRules.TownReached(sim)) return RejectReason.EraLocked;
            if (State(sim).Status != DistrictBuildStatus.None) return RejectReason.AlreadyBuilt;
            return UtilityRules.Built(sim, UtilityDef.Grid) ? RejectReason.None : RejectReason.NoGrid;
        }

        internal static void OnCommissioned(Simulation sim, long share)
        {
            DistrictBuildState s = State(sim);
            long now = sim.State.Clock.SimTime;
            s.Status = DistrictBuildStatus.Building;
            s.StartedAt = now;
            s.ReadyAt = now + Def(sim).BuildHours * 3600L;
            s.Share = share;
            s.JobId = sim.ScheduleJob(Job, 0, s.ReadyAt).Id;
        }

        // ---- the price of electricity ----

        /// <summary>What a park short of its big repair still gives (spec 046 §3.4): the cut, the power made and its environment points alike.</summary>
        private static Fixed Worn(Simulation sim) { return RepairRules.Strength(sim, RepairRules.SolarPark); }

        /// <summary>The part of an electricity bill the park takes off while it works.</summary>
        public static Fixed Cut(Simulation sim) { return Def(sim).PowerCut * Worn(sim); }

        /// <summary>The town's environment points it brings now; none while it doesn't work.</summary>
        public static Fixed Environment(Simulation sim) { return Working(sim) ? Fixed.FromInt(Def(sim).Environment) * Worn(sim) : Fixed.Zero; }

        /// <summary>What a coin of electricity costs now: 1, or less while the park works.</summary>
        public static Fixed Rate(Simulation sim) { return Working(sim) ? Fixed.One - Cut(sim) : Fixed.One; }

        /// <summary>An electricity bill at the price now.</summary>
        public static long Priced(Simulation sim, long full) { return Working(sim) ? Money.MulRate(full, Rate(sim)) : full; }

        /// <summary>Electricity a business or a pump has paid for counts as used, at its full price, while the park works.</summary>
        internal static void Used(Simulation sim, long paid)
        {
            if (paid > 0 && Working(sim)) sim.State.Township.PowerUsed += Money.MulRate(paid, Fixed.One / Rate(sim));
        }

        // ---- the spare ----

        /// <summary>What the park makes a season, at the full price.</summary>
        public static long Makes(Simulation sim) { return Money.MulRate(MarketRules.Indexed(sim, Def(sim).Makes), Worn(sim)); }

        /// <summary>One user of electricity and what it uses a season, at the full price: a business's machines or its evening light, or a pump (1 the well's, 2 the borewell's).</summary>
        public readonly struct Use
        {
            public readonly long BusinessId;
            public readonly int Pump;
            public readonly bool Light;
            public readonly long Full;

            public Use(long businessId, int pump, bool light, long full) { BusinessId = businessId; Pump = pump; Light = light; Full = full; }
        }

        /// <summary>
        /// Who uses electricity, and how much a season, the largest first: machines by what they paid in the last closed season (this one so far in a business's first), the light at today's hours, the
        /// pumps for the acres they water now. What each saves is <c>powerCut</c> of it.
        /// </summary>
        public static List<Use> Uses(Simulation sim)
        {
            var list = new List<Use>();
            Fixed full = Fixed.One / Rate(sim);
            if (sim.State.Businesses != null)
                foreach (Business.Business b in sim.State.Businesses.Businesses)
                {
                    if (b.Status != Business.BusinessStatus.Open) continue;
                    BusinessTypeDef t = Business.BusinessRules.TypeOf(sim, b);
                    if (t.PowerPerKg > Fixed.Zero || t.MillTrade != null || t.Plant != null) // all of its power is electricity
                    {
                        bool closed = b.Reports.Count > 0;
                        long paid = (closed ? b.Reports[b.Reports.Count - 1] : Business.BusinessBooks.Report(b, sim.Period)).Balance(Account.Power);
                        bool cheap = Working(sim) && (!closed || State(sim).ReadyAt <= (sim.Period - 1) * sim.Clock.SecondsPerSeason);
                        Put(list, new Use(b.Id, 0, false, cheap ? Money.MulRate(paid, full) : paid));
                    }
                    if (Business.BusinessRules.Staffed(sim, b)) Put(list, new Use(b.Id, 0, true, Money.MulRate(Business.LightRules.Season(sim, b), full)));
                }
            for (int pump = 1; pump <= 2; pump++) Put(list, new Use(0, pump, false, Money.MulRate(Land.IrrigationRules.PumpPower(sim, pump), full)));
            return list;
        }

        private static void Put(List<Use> list, Use use)
        {
            if (use.Full <= 0) return;
            int at = list.Count;
            while (at > 0 && list[at - 1].Full < use.Full) at--;
            list.Insert(at, use);
        }

        /// <summary>The electricity your businesses and pumps use a season, at the full price; this season's once it is past what they usually use.</summary>
        public static long SeasonUse(Simulation sim)
        {
            long sum = 0;
            foreach (Use u in Uses(sim)) sum += u.Full;
            return System.Math.Max(sum, sim.State.Township.PowerUsed);
        }

        /// <summary>What the coming close is expected to sell; nothing while it doesn't work.</summary>
        public static long SpareAhead(Simulation sim) { return Working(sim) ? SpareOf(sim, SeasonUse(sim)) : 0; }

        /// <summary>What a close would sell now, on what was really used; nothing while it doesn't work.</summary>
        public static long Spare(Simulation sim) { return Working(sim) ? SpareOf(sim, sim.State.Township.PowerUsed) : 0; }

        /// <summary>What the spare brings the town in a season that uses this much.</summary>
        public static long SpareOf(Simulation sim, long used) { return Money.MulRate(System.Math.Max(0, Makes(sim) - used), Def(sim).SellShare); }

        /// <summary>At the close: the spare is sold for the town, and the new season's count starts.</summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            if (!On(sim)) return;
            long n = Spare(sim);
            if (n > 0) TreasuryRules.State(sim).Ledger.Post(sim.State.Clock.SimTime, closing, "ledger.townSolar", "solar", new Posting(Account.Cash, n), new Posting(Account.SolarSales, -n));
            sim.State.Township.PowerLast = sim.State.Township.PowerUsed;
            sim.State.Township.PowerUsed = 0;
        }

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
                sim.Emit(new SolarParkOpened(sim.State.Clock.SimTime));
            }
        }
    }
}
