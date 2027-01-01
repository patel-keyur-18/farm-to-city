using System.Collections.Generic;
using Sim.Core.Finance;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>Where a department line's amount comes from (spec 021 §3.4).</summary>
    public enum LineAmount
    {
        /// <summary>The line's own <c>amount</c>.</summary>
        Fixed = 0,
        ClerkWage = 1,
        DoctorAllowance = 2,

        /// <summary>The school's upkeep in <c>population.json</c> (the founder's gift becomes the treasury's line, spec 021 §3.1).</summary>
        SchoolUpkeep = 3,

        /// <summary>A policy's cost a season (spec 022 §3.5), from <see cref="LineDef.Policy"/>.</summary>
        Policy = 4,

        /// <summary>A named road's routine upkeep a season (spec 039 §3.2), from <see cref="LineDef.RoadId"/>.</summary>
        RoadUpkeep = 5,

        /// <summary>A named road's renewal: its open acres × the renewal an acre.</summary>
        RoadRenewal = 6,

        /// <summary>The line's own <c>amount</c> for every home in the town: streets, their lights and cleaning (ADR 0388).</summary>
        PerHome = 7,
    }

    /// <summary>When a line exists (spec 021 §3.4's "Opens with").</summary>
    public enum LineRequires
    {
        /// <summary>From the treasury's opening.</summary>
        Treasury = 0,
        School = 1,

        /// <summary>A staffed clinic (spec 023); until it is built the line never opens.</summary>
        Clinic = 2,

        /// <summary>While its policy is enacted (spec 022 §3.6).</summary>
        Policy = 3,

        /// <summary>While the clinic stands, doctor or not (spec 023 §3.8's upkeep).</summary>
        ClinicOpen = 4,

        /// <summary>Once the paved link road is built (spec 023 §3.8's road upkeep).</summary>
        Road = 5,

        /// <summary>While a civic building stands (spec 023 §3.7): its upkeep.</summary>
        CivicBuilt = 6,

        /// <summary>While a civic building's post is filled (spec 023 §3.7): the watchman's or caretaker's wage.</summary>
        CivicStaffed = 7,

        /// <summary>While a utility stands and works (spec 025 §3.1): its upkeep, fuel or collector's wage.</summary>
        UtilityBuilt = 8,

        /// <summary>While a named road is paved (spec 039 §3.2): its upkeep.</summary>
        RoadPaved = 9,

        /// <summary>From the season before a named road's renewal falls due until it is paid (spec 039 §3.2).</summary>
        RoadRenewal = 10,

        /// <summary>While the secondary school stands open (spec 036 §3.6): its upkeep.</summary>
        Secondary = 11,

        /// <summary>While the police station stands open (spec 043 §3.1): its upkeep.</summary>
        Police,

        /// <summary>While the fire station stands open: its upkeep.</summary>
        Fire,

        /// <summary>Once the embankment stands (spec 043 §3.3): its upkeep.</summary>
        Embankment,

        /// <summary>Once the solar park stands (spec 049 §3.4): its upkeep.</summary>
        SolarPark,

        /// <summary>Once the college stands (spec 049 §3.2): its upkeep.</summary>
        College,

        /// <summary>Once the hospital stands (spec 049 §3.3): its upkeep.</summary>
        Hospital,

        /// <summary>While the season's close owes traffic police for days on the roads (ADR 0381).</summary>
        TrafficPolice,
    }

    /// <summary>One of the seven departments, in the order they are paid (spec 021 §3.4, spec 022 §3.5).</summary>
    public sealed class DepartmentDef
    {
        public string Id { get; }
        public Account Account { get; }

        public DepartmentDef(string id, Account account)
        {
            Id = id;
            Account = account;
        }
    }

    /// <summary>One line a department pays: a wage or an upkeep (spec 021 §3.4). Wages are paid before upkeep inside a department.</summary>
    public sealed class LineDef
    {
        public string Id { get; }
        public int Department { get; }
        public bool Wage { get; }
        public LineAmount Source { get; }

        /// <summary>Year-0 coins for a <see cref="LineAmount.Fixed"/> line.</summary>
        public long Amount { get; }
        public LineRequires Requires { get; }

        /// <summary>The policy a <see cref="LineAmount.Policy"/> line pays for (an index into the six), else -1.</summary>
        public int Policy { get; }

        /// <summary>The civic building a <see cref="LineRequires.CivicBuilt"/> or <see cref="LineRequires.CivicStaffed"/> line belongs to (an index of <see cref="CivicDef"/>), else -1.</summary>
        public int Civic { get; }

        /// <summary>The utility a <see cref="LineRequires.UtilityBuilt"/> line belongs to (an index of <see cref="UtilityDef"/>), else -1.</summary>
        public int Utility { get; }

        /// <summary>The named road (<c>roads.json</c>) a road line belongs to, or null.</summary>
        public string RoadId { get; }

        public LineDef(string id, int department, bool wage, LineAmount source, long amount, LineRequires requires, int policy = -1, int civic = -1, int utility = -1, string roadId = null)
        {
            RoadId = roadId;
            Utility = utility;
            Civic = civic;
            Policy = policy;
            Id = id;
            Department = department;
            Wage = wage;
            Source = source;
            Amount = amount;
            Requires = requires;
        }
    }

    /// <summary>A capital work the treasury can commission (spec 021 §3.7): paid from its cash to a builder, kept at cost and depreciated.</summary>
    public sealed class TownWorkDef
    {
        public string Id { get; }

        /// <summary>Year-0 coins, indexed when paid.</summary>
        public long Cost { get; }
        public int LifeSeasons { get; }

        public TownWorkDef(string id, long cost, int lifeSeasons)
        {
            Id = id;
            Cost = cost;
            LifeSeasons = lifeSeasons;
        }
    }

    /// <summary>
    /// <c>treasury.json</c> (spec 021 §4, ADR 0108): the town's second wallet. Optional content: without it there is no treasury, so
    /// the frozen golden content is unchanged. Every coin amount is year-0 coins, indexed when charged (ADR 0034).
    /// </summary>
    /// <summary>The council's mood toward you, which sets the tax ceilings (spec 040 §3.8).</summary>
    public enum CouncilMood
    {
        Hostile = 0,
        Neutral = 1,
        Supportive = 2,
    }

    /// <summary>The taxes' and the market fee's defaults and ceilings, and the village shops' reference profits (spec 022 §3.1, §3.2, §4; spec 040 §3.6, §3.8).</summary>
    public sealed class TaxDef
    {
        /// <summary>A year's rate on a house's assessed value, and the most a house's tax may be of its rent.</summary>
        public Fixed HouseRate { get; }
        public Fixed MaxShareOfRent { get; }
        public Fixed BusinessRate { get; }

        /// <summary>The market fee's default, and the era it can first be set in (the Town).</summary>
        public Fixed MarketRate { get; }
        public int MarketEra { get; }

        /// <summary>The highest rate of each tax by mood, indexed by <see cref="CouncilMood"/> then house, business, market.</summary>
        private readonly Fixed[][] _ceilings;

        /// <summary>The ceiling of a tax (its <c>TaxKind</c> as a number) under a mood.</summary>
        public Fixed Ceiling(CouncilMood mood, Town.TaxKind kind) { return _ceilings[(int)mood][(int)kind]; }

        /// <summary>The neutral ceilings: what a house's guard and the business climate are measured against.</summary>
        public Fixed HouseMax { get { return Ceiling(CouncilMood.Neutral, Town.TaxKind.House); } }
        public Fixed BusinessMax { get { return Ceiling(CouncilMood.Neutral, Town.TaxKind.Business); } }

        /// <summary>Each rival shop's reference profit by its id, and a newcomer's (indexed when billed).</summary>
        public IReadOnlyDictionary<string, long> ReferenceProfit { get; }

        public TaxDef(Fixed houseRate, Fixed maxShareOfRent, Fixed businessRate, Fixed marketRate, int marketEra, Fixed[][] ceilings, IReadOnlyDictionary<string, long> referenceProfit)
        {
            HouseRate = houseRate;
            MaxShareOfRent = maxShareOfRent;
            BusinessRate = businessRate;
            MarketRate = marketRate;
            MarketEra = marketEra;
            _ceilings = ceilings;
            ReferenceProfit = referenceProfit;
        }
    }

    /// <summary>
    /// The six policies' numbers (spec 022 §3.5, §4). Their effects are code; their costs, lags and sizes are content. Money is year-0 coins,
    /// indexed when charged.
    /// </summary>
    public sealed class PolicyDefs
    {
        public int MaxActive { get; }

        /// <summary>A repealed policy can be enacted again after this many full seasons.</summary>
        public int ReenactAfterSeasons { get; }

        /// <summary>By policy (meals, subsidy, grant, minimum wage, rent control, pollution limits): the closes after the first payment before the effect starts, and the department that pays.</summary>
        public IReadOnlyList<int> Lag { get; }
        public IReadOnlyList<int> Department { get; }
        public long MealPerPupil { get; }
        public Fixed MealShare { get; }
        public Fixed MealHealth { get; }
        public long SubsidyPerAcre { get; }
        public Fixed SubsidySupply { get; }
        public Fixed SubsidyHangover { get; }
        public int SubsidyHangoverSeasons { get; }
        public long GrantAmount { get; }
        public Fixed GrantWasted { get; }
        public Fixed GrantNewcomerChance { get; }
        public Fixed MinWageAbove { get; }
        public Fixed MinWageNewcomerChance { get; }
        public long InspectorCost { get; }
        public Fixed RentControlCap { get; }
        public long RentOfficerCost { get; }
        /// <summary>The pollution limits (spec 042 §3.4): every source's smoke and noise are cut to this share; your polluting businesses pay this share of their sales; the town's inspector a season.</summary>
        public Fixed PollutionCut { get; }
        public Fixed PollutionCompliance { get; }
        public long PollutionInspector { get; }

        /// <summary>Tourism promotion (spec 043 §3.4): its cost a season, the share more travellers and the happiness the centre loses.</summary>
        public long TourismCost { get; }
        public Fixed TourismTravellers { get; }
        public int TourismCrowding { get; }

        public PolicyDefs(int maxActive, int reenactAfterSeasons, IReadOnlyList<int> lag, IReadOnlyList<int> department, long mealPerPupil, Fixed mealShare, Fixed mealHealth,
            long subsidyPerAcre, Fixed subsidySupply, Fixed subsidyHangover, int subsidyHangoverSeasons, long grantAmount, Fixed grantWasted, Fixed grantNewcomerChance,
            Fixed minWageAbove, Fixed minWageNewcomerChance, long inspectorCost, Fixed rentControlCap, long rentOfficerCost, Fixed pollutionCut, Fixed pollutionCompliance, long pollutionInspector,
            long tourismCost, Fixed tourismTravellers, int tourismCrowding)
        {
            MaxActive = maxActive; ReenactAfterSeasons = reenactAfterSeasons; Lag = lag; Department = department;
            MealPerPupil = mealPerPupil; MealShare = mealShare; MealHealth = mealHealth;
            SubsidyPerAcre = subsidyPerAcre; SubsidySupply = subsidySupply; SubsidyHangover = subsidyHangover; SubsidyHangoverSeasons = subsidyHangoverSeasons;
            GrantAmount = grantAmount; GrantWasted = grantWasted; GrantNewcomerChance = grantNewcomerChance;
            MinWageAbove = minWageAbove; MinWageNewcomerChance = minWageNewcomerChance; InspectorCost = inspectorCost; RentControlCap = rentControlCap; RentOfficerCost = rentOfficerCost;
            PollutionCut = pollutionCut; PollutionCompliance = pollutionCompliance; PollutionInspector = pollutionInspector;
            TourismCost = tourismCost; TourismTravellers = tourismTravellers; TourismCrowding = tourismCrowding;
        }
    }

    /// <summary>One credit grade (spec 040 §3.3): the points it starts at, the loan's rate a season and the bond's (below zero: no bond).</summary>
    public sealed class CreditGradeDef
    {
        public string Id { get; internal set; }
        public int Points { get; internal set; }
        public Fixed LoanRate { get; internal set; }
        public Fixed BondRate { get; internal set; }
    }

    /// <summary>The town's borrowing (spec 040 §3.1 to §3.4, US-166).</summary>
    public sealed class BorrowingDef
    {
        /// <summary>Index of the era it opens in (the Town).</summary>
        public int Era { get; internal set; }
        public long LoanMinWork { get; internal set; }
        public long BondMinWork { get; internal set; }

        /// <summary>Your lots in a bond (spec 040 §3.7): a lot's face value, the most of an issue you may hold, and the share of face a lot sells for early.</summary>
        public long Lot { get; internal set; }
        public Fixed LotMaxShare { get; internal set; }
        public Fixed LotSale { get; internal set; }

        /// <summary>A town holding more than this many seasons of its regular income gets no grant that season (G10).</summary>
        public int GrantWaitSeasons { get; internal set; }
        public int LoanMinSeasons { get; internal set; }
        public int LoanMaxSeasons { get; internal set; }
        public int BondMinSeasons { get; internal set; }
        public int BondMaxSeasons { get; internal set; }

        /// <summary>The most a season's debt may cost as a share of the regular income (0.30).</summary>
        public Fixed BurdenLimit { get; internal set; }

        /// <summary>Closes the rating stays at the lowest after the district had to pay a debt for the town.</summary>
        public int AdvanceCloses { get; internal set; }

        /// <summary>Best grade first; the last starts at 0 points.</summary>
        public IReadOnlyList<CreditGradeDef> Grades { get; internal set; }

        /// <summary>Each part's two boundaries (a value on a boundary takes the middle): own income's share, surplus closes, cash in seasons of spending, debt's share.</summary>
        public Fixed[] OwnIncome { get; internal set; }
        public Fixed[] SurplusCloses { get; internal set; }
        public Fixed[] CashSeasons { get; internal set; }
        public Fixed[] Burden { get; internal set; }
    }

    /// <summary>Big repairs of the town's buildings (spec 046, <c>treasury.json</c> <c>repairs</c>).</summary>
    public sealed class RepairsDef
    {
        /// <summary>Seasons between two big repairs, the share of the building's price one costs, and the hours it takes.</summary>
        public int Seasons { get; internal set; }
        public Fixed Share { get; internal set; }
        public int Hours { get; internal set; }

        /// <summary>What a building gives once a due repair went unpaid at one close, and at two or more.</summary>
        public Fixed Worn { get; internal set; }
        public Fixed WornOut { get; internal set; }
    }

    public sealed class TreasuryDef
    {
        /// <summary>Index of the era it opens in (the Township).</summary>
        public int Era { get; }
        public long StartUpGrant { get; }

        /// <summary>A resident a season, untied and tied to the clinic.</summary>
        public long GrantUntied { get; }
        public long GrantTied { get; }
        public long ClerkWage { get; }
        public long DoctorAllowance { get; }
        public IReadOnlyList<DepartmentDef> Departments { get; }
        public IReadOnlyList<LineDef> Lines { get; }
        public IReadOnlyList<TownWorkDef> Works { get; internal set; }
        public Fixed ConditionStep { get; }
        public Fixed OfficeBase { get; }
        public Fixed OfficeWeight { get; }
        public Fixed HealthLeaveBelow { get; }
        public Fixed EducationMinCondition { get; }
        public Fixed BudgetMaxOfNeeds { get; }
        public long GiftMinimum { get; }
        public int RetainSeasons { get; }
        public TaxDef Taxes { get; }
        public PolicyDefs Policies { get; }

        /// <summary>The town's borrowing (spec 040), or null without it.</summary>
        public BorrowingDef Borrowing { get; internal set; }

        /// <summary>The town buildings' big repairs (spec 046), or null without them.</summary>
        public RepairsDef Repairs { get; internal set; }

        public TreasuryDef(int era, long startUpGrant, long grantUntied, long grantTied, long clerkWage, long doctorAllowance, IReadOnlyList<DepartmentDef> departments,
            IReadOnlyList<LineDef> lines, IReadOnlyList<TownWorkDef> works, Fixed conditionStep, Fixed officeBase, Fixed officeWeight, Fixed healthLeaveBelow,
            Fixed educationMinCondition, Fixed budgetMaxOfNeeds, long giftMinimum, int retainSeasons, TaxDef taxes, PolicyDefs policies)
        {
            Taxes = taxes;
            Policies = policies;
            Era = era;
            StartUpGrant = startUpGrant;
            GrantUntied = grantUntied;
            GrantTied = grantTied;
            ClerkWage = clerkWage;
            DoctorAllowance = doctorAllowance;
            Departments = departments;
            Lines = lines;
            Works = works;
            ConditionStep = conditionStep;
            OfficeBase = officeBase;
            OfficeWeight = officeWeight;
            HealthLeaveBelow = healthLeaveBelow;
            EducationMinCondition = educationMinCondition;
            BudgetMaxOfNeeds = budgetMaxOfNeeds;
            GiftMinimum = giftMinimum;
            RetainSeasons = retainSeasons;
        }

        /// <summary>The index of a department by id, or -1.</summary>
        public int DepartmentIndex(string id)
        {
            for (int i = 0; i < Departments.Count; i++) if (Departments[i].Id == id) return i;
            return -1;
        }
    }
}
