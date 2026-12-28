using System;
using Sim.Core.Definitions;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// How fast a Town grows (US-344, spec 047 §3.1, ADRs 0341 and 0342): the more people live here, the more often a family comes and the more building
    /// materials the district sends, by themselves. From the Town only: before it the factor is 1 and every earlier era keeps its pace. Near the City's
    /// largest size fewer families come from outside, and then none; nobody is ever sent away.
    /// </summary>
    public static class GrowthRules
    {
        /// <summary>The save schema that added the day's count of residents.</summary>
        public const int Schema = 42;

        public static GrowthDef Def(Simulation sim) { return sim.Config.Game?.Town?.Growth; }

        public static bool On(Simulation sim) { return Def(sim) != null && TownshipRules.State(sim) != null && TownshipRules.TownReached(sim); }

        /// <summary>The residents as read at 6:00 (0 before the first reading): the whole day goes by them, so nothing changes within a day.</summary>
        public static int People(Simulation sim) { return On(sim) ? TownshipRules.State(sim).GrowthPeople : 0; }

        /// <summary>1 + (residents − from) ÷ span, never under 1 or over the most (spec 047 §3.1).</summary>
        public static Fixed Factor(GrowthDef d, int people)
        {
            if (people <= d.From) return Fixed.One;
            Fixed g = Fixed.One + Fixed.FromRatio(people - d.From, d.Span);
            return g > d.Max ? d.Max : g;
        }

        public static Fixed Factor(Simulation sim) { int n = People(sim); return n == 0 ? Fixed.One : Factor(Def(sim), n); }

        /// <summary>The share of families that still come as the town fills up: 1 up to <c>slowFrom</c>, 0 from <c>limit</c>.</summary>
        public static Fixed Room(Simulation sim)
        {
            int n = People(sim);
            if (n == 0) return Fixed.One;
            GrowthDef d = Def(sim);
            return n <= d.SlowFrom ? Fixed.One : n >= d.Limit ? Fixed.Zero : Fixed.FromRatio(d.Limit - n, d.Limit - d.SlowFrom);
        }

        /// <summary>The town is as big as it gets: no family comes from outside.</summary>
        public static bool Full(Simulation sim) { return Room(sim) == Fixed.Zero; }

        /// <summary>A family's wait at this size of town (not asked when it is full).</summary>
        public static long Wait(Simulation sim, long seconds)
        {
            Fixed pace = Factor(sim) * Room(sim);
            return pace == Fixed.One || pace == Fixed.Zero ? seconds : (Fixed.FromInt(seconds) / pace).FloorToLong();
        }

        /// <summary>A number that grows with the town (a day's bricks, the families remembered, the builders' works), rounded down.</summary>
        public static long Scaled(Simulation sim, long amount)
        {
            Fixed g = Factor(sim);
            return g == Fixed.One ? amount : g.MulRatio(amount, 1).FloorToLong();
        }

        /// <summary>The hourly pass: the day's reading at the hour the materials come.</summary>
        internal static void Hourly(Simulation sim)
        {
            if (!On(sim)) return;
            if (sim.State.Clock.SimTime % 86400 / 3600 != ConstructionRules.Def(sim).RestockHour) return;
            TownshipState s = TownshipRules.State(sim);
            s.GrowthPeople = Math.Max(1, TreasuryRules.Residents(sim));
            if (Full(sim)) s.TurnedAway = 0; // nobody comes from outside any more: those who found no home went elsewhere, and builders build for no one (ADR 0342)
        }
    }
}
