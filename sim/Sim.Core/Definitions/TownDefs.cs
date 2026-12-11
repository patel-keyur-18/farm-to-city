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

        /// <summary>Flats in the pucca house (spec 037 §3).</summary>
        public HomesDef Homes { get; internal set; }
    }

    /// <summary>The pucca building's flats (spec 037 §3.1–§3.4, <c>town.json</c> <c>homes</c>). Money at the base index, 1/100 coin.</summary>
    public sealed class HomesDef
    {
        /// <summary>A season's rent of a ground-floor flat before the place and prices, and what the first floor adds.</summary>
        public long FlatBaseRent { get; internal set; }
        public Fixed FirstFloorPremium { get; internal set; }

        /// <summary>Belonging the shared terrace adds, and what a season with a move out takes.</summary>
        public Fixed TerraceBelonging { get; internal set; }
        public Fixed MoveOutBelonging { get; internal set; }

        public int BuildersUpgradesPerClose { get; internal set; }

        /// <summary>A pucca house's assessed value whatever its layout (ADR 0235).</summary>
        public long PuccaValue { get; internal set; }

        /// <summary>Happiness points a family has in a pucca house to itself.</summary>
        public int OneFamilyHappiness { get; internal set; }
    }
}
