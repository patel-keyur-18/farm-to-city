using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Progress;

namespace Sim.Core.Town
{
    /// <summary>
    /// The City's gate (spec 049 §3.6, US-338): 1,500 residents, counted as the Town's, and the college, the hospital and the solar park open. Checked every hour from the Town; a goal once met stays met
    /// (<see cref="TownshipState.CityMet"/>), and the era unlocks once.
    /// </summary>
    public static class CityGateRules
    {
        public const int Population = 1, College = 2, Hospital = 4, Solar = 8;

        /// <summary>The goals' bits in the order the sheet lists them.</summary>
        public static readonly int[] Goals = { Population, College, Hospital, Solar };

        public static bool On(Simulation sim) { return sim.Config.Game?.Town != null && sim.Config.Game.Town.CityPopulation > 0 && sim.State.Township != null && sim.State.Citizens != null; }

        /// <summary>The residents the gate asks for.</summary>
        public static int Need(Simulation sim) { return sim.Config.Game.Town.CityPopulation; }

        public static bool Holds(Simulation sim, int goal)
        {
            switch (goal)
            {
                case Population: return TownGateRules.Residents(sim) >= Need(sim);
                case College: return CollegeRules.IsOpen(sim);
                case Hospital: return HospitalRules.IsOpen(sim);
                case Solar: return SolarRules.On(sim) && SolarRules.Working(sim);
                default: return false;
            }
        }

        public static bool IsMet(Simulation sim, int goal) { return (sim.State.Township.CityMet & goal) != 0 || Holds(sim, goal); }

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
            foreach (int g in Goals)
            {
                if ((sim.State.Township.CityMet & g) != 0 || !Holds(sim, g)) continue;
                sim.State.Township.CityMet |= g;
                sim.Emit(new CityGoalMet(sim.State.Clock.SimTime, g));
            }
        }

        internal static void Hourly(Simulation sim)
        {
            if (On(sim) && TownshipRules.TownReached(sim) && !TownshipRules.CityReached(sim)) EraRules.OnTown(sim);
        }
    }
}
