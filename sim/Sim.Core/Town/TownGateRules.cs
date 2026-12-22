using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.People;
using Sim.Core.Progress;

namespace Sim.Core.Town
{
    /// <summary>
    /// The Town's gate (spec 036 §3.8, US-104, ADR 0264): 350 residents (ADR 0266: every citizen, the family and builders' tenants, and the old village's cohort), the
    /// secondary school open with a teacher, 35 <i>jobs in town</i> once the population goal is met (ADR 0265, ADR 0267) and the treasury closed two seasons in a row with a surplus (the credit rating's test,
    /// <see cref="TownDebtRules.IsSurplus"/>). Checked at the end of the treasury's close, when the school opens and when a household forms; a goal once met
    /// stays met (as the Township's do), and the era unlocks once.
    /// </summary>
    public static class TownGateRules
    {
        public const int Population = 1, School = 2, Jobs = 4, Surplus = 8;

        /// <summary>The goals' bits in the order the sheet lists them.</summary>
        public static readonly int[] Goals = { Population, School, Jobs, Surplus };

        public static TownGateDef Def(Simulation sim) { return sim.Config.Game?.Town?.Gate; }

        public static TownGateState State(Simulation sim) { return sim.State.Township?.TownGate; }

        public static bool On(Simulation sim) { return Def(sim) != null && State(sim) != null && sim.State.Citizens != null; }

        /// <summary>Every resident: your people, the family, builders' tenants and the old village's cohort.</summary>
        public static int Residents(Simulation sim) { return TreasuryRules.Residents(sim); }

        /// <summary>Town jobs held now (spec 036 §3.7).</summary>
        public static int JobsNow(Simulation sim) { return JobsInTownRules.Count(sim).Jobs; }

        /// <summary>The town jobs the gate asks for.</summary>
        public static int JobsNeed(Simulation sim) { return Def(sim).Jobs; }

        public static bool Holds(Simulation sim, int goal)
        {
            TownGateDef d = Def(sim);
            switch (goal)
            {
                case Population: return Residents(sim) >= d.Population;
                case School: return SecondarySchoolRules.IsOpen(sim) && SecondarySchoolRules.Teachers(sim) >= 1;
                case Jobs:
                {
                    // Counted only once the town has its people (ADR 0265): a tiny town's few jobs never latch it.
                    if (!IsMet(sim, Population)) return false;
                    return JobsNow(sim) >= JobsNeed(sim);
                }
                case Surplus: return State(sim).SurplusRun >= d.SurplusCloses;
                default: return false;
            }
        }

        public static bool IsMet(Simulation sim, int goal) { return (State(sim).Met & goal) != 0 || Holds(sim, goal); }

        public static bool Met(Simulation sim)
        {
            if (!On(sim)) return false;
            foreach (int g in Goals) if (!IsMet(sim, g)) return false;
            return true;
        }

        /// <summary>Goals that hold now are met for good; each new one is announced once.</summary>
        internal static void Latch(Simulation sim)
        {
            if (!On(sim)) return;
            TownGateState s = State(sim);
            foreach (int g in Goals)
            {
                if ((s.Met & g) != 0 || !Holds(sim, g)) continue;
                s.Met |= g;
                sim.Emit(new TownGoalMet(sim.State.Clock.SimTime, g));
            }
        }

        /// <summary>Spec 036 §3.8: a job filled or lost counts within the hour, not only at the close.</summary>
        internal static void Hourly(Simulation sim)
        {
            if (On(sim) && TownshipRules.Reached(sim) && !TownshipRules.TownReached(sim)) EraRules.OnTown(sim);
        }

        /// <summary>
        /// The end of the treasury's close (spec 036 §3.10): the season just shut counts toward the surplus run (any close without a surplus resets it), then the gate is checked.
        /// Nothing is read before the Township, nor after the Town has come.
        /// </summary>
        internal static void AtClose(Simulation sim)
        {
            if (!On(sim) || TownshipRules.TownReached(sim) || !TownshipRules.Reached(sim)) return;
            TreasuryState t = TreasuryRules.State(sim);
            if (t == null || t.Reports.Count == 0) return;
            TownGateState s = State(sim);
            s.SurplusRun = TownDebtRules.IsSurplus(t.Reports[t.Reports.Count - 1]) ? s.SurplusRun + 1 : 0;
            EraRules.OnTown(sim);
        }
    }
}
