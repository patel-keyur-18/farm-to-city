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

        /// <summary>The secondary school (spec 036 §3.6, US-313).</summary>
        public SecondaryDef Secondary { get; internal set; }

        /// <summary>The police station and the fire station (spec 043 §3.1, US-314), by <c>StationRules.Police</c> and <c>Fire</c>.</summary>
        public System.Collections.Generic.IReadOnlyList<StationDef> Stations { get; internal set; }

        /// <summary>From the Town, crime gets +1 for every <see cref="CrimeSizePer"/> residents above <see cref="CrimeSizeAbove"/>, at most <see cref="CrimeSizeMax"/> (ADR 0270).</summary>
        public int CrimeSizeAbove { get; internal set; }
        public int CrimeSizePer { get; internal set; }
        public int CrimeSizeMax { get; internal set; }

        /// <summary>The Town's gate (spec 036 §3.8).</summary>
        public TownGateDef Gate { get; internal set; }
    }

    /// <summary>The Town's goals (spec 036 §3.8, ADR 0264): residents, <i>Jobs in town</i> (a share of the labour force) and closes in a row with a surplus; the secondary school is a goal with no number.</summary>
    public sealed class TownGateDef
    {
        public int Population { get; internal set; }
        /// <summary>Town jobs the gate asks for, a count so it never grows with the town (ADR 0267).</summary>
        public int Jobs { get; internal set; }
        public int SurplusCloses { get; internal set; }
    }

    /// <summary>A police or fire station (spec 043 §3.1, ADR 0270): the district builds and staffs it, the town pays <see cref="Share"/> of <see cref="Cost"/> and the upkeep.</summary>
    public sealed class StationDef
    {
        public int Tile { get; internal set; }
        public string Work { get; internal set; }
        public long Cost { get; internal set; }
        public Fixed Share { get; internal set; }
        public int BuildHours { get; internal set; }
        public long Upkeep { get; internal set; }

        /// <summary>The district's constables or firefighters, shown on the sheet.</summary>
        public int Staff { get; internal set; }
        public int Reach { get; internal set; }

        /// <summary>The police station: people served and what it takes off crime, as a share of 100 points. Zero for the fire station.</summary>
        public int Capacity { get; internal set; }
        public Fixed Gain { get; internal set; }

        /// <summary>The fire station: a fire's damage within its reach. Zero for the police station.</summary>
        public Fixed DamageShare { get; internal set; }
    }

    /// <summary>
    /// The secondary school (spec 036 §3.6, ADR 0262): the district builds it for <see cref="Cost"/>, the council's <see cref="Share"/> of it is the treasury's work
    /// <see cref="Work"/> (or your gift); the district's teachers, at least <see cref="MinTeachers"/>; pupils <see cref="AgeMin"/> to <see cref="AgeMax"/> who can read.
    /// </summary>
    public sealed class SecondaryDef
    {
        /// <summary>The map's plot tile (<c>spare_plot</c>) and the treasury work that pays the share.</summary>
        public int Tile { get; internal set; }
        public string Work { get; internal set; }

        /// <summary>What the district builds it for (year-0 coins, indexed) and the council's share of it; the share is the work's price.</summary>
        public long Cost { get; internal set; }
        public Fixed Share { get; internal set; }
        public int BuildHours { get; internal set; }
        public long Upkeep { get; internal set; }

        public int Reach { get; internal set; }
        public int Capacity { get; internal set; }
        public int PupilsPerTeacher { get; internal set; }
        public int MinTeachers { get; internal set; }

        /// <summary>Seasons (life-years) at the school until a pupil holds Secondary, and the pupils' ages.</summary>
        public int Years { get; internal set; }
        public int AgeMin { get; internal set; }
        public int AgeMax { get; internal set; }

        /// <summary>What Secondary adds to a literate adult's outside pay, on top (0.20), and the land value within reach.</summary>
        public Fixed OutsideBoost { get; internal set; }
        public Fixed LandValue { get; internal set; }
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
