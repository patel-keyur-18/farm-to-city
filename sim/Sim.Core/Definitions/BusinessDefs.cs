using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>A product a business makes from its input, kg for kg (spec 016 §3.5a: 1 kg wheat → 0.97 atta + 0.03 bran).</summary>
    public readonly struct BusinessOutput
    {
        public int Good { get; }
        public Fixed Yield { get; }

        public BusinessOutput(int good, Fixed yield)
        {
            Good = good;
            Yield = yield;
        }
    }

    /// <summary>
    /// A recipe (spec 016 §3.9, §3.9c): a batch's inputs (goods, grams) into one product, with fuel (expensed as power and fuel)
    /// and supplies (part of the product's cost), coins a batch at year-0 prices. Made in any amount, pro rata to the batch.
    /// </summary>
    public sealed class RecipeDef
    {
        public string Id { get; internal set; }
        public IReadOnlyList<KeyValuePair<int, long>> Inputs { get; internal set; }
        public int Output { get; internal set; }
        public long OutputGrams { get; internal set; }
        public Fixed Fuel { get; internal set; }
        public Fixed Supplies { get; internal set; }

        /// <summary>Grams of inputs a batch, all together (what counts against the rate).</summary>
        public long InputGrams
        {
            get { long n = 0; foreach (KeyValuePair<int, long> kv in Inputs) n += kv.Value; return n; }
        }
    }

    /// <summary>
    /// The brick kiln's own numbers (spec 025 §3.3, US-243, Preview 3): bricks fired an hour, the fuel a brick takes and its price a kg
    /// (year-0 coins), the yard's size, the most the trader buys a day and the share of his price he pays. Its smoke is in <c>township.json</c>.
    /// </summary>
    public sealed class KilnDef
    {
        public long BricksPerHour { get; internal set; }
        public Fixed FuelKg { get; internal set; }
        public Fixed FuelPrice { get; internal set; }
        public long YardMax { get; internal set; }
        public long TraderPerDay { get; internal set; }
        public Fixed TraderShare { get; internal set; }
    }

    /// <summary>
    /// The tuition centre's own numbers (spec 028 §3.5, US-244, ADR 0161): batches of pupils in the evening, the fee a pupil a season (year-0 coins) and its
    /// presets, the stars it starts with and the share of affordable children sent at 0 and at 5 stars, the books and chalk a pupil uses a season, and
    /// the skill a season of tuition adds (up to a cap in all).
    /// </summary>
    public sealed class TuitionDef
    {
        public int Batches { get; internal set; }
        public int BatchSize { get; internal set; }
        public int AgeMin { get; internal set; }
        public int AgeMax { get; internal set; }
        public long Fee { get; internal set; }
        public System.Collections.Generic.IReadOnlyList<Fixed> Presets { get; internal set; }
        public Fixed StartStars { get; internal set; }
        public Fixed TakeUpLow { get; internal set; }
        public Fixed TakeUpHigh { get; internal set; }

        /// <summary>What a centre in the middle of your homes adds to the take-up, fading to nothing this far from it (ADR 0387).</summary>
        public Fixed NearShare { get; internal set; }
        public int NearMetres { get; internal set; }
        public long SuppliesPerPupil { get; internal set; }
        public int GainPerSeason { get; internal set; }
        public int GainMax { get; internal set; }

        /// <summary>Pupils a season: batches × batch size.</summary>
        public int Capacity { get { return Batches * BatchSize; } }
    }

    /// <summary>Helpers beside a shop's first worker (ADR 0387): how many at most, and the share of the shop's equipment each one's place costs.</summary>
    public sealed class HelpersDef
    {
        public int Max { get; internal set; }
        public Fixed EquipmentShare { get; internal set; }
    }

    /// <summary>One dish on the restaurant's menu (US-246): its price a portion (year-0 coins), the diners' share of it, what a portion takes and its fuel and supplies.</summary>
    public sealed class DishDef
    {
        public string Id { get; internal set; }
        public string NameKey { get; internal set; }
        public Fixed Price { get; internal set; }

        /// <summary>Parts of ten diners that order it (a thali 6, a paratha plate 4).</summary>
        public int Share { get; internal set; }
        public IReadOnlyList<KeyValuePair<int, long>> Inputs { get; internal set; }
        public Fixed Fuel { get; internal set; }
        public Fixed Supplies { get; internal set; }
    }

    /// <summary>
    /// The restaurant's own numbers (spec 028 §3.7, US-246, ADR 0163): the two sittings (open 11:00 to 15:00 and 18:00 to 22:00, so the break is the hours between),
    /// the dishes, the part of a household's leisure that goes on eating out and the income below which a household eats at home, and how much dearer
    /// good quality's finer ingredients are.
    /// </summary>
    public sealed class MealsDef
    {
        public int BreakFrom { get; internal set; }
        public int BreakTo { get; internal set; }
        public IReadOnlyList<DishDef> Dishes { get; internal set; }
        public Fixed LeisureShare { get; internal set; }
        public long MinIncome { get; internal set; }

        /// <summary>Hours the doors are shut between the sittings.</summary>
        public int BreakHours { get { return BreakTo - BreakFrom; } }

        /// <summary>The ten diners' parts, added up.</summary>
        public int ShareTotal { get { int n = 0; foreach (DishDef d in Dishes) n += d.Share; return n; } }
    }

    /// <summary>A business type from <c>content/businesses.json</c> (spec 016 §3.1): the flour mill (Hamlet), the bakery and the dairy (Village).</summary>
    /// <summary>One size of a crewed business (spec 038 §3.3): its posts (the head included), its capacity (a mill's grams a day) and what it is built of.</summary>
    public sealed class CrewSize
    {
        public int Posts { get; internal set; }

        /// <summary>Hours to enlarge to it, or 0 for the business's own building time (the mall's second floor, spec 051 §3.1).</summary>
        public int Hours { get; internal set; }
        public long Capacity { get; internal set; }
        public long BuildingValue { get; internal set; }
        public long EquipmentValue { get; internal set; }
    }

    /// <summary>
    /// The hardware store's numbers (spec 038 §3.6, ADR 0276): what the district charges as a share of market, the most it hands out a day of each material
    /// (bricks, cement bags, timber in 0.1 m³, steel in grams), what the villages buy a day (year-0 coins), its price levels (the usual first), how much more price
    /// counts than at the other shops, and the trader's stars.
    /// </summary>
    public sealed class HardwareDef
    {
        public Fixed CostShare { get; internal set; }
        public long[] Daily { get; internal set; }
        public long VillageDaily { get; internal set; }
        public IReadOnlyList<Fixed> Presets { get; internal set; }
        public Fixed PriceWeight { get; internal set; }
        public Fixed TraderStars { get; internal set; }
    }

    /// <summary>
    /// The hotel (spec 043 §3.4, ADR 0284): the travellers who stop a real night, its rates, the nights a room sells a season, the share of rooms sold at the usual
    /// rate and three stars, how rate and stars shift it, the most it can be, and what a night uses. A crew size's capacity is its rooms.
    /// </summary>
    public sealed class HotelDef
    {
        public int TravellersPerNight { get; internal set; }
        public IReadOnlyList<long> Rates { get; internal set; }
        public int Usual { get; internal set; }
        public int NightsPerRoom { get; internal set; }
        public Fixed Occupancy { get; internal set; }
        public Fixed FullOccupancy { get; internal set; }
        public IReadOnlyList<Fixed> RateShift { get; internal set; }
        public Fixed StarShift { get; internal set; }
        public IReadOnlyList<Fixed> RateStars { get; internal set; }
        public long SuppliesPerNight { get; internal set; }
    }

    /// <summary>
    /// The mall (spec 051 §3.1 to §3.4, US-354): how families' money reaches it, how its tenants share it, and what they pay. Its units are its crew sizes' capacity.
    /// </summary>
    public sealed class MallDef
    {
        /// <summary>Units on the ground floor: a supermarket stands only there.</summary>
        public int GroundUnits { get; internal set; }

        /// <summary>The rent a season for the town's two acres by the highway, to its treasury.</summary>
        public long PlotRent { get; internal set; }
        public long GuardsPerUnit { get; internal set; }
        public int JobsPerUnit { get; internal set; }
        public int LeaseSeasons { get; internal set; }
        public int MoveInHours { get; internal set; }

        /// <summary>Names on the list at a close, and on the day it opens.</summary>
        public int Names { get; internal set; }
        public int OpeningNames { get; internal set; }

        /// <summary>The part of the clothing money no tailor stitches, and of the leisure money, that is spent here; and what a hotel guest spends a night.</summary>
        public Fixed ClothingShare { get; internal set; }
        public Fixed LeisureShare { get; internal set; }
        public long PerHotelNight { get; internal set; }
        public Fixed FestivalCrowd { get; internal set; }

        /// <summary>What the first, second, third and later shops of one trade weigh, and the weight the money is shared over at least.</summary>
        public IReadOnlyList<Fixed> Repeats { get; internal set; }
        public Fixed FullWeight { get; internal set; }

        /// <summary>The rent's share of sales, the smallest rent's share of that at the lease's start, and the share of sales a shop cannot carry for <see cref="TroubleSeasons"/>.</summary>
        public Fixed RentShare { get; internal set; }
        public Fixed MinimumShare { get; internal set; }
        public Fixed TroubleShare { get; internal set; }
        public int TroubleSeasons { get; internal set; }

        /// <summary>The part of the town's shops' customers its supermarket or food court takes while it is open.</summary>
        public Fixed RivalShare { get; internal set; }
        public IReadOnlyList<MallTradeDef> Trades { get; internal set; }

        public int IndexOf(string trade) { for (int i = 0; i < Trades.Count; i++) if (Trades[i].Id == trade) return i; return -1; }
    }

    /// <summary>The IT firm (spec 051 §3.5, US-355), coins at year-0 prices a season. Its desks are its crew sizes' capacity, a graduate's pay the crew's post wage.</summary>
    public sealed class ItFirmDef
    {
        /// <summary>The rent for the town's two acres, to its treasury.</summary>
        public long PlotRent { get; internal set; }

        /// <summary>What someone from another city is paid.</summary>
        public long OutsiderWage { get; internal set; }

        /// <summary>What clients pay for a desk of steady work and for one on projects.</summary>
        public long SteadyPay { get; internal set; }
        public long ProjectPay { get; internal set; }

        /// <summary>The chance a season that a client walks away, and in a recession.</summary>
        public Fixed LeaveChance { get; internal set; }
        public Fixed RecessionChance { get; internal set; }

        /// <summary>Computers and cooling, before the solar park.</summary>
        public long PowerPerDesk { get; internal set; }
    }

    /// <summary>One trade of the mall's tenants (spec 051 §3.2).</summary>
    public sealed class MallTradeDef
    {
        public string Id { get; internal set; }
        public int Units { get; internal set; }

        /// <summary>It stands only on the ground floor (the supermarket's trolleys).</summary>
        public bool GroundOnly { get; internal set; }

        /// <summary>Its part of the mall's money, or 0 for one that lives on food money and pays <see cref="FixedRent"/>.</summary>
        public Fixed Weight { get; internal set; }
        public long SmallestRent { get; internal set; }
        public long FixedRent { get; internal set; }
        public Fixed Crowd { get; internal set; }

        /// <summary>The kinds of the town's shops it takes customers from.</summary>
        public IReadOnlyList<ShopKind> Rivals { get; internal set; }
        public IReadOnlyList<string> Names { get; internal set; }
        public bool Anchor { get { return FixedRent > 0; } }
    }

    /// <summary>
    /// The private clinic (spec 043 §3.2, ADR 0282): the people of capacity it adds, its reach, its fees a visit (the usual one first in <see cref="Usual"/>),
    /// the share of visits that go private, how each fee shifts it and each star, and what a fee does to its stars.
    /// </summary>
    public sealed class ClinicBusinessDef
    {
        public int Capacity { get; internal set; }
        public int Reach { get; internal set; }
        public IReadOnlyList<long> Fees { get; internal set; }
        public int Usual { get; internal set; }
        public Fixed Share { get; internal set; }
        public IReadOnlyList<Fixed> FeeShift { get; internal set; }
        public Fixed StarShift { get; internal set; }
        public IReadOnlyList<Fixed> FeeStars { get; internal set; }
    }

    /// <summary>The dairy farm (spec 043 §3.5, ADR 0280): how many animals a shed holds. A crew size's capacity is its sheds.</summary>
    public sealed class DairyFarmDef
    {
        public int AnimalsPerShed { get; internal set; }
    }

    /// <summary>A crew (spec 038 §3.1): the wage of a post and the sizes, smallest first.</summary>
    public sealed class CrewDef
    {
        public long PostWage { get; internal set; }
        public IReadOnlyList<CrewSize> Sizes { get; internal set; }
    }

    /// <summary>One grain the rice and oil mill works (spec 038 §3.3): what a kilo gives, its power, the villagers' fee a kilo and what they bring a person a day.</summary>
    public sealed class MillLine
    {
        public int Input { get; internal set; }
        public IReadOnlyList<BusinessOutput> Outputs { get; internal set; }
        public Fixed PowerPerKg { get; internal set; }
        public Fixed Fee { get; internal set; }
        public Fixed AreaKgPerPersonPerDay { get; internal set; }
    }

    /// <summary>The rice and oil mill (spec 038 §3.3): its two grains, the wholesaler's share of the market price, the mandi's commission and the day's default split.</summary>
    public sealed class MillTradeDef
    {
        public IReadOnlyList<MillLine> Lines { get; internal set; }
        public Fixed WholesaleShare { get; internal set; }
        public Fixed Commission { get; internal set; }
        public int DefaultShare { get; internal set; }
    }

    /// <summary>One line of the food plant (spec 042 §3.1): the goods it takes (a fruit line takes four), what a kilo of input makes, its power, and the most the valley sends it a day.</summary>
    public sealed class PlantLine
    {
        public IReadOnlyList<int> Inputs { get; internal set; }
        public int Output { get; internal set; }

        /// <summary>Kilos of output a kilo of input makes (1/4 for chips).</summary>
        public Fixed Yield { get; internal set; }

        /// <summary>What the same kilo makes beside it (the textile mill's cottonseed, spec 050 §3.2): the good, or −1, and its kilos.</summary>
        public int By { get; internal set; } = -1;
        public Fixed ByYield { get; internal set; }
        public Fixed PowerPerKg { get; internal set; }

        /// <summary>The most it buys of the line's input in a day, grams (G14): the region's daily trade volume for it.</summary>
        public long ValleyGrams { get; internal set; }

        /// <summary>The line takes the neighbours' milk (the dairy's price and premium) rather than the market's.</summary>
        public bool Neighbours { get; internal set; }

        /// <summary>Your own input a day by default, grams.</summary>
        public long DefaultOwnGrams { get; internal set; }
    }

    /// <summary>The food plant (spec 042 §3.1): its four lines, the wholesaler's share of the market price and the mandi's commission.</summary>
    public sealed class PlantDef
    {
        public IReadOnlyList<PlantLine> Lines { get; internal set; }
        public Fixed WholesaleShare { get; internal set; }
        public Fixed Commission { get; internal set; }

        /// <summary>It pays to have what it makes carried as well as what it takes in (the textile mill, spec 050 §3.5).</summary>
        public bool HaulsOutput { get; internal set; }

        /// <summary>Its hired head answers a strike or a breakdown you left unanswered (spec 050 §3.5, G7).</summary>
        public bool HeadAnswers { get; internal set; }

        /// <summary>A City business: idle while the solar park is closed for want of its upkeep (spec 049 §3.4).</summary>
        public bool NeedsSolar { get; internal set; }

        /// <summary>Its own cleaning plant (spec 050 §3.6): its cost as a share of the building and machines, its upkeep a season as a share of that, and the part of the river's load it leaves. Zero cost: none to build.</summary>
        public Fixed CleaningShare { get; internal set; }
        public Fixed CleaningUpkeep { get; internal set; }
        public Fixed CleaningLeaves { get; internal set; }
        public bool Cleans { get { return CleaningShare > Fixed.Zero; } }
    }

    /// <summary>The construction firm (spec 038 §3.4): what a mason-day earns it from your builds, the town's builders and outside contracts (1/100 coin, before the price index).</summary>
    public sealed class FirmDef
    {
        public long RateOwn { get; internal set; }
        public long RateBuilders { get; internal set; }
        public long RateOutside { get; internal set; }

        /// <summary>How many times faster than a mason's hours a build the firm takes goes (3).</summary>
        public int Speed { get; internal set; }

        /// <summary>A usual season's builders' work as a percent of the pool (56: 135 of a small firm's 240 mason-days, spec 038 §3.4); the rest goes to outside contracts.</summary>
        public int UsualBuildersPercent { get; internal set; }
    }

    /// <summary>
    /// What moving goods costs a business that hires a lorry (spec 039 §3.4, US-161): coins a kg on a paved route (× the route's factor), the share your own truck charges, a
    /// brick's weight and what a mason-day's tools and gang cost to carry to a site.
    /// </summary>
    public sealed class HaulageDef
    {
        /// <summary>Coins a kg at year-0 prices on a paved route.</summary>
        public Fixed RatePerKg { get; internal set; }

        /// <summary>The share of the hired rate your own truck charges your businesses (0.8).</summary>
        public Fixed OwnShare { get; internal set; }

        /// <summary>A brick's weight in grams (3,000).</summary>
        public long BrickGrams { get; internal set; }

        /// <summary>The firm's carrying a mason-day, 1/100 coin before the price index (10 a day).</summary>
        public long PerMasonDay { get; internal set; }
    }

    /// <summary>
    /// Your truck company (spec 039 §3.5, US-161): a truck's load and the diesel and wear of a leg (1/100 coin before the price index), what outside hauls pay a leg, and the town's legs
    /// a day at each of the four rate presets.
    /// </summary>
    public sealed class TruckCompanyDef
    {
        /// <summary>Grams one leg carries (4,000 kg).</summary>
        public long LoadGrams { get; internal set; }

        /// <summary>Diesel and wear of a leg on a paved route, × the route's factor.</summary>
        public long LegCost { get; internal set; }

        /// <summary>What an outside haul pays a leg, whatever your rate.</summary>
        public long OutsideRate { get; internal set; }

        /// <summary>Your rate presets a town leg, and the legs the town offers a day at each (the dearer, the fewer).</summary>
        public IReadOnlyList<long> Rates { get; internal set; }
        public IReadOnlyList<int> TownLegs { get; internal set; }

        /// <summary>The preset a new company starts at (the usual 1,400).</summary>
        public int DefaultRate { get; internal set; }

        /// <summary>The hours a truck works: it starts at the business's open hour and stops at its close, a leg an hour.</summary>
        public int LegsPerTruckDay { get; internal set; }

        /// <summary>The most one load of the farm's mandi trip may weigh with your truck, in grams (4,000 kg).</summary>
        public long MandiLoadGrams { get; internal set; }
    }

    /// <summary>The bus company (spec 039 §3.6, US-307): seats and trips, what a trip burns, who rides and what a served road does.</summary>
    public sealed class BusCompanyDef
    {
        public int Seats { get; internal set; }
        public int TripsPerBus { get; internal set; }
        public int MinTripsPerRoad { get; internal set; }
        public long DieselPerTrip { get; internal set; }

        /// <summary>Highway travellers at the stand who would ride each day, at the usual fare.</summary>
        public int HighwayRiders { get; internal set; }

        /// <summary>The fare presets, and the share of riders who still come at each (1 at the usual fare).</summary>
        public IReadOnlyList<long> Fares { get; internal set; }
        public IReadOnlyList<Fixed> RiderShare { get; internal set; }
        public int DefaultFare { get; internal set; }

        /// <summary>A home this near a served road's acre rides, and reaches the school, clinic, square and shops as if 100 m away.</summary>
        public int ReachMetres { get; internal set; }

        /// <summary>A worker whose home is farther than this from an estate business rides there and back, and their family is this much happier.</summary>
        public int FarMetres { get; internal set; }
        public int CommuterHappiness { get; internal set; }

        /// <summary>What an acre near a served road gains in land value.</summary>
        public Fixed LandValue { get; internal set; }

        /// <summary>The road the old village lives along, and the road to the estate (ids in roads.json).</summary>
        public string OldVillageRoad { get; internal set; }
        public string EstateRoad { get; internal set; }
    }

    public sealed class BusinessTypeDef
    {
        public string Id { get; internal set; }
        public string NameKey { get; internal set; }

        /// <summary>The hardware store's numbers (spec 038 §3.6), or null.</summary>
        public HardwareDef Hardware { get; internal set; }

        public bool IsHardware { get { return Hardware != null; } }

        /// <summary>The dairy farm's numbers, or null.</summary>
        public DairyFarmDef DairyFarm { get; internal set; }

        public bool IsDairyFarm { get { return DairyFarm != null; } }

        /// <summary>The private clinic's numbers, or null. You cannot run it: a doctor does.</summary>
        public ClinicBusinessDef Clinic { get; internal set; }

        public bool IsClinic { get { return Clinic != null; } }

        /// <summary>The hotel's numbers, or null.</summary>
        public HotelDef Hotel { get; internal set; }

        public bool IsHotel { get { return Hotel != null; } }

        /// <summary>You can own only one of it: a crewed business grows by enlarging (spec 038 §2) and the hardware store is one (ADR 0276).</summary>
        public bool OneOnly { get { return Crew != null || IsHardware || IsClinic || IsExport; } }

        /// <summary>The mall's numbers (spec 051 §3.1 to §3.4), or null.</summary>
        public MallDef Mall { get; internal set; }

        public bool IsMall { get { return Mall != null; } }

        /// <summary>The IT firm's numbers (spec 051 §3.5), or null.</summary>
        public ItFirmDef It { get; internal set; }

        public bool IsIt { get { return It != null; } }

        /// <summary>The export house's number (spec 052 §3.1), or null.</summary>
        public ExportDef Export { get; internal set; }

        public bool IsExport { get { return Export != null; } }

        /// <summary>The town's own plot it stands on and rents (a place kind of the map: the mall's, the IT firm's), or null: your land or a pitch.</summary>
        public string Plot { get; internal set; }

        /// <summary>The construction firm's numbers (spec 038 §3.4), or null.</summary>
        public FirmDef Firm { get; internal set; }

        public bool IsFirm { get { return Firm != null; } }

        /// <summary>The era it unlocks in (an index into the eras).</summary>
        public int Era { get; internal set; }

        /// <summary>The land use it is founded on from the Township (spec 036 §3.2): a <c>Town.Zone</c> as an int.</summary>
        public int Use { get; internal set; }

        /// <summary>What an industrial plot must have (§3.4): <c>PlotNeed</c> bits.</summary>
        public int Needs { get; internal set; }
        public long BuildingValue { get; internal set; }
        public int BuildingLifeSeasons { get; internal set; }
        public long EquipmentValue { get; internal set; }
        public int EquipmentLifeSeasons { get; internal set; }
        public int BuildHours { get; internal set; }

        /// <summary>The acres it stands on: 1, or 2 side by side on one plot (the textile mill, spec 050 G8).</summary>
        public int Acres { get; internal set; } = 1;

        /// <summary>The worker's role ("miller"): strings <c>business.role.&lt;id&gt;</c>.</summary>
        public string Worker { get; internal set; }

        /// <summary>The skill the role reads (spec 015 §3.4): crafting (miller, baker) or farming (dairyman).</summary>
        public bool WorkerFarms { get; internal set; }

        /// <summary>A season's wage at year-0 prices (spec 016 §3.6).</summary>
        public long Wage { get; internal set; }

        /// <summary>Grams a real hour while open: a real working day × 0.95 (§3 time compression).</summary>
        public long GramsPerHour { get; internal set; }

        /// <summary>Its light an hour after 20:00 (1/100 coin, year 0; spec 049 §3.10); 0 for one that pays for its power by the kilo or never works in the dark.</summary>
        public long EveningLight { get; internal set; }

        /// <summary>Coins (year-0) a kg worked, and the share of the equipment's cost spent on repairs a season.</summary>
        public Fixed PowerPerKg { get; internal set; }
        public Fixed RepairsShare { get; internal set; }

        public int OpenHour { get; internal set; }
        public int CloseHour { get; internal set; }

        /// <summary>The service fee a kg at year-0 prices (the mill's grinding, §3.5b).</summary>
        public Fixed Fee { get; internal set; }

        /// <summary>The founder's own input a day by default, in grams.</summary>
        public long OwnPerDay { get; internal set; }

        /// <summary>The mill's input and its yields (spec 016 §3.5a); −1 and empty for a type that works by recipes.</summary>
        public int Input { get; internal set; } = -1;
        public IReadOnlyList<BusinessOutput> Outputs { get; internal set; } = new BusinessOutput[0];

        /// <summary>The recipes, in the order the worker makes them (§3.9c): a product's recipes in order of preference (buffalo milk first for paneer).</summary>
        public IReadOnlyList<RecipeDef> Recipes { get; internal set; } = new RecipeDef[0];

        /// <summary>The goods it makes by recipe, each once, in recipe order.</summary>
        public IReadOnlyList<int> Products { get; internal set; } = new int[0];

        /// <summary>What the village shops buy at the morning round (§3.9c), kg a person a day of life, by good.</summary>
        public IReadOnlyList<KeyValuePair<int, Fixed>> Shops { get; internal set; } = new KeyValuePair<int, Fixed>[0];

        /// <summary>Whether it keeps your animals' milk at the 6:00 milking, up to its milk a day (the dairy, §3.9b).</summary>
        public bool TakesMilk { get; internal set; }

        /// <summary>What the dairy pays neighbours above the co-op's price a litre for their milk, when it buys it (§3.9b; coins, year-0).</summary>
        public Fixed NeighbourMilkPremium { get; internal set; }

        public bool ByRecipe { get { return Recipes.Count > 0; } }

        /// <summary>The brick kiln's numbers (US-243), or null: it fires bricks, not grams of goods.</summary>
        public KilnDef Kiln { get; internal set; }

        public bool IsKiln { get { return Kiln != null; } }

        /// <summary>The truck company's numbers (spec 039 §3.5), or null.</summary>
        public TruckCompanyDef Truck { get; internal set; }

        public bool IsTruck { get { return Truck != null; } }

        /// <summary>The bus company's numbers (spec 039 §3.6), or null.</summary>
        public BusCompanyDef Bus { get; internal set; }
        public bool IsBus { get { return Bus != null; } }

        /// <summary>It runs on its crew with no head hired (spec 039 G10): the truck company.</summary>
        public bool Headless { get; internal set; }

        /// <summary>A business whose size sets its posts (spec 038 §3.1), or null.</summary>
        public CrewDef Crew { get; internal set; }

        /// <summary>The rice and oil mill's numbers (spec 038 §3.3), or null.</summary>
        public MillTradeDef MillTrade { get; internal set; }

        public bool IsMillTrade { get { return MillTrade != null; } }

        /// <summary>The food plant's numbers (spec 042 §3.1), or null.</summary>
        public PlantDef Plant { get; internal set; }

        public bool IsPlant { get { return Plant != null; } }

        /// <summary>The tuition centre's numbers (US-244), or null: it teaches pupils for a fee, not goods.</summary>
        public TuitionDef Tuition { get; internal set; }

        public bool IsTuition { get { return Tuition != null; } }

        /// <summary>The restaurant's numbers (US-246), or null: it cooks dishes to order, from your store and the market.</summary>
        public MealsDef Meals { get; internal set; }

        public bool IsMeals { get { return Meals != null; } }

        /// <summary>Hours a day its doors are open: the span less the restaurant's break between sittings.</summary>
        public int OpenSpan(int openHour, int closeHour) { return closeHour - openHour - (Meals != null ? Meals.BreakHours : 0); }

        /// <summary>What kind of shop it is (spec 017 §3.1), or None for the mill, bakery and dairy.</summary>
        public ShopKind Kind { get; internal set; }

        public bool IsShop { get { return Kind != ShopKind.None; } }

        /// <summary>The building on a rented pitch in the square when it differs (the vegetable stall's handcart and shade, §3.1); −1: the same.</summary>
        public long PitchBuildingValue { get; internal set; } = -1;
        public int PitchBuildingLifeSeasons { get; internal set; }

        /// <summary>A shop's most a real hour (§3.1): grams for the vegetable stall and the sweet shop, cups for the tea stall.</summary>
        public long CapacityPerHour { get; internal set; }

        /// <summary>The goods a stall may put out (§3.1): the vegetable stall's produce and products, the tea stall's snacks.</summary>
        public IReadOnlyList<int> Goods { get; internal set; } = new int[0];

        /// <summary>A cup of chai (§3.1): its milk (ml), its tea and sugar (coins, year-0) and the snack that goes with some cups (grams).</summary>
        public long CupMilkMl { get; internal set; }
        public Fixed CupSupplies { get; internal set; }
        public long SnackGrams { get; internal set; }

        /// <summary>
        /// Good quality's costs (spec 017 §3.5, ADR 0092): a good cup's milk (ml: full-cream); the extra share on a recipe's cost (pure
        /// ghee, fresh paneer); and whether nothing is kept overnight (leftovers cleared at 6:00 as spoilage).
        /// </summary>
        public long GoodCupMilkMl { get; internal set; }
        public Fixed GoodRecipeExtra { get; internal set; }
        public bool GoodFresh { get; internal set; }

        /// <summary>A cup's milk at <paramref name="quality"/> (1 standard, 2 good).</summary>
        public long CupMl(int quality) { return quality == 2 ? GoodCupMilkMl : CupMilkMl; }

        /// <summary>Whether a stall may put <paramref name="good"/> out.</summary>
        public bool Sells(int good)
        {
            foreach (int g in Goods) if (g == good) return true;
            return false;
        }

        /// <summary>Whether your shops and kitchens can take <paramref name="good"/> from it: what it makes by a recipe, or mills (the flour mill's atta, spec 028 §3.10).</summary>
        public bool Supplies(int good)
        {
            if (Makes(good)) return true;
            if (!IsShop && !ByRecipe) foreach (BusinessOutput o in Outputs) if (o.Good == good) return true;
            return false;
        }

        /// <summary>Whether it makes <paramref name="good"/> by a recipe.</summary>
        public bool Makes(int good)
        {
            if (IsMillTrade || IsPlant) foreach (BusinessOutput o in Outputs) if (o.Good == good) return true; // your kirana and kitchen take its Rice and oil
            foreach (int p in Products) if (p == good) return true;
            return false;
        }
    }

    /// <summary>Businesses (spec 016 §4): the types, the area a mill serves, funding and closing.</summary>
    public sealed class BusinessDefs
    {
        public IReadOnlyList<BusinessTypeDef> Types { get; internal set; }

        /// <summary>People outside your town whose grain comes to a mill (§3.5b), and the grain a person brings a day of life, kg.</summary>
        public int CatchmentPeople { get; internal set; }
        public Fixed GrainPerPersonPerRealDay { get; internal set; }

        /// <summary>The next village's chakki's fee a kg (year-0), and how far above it yours can be before the area goes there (§3.7).</summary>
        public Fixed NextVillageFee { get; internal set; }
        public Fixed FeeTolerance { get; internal set; }

        /// <summary>A mill buys wheat at the market only while its unsold atta and bran stay under this many days of what the trader takes (ADR 0140).</summary>
        public int MarketStockDays { get; internal set; }

        /// <summary>The goods a mill's unsold output is also offered to the village market (US-264, spec 016 §3.5c): atta.</summary>
        public System.Collections.Generic.List<string> VillageGoods { get; internal set; } = new System.Collections.Generic.List<string>();

        /// <summary>Manual supply's fixed amounts a day, grams, ascending (spec 030 §3.5, US-268; optional in content: 5, 10, 20, 50 kg).</summary>
        public System.Collections.Generic.List<long> SupplySteps { get; internal set; } = new System.Collections.Generic.List<long> { 5_000, 10_000, 20_000, 50_000 };

        /// <summary>Days of a stall's market buying the order for your vegetable stall ranks by (spec 030 §3.6; optional in content: 2).</summary>
        public int SupplyLookbackDays { get; internal set; } = 2;

        /// <summary>The haulage rates (spec 039 §3.4), or null in content without them.</summary>
        public HaulageDef Haulage { get; internal set; }

        public Fixed BusinessLtv { get; internal set; }
        public int TermSeasons { get; internal set; }
        public Fixed OverdraftLimit { get; internal set; }
        public Fixed OverdraftRate { get; internal set; }
        public Fixed ClosingSaleShare { get; internal set; }

        /// <summary>More workers in the shops and the restaurant (ADR 0387), or null in content without them.</summary>
        public HelpersDef Helpers { get; internal set; }

        /// <summary>The lender of business loans and overdrafts (§3.8), and the term of the loan you take on when a closed business still owes (§3.10).</summary>
        public string LenderId { get; internal set; }
        public int GuaranteeTermSeasons { get; internal set; }

        public int IndexOfType(string id)
        {
            for (int i = 0; i < Types.Count; i++) if (Types[i].Id == id) return i;
            return -1;
        }
    }
}
