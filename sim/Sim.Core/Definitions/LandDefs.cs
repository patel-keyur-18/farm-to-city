using System;
using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    public enum Terrain
    {
        Farm = 0,
        Yard = 1,

        /// <summary>The labour quarters beside the yard: hands' huts only (ADR 0040).</summary>
        Quarters = 2,

        /// <summary>A road acre: road and verges on half of it; the village's, never for sale (spec 010, ADR 0053).</summary>
        Road = 3,

        /// <summary>The village centre: houses, shops, the temple, the council hall, the school plot (spec 010).</summary>
        Village = 4,

        /// <summary>The grazing commons on the river bank (spec 010).</summary>
        Commons = 5,

        /// <summary>The rest of the river bank (spec 010).</summary>
        Bank = 6,

        /// <summary>The cattle acre (ADR 0064): inherited barren land beside the yard, never farmed; the cattle shed's place.</summary>
        Cattle = 7,

        /// <summary>The ring's hills (spec 025 §3.5): drawn from the Township, for sale and plantable with apples only from Sprint 24.</summary>
        Hill = 8,

        /// <summary>The river across the ring's north and the bend at its north-east corner: never land (spec 025 §3.4).</summary>
        River = 9,

        /// <summary>The ring's scrub and verge: natural land, never for sale.</summary>
        Scrub = 10,

        /// <summary>A gravel lane's acre (spec 025 §3.4): a track until the treasury builds its section, a road after.</summary>
        Lane = 11,

        /// <summary>The highway along the map's south edge (spec 025 §3.4); from the Town ring it runs through the map, with fields south of it (spec 036 §3.1).</summary>
        Highway = 12,

        /// <summary>The tree belt between the old village and the industrial estate (spec 036 §3.1): natural woodland, never for sale.</summary>
        Forest = 13,

        /// <summary>An acre of the industrial estate, street or plot (spec 036 §3.1, §3.5): walled, closed until the Town.</summary>
        Estate = 14,
    }

    /// <summary>A soil type from <c>content/land.json</c> (spec 002 §4).</summary>
    public sealed class SoilDef
    {
        public string Id { get; }
        public string NameKey { get; }
        public Fixed YieldFactor { get; }
        public Fixed GainFactor { get; }
        public Fixed LossFactor { get; }
        public Fixed PriceFactor { get; }
        public Fixed FallowCap { get; }

        public SoilDef(string id, string nameKey, Fixed yieldFactor, Fixed gainFactor, Fixed lossFactor, Fixed priceFactor, Fixed fallowCap)
        {
            Id = id;
            NameKey = nameKey;
            YieldFactor = yieldFactor;
            GainFactor = gainFactor;
            LossFactor = lossFactor;
            PriceFactor = priceFactor;
            FallowCap = fallowCap;
        }
    }

    /// <summary>A drainage class from <c>content/land.json</c> (spec 002 §4).</summary>
    public sealed class DrainageDef
    {
        public string Id { get; }
        public Fixed DrainAbove { get; }
        public Fixed DrainRatePerHour { get; }
        public Fixed PriceFactor { get; }

        public DrainageDef(string id, Fixed drainAbove, Fixed drainRatePerHour, Fixed priceFactor)
        {
            Id = id;
            DrainAbove = drainAbove;
            DrainRatePerHour = drainRatePerHour;
            PriceFactor = priceFactor;
        }
    }

    /// <summary>One point of a piecewise-linear curve.</summary>
    public readonly struct CurvePoint
    {
        public Fixed X { get; }
        public Fixed Y { get; }

        public CurvePoint(Fixed x, Fixed y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// Land parameters from <c>content/land.json</c> (spec 002 §4): <c>LandDef</c> plus <c>WellDef.moistureFloor</c>.
    /// </summary>
    public sealed class LandDef
    {
        /// <summary>Moisture points per hour, indexed like <see cref="WeatherSet.Types"/>.</summary>
        public IReadOnlyList<Fixed> MoistureByWeather { get; }
        public IReadOnlyList<CurvePoint> FertilityFactorCurve { get; }
        public Fixed FallowRecoveryPerSeason { get; }

        /// <summary>Money (1/100 coin).</summary>
        public long AcreBasePrice { get; }
        public Fixed FertilityPriceMin { get; }
        public Fixed FertilityPriceMax { get; }
        public Fixed QuickSaleFactor { get; }
        public int FieldEdgeSlotsPerAcre { get; }
        public Fixed MinShadeFactor { get; }
        public Fixed WellMoistureFloor { get; }

        /// <summary>The well acres (<c>WellDef.irrigatedTiles</c>, ADR 0032): the only tiles the well's floor applies to.</summary>
        public IReadOnlyList<int> WellTiles { get; }

        /// <summary>What the village pays for land a road takes, × its price (spec 010 §3.4; 2.0).</summary>
        public Fixed RoadTakeFactor { get; }

        /// <summary>
        /// Below this moisture, drying slows in proportion to the water left: × m ÷ this (spec 002 §3.2, ADR 0085: dry soil gives up
        /// its last water slowly). 0 turns it off (the content before ADR 0085, such as the frozen golden content).
        /// </summary>
        public Fixed DryingSlowsBelow { get; }

        public LandDef(IReadOnlyList<Fixed> moistureByWeather, IReadOnlyList<CurvePoint> fertilityFactorCurve,
            Fixed fallowRecoveryPerSeason, long acreBasePrice, Fixed fertilityPriceMin, Fixed fertilityPriceMax,
            Fixed quickSaleFactor, int fieldEdgeSlotsPerAcre, Fixed minShadeFactor,
            Fixed wellMoistureFloor, IReadOnlyList<int> wellTiles, Fixed roadTakeFactor, Fixed dryingSlowsBelow)
        {
            RoadTakeFactor = roadTakeFactor;
            DryingSlowsBelow = dryingSlowsBelow;
            WellTiles = new List<int>(wellTiles).AsReadOnly();
            MoistureByWeather = new List<Fixed>(moistureByWeather).AsReadOnly();
            FertilityFactorCurve = new List<CurvePoint>(fertilityFactorCurve).AsReadOnly();
            FallowRecoveryPerSeason = fallowRecoveryPerSeason;
            AcreBasePrice = acreBasePrice;
            FertilityPriceMin = fertilityPriceMin;
            FertilityPriceMax = fertilityPriceMax;
            QuickSaleFactor = quickSaleFactor;
            FieldEdgeSlotsPerAcre = fieldEdgeSlotsPerAcre;
            MinShadeFactor = minShadeFactor;
            WellMoistureFloor = wellMoistureFloor;
        }
    }

    /// <summary>A tile's starting values in <c>content/map.json</c>. Soil and drainage are indices into <see cref="GameDefs"/>.</summary>
    public sealed class TileDef
    {
        public Terrain Terrain { get; }
        public int Soil { get; }
        public int Drainage { get; }
        public Fixed Fertility { get; }
        public Fixed Moisture { get; }

        public TileDef(Terrain terrain, int soil, int drainage, Fixed fertility, Fixed moisture)
        {
            Terrain = terrain;
            Soil = soil;
            Drainage = drainage;
            Fertility = fertility;
            Moisture = moisture;
        }
    }

    public sealed class ParcelDef
    {
        public string Id { get; }
        public IReadOnlyList<int> Tiles { get; }
        public Fixed LocationFactor { get; }

        /// <summary>False for the village's land and neighbours not for sale yet: <c>BuyParcel</c> rejects it (spec 010 §3.1).</summary>
        public bool ForSale { get; }

        /// <summary>A neighbour's name key for the not-for-sale card, or null (spec 010 §3.7).</summary>
        public string OwnerKey { get; }

        /// <summary>
        /// Null, or what opens the parcel (spec 025 §3.4): <c>township</c> for the ring's land, <c>hills</c> for the hill parcels (Sprint 24).
        /// Until then it can't be bought, built on, zoned or used by a builder, and it isn't simulated.
        /// </summary>
        public string Opens { get; }

        /// <summary>A plot of the district's industrial estate (spec 036 §3.5): industrial, bought or leased from the district.</summary>
        public bool Estate { get; }

        public ParcelDef(string id, IReadOnlyList<int> tiles, Fixed locationFactor, bool forSale = true, string ownerKey = null, string opens = null, bool estate = false)
        {
            Estate = estate;
            Opens = opens;
            Id = id;
            Tiles = new List<int>(tiles).AsReadOnly();
            LocationFactor = locationFactor;
            ForSale = forSale;
            OwnerKey = ownerKey;
        }
    }

    /// <summary>One section of a gravel lane in the ring (spec 025 §3.4).</summary>
    public sealed class LaneDef
    {
        public string Id { get; }
        public IReadOnlyList<int> Tiles { get; }

        public LaneDef(string id, IReadOnlyList<int> tiles) { Id = id; Tiles = new List<int>(tiles).AsReadOnly(); }
    }

    /// <summary>A place in the village centre (spec 010 §3.3): content only, drawn and tappable, no sim state.</summary>
    public sealed class PlaceDef
    {
        public string Id { get; }
        public string Kind { get; }
        public int Tile { get; }

        public PlaceDef(string id, string kind, int tile)
        {
            Id = id;
            Kind = kind;
            Tile = tile;
        }
    }

    /// <summary>The hand-authored homestead map (spec 002 §3.1). Tile id = y × width + x.</summary>
    public sealed class MapDef
    {
        public int Width { get; }
        public int Height { get; }
        public IReadOnlyList<TileDef> Tiles { get; }

        /// <summary>
        /// Where a tile stands on the grid. Tile ids are stable: the 16 × 12 map's tiles keep ids 0–191 and the ring's tiles follow
        /// (spec 025 §3.4, ADR 0125), so a tile's id is no longer <c>y × width + x</c>: use <see cref="X"/>, <see cref="Y"/> and <see cref="TileAt"/>.
        /// </summary>
        private readonly int[] _x, _y, _at;

        /// <summary>The column of a tile.</summary>
        public int X(int tile) { return _x[tile]; }

        /// <summary>The row of a tile.</summary>
        public int Y(int tile) { return _y[tile]; }

        /// <summary>The tile at a place on the grid, or −1 off the map.</summary>
        public int TileAt(int x, int y) { return x < 0 || y < 0 || x >= Width || y >= Height ? -1 : _at[y * Width + x]; }

        /// <summary>The first <c>LegacyTiles</c> ids are the 16 × 12 map's, in its row order (0 when the map is a plain grid).</summary>
        public int LegacyTiles { get; }

        /// <summary>The 16 × 12 map's width: its tiles' row-major ids are the first <c>LegacyTiles</c> (0 for a plain grid).</summary>
        public int LegacyWidth { get; }

        /// <summary>
        /// The first <c>RingTwoFromId</c> ids are the 24 × 18 map's (the 16 × 12 map and the Township's ring); the Town ring's tiles follow
        /// (spec 036 §3.1, ADR 0229), 0 when the map has no Town ring.
        /// </summary>
        public int RingTwoFromId { get; }

        /// <summary>The 24 × 18 map's rectangle in this grid (the Township's ring, where the camera stays until the Town): left, top, right, bottom tile, all inclusive.</summary>
        public (int Left, int Top, int Right, int Bottom) RingOne { get; }

        /// <summary>A parcel's index in this list is its id in the state.</summary>
        public IReadOnlyList<ParcelDef> Parcels { get; }

        /// <summary>The village centre's places, in file order (spec 010 §3.3).</summary>
        public IReadOnlyList<PlaceDef> Places { get; }

        /// <summary>The ring's gravel lane sections (spec 025 §3.4): each a few <see cref="Terrain.Lane"/> acres the treasury builds as one work of the same id.</summary>
        public IReadOnlyList<LaneDef> Lanes { get; }

        public MapDef(int width, int height, IReadOnlyList<TileDef> tiles, IReadOnlyList<ParcelDef> parcels, IReadOnlyList<PlaceDef> places = null,
            int[] xs = null, int[] ys = null, int legacyTiles = 0, int legacyWidth = 0, IReadOnlyList<LaneDef> lanes = null, int ringTwoFromId = 0)
        {
            RingTwoFromId = ringTwoFromId;
            Lanes = new List<LaneDef>(lanes ?? new LaneDef[0]).AsReadOnly();
            Width = width;
            Height = height;
            LegacyTiles = legacyTiles;
            LegacyWidth = legacyWidth;
            _x = new int[tiles.Count];
            _y = new int[tiles.Count];
            _at = new int[width * height];
            for (int i = 0; i < _at.Length; i++) _at[i] = -1;
            for (int i = 0; i < tiles.Count; i++)
            {
                _x[i] = xs != null ? xs[i] : i % width;
                _y[i] = ys != null ? ys[i] : i / width;
                _at[_y[i] * width + _x[i]] = i;
            }
            int last = ringTwoFromId == 0 ? tiles.Count : ringTwoFromId, l = int.MaxValue, t = int.MaxValue, rt = int.MinValue, b = int.MinValue;
            for (int i = 0; i < last; i++) { l = System.Math.Min(l, _x[i]); rt = System.Math.Max(rt, _x[i]); t = System.Math.Min(t, _y[i]); b = System.Math.Max(b, _y[i]); }
            RingOne = (l, t, rt, b);
            Tiles = new List<TileDef>(tiles).AsReadOnly();
            Parcels = new List<ParcelDef>(parcels).AsReadOnly();
            Places = new List<PlaceDef>(places ?? new PlaceDef[0]).AsReadOnly();
        }

        public int IndexOfParcel(string id)
        {
            for (int i = 0; i < Parcels.Count; i++)
                if (Parcels[i].Id == id) return i;
            return -1;
        }
    }

    /// <summary>From <c>content/buildings.json</c> (spec 002 §4; later specs add fields).</summary>
    public sealed class BuildingDef
    {
        /// <summary>Every start needs the well: it keeps the inherited acres above the moisture floor (spec 002 §3.2).</summary>
        public const string WellId = "well";

        public string Id { get; }
        public string NameKey { get; }
        public int YardTreeSlots { get; }

        /// <summary>Opening book value, money (1/100 coin).</summary>
        public long Value { get; }
        public int UsefulLifeSeasons { get; }

        /// <summary>The store's capacity in kg (spec 004 §3.5; hut 2,000). The founder's store is the sum over their buildings.</summary>
        public long StoreCapacityKg { get; }

        /// <summary>How much of a rest day's fatigue recovery the home gives (spec 003 §3.11; hut 0.80).</summary>
        public Fixed RestRecovery { get; }

        /// <summary>Kitchen-garden beds by the home (spec 003 §3.13; hut 2).</summary>
        public int GardenBeds { get; }

        /// <summary>Hours to build (spec 006 §3.4; hand's hut 24, inherited buildings 0).</summary>
        public int BuildHours { get; }

        /// <summary>Resident hands it houses (hand's hut 1).</summary>
        public int HousesHands { get; }

        /// <summary>Animals the cattle shed holds (spec 012 §3.3; cattle shed 4).</summary>
        public int Animals { get; }

        /// <summary>Capacity in kg of the places that come with this building (spec 012 §3.3): the shed's feed room and straw stack, the home's compost pit.</summary>
        public long FeedRoomKg { get; }
        public long StrawStackKg { get; }
        public long CompostPitKg { get; }

        public BuildingDef(string id, string nameKey, int yardTreeSlots, long value, int usefulLifeSeasons, long storeCapacityKg,
            Fixed restRecovery, int gardenBeds, int buildHours = 0, int housesHands = 0, int animals = 0, long feedRoomKg = 0, long strawStackKg = 0,
            long compostPitKg = 0)
        {
            Animals = animals;
            FeedRoomKg = feedRoomKg;
            StrawStackKg = strawStackKg;
            CompostPitKg = compostPitKg;
            BuildHours = buildHours;
            HousesHands = housesHands;
            RestRecovery = restRecovery;
            GardenBeds = gardenBeds;
            StoreCapacityKg = storeCapacityKg;
            Id = id;
            NameKey = nameKey;
            YardTreeSlots = yardTreeSlots;
            Value = value;
            UsefulLifeSeasons = usefulLifeSeasons;
        }
    }

    /// <summary>A building placed at new game: an index into <see cref="GameDefs.Buildings"/> and a tile id.</summary>
    public readonly struct StartBuilding
    {
        public int Building { get; }
        public int Tile { get; }

        public StartBuilding(int building, int tile)
        {
            Building = building;
            Tile = tile;
        }
    }

    /// <summary>A good in the inherited store: an index into <see cref="MarketDefs.Goods"/> and a quantity in its units (grams, ml, each).</summary>
    public readonly struct StartStock
    {
        public int Good { get; }
        public long Quantity { get; }

        public StartStock(int good, long quantity)
        {
            Good = good;
            Quantity = quantity;
        }
    }

    /// <summary>The inherited start from <c>content/start.json</c> (spec 002 §4, spec 004 §4, spec 005 §4).</summary>
    public sealed class StartDef
    {
        /// <summary>Indices into <see cref="MapDef.Parcels"/>: the protected inheritance (ADR 0030).</summary>
        public IReadOnlyList<int> InheritedParcels { get; }
        public IReadOnlyList<StartBuilding> Buildings { get; }

        /// <summary>Money (1/100 coin).</summary>
        public long StartingCash { get; }

        /// <summary>The inherited store (ADR 0030), in good order of the file.</summary>
        public IReadOnlyList<StartStock> Store { get; }

        /// <summary>Saved-seed age per crop index in seasons of growth, or null for no age yet (ADR 0032).</summary>
        public IReadOnlyList<Fixed?> SavedSeedAge { get; }

        public StartDef(IReadOnlyList<int> inheritedParcels, IReadOnlyList<StartBuilding> buildings, long startingCash,
            IReadOnlyList<StartStock> store, IReadOnlyList<Fixed?> savedSeedAge)
        {
            SavedSeedAge = new List<Fixed?>(savedSeedAge).AsReadOnly();
            Store = new List<StartStock>(store).AsReadOnly();
            InheritedParcels = new List<int>(inheritedParcels).AsReadOnly();
            Buildings = new List<StartBuilding>(buildings).AsReadOnly();
            StartingCash = startingCash;
        }
    }

    /// <summary>From <c>content/finance.json</c> (spec 005 §4).</summary>
    /// <summary>The numbers behind the five wealth milestones (spec 019 §3.6): never a reward, so they never steer play.</summary>
    public sealed class MilestonesDef
    {
        /// <summary>First lakh saved: cash plus the deposit, less what you owe, reaches this.</summary>
        public long Savings { get; }

        /// <summary>Net worth reaches this many times the inheritance, in today's coins.</summary>
        public int NetWorthTimes { get; }

        /// <summary>Passive income covers your living: the ratio reaches this percent.</summary>
        public int PassivePercent { get; }

        public MilestonesDef(long savings, int netWorthTimes, int passivePercent)
        {
            Savings = savings;
            NetWorthTimes = netWorthTimes;
            PassivePercent = passivePercent;
        }
    }

    public sealed class LedgerDef
    {
        public int RetainSeasons { get; }

        /// <summary>The hub's debt-to-assets bands (spec 019 §3.2): under the first "comfortable", over the second "risky"; the accountant's debt note speaks at the second.</summary>
        public Fixed DebtComfortableUnder { get; }
        public Fixed DebtRiskyOver { get; }

        /// <summary>The co-op bank's savings rate a season, added to the deposit at each close, and the least you can put in (spec 019 §3.5).</summary>
        public Fixed SavingsInterest { get; }
        public long SavingsMinimum { get; }

        /// <summary>The most the savings sheet moves in one go, and the slider's step (Sprint 18 review, owner 2026-11-13). The sheet's limits; the sim refuses only below the minimum.</summary>
        public long SavingsMaxPerMove { get; }
        public long SavingsStep { get; }

        /// <summary>The wealth milestones' thresholds (spec 019 §3.6); null when the content has none (the frozen golden content), so no milestone is ever checked.</summary>
        public MilestonesDef Milestones { get; }

        public LedgerDef(int retainSeasons, Fixed debtComfortableUnder, Fixed debtRiskyOver, Fixed savingsInterest, long savingsMinimum, MilestonesDef milestones = null, long savingsMaxPerMove = 0, long savingsStep = 0)
        {
            SavingsMaxPerMove = savingsMaxPerMove > 0 ? savingsMaxPerMove : 1_00_000 * Finance.Money.Coin;
            SavingsStep = savingsStep > 0 ? savingsStep : 1_000 * Finance.Money.Coin;
            Milestones = milestones;
            RetainSeasons = retainSeasons;
            DebtComfortableUnder = debtComfortableUnder;
            DebtRiskyOver = debtRiskyOver;
            SavingsInterest = savingsInterest;
            SavingsMinimum = savingsMinimum;
        }
    }

    /// <summary>
    /// The game content beyond the clock and weather: land, map, buildings, the start and the ledger. A
    /// simulation without it runs time and weather only (the spec 001 tests and golden replay).
    /// </summary>
    public sealed class GameDefs
    {
        public IReadOnlyList<SoilDef> Soils { get; }
        public IReadOnlyList<DrainageDef> Drainages { get; }
        public LandDef Land { get; }
        public MapDef Map { get; }
        public IReadOnlyList<BuildingDef> Buildings { get; }
        public StartDef Start { get; }
        public LedgerDef Ledger { get; }

        /// <summary>Goods, the region and the economy (spec 004).</summary>
        public MarketDefs Market { get; }

        /// <summary>Crops, the garden, trees and the founder (spec 003).</summary>
        public FarmDefs Farm { get; }

        /// <summary>Lenders and the credit score rules, or null when the content has none (a game without credit, ADR 0038).</summary>
        public CreditDefs Credit { get; }

        /// <summary>Day labourers, hands and orders (spec 006), or null when the buildings have no hand's hut.</summary>
        public PeopleDefs People { get; }

        /// <summary>The first session, the letter's chapters and the eras (spec 009), or null without people.</summary>
        public OnboardingDefs Onboarding { get; }

        /// <summary>Buffalo, cows and the shed (spec 012), or null when the buildings have no cattle shed.</summary>
        public LivestockDefs Livestock { get; }

        /// <summary>Citizens, households and the family house (spec 014), or null when the buildings have no family house.</summary>
        public PopulationDefs Population { get; }

        /// <summary>Businesses (spec 016), with population content (a business's worker is a citizen); null without.</summary>
        public BusinessDefs Businesses { get; internal set; }

        /// <summary>The godown in the mandi town, renting and letting (spec 013 §3.4, ADR 0087); null when the buildings have no godown.</summary>
        public GodownDef Godown { get; internal set; }

        /// <summary>The founder's home ladder (spec 034 §3.3), or null in content without it.</summary>
        public HomeDefs Home { get; internal set; }

        /// <summary>Spec 013 §3.1: the pump, the borewell, the canal and drip; null in content without a pump.</summary>
        public IrrigationDef Irrigation { get; internal set; }

        /// <summary>The equipment ladder (spec 013 §3.2), or null in content without it.</summary>
        public EquipmentDefs Equipment { get; internal set; }

        /// <summary>Whole-acre orchards (spec 013 §3.3), or null in content without them.</summary>
        public OrchardDefs Orchard { get; internal set; }

        /// <summary>Shops and customer choice (spec 017), with businesses that include a shop type; else null.</summary>
        public ShopDefs Shops { get; internal set; }

        /// <summary>The first school, literacy and adult classes (spec 018 §3.1), with population content and a school plot; else null.</summary>
        public SchoolDef School { get; internal set; }

        /// <summary>The Concept Codex (spec 018 §3.3), with the school's content; else null.</summary>
        public CodexDefs Codex { get; internal set; }

        /// <summary>The town's Chronicle (spec 029, schema 24), with the school's content; else null.</summary>
        public ChronicleDefs Chronicle { get; internal set; }

        /// <summary>The citizen arcs' numbers (spec 029 §3.6), with the Chronicle; else null.</summary>
        public StoriesDefs Stories { get; internal set; }

        /// <summary>The three advisors and their notes (spec 018 §3.4), with the school's content; else null.</summary>
        public AdvisorDefs Advisors { get; internal set; }

        /// <summary>The town treasury (spec 021, ADR 0108), with <c>treasury.json</c> beside the school and the eras; else null.</summary>
        public TreasuryDef Treasury { get; internal set; }

        /// <summary>The Town's polls and council moods (spec 041), or null without <c>elections.json</c>.</summary>
        public ElectionDef Elections { get; internal set; }

        /// <summary>The Township's road, with <c>township.json</c> beside the treasury (spec 023 §4); else null.</summary>
        public TownshipDef Township { get; internal set; }

        /// <summary>Land uses, the town plan and the estate (spec 036), or null.</summary>
        public TownDefs Town { get; internal set; }

        /// <summary>Scholarships (spec 043 §3.7, <c>scholarships.json</c>), with the town's uses, or null.</summary>
        public ScholarshipDef Scholarships { get; internal set; }

        /// <summary>Trade with other cities (spec 052, <c>trade.json</c>), with the export house, or null.</summary>
        public TradeDefs Trade { get; internal set; }

        /// <summary>The share market (spec 053, <c>shares.json</c>), with the town's content, or null.</summary>
        public ShareDefs Shares { get; internal set; }

        /// <summary>The City's titles (spec 053 §3.4, <c>titles.json</c>), with the town's content, or null.</summary>
        public TitleDefs Titles { get; internal set; }

        /// <summary>Events (spec 027, <c>events.json</c>), from the Township's content, or null.</summary>
        public EventsDef Events { get; internal set; }

        /// <summary>Insurance (spec 027 §3.5–§3.6, <c>insurance.json</c>), with the events, or null.</summary>
        public InsuranceDef Insurance { get; internal set; }

        /// <summary>Forward contracts (spec 027 §3.7, <c>contracts.json</c>), with the events, or null.</summary>
        public ContractsDef Contracts { get; internal set; }

        /// <summary>Invoices between businesses (spec 028 §3.1, <c>invoices.json</c>), with the events and the shops, or null.</summary>
        public InvoicesDef Invoices { get; internal set; }

        /// <summary>Managers (spec 028 §3.2, <c>managers.json</c>), with the hiring board and the shops, or null.</summary>
        public ManagersDef Managers { get; internal set; }

        /// <summary>Valuing, selling and branching a business (spec 028 §3.3, <c>exit.json</c>), with the managers, or null.</summary>
        public ExitDef Exit { get; internal set; }

        /// <summary>The town's six named roads (spec 039, <c>roads.json</c>), from the Township, or null.</summary>
        public RoadsDef Roads { get; internal set; }

        /// <summary>Benefits and the night shift (spec 028 §3.8, <c>content/benefits.json</c>), from the Township's content, or null.</summary>
        public BenefitsDef Benefits { get; internal set; }

        /// <summary>Supervisors, accidents, conflicts and associations (spec 028 §3.9, <c>content/workplace.json</c>), with the benefits, or null.</summary>
        public WorkplaceDef Workplace { get; internal set; }

        /// <summary>The founder's and the town's names (spec 034 §4), with the people; null without them.</summary>
        public NamingDefs Naming { get; internal set; }

        /// <summary>The founder's family (spec 035 §4), with the citizens; null without them.</summary>
        public FamilyDefs Family { get; internal set; }

        public GameDefs(IReadOnlyList<SoilDef> soils, IReadOnlyList<DrainageDef> drainages, LandDef land, MapDef map,
            IReadOnlyList<BuildingDef> buildings, StartDef start, LedgerDef ledger, MarketDefs market, FarmDefs farm, CreditDefs credit = null,
            PeopleDefs people = null, OnboardingDefs onboarding = null, LivestockDefs livestock = null, PopulationDefs population = null)
        {
            Population = population;
            Livestock = livestock;
            Onboarding = onboarding;
            People = people;
            Credit = credit;
            Farm = farm ?? throw new ArgumentNullException(nameof(farm));
            Market = market ?? throw new ArgumentNullException(nameof(market));
            Soils = new List<SoilDef>(soils).AsReadOnly();
            Drainages = new List<DrainageDef>(drainages).AsReadOnly();
            Land = land ?? throw new ArgumentNullException(nameof(land));
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Buildings = new List<BuildingDef>(buildings).AsReadOnly();
            Start = start ?? throw new ArgumentNullException(nameof(start));
            Ledger = ledger ?? throw new ArgumentNullException(nameof(ledger));
        }
    }
}
