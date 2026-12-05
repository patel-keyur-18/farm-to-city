using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>
    /// The founder's family (spec 035 §4, <c>content/founder.json</c> <c>family</c>): weddings, the living-cost scale, the family's hours on the
    /// fields and births. Optional content, with the citizens (the frozen golden content has none).
    /// </summary>
    public sealed class FamilyDefs
    {
        /// <summary>The era from which Dadi offers the founder a match (§3.2: the Hamlet).</summary>
        public int UnlockEra { get; }

        /// <summary>Every wedding in the family (year-0 money, indexed when charged; ADR 0034).</summary>
        public long WeddingCost { get; }

        /// <summary>Seasons until Dadi's match comes again after Not yet (G1).</summary>
        public int MatchAgainSeasons { get; }

        /// <summary>The living-cost scale's weights in hundredths (OECD-modified, §3.4): each other adult at home, each child.</summary>
        public int AdultWeightPct { get; }
        public int ChildWeightPct { get; }

        /// <summary>Hours a day on your fields (§3.3, §3.6): the wife, the wife with a baby, a grown member.</summary>
        public Fixed WifeHours { get; }
        public Fixed NursingHours { get; }
        public Fixed GrownHours { get; }

        /// <summary>Life-years her youngest is a baby (§3.3).</summary>
        public int NursingYears { get; }

        /// <summary>The age the ageless wife is drawn and counted at (an adult, never a child or an elder).</summary>
        public int WifeAge { get; }

        /// <summary>Births (§3.5): the chance a season with the wish on and room at home, the seasons between births, the most children.</summary>
        public Fixed BirthChance { get; }
        public int BirthSpacingSeasons { get; }
        public int MaxChildren { get; }

        public FamilyDefs(int unlockEra, long weddingCost, int matchAgainSeasons, int adultWeightPct, int childWeightPct, Fixed wifeHours, Fixed nursingHours,
            Fixed grownHours, int nursingYears, int wifeAge, Fixed birthChance, int birthSpacingSeasons, int maxChildren)
        {
            UnlockEra = unlockEra;
            WeddingCost = weddingCost;
            MatchAgainSeasons = matchAgainSeasons;
            AdultWeightPct = adultWeightPct;
            ChildWeightPct = childWeightPct;
            WifeHours = wifeHours;
            NursingHours = nursingHours;
            GrownHours = grownHours;
            NursingYears = nursingYears;
            WifeAge = wifeAge;
            BirthChance = birthChance;
            BirthSpacingSeasons = birthSpacingSeasons;
            MaxChildren = maxChildren;
        }
    }
}
