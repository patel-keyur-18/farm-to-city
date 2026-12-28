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
        public GrowthDef Growth { get; internal set; }

        /// <summary>Public buildings enlarged where they stand (spec 047 §3.5).</summary>
        public EnlargeDef Enlarge { get; internal set; }

        /// <summary>The solar park (spec 049 §3.4).</summary>
        public SolarParkDef SolarPark { get; internal set; }

        /// <summary>The college (spec 049 §3.2, US-348).</summary>
        public CollegeDef College { get; internal set; }

        /// <summary>The hospital (spec 049 §3.3, US-349).</summary>
        public HospitalDef Hospital { get; internal set; }

        /// <summary>The secondary school (spec 036 §3.6, US-313).</summary>
        public SecondaryDef Secondary { get; internal set; }

        /// <summary>The police station and the fire station (spec 043 §3.1, US-314), by <c>StationRules.Police</c> and <c>Fire</c>.</summary>
        public System.Collections.Generic.IReadOnlyList<StationDef> Stations { get; internal set; }

        /// <summary>The embankment (spec 043 §3.3, US-318).</summary>
        public EmbankmentDef Embankment { get; internal set; }

        /// <summary>From the Town, crime gets +1 for every <see cref="CrimeSizePer"/> residents above <see cref="CrimeSizeAbove"/>, at most <see cref="CrimeSizeMax"/> (ADR 0270).</summary>
        public int CrimeSizeAbove { get; internal set; }
        public int CrimeSizePer { get; internal set; }
        public int CrimeSizeMax { get; internal set; }

        /// <summary>The river downstream (spec 042 §3.6, US-315).</summary>
        public RiverDef River { get; internal set; }

        /// <summary>What a working treatment plant and sewage plant give every home (spec 042 §3.5): health and land value, and land value.</summary>
        public Fixed TreatmentHealth { get; internal set; }
        public Fixed TreatmentLandValue { get; internal set; }
        public Fixed SewageLandValue { get; internal set; }

        /// <summary>The Town's gate (spec 036 §3.8).</summary>
        public TownGateDef Gate { get; internal set; }

        /// <summary>The residents the City's gate asks for (spec 049 §3.6); its three buildings are goals with no number.</summary>
        public int CityPopulation { get; internal set; }
    }

    /// <summary>The solar park (spec 049 §3.4, <c>town.json</c>'s <c>solarPark</c>).</summary>
    public sealed class SolarParkDef
    {
        /// <summary>The acre with its gate, and every acre it stands on, west to east.</summary>
        public int Tile { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<int> Tiles { get; internal set; }
        public string Work { get; internal set; }
        public long Cost { get; internal set; }
        public Fixed Share { get; internal set; }
        public int BuildHours { get; internal set; }
        public long Upkeep { get; internal set; }

        /// <summary>What it takes off every electricity bill.</summary>
        public Fixed PowerCut { get; internal set; }

        /// <summary>The electricity it makes a season, at the full price (1/100 coin, year 0), and the share of its worth the spare sells for.</summary>
        public long Makes { get; internal set; }
        public Fixed SellShare { get; internal set; }

        /// <summary>Points on the town's environment score while it works.</summary>
        public int Environment { get; internal set; }
    }

    /// <summary>The college the district builds for a share (spec 049 §3.1, §3.2, <c>town.json</c> <c>college</c>).</summary>
    public sealed class CollegeDef
    {
        /// <summary>The acre with its sign, and both of its acres, west to east.</summary>
        public int Tile { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<int> Tiles { get; internal set; }
        public string Work { get; internal set; }
        public long Cost { get; internal set; }
        public Fixed Share { get; internal set; }
        public int BuildHours { get; internal set; }
        public long Upkeep { get; internal set; }

        /// <summary>Students at a time, how many start a close at most, and the seasons they study.</summary>
        public int Places { get; internal set; }
        public int Intake { get; internal set; }
        public int Years { get; internal set; }
        public int AgeMin { get; internal set; }
        public int AgeMax { get; internal set; }

        /// <summary>For your own child (spec 049 §3.5): the fee a season, and the oldest they may start.</summary>
        public long FamilyFee { get; internal set; }
        public int FamilyAgeMax { get; internal set; }

        /// <summary>What a graduate earns outside over a literate adult, in place of Secondary's part, and the least crafting skill they finish with.</summary>
        public Fixed OutsideBoost { get; internal set; }
        public int TrainedSkill { get; internal set; }

        /// <summary>Of 100 who enter: to be teachers, engineers, doctors.</summary>
        public int TeacherShare { get; internal set; }
        public int EngineerShare { get; internal set; }
        public int DoctorShare { get; internal set; }
        public Fixed LandValue { get; internal set; }
        public int LandReach { get; internal set; }
    }

    /// <summary>The hospital the district builds for a share (spec 049 §3.1, §3.3, <c>town.json</c> <c>hospital</c>).</summary>
    public sealed class HospitalDef
    {
        /// <summary>The acre with its sign, and both of its acres, west to east.</summary>
        public int Tile { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<int> Tiles { get; internal set; }
        public string Work { get; internal set; }
        public long Cost { get; internal set; }
        public Fixed Share { get; internal set; }
        public int BuildHours { get; internal set; }
        public long Upkeep { get; internal set; }

        /// <summary>The people it has room for, and the Health service level it closes under.</summary>
        public int Places { get; internal set; }
        public Fixed MinCondition { get; internal set; }

        /// <summary>The care's effects with it, in place of the clinic's (spec 023 §3.2).</summary>
        public Fixed SickCut { get; internal set; }
        public Fixed LossCut { get; internal set; }
        public Fixed GainBoost { get; internal set; }
        public Fixed DeathCut { get; internal set; }

        /// <summary>An epidemic's days, and what it leaves of the extra sickness, in place of the clinic's part (spec 027 §3.4).</summary>
        public int EpidemicDays { get; internal set; }
        public Fixed EpidemicFactor { get; internal set; }
    }

    /// <summary>Public buildings enlarged where they stand (spec 047 §3.5, <c>town.json</c>'s <c>enlarge</c>).</summary>
    public sealed class EnlargeDef
    {
        /// <summary>Of the building's own price for as many places: what added places cost, and what they add to its upkeep and big repairs.</summary>
        public Fixed Share { get; internal set; }
        public int Hours { get; internal set; }

        /// <summary>How full a building is when the game suggests enlarging it.</summary>
        public Fixed SuggestAt { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<EnlargeBuildingDef> Buildings { get; internal set; }
    }

    /// <summary>One building's steps: what it was built for, what each step makes it serve, and each step's work of the treasury (made at load, <c>community_hall_2</c>).</summary>
    public sealed class EnlargeBuildingDef
    {
        /// <summary>The building, as <c>RepairRules</c> counts them.</summary>
        public int Building { get; internal set; }
        public int Built { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<int> Steps { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<string> Works { get; internal set; }
    }

    /// <summary>The Town's goals (spec 036 §3.8, ADR 0264): residents, <i>Jobs in town</i> (a number of town jobs, ADR 0267) and closes in a row with a surplus; the secondary school is a goal with no number.</summary>
    public sealed class TownGateDef
    {
        public int Population { get; internal set; }
        /// <summary>Town jobs the gate asks for, a count so it never grows with the town (ADR 0267).</summary>
        public int Jobs { get; internal set; }
        public int SurplusCloses { get; internal set; }
    }

    /// <summary>The river (spec 042 §3.6): what goes in, how fast it moves, its states and what a dirty one costs.</summary>
    public sealed class RiverDef
    {
        /// <summary>Points it moves towards its target each close.</summary>
        public int Step { get; internal set; }

        /// <summary>The sewage load with no sewer at all, and the share of it the drains still carry to the river.</summary>
        public int SewageLoad { get; internal set; }
        public Fixed DrainsShare { get; internal set; }

        /// <summary>A polluting business type's load by size (small, medium, large), or null.</summary>
        public System.Collections.Generic.IReadOnlyList<System.Collections.Generic.KeyValuePair<string, int[]>> Effluents { get; internal set; }

        public int[] Effluent(string typeId)
        {
            foreach (var e in Effluents) if (e.Key == typeId) return e.Value;
            return null;
        }

        /// <summary>Clean at or above <see cref="MurkyBelow"/>, foul under <see cref="FoulBelow"/>.</summary>
        public int MurkyBelow { get; internal set; }
        public int FoulBelow { get; internal set; }

        /// <summary>By state (clean, murky, foul): points off the environment score, and land value off a bank acre.</summary>
        public int[] Environment { get; internal set; }
        public Fixed[] BankLandValue { get; internal set; }

        /// <summary>The share of yield a canal-watered field loses when the river is foul.</summary>
        public Fixed CanalYield { get; internal set; }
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

    /// <summary>The embankment (spec 043 §3.3, ADR 0278): the district builds it for <see cref="Cost"/>, the town pays <see cref="Share"/> of it as the treasury's work <see cref="Work"/>.</summary>
    public sealed class EmbankmentDef
    {
        public int Tile { get; internal set; }
        public string Work { get; internal set; }
        public long Cost { get; internal set; }
        public Fixed Share { get; internal set; }
        public int BuildHours { get; internal set; }
        public long Upkeep { get; internal set; }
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

    /// <summary>How a Town's families and materials follow its residents (spec 047 §3.1, <c>town.json</c> <c>growth</c>).</summary>
    public sealed class GrowthDef
    {
        /// <summary>The factor is 1 up to <see cref="From"/> residents, one more for each <see cref="Span"/>, at most <see cref="Max"/>.</summary>
        public int From { get; internal set; }
        public int Span { get; internal set; }
        public Fixed Max { get; internal set; }

        /// <summary>From here fewer families come from outside, at <see cref="Limit"/> none (ADR 0342).</summary>
        public int SlowFrom { get; internal set; }
        public int Limit { get; internal set; }
    }

    /// <summary>The pucca building's flats (spec 037 §3.1–§3.4, <c>town.json</c> <c>homes</c>). Money at the base index, 1/100 coin.</summary>
    public sealed class HomesDef
    {
        /// <summary>A season's rent of a ground-floor flat before the place and prices, and each floor's share of it from the ground up (spec 047 §3.3).</summary>
        public long FlatBaseRent { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<Fixed> FloorRent { get; internal set; }

        /// <summary>Mason-days to take down each house a big building replaces.</summary>
        public int ClearMasonDays { get; internal set; }

        /// <summary>Belonging the shared terrace adds, and what a season with a move out takes.</summary>
        public Fixed TerraceBelonging { get; internal set; }
        public Fixed MoveOutBelonging { get; internal set; }

        /// <summary>A pucca house's assessed value whatever its layout (ADR 0235).</summary>
        public long PuccaValue { get; internal set; }

        /// <summary>Happiness points a family has in a pucca house to itself.</summary>
        public int OneFamilyHappiness { get; internal set; }

        // Shop-houses (spec 037 §3.5, ADR 0289): a let shop's rent, jobs, chance of a tenant and trades; the road front's pull on your shop
        // and the part of the own-acre building your fit-out costs.
        public long ShopRent { get; internal set; }
        public int ShopJobs { get; internal set; }
        public Fixed ShopTenantChance { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<string> ShopTrades { get; internal set; }
        public Fixed RoadFrontScore { get; internal set; }
        public Fixed ShopFitOutShare { get; internal set; }
    }
}
