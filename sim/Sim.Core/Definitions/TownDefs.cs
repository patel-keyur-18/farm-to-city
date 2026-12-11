using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>The Town's numbers (spec 036 §4, <c>town.json</c>).</summary>
    public sealed class TownDefs
    {
        /// <summary>The change-of-land-use fee, as a share of the parcel's land value (spec 036 §3.3).</summary>
        public Fixed FeeRate { get; internal set; }

        /// <summary>What being in the town plan adds to an acre's land value.</summary>
        public Fixed InPlanValue { get; internal set; }

        /// <summary>An estate plot's lease, as a share of its land value a season (§3.5).</summary>
        public Fixed LeaseYield { get; internal set; }
    }
}
