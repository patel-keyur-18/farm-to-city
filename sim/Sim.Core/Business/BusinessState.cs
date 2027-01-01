using System.Collections.Generic;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>A mill's day as it settled at 18:00 (spec 038 §3.3): grams in, and the coins.</summary>
    public sealed class MillDay
    {
        /// <summary>The villagers' grain (they take it home), all and the paddy of it; your grain and the valley's; and of those two, paddy and mustard.</summary>
        public long AreaGrams, AreaPaddyGrams, OwnGrams, BoughtGrams, PaddyGrams, MustardGrams;

        /// <summary>What the wholesaler paid, what the grain cost and the power (1/100 coin).</summary>
        public long Sales, Grain, Power;

        internal MillDay Clone() { return (MillDay)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            foreach (long v in new[] { AreaGrams, AreaPaddyGrams, OwnGrams, BoughtGrams, PaddyGrams, MustardGrams, Sales, Grain, Power }) h.WriteLong(v);
        }

        internal static MillDay ReadFrom(SaveReader r)
        {
            return new MillDay
            {
                AreaGrams = r.ReadLong(), AreaPaddyGrams = r.ReadLong(), OwnGrams = r.ReadLong(), BoughtGrams = r.ReadLong(), PaddyGrams = r.ReadLong(), MustardGrams = r.ReadLong(),
                Sales = r.ReadLong(), Grain = r.ReadLong(), Power = r.ReadLong(),
            };
        }
    }

    /// <summary>
    /// A crewed business (spec 038 §3.1): its size (and the one being built), the townspeople in its crew (the posts left are neighbours'), the
    /// season the crew is paid for, and the mill's day and settings.
    /// </summary>
    public sealed class CrewState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 31;

        public int Size { get; internal set; }

        /// <summary>The size being built, or −1.</summary>
        public int NextSize { get; internal set; } = -1;
        public List<long> Members { get; internal set; } = new List<long>();
        public long PaidPeriod { get; internal set; } = -1;

        /// <summary>The mill's split (% on paddy), the one today runs on (a change takes tomorrow), and whether it buys only while it pays.</summary>
        public int Share { get; internal set; }
        public int ShareToday { get; internal set; }
        public bool BuyOnlyIfPays { get; internal set; } = true;

        /// <summary>Your mustard a day, in grams (your paddy a day is <see cref="Business.OwnPerDay"/>).</summary>
        public long OwnSecondPerDay { get; internal set; }

        /// <summary>Today so far: the capacity left for your grain and the valley's, the villagers' grain by line, and their power still to pay.</summary>
        public long CapToday { get; internal set; }
        public long AreaPaddyToday { get; internal set; }
        public long AreaSecondToday { get; internal set; }
        public long PowerDue { get; internal set; }

        /// <summary>The last day that settled.</summary>
        public MillDay Last { get; internal set; } = new MillDay();

        internal CrewState Clone()
        {
            var c = (CrewState)MemberwiseClone();
            c.Members = new List<long>(Members);
            c.Last = Last.Clone();
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Size);
            h.WriteInt(NextSize);
            h.WriteInt(Members.Count);
            foreach (long id in Members) h.WriteLong(id);
            h.WriteLong(PaidPeriod);
            h.WriteInt(Share);
            h.WriteInt(ShareToday);
            h.WriteBool(BuyOnlyIfPays);
            foreach (long v in new[] { OwnSecondPerDay, CapToday, AreaPaddyToday, AreaSecondToday, PowerDue }) h.WriteLong(v);
            Last.WriteTo(h);
        }

        internal static CrewState ReadFrom(SaveReader r)
        {
            var c = new CrewState { Size = r.ReadInt(), NextSize = r.ReadInt() };
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) c.Members.Add(r.ReadLong());
            c.PaidPeriod = r.ReadLong();
            c.Share = r.ReadInt();
            c.ShareToday = r.ReadInt();
            c.BuyOnlyIfPays = r.ReadBool();
            c.OwnSecondPerDay = r.ReadLong(); c.CapToday = r.ReadLong(); c.AreaPaddyToday = r.ReadLong(); c.AreaSecondToday = r.ReadLong(); c.PowerDue = r.ReadLong();
            c.Last = MillDay.ReadFrom(r);
            return c;
        }
    }

    /// <summary>Where a business is in its life (spec 016 §3.3, §3.10).</summary>
    public enum BusinessStatus
    {
        Building = 0,
        Open = 1,
        Closed = 2,
    }

    /// <summary>Who works at a business (spec 016 §3.6): a citizen of your town, a daily worker from a neighbouring village, or you.</summary>
    public enum WorkerKind
    {
        None = 0,
        Citizen = 1,
        Neighbour = 2,
        Founder = 3,

        /// <summary>No head: the business runs on its crew (the truck company, spec 039 G10).</summary>
        Crew = 4,
    }

    /// <summary>What the founder planned when founding (spec 016 §3.3): a season's projected figures, line by line, compared after 4 seasons.</summary>
    public sealed class BusinessPlan
    {
        public long Revenue { get; internal set; }
        public long Costs { get; internal set; }
        public long Profit { get; internal set; }
        public long CashNeeded { get; internal set; }
        public long MadeAt { get; internal set; }

        /// <summary>The lines behind the totals (plan vs actual, US-116): grams ground for the area and of your own input, and each amount.</summary>
        public long AreaGrams { get; internal set; }
        public long OwnGrams { get; internal set; }
        public long Fees { get; internal set; }
        public long Sales { get; internal set; }
        public long Input { get; internal set; }
        public long Power { get; internal set; }
        public long Repairs { get; internal set; }
        public long Depreciation { get; internal set; }
        public long Wage { get; internal set; }

        /// <summary>The business loan's interest a season, when it borrowed (§3.8).</summary>
        public long Interest { get; internal set; }

        internal BusinessPlan Clone() { return (BusinessPlan)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            foreach (long v in new[] { Revenue, Costs, Profit, CashNeeded, MadeAt, AreaGrams, OwnGrams, Fees, Sales, Input, Power, Repairs, Depreciation, Wage, Interest }) h.WriteLong(v);
        }

        internal static BusinessPlan ReadFrom(SaveReader r)
        {
            return new BusinessPlan
            {
                Revenue = r.ReadLong(), Costs = r.ReadLong(), Profit = r.ReadLong(), CashNeeded = r.ReadLong(), MadeAt = r.ReadLong(), AreaGrams = r.ReadLong(), OwnGrams = r.ReadLong(),
                Fees = r.ReadLong(), Sales = r.ReadLong(), Input = r.ReadLong(), Power = r.ReadLong(), Repairs = r.ReadLong(), Depreciation = r.ReadLong(), Wage = r.ReadLong(), Interest = r.ReadLong(),
            };
        }
    }

    /// <summary>
    /// A business's closed season (spec 016 §3.2): every account's balance before the close (the P&amp;L and the balance sheet), the cash
    /// flow, and what it ground. Immutable.
    /// </summary>
    public sealed class BusinessReport
    {
        public long Period { get; internal set; }
        public IReadOnlyList<KeyValuePair<Account, long>> Balances { get; internal set; }
        public long Opening { get; internal set; }
        public long Inflows { get; internal set; }
        public long Outflows { get; internal set; }
        public long Closing { get { return Opening + Inflows - Outflows; } }
        public long AreaGrams { get; internal set; }
        public long OwnGrams { get; internal set; }

        public long Balance(Account a)
        {
            foreach (KeyValuePair<Account, long> kv in Balances)
                if (kv.Key == a) return kv.Value;
            return 0;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Period);
            h.WriteInt(Balances.Count);
            foreach (KeyValuePair<Account, long> kv in Balances)
            {
                h.WriteInt((int)kv.Key);
                h.WriteLong(kv.Value);
            }
            foreach (long v in new[] { Opening, Inflows, Outflows, AreaGrams, OwnGrams }) h.WriteLong(v);
        }

        internal static BusinessReport ReadFrom(SaveReader r)
        {
            long period = r.ReadLong();
            var balances = new List<KeyValuePair<Account, long>>();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++)
            {
                var a = (Account)r.ReadInt();
                balances.Add(new KeyValuePair<Account, long>(a, r.ReadLong()));
            }
            return new BusinessReport
            {
                Period = period, Balances = balances.AsReadOnly(), Opening = r.ReadLong(), Inflows = r.ReadLong(), Outflows = r.ReadLong(), AreaGrams = r.ReadLong(), OwnGrams = r.ReadLong(),
            };
        }
    }

    /// <summary>A business the founder owns (spec 016 §4): its acre, settings, worker, own books and stock.</summary>
    public sealed class Business
    {
        public long Id { get; internal set; }

        /// <summary>Index into <see cref="Definitions.BusinessDefs.Types"/>.</summary>
        public int Type { get; internal set; }
        public int TileId { get; internal set; }

        /// <summary>The second acre of a business that covers two (spec 050 G8; save schema 45, hashed once used), or −1.</summary>
        public int SecondTile { get; internal set; } = -1;
        public BusinessStatus Status { get; internal set; }
        public long FoundedAt { get; internal set; }
        public long ReadyAt { get; internal set; }

        /// <summary>Its place on an acre two small shops share: 0 or 1 (ADR 0387; save schema 49, hashed once used).</summary>
        public int Spot { get; internal set; }

        /// <summary>Those who work beside its first worker (ADR 0387; save schema 49, hashed once used), or null.</summary>
        public HelpersState Helpers { get; internal set; }

        /// <summary>The light of its evening hours since the last close, not yet paid (spec 049 §3.10).</summary>
        public long LightDue { get; internal set; }

        public int OpenHour { get; internal set; }
        public int CloseHour { get; internal set; }

        /// <summary>The service fee a kg at year-0 prices (§3.5b).</summary>
        public Fixed Fee { get; internal set; }

        /// <summary>The founder's own input taken a day, grams, and whether it may buy more at the market (§3.5c).</summary>
        public long OwnPerDay { get; internal set; }
        public bool BuyFromMarket { get; internal set; }

        public WorkerKind Worker { get; internal set; }

        /// <summary>The citizen working here when <see cref="Worker"/> is Citizen, else 0.</summary>
        public long WorkerCitizen { get; internal set; }

        /// <summary>The business's own books (spec 016 §3.2).</summary>
        public Ledger Ledger { get; internal set; }

        /// <summary>Stock by good (grams) and its cost (1/100 coin), indexed like the goods.</summary>
        public long[] Stock { get; internal set; }
        public long[] StockCost { get; internal set; }

        /// <summary>Today's day index (t ÷ day) and what came today: the founder's input, the area's grain ground (grams).</summary>
        public long Day { get; internal set; }
        public long OwnToday { get; internal set; }
        public long AreaToday { get; internal set; }

        /// <summary>The atta a mill sold at the village market today, grams (US-264; schema 22): the sheet says what went where.</summary>
        public long VillageToday { get; internal set; }

        /// <summary>The bank's business loan's id, or 0 (spec 016 §3.8, US-117).</summary>
        public long LoanId { get; internal set; }

        public BusinessPlan Plan { get; internal set; } = new BusinessPlan();

        /// <summary>Cash at the start of this season, and this season's grams ground for the area and of your own (the books, US-116).</summary>
        public long SeasonOpeningCash { get; internal set; }
        public long AreaSeason { get; internal set; }
        public long OwnSeason { get; internal set; }

        /// <summary>The last closed seasons' reports, oldest first, at most <see cref="BusinessBooks.KeptReports"/>.</summary>
        public List<BusinessReport> Reports { get; internal set; } = new List<BusinessReport>();

        /// <summary>
        /// The day's mix (spec 016 §3.9c; save schema 11): grams a day to make of each product, and what was made since the last
        /// morning round, indexed like the goods. All zero for the mill.
        /// </summary>
        public long[] Mix { get; internal set; }
        public long[] MadeToday { get; internal set; }

        // A shop's own (spec 017; save schema 14). Zero, the reference price and the starting stars for the mill, bakery and dairy.

        /// <summary>The square's pitch it stands on (0-based), or −1 on its own acre (§3.4).</summary>
        public int Pitch { get; internal set; } = -1;

        /// <summary>Its price as a share of the reference (§3.1): 1 is the reference, 0.9 ten percent below.</summary>
        public Fixed PriceFactor { get; internal set; } = Fixed.One;

        /// <summary>1 standard, 2 good (§3.5; US-121 lets you choose).</summary>
        public int Quality { get; internal set; } = 1;
        public Fixed Stars { get; internal set; } = Fixed.FromRatio(5, 2);

        /// <summary>What a stall puts out a day, grams by good (§5 <c>SetStallGoods</c>): taken at 6:00 up to that much.</summary>
        public long[] PutOut { get; internal set; }

        /// <summary>Last hour's customers and what it could serve (cups or grams), for the queue this hour (§3.3).</summary>
        public long LastArrivals { get; internal set; }
        public long LastCapacity { get; internal set; }

        /// <summary>Today's customers who chose it and those it served (cups or grams), and this season's.</summary>
        public long CustomersToday { get; internal set; }
        public long ServedToday { get; internal set; }
        public long SeasonCustomers { get; internal set; }
        public long SeasonServed { get; internal set; }

        /// <summary>
        /// This season's served at its price, in reference units (Σ price factor × served, schema 15): above <see cref="SeasonServed"/>
        /// it sold the season above the reference, which draws a newcomer (spec 017 §3.7, ADR 0095 §1).
        /// </summary>
        public long SeasonAtPrice { get; internal set; }

        /// <summary>Seasons its own P&amp;L closed with a net profit above 0 (schema 15): the Village's gate counts them (spec 018 §3.6).</summary>
        public int ProfitableSeasons { get; internal set; }

        /// <summary>The day (t ÷ day) a stall last took its goods: at 6:00, or the hour it first opens or is first staffed (ADR 0091 §4).</summary>
        public long StockedDay { get; internal set; } = -1;

        /// <summary>Whether it opened at any hour today, and its shut days in a row (§3.5, ADR 0092: the first is forgiven).</summary>
        public bool OpenToday { get; internal set; }
        public int ShutDays { get; internal set; }

        // The brick kiln's own (US-243; save schema 21): the bricks in its yard and what they cost to fire, and today's and this season's counts.

        /// <summary>Bricks in the yard and what they cost (1/100 coin).</summary>
        public long Yard { get; internal set; }
        public long YardCost { get; internal set; }

        /// <summary>Today's bricks fired, sent to your builds and sold to the trader, and this season's fired.</summary>
        public long KilnMade { get; internal set; }
        public long KilnToBuilds { get; internal set; }
        public long KilnSold { get; internal set; }
        public long KilnSeason { get; internal set; }

        // Selling and branching (spec 028 §3.3; save schema 23). Zero until listed.

        /// <summary>When it was listed for sale, and when a buyer completes (0: not listed); the buyer's kind and the share of its worth he pays; whether it is a rushed sale.</summary>
        public long ListedAt { get; internal set; }
        public long CompletesAt { get; internal set; }
        public int ListBuyer { get; internal set; }
        public Fixed ListShare { get; internal set; }
        public bool Rushed { get; internal set; }

        /// <summary>The id of the first business of its kind this one is a branch of, or 0.</summary>
        public long BranchOf { get; internal set; }

        public bool Listed { get { return CompletesAt != 0 && Status != BusinessStatus.Closed; } }

        /// <summary>Outside owners (spec 028 §3.4): an investor and a partner at most; and the period a rival last offered to buy it (0: never).</summary>
        public List<Stake> Stakes { get; internal set; } = new List<Stake>();
        public long BoughtOutOfferedAt { get; internal set; }

        /// <summary>Benefits it gives all its workers (spec 028 §3.8; the bits are <see cref="People.Benefit"/>), the season +1 its festival bonus was last paid in, and the last days its day shift could not keep up with the day's plan (bit 0 the latest), with the day +1 last recorded.</summary>
        public int Benefits { get; internal set; }
        public long FestivalPaid { get; internal set; }
        public int ShortDays { get; internal set; }
        public long ShortDay { get; internal set; }

        /// <summary>A tuition centre's pupils this season (US-244, ADR 0161, schema 23): your children by citizen id, the old village's as a head-count, and the fees it took this season.</summary>
        public List<long> Pupils { get; internal set; } = new List<long>();
        public int CohortPupils { get; internal set; }
        public long TuitionFees { get; internal set; }

        /// <summary>A restaurant's dishes switched off (US-246, schema 23): bit k is the k-th dish; a dish off hands its diners to the other.</summary>
        public int DishesOff { get; internal set; }

        // A shop's marketing and khata (spec 028 §3.10; save schema 24). Zero until used.

        /// <summary>The marketing budget a season, year-0 coins (one of the content's budgets), and the score it adds now (rises to its budget's at the close, fades a fifth each close once stopped).</summary>
        public long Marketing { get; internal set; }
        public Fixed MarketLift { get; internal set; }

        /// <summary>Whether it sells on khata, and what a household may owe it (year-0 coins).</summary>
        public bool Khata { get; internal set; }
        public long KhataLimit { get; internal set; }

        /// <summary>The households that owe it, in household order (a household with nothing owed and nothing cut off is not kept).</summary>
        public List<KhataAccount> Credit { get; internal set; } = new List<KhataAccount>();

        /// <summary>This season's sales on credit, and the last close's honest value: credit sold, the sales khata brought, the bad debt written off, the marketing paid and the customers it drew.</summary>
        public long CreditSeason { get; internal set; }
        public long LastCredit { get; internal set; }
        public long LastGain { get; internal set; }
        public long LastLost { get; internal set; }
        public long LastSpend { get; internal set; }
        public long LastDrew { get; internal set; }

        /// <summary>The marketing already paid for this season (its budget at today's prices): a rise in the budget pays only the difference.</summary>
        public long SpendSeason { get; internal set; }

        // Worked out each hour from the households' homes (derived, never saved or hashed): the score khata adds to the town's households and the share of the town's people it covers.
        internal Fixed KhataLiftNow;
        internal Fixed KhataCover;

        internal bool GrowthUsed { get { return Marketing != 0 || MarketLift != Fixed.Zero || Khata || Credit.Count > 0 || CreditSeason != 0 || LastCredit != 0 || LastGain != 0 || LastLost != 0 || LastSpend != 0 || LastDrew != 0 || SpendSeason != 0; } }

        private bool ExitUsed { get { return ListedAt != 0 || CompletesAt != 0 || BranchOf != 0 || Stakes.Count > 0 || BoughtOutOfferedAt != 0 || Benefits != 0 || FestivalPaid != 0 || ShortDays != 0 || ShortDay != 0; } }

        // Supply (spec 030 §3.4, §3.5; save schema 25). The per-good arrays are made when first used (SupplyRules.Ensure).
        /// <summary>Manual: a cap on what it takes from you a day, for each good it can (false: Automatic, today's rule).</summary>
        public bool SupplyManual { get; internal set; }

        /// <summary>Hashed only once Manual or a cap has ever been set, so every town that never uses it keeps its hash.</summary>
        public bool SupplyUsed { get; internal set; }

        /// <summary>The supply day the counters belong to (from 6:00 to 6:00), see <see cref="SupplyRules.DayIndex"/>.</summary>
        public long SupplyDay { get; internal set; }

        /// <summary>Grams a good came from you (your store, your herd, your other businesses) and was bought, this supply day.</summary>
        public long[] FromYouToday { get; internal set; }
        public long[] BoughtToday { get; internal set; }

        /// <summary>Manual's cap a day for each good: grams (above 0 wins) or a share of its day's amount (0, 25, 50 or 100 percent).</summary>
        public long[] CapGrams { get; internal set; }
        public int[] CapShare { get; internal set; }

        /// <summary>Grams bought at the market on each of the days before this one, newest first, up to <c>supplyLookbackDays</c> (US-269 ranks by it).</summary>
        public List<long[]> BoughtDays { get; internal set; } = new List<long[]>();

        /// <summary>A crewed business's size, crew and day (spec 038, save schema 31), or null.</summary>
        public CrewState Crewed { get; internal set; }

        /// <summary>The food plant's lines and day (spec 042 §3.1, schema 36), or null.</summary>
        public PlantState Plant { get; internal set; }

        /// <summary>A hardware store's own state (spec 038 §3.6), or null.</summary>
        public HardwareState Hardware { get; internal set; }

        /// <summary>A hotel's nights sold, or null.</summary>
        public HotelState Hotel { get; internal set; }
        /// <summary>The mall's tenants (spec 051 §3.2, schema 45), or null.</summary>
        public MallState Mall { get; internal set; }

        /// <summary>The IT firm's desks and season (spec 051 §3.5, schema 46), or null.</summary>
        public ItFirmState It { get; internal set; }

        /// <summary>The clinic's fee level from tomorrow, plus one; 0 when none is waiting (spec 043 §3.2, schema 38).</summary>
        public int NextFee { get; internal set; }

        /// <summary>The shop-house it is in (spec 037 §3.5, schema 39), or 0.</summary>
        public long House { get; internal set; }

        /// <summary>When it joined your general manager's group (spec 043 §3.6, schema 39), or 0; what it bought from outside last season and got back; and that season against the target.</summary>
        public long HoldingSince { get; internal set; }
        public long HoldingPurchases { get; internal set; }
        public long HoldingSaved { get; internal set; }
        public long HoldingGoal { get; internal set; }
        public long HoldingResult { get; internal set; }
        public bool HoldingMet { get; internal set; }

        /// <summary>The close (period + 1) whose holding report lists it, or 0: it stays in that report even if it leaves the group or loses its worker.</summary>
        public long HoldingReported { get; internal set; }

        /// <summary>A vegetable stall's morning and evening rounds today, or null (spec 037 §3.6, schema 39).</summary>
        public StallRound Round { get; internal set; }

        /// <summary>A dairy farm's sheds and last morning, or null.</summary>
        public DairyFarmState Dairy { get; internal set; }

        /// <summary>The construction firm's pool and season (spec 038 §3.4), or null.</summary>
        public FirmState Firm { get; internal set; }

        /// <summary>What it has paid to have its goods carried (spec 039 §3.4, schema 34), or null before its first haulage.</summary>
        public HaulState Haul { get; internal set; }

        /// <summary>The market fee this shop's customers have paid and the town hasn't had yet (spec 040 §3.6, schema 34).</summary>
        public long FeeHeld { get; internal set; }

        /// <summary>Your truck company's rate and work (spec 039 §3.5, schema 34), or null.</summary>
        public TruckState Trucks { get; internal set; }

        /// <summary>The bus company's fare, roads and season (spec 039 §3.6), or null.</summary>
        public BusState Bus { get; internal set; }

        private bool TuitionUsed { get { return Pupils.Count > 0 || CohortPupils != 0 || TuitionFees != 0; } }

        private bool KilnUsed { get { return Yard != 0 || YardCost != 0 || KilnMade != 0 || KilnToBuilds != 0 || KilnSold != 0 || KilnSeason != 0; } }

        internal Business Clone()
        {
            var c = (Business)MemberwiseClone();
            c.Ledger = Ledger.Clone();
            c.Stock = (long[])Stock.Clone();
            c.StockCost = (long[])StockCost.Clone();
            c.Mix = (long[])Mix.Clone();
            c.MadeToday = (long[])MadeToday.Clone();
            c.PutOut = (long[])PutOut.Clone();
            c.Round = Round?.Clone();
            if (FromYouToday != null) { c.FromYouToday = (long[])FromYouToday.Clone(); c.BoughtToday = (long[])BoughtToday.Clone(); c.CapGrams = (long[])CapGrams.Clone(); c.CapShare = (int[])CapShare.Clone(); }
            c.BoughtDays = BoughtDays.ConvertAll(x => (long[])x.Clone());
            c.Plan = Plan.Clone();
            c.Reports = new List<BusinessReport>(Reports); // reports are immutable
            c.Stakes = Stakes.ConvertAll(x => x.Clone());
            c.Pupils = new List<long>(Pupils);
            c.Crewed = Crewed?.Clone();
            c.Helpers = Helpers?.Clone();
            c.Plant = Plant?.Clone();
            c.Hardware = Hardware?.Clone();
            c.Dairy = Dairy?.Clone();
            c.Hotel = Hotel?.Clone();
            c.Mall = Mall?.Clone();
            c.It = It?.Clone();
            c.Firm = Firm?.Clone();
            c.Haul = Haul?.Clone();
            c.Trucks = Trucks?.Clone();
            c.Bus = Bus?.Clone();
            c.Credit = Credit.ConvertAll(x => x.Clone());
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Id);
            h.WriteInt(Type);
            h.WriteInt(TileId);
            h.WriteInt((int)Status);
            h.WriteLong(FoundedAt);
            h.WriteLong(ReadyAt);
            h.WriteInt(OpenHour);
            h.WriteInt(CloseHour);
            h.WriteFixed(Fee);
            h.WriteLong(OwnPerDay);
            h.WriteBool(BuyFromMarket);
            h.WriteInt((int)Worker);
            h.WriteLong(WorkerCitizen);
            Ledger.WriteTo(h);
            h.WriteInt(Stock.Length);
            for (int i = 0; i < Stock.Length; i++)
            {
                h.WriteLong(Stock[i]);
                h.WriteLong(StockCost[i]);
            }
            h.WriteLong(Day);
            h.WriteLong(OwnToday);
            h.WriteLong(AreaToday);
            h.WriteLong(LoanId);
            Plan.WriteTo(h);
            h.WriteLong(SeasonOpeningCash);
            h.WriteLong(AreaSeason);
            h.WriteLong(OwnSeason);
            h.WriteInt(Reports.Count);
            foreach (BusinessReport report in Reports) report.WriteTo(h);
            if (h is SaveWriter sw && sw.Schema < 11) return;
            for (int i = 0; i < Mix.Length; i++)
            {
                h.WriteLong(Mix[i]);
                h.WriteLong(MadeToday[i]);
            }
            if (h is SaveWriter s14 && s14.Schema < 14) return;
            h.WriteInt(Pitch);
            h.WriteFixed(PriceFactor);
            h.WriteInt(Quality);
            h.WriteFixed(Stars);
            for (int i = 0; i < PutOut.Length; i++) h.WriteLong(PutOut[i]);
            foreach (long v in new[] { LastArrivals, LastCapacity, CustomersToday, ServedToday, SeasonCustomers, SeasonServed, StockedDay }) h.WriteLong(v);
            h.WriteBool(OpenToday);
            h.WriteInt(ShutDays);
            if (h.Hashing ? SeasonAtPrice != 0 : !(h is SaveWriter s15 && s15.Schema < 15)) h.WriteLong(SeasonAtPrice); // hashed only once used
            if (h.Hashing ? ProfitableSeasons != 0 : !(h is SaveWriter p15 && p15.Schema < 15)) h.WriteInt(ProfitableSeasons);
            if (h.Hashing ? KilnUsed : !(h is SaveWriter k21 && k21.Schema < Saves.MapMigration.RingSchema)) // schema 21; hashed once a kiln has fired
                foreach (long v in new[] { Yard, YardCost, KilnMade, KilnToBuilds, KilnSold, KilnSeason }) h.WriteLong(v);
            if (h.Hashing ? VillageToday != 0 : !(h is SaveWriter v22 && v22.Schema < Town.TownshipState.TownLifeSchema)) h.WriteLong(VillageToday); // schema 22; hashed once a mill has sold at the village
            if (h.Hashing ? ExitUsed : !(h is SaveWriter x23 && x23.Schema < Town.TownshipState.GrowthSchema)) // schema 23; hashed once listed or a branch
            {
                h.WriteLong(ListedAt); h.WriteLong(CompletesAt); h.WriteInt(ListBuyer); h.WriteFixed(ListShare); h.WriteBool(Rushed); h.WriteLong(BranchOf);
                h.WriteInt(Stakes.Count);
                foreach (Stake k in Stakes) k.WriteTo(h);
                h.WriteLong(BoughtOutOfferedAt);
                h.WriteInt(Benefits); h.WriteLong(FestivalPaid); h.WriteInt(ShortDays); h.WriteLong(ShortDay);
            }
            if (h.Hashing ? TuitionUsed : !(h is SaveWriter t23 && t23.Schema < Town.TownshipState.GrowthSchema)) // schema 23; hashed once a tuition centre has pupils
            {
                h.WriteInt(Pupils.Count);
                foreach (long id in Pupils) h.WriteLong(id);
                h.WriteInt(CohortPupils); h.WriteLong(TuitionFees);
            }
            if (h.Hashing ? DishesOff != 0 : !(h is SaveWriter m23 && m23.Schema < Town.TownshipState.GrowthSchema)) h.WriteInt(DishesOff); // schema 23; hashed once a dish has been switched off
            if (h.Hashing ? GrowthUsed : !(h is SaveWriter g24 && g24.Schema < 24)) // schema 24; hashed once marketing or khata is used
            {
                h.WriteLong(Marketing); h.WriteFixed(MarketLift); h.WriteBool(Khata); h.WriteLong(KhataLimit);
                h.WriteInt(Credit.Count);
                foreach (KhataAccount a in Credit) a.WriteTo(h);
                foreach (long v in new[] { CreditSeason, LastCredit, LastGain, LastLost, LastSpend, LastDrew, SpendSeason }) h.WriteLong(v);
            }
            if (h.Hashing ? SupplyUsed : !(h is SaveWriter s25 && s25.Schema < SupplyRules.Schema)) // schema 25; hashed once Manual or a cap has been set
            {
                h.WriteBool(SupplyManual); h.WriteBool(SupplyUsed); h.WriteLong(SupplyDay);
                for (int i = 0; i < Stock.Length; i++)
                {
                    h.WriteLong(FromYouToday == null ? 0 : FromYouToday[i]);
                    h.WriteLong(BoughtToday == null ? 0 : BoughtToday[i]);
                    h.WriteLong(CapGrams == null ? 0 : CapGrams[i]);
                    h.WriteInt(CapShare == null ? 100 : CapShare[i]);
                }
                h.WriteInt(BoughtDays.Count);
                foreach (long[] day in BoughtDays) for (int i = 0; i < Stock.Length; i++) h.WriteLong(day[i]);
            }
            if (h.Hashing ? Crewed != null : !(h is SaveWriter c31 && c31.Schema < CrewState.Schema)) // schema 31; hashed once a crewed business exists
            {
                h.WriteBool(Crewed != null);
                Crewed?.WriteTo(h);
            }
            if (h.Hashing ? Firm != null : !(h is SaveWriter f32 && f32.Schema < FirmState.Schema)) // schema 32; hashed once a firm exists
            {
                h.WriteBool(Firm != null);
                Firm?.WriteTo(h);
            }
            if (h.Hashing ? Haul != null : !(h is SaveWriter h34 && h34.Schema < HaulState.Schema)) // schema 34; hashed once a business has hauled
            {
                h.WriteBool(Haul != null);
                Haul?.WriteTo(h);
            }
            if (h.Hashing ? Trucks != null : !(h is SaveWriter t34 && t34.Schema < HaulState.Schema)) // schema 34; hashed once a truck company exists
            {
                h.WriteBool(Trucks != null);
                Trucks?.WriteTo(h);
            }
            if (h.Hashing ? Bus != null : !(h is SaveWriter t34b && t34b.Schema < HaulState.Schema)) // schema 34; hashed once a bus company exists
            {
                h.WriteBool(Bus != null);
                Bus?.WriteTo(h);
            }
            if (h.Hashing ? FeeHeld != 0 : !(h is SaveWriter t34c && t34c.Schema < HaulState.Schema)) // schema 34; hashed once a fee is held
                h.WriteLong(FeeHeld);
            if (h.Hashing ? Plant != null : !(h is SaveWriter p36 && p36.Schema < PlantState.Schema)) // schema 36; hashed once a food plant exists
            {
                h.WriteBool(Plant != null);
                Plant?.WriteTo(h);
            }
            if (h.Hashing ? Hardware != null : !(h is SaveWriter hw && hw.Schema < HardwareState.Schema)) // schema 38; hashed once a store exists
            {
                h.WriteBool(Hardware != null);
                Hardware?.WriteTo(h);
            }
            if (h.Hashing ? Dairy != null : !(h is SaveWriter df && df.Schema < DairyFarmState.Schema)) // schema 38; hashed once a dairy farm exists
            {
                h.WriteBool(Dairy != null);
                Dairy?.WriteTo(h);
            }
            if (h.Hashing ? Hotel != null : !(h is SaveWriter ho && ho.Schema < HotelState.Schema)) // schema 38; hashed once a hotel exists
            {
                h.WriteBool(Hotel != null);
                Hotel?.WriteTo(h);
            }
            if (h.Hashing ? NextFee != 0 : !(h is SaveWriter nf && nf.Schema < HotelState.Schema)) h.WriteInt(NextFee); // schema 38; hashed while a fee waits
            if (h.Hashing ? Round != null : !(h is SaveWriter rd && rd.Schema < Saves.SaveCodec.FarmlandSchema)) // schema 39; hashed once a vegetable stall has a round
            {
                h.WriteBool(Round != null);
                Round?.WriteTo(h);
            }
            if (h.Hashing ? House != 0 : !(h is SaveWriter hs && hs.Schema < Saves.SaveCodec.FarmlandSchema)) h.WriteLong(House); // schema 39; hashed once in a shop-house
            if (h.Hashing ? SecondTile >= 0 : !(h is SaveWriter ta && ta.Schema < Saves.SaveCodec.CottonSchema)) h.WriteInt(SecondTile); // schema 45; hashed once a business covers two acres
            if (h.Hashing ? Mall != null : !(h is SaveWriter ml && ml.Schema < Saves.SaveCodec.CottonSchema)) // schema 45; hashed once a mall exists
            {
                h.WriteBool(Mall != null);
                Mall?.WriteTo(h);
            }
            if (h.Hashing ? It != null : !(h is SaveWriter it && it.Schema < Saves.SaveCodec.ItFirmSchema)) // schema 46; hashed once an IT firm exists
            {
                h.WriteBool(It != null);
                It?.WriteTo(h);
            }
            if (h.Hashing ? HoldingSince != 0 || HoldingReported != 0 : !(h is SaveWriter hg && hg.Schema < Saves.SaveCodec.FarmlandSchema)) // schema 39; hashed while in a group
            {
                h.WriteLong(HoldingSince); h.WriteLong(HoldingPurchases); h.WriteLong(HoldingSaved); h.WriteLong(HoldingGoal); h.WriteLong(HoldingResult); h.WriteBool(HoldingMet); h.WriteLong(HoldingReported);
            }
            if (h.Hashing ? LightDue != 0 : !(h is SaveWriter l43 && l43.Schema < Saves.SaveCodec.BigBuildingSchema)) h.WriteLong(LightDue); // schema 43; hashed while evening light is owed
            if (h.Hashing ? Spot != 0 : !(h is SaveWriter sp && sp.Schema < Saves.SaveCodec.SmallShopsSchema)) h.WriteInt(Spot); // schema 49; hashed once beside another shop
            if (h.Hashing ? Helpers != null : !(h is SaveWriter he && he.Schema < Saves.SaveCodec.SmallShopsSchema)) // schema 49; hashed once one is hired
            {
                h.WriteBool(Helpers != null);
                Helpers?.WriteTo(h);
            }
        }

        internal static Business ReadFrom(SaveReader r)
        {
            var b = new Business
            {
                Id = r.ReadLong(), Type = r.ReadInt(), TileId = r.ReadInt(), Status = (BusinessStatus)r.ReadInt(), FoundedAt = r.ReadLong(), ReadyAt = r.ReadLong(),
                OpenHour = r.ReadInt(), CloseHour = r.ReadInt(), Fee = r.ReadFixed(), OwnPerDay = r.ReadLong(), BuyFromMarket = r.ReadBool(),
                Worker = (WorkerKind)r.ReadInt(), WorkerCitizen = r.ReadLong(), Ledger = Ledger.ReadFrom(r),
            };
            // Per-good arrays in the save's good order, put back in the running content's (goods added since start empty).
            int n = r.ReadCount(), goods = r.Count(ContentTable.Good);
            if (n != r.SavedCount(ContentTable.Good)) throw new SaveContentException("a business has " + n + " goods, the save " + r.SavedCount(ContentTable.Good));
            b.Stock = new long[goods];
            b.StockCost = new long[goods];
            b.Mix = new long[goods];
            b.MadeToday = new long[goods];
            b.PutOut = new long[goods];
            for (int i = 0; i < n; i++)
            {
                int at = r.Slot(ContentTable.Good, i);
                b.Stock[at] = r.ReadLong();
                b.StockCost[at] = r.ReadLong();
            }
            b.Day = r.ReadLong();
            b.OwnToday = r.ReadLong();
            b.AreaToday = r.ReadLong();
            b.LoanId = r.ReadLong();
            b.Plan = BusinessPlan.ReadFrom(r);
            b.SeasonOpeningCash = r.ReadLong();
            b.AreaSeason = r.ReadLong();
            b.OwnSeason = r.ReadLong();
            int reports = r.ReadCount();
            for (int i = 0; i < reports; i++) b.Reports.Add(BusinessReport.ReadFrom(r));
            if (r.Schema >= 11)
                for (int i = 0; i < n; i++)
                {
                    int at = r.Slot(ContentTable.Good, i);
                    b.Mix[at] = r.ReadLong();
                    b.MadeToday[at] = r.ReadLong();
                }
            if (r.Schema < 14) return b; // schema 13: no shops yet, the mill and the rest at the reference and the starting stars
            b.Pitch = r.ReadInt();
            b.PriceFactor = r.ReadFixed();
            b.Quality = r.ReadInt();
            b.Stars = r.ReadFixed();
            for (int i = 0; i < n; i++) b.PutOut[r.Slot(ContentTable.Good, i)] = r.ReadLong();
            b.LastArrivals = r.ReadLong();
            b.LastCapacity = r.ReadLong();
            b.CustomersToday = r.ReadLong();
            b.ServedToday = r.ReadLong();
            b.SeasonCustomers = r.ReadLong();
            b.SeasonServed = r.ReadLong();
            b.StockedDay = r.ReadLong();
            b.OpenToday = r.ReadBool();
            b.ShutDays = r.ReadInt();
            if (r.Schema >= 15)
            {
                b.SeasonAtPrice = r.ReadLong();
                b.ProfitableSeasons = r.ReadInt();
            }
            else foreach (BusinessReport x in b.Reports) if (BusinessBooks.NetProfit(x) > 0) b.ProfitableSeasons++; // from its own books (ADR 0095 §9)
            if (r.Schema >= Saves.MapMigration.RingSchema)
            {
                b.Yard = r.ReadLong(); b.YardCost = r.ReadLong(); b.KilnMade = r.ReadLong(); b.KilnToBuilds = r.ReadLong(); b.KilnSold = r.ReadLong(); b.KilnSeason = r.ReadLong();
            }
            if (r.Schema >= Town.TownshipState.TownLifeSchema) b.VillageToday = r.ReadLong();
            if (r.Schema >= Town.TownshipState.GrowthSchema)
            {
                b.ListedAt = r.ReadLong(); b.CompletesAt = r.ReadLong(); b.ListBuyer = r.ReadInt(); b.ListShare = r.ReadFixed(); b.Rushed = r.ReadBool(); b.BranchOf = r.ReadLong();
                int stakes = r.ReadCount();
                for (int i = 0; i < stakes; i++) b.Stakes.Add(Stake.ReadFrom(r));
                b.BoughtOutOfferedAt = r.ReadLong();
                b.Benefits = r.ReadInt(); b.FestivalPaid = r.ReadLong(); b.ShortDays = r.ReadInt(); b.ShortDay = r.ReadLong();
                int pupils = r.ReadCount();
                for (int i = 0; i < pupils; i++) b.Pupils.Add(r.ReadLong());
                b.CohortPupils = r.ReadInt(); b.TuitionFees = r.ReadLong();
                b.DishesOff = r.ReadInt();
            }
            if (r.Schema >= 24)
            {
                b.Marketing = r.ReadLong(); b.MarketLift = r.ReadFixed(); b.Khata = r.ReadBool(); b.KhataLimit = r.ReadLong();
                int credit = r.ReadCount();
                for (int i = 0; i < credit; i++) b.Credit.Add(KhataAccount.ReadFrom(r));
                b.CreditSeason = r.ReadLong(); b.LastCredit = r.ReadLong(); b.LastGain = r.ReadLong(); b.LastLost = r.ReadLong(); b.LastSpend = r.ReadLong(); b.LastDrew = r.ReadLong(); b.SpendSeason = r.ReadLong();
            }
            if (r.Schema >= SupplyRules.Schema)
            {
                b.SupplyManual = r.ReadBool(); b.SupplyUsed = r.ReadBool(); b.SupplyDay = r.ReadLong();
                b.FromYouToday = new long[goods]; b.BoughtToday = new long[goods]; b.CapGrams = new long[goods]; b.CapShare = new int[goods];
                for (int i = 0; i < goods; i++) b.CapShare[i] = 100;
                for (int i = 0; i < n; i++)
                {
                    int at = r.Slot(ContentTable.Good, i);
                    b.FromYouToday[at] = r.ReadLong(); b.BoughtToday[at] = r.ReadLong(); b.CapGrams[at] = r.ReadLong(); b.CapShare[at] = r.ReadInt();
                }
                int days = r.ReadCount();
                for (int d = 0; d < days; d++)
                {
                    var day = new long[goods];
                    for (int i = 0; i < n; i++) day[r.Slot(ContentTable.Good, i)] = r.ReadLong();
                    b.BoughtDays.Add(day);
                }
            }
            if (r.Schema >= CrewState.Schema && r.ReadBool()) b.Crewed = CrewState.ReadFrom(r);
            if (r.Schema >= FirmState.Schema && r.ReadBool()) b.Firm = FirmState.ReadFrom(r);
            if (r.Schema >= HaulState.Schema && r.ReadBool()) b.Haul = HaulState.ReadFrom(r);
            if (r.Schema >= HaulState.Schema && r.ReadBool()) b.Trucks = TruckState.ReadFrom(r);
                if (r.Schema >= HaulState.Schema && r.ReadBool()) b.Bus = BusState.ReadFrom(r);
            if (r.Schema >= HaulState.Schema) b.FeeHeld = r.ReadLong();
            if (r.Schema >= PlantState.Schema && r.ReadBool()) b.Plant = PlantState.ReadFrom(r);
            if (r.Schema >= HardwareState.Schema && r.ReadBool()) b.Hardware = HardwareState.ReadFrom(r);
            if (r.Schema >= DairyFarmState.Schema && r.ReadBool()) b.Dairy = DairyFarmState.ReadFrom(r);
            if (r.Schema >= HotelState.Schema && r.ReadBool()) b.Hotel = HotelState.ReadFrom(r);
            if (r.Schema >= HotelState.Schema) b.NextFee = r.ReadInt();
            if (r.Schema >= Saves.SaveCodec.FarmlandSchema && r.ReadBool()) b.Round = StallRound.ReadFrom(r, goods);
            if (r.Schema >= Saves.SaveCodec.FarmlandSchema) b.House = r.ReadLong();
            if (r.Schema >= Saves.SaveCodec.CottonSchema) b.SecondTile = r.ReadInt();
            if (r.Schema >= Saves.SaveCodec.CottonSchema && r.ReadBool()) b.Mall = MallState.ReadFrom(r);
            if (r.Schema >= Saves.SaveCodec.ItFirmSchema && r.ReadBool()) b.It = ItFirmState.ReadFrom(r);
            if (r.Schema >= Saves.SaveCodec.FarmlandSchema)
            {
                b.HoldingSince = r.ReadLong(); b.HoldingPurchases = r.ReadLong(); b.HoldingSaved = r.ReadLong(); b.HoldingGoal = r.ReadLong(); b.HoldingResult = r.ReadLong(); b.HoldingMet = r.ReadBool(); b.HoldingReported = r.ReadLong();
            }
            if (r.Schema >= Saves.SaveCodec.BigBuildingSchema) b.LightDue = r.ReadLong();
            if (r.Schema >= Saves.SaveCodec.SmallShopsSchema) b.Spot = r.ReadInt();
            if (r.Schema >= Saves.SaveCodec.SmallShopsSchema && r.ReadBool()) b.Helpers = HelpersState.ReadFrom(r);
            return b;
        }
    }

    /// <summary>
    /// What one household owes a shop on khata (spec 028 §3.10, schema 24): this season's balance, the part of last season's paid a season late
    /// (overdue: no new credit while it stands), whether you cut it off, and what the shop has written off from it over the years.
    /// </summary>
    public sealed class KhataAccount
    {
        public long Household { get; internal set; }
        public long Balance { get; internal set; }
        public long Late { get; internal set; }
        public bool CutOff { get; internal set; }
        public long WrittenOff { get; internal set; }

        internal KhataAccount Clone() { return (KhataAccount)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Household); h.WriteLong(Balance); h.WriteLong(Late); h.WriteBool(CutOff); h.WriteLong(WrittenOff);
        }

        internal static KhataAccount ReadFrom(SaveReader r)
        {
            return new KhataAccount { Household = r.ReadLong(), Balance = r.ReadLong(), Late = r.ReadLong(), CutOff = r.ReadBool(), WrittenOff = r.ReadLong() };
        }
    }

    /// <summary>The founder's businesses (spec 016 §4; save schema 10). Null when the content has no businesses.</summary>
    public sealed class BusinessesState
    {
        /// <summary>In id order, closed ones included (their books stay readable).</summary>
        public List<Business> Businesses { get; internal set; } = new List<Business>();
        public long NextId { get; internal set; } = 1;

        /// <summary>Your general manager and his group (spec 043 §3.6, schema 39), or null.</summary>
        public Holding Holding { get; internal set; }

        /// <summary>Trade with other cities (spec 052, schema 46), or null while nothing they want was made.</summary>
        public TradeState Trade { get; internal set; }

        public Business Find(long id) { return Businesses.Find(b => b.Id == id); }

        /// <summary>The business standing on a tile (building or open), or null. A shop on a pitch in the square isn't on its acre.</summary>
        public Business On(int tileId) { return Businesses.Find(b => (b.TileId == tileId || b.SecondTile == tileId && tileId >= 0) && b.Pitch < 0 && b.House == 0 && b.Status != BusinessStatus.Closed); } // a shop-house's shop belongs to the house

        /// <summary>Everything of yours standing on an acre, in id order: two at most, both small shops (ADR 0387).</summary>
        public List<Business> AllOn(int tileId) { return Businesses.FindAll(b => b.TileId == tileId && b.Pitch < 0 && b.House == 0 && b.Status != BusinessStatus.Closed); }

        /// <summary>Your shop on the square's pitch (building or open), or null.</summary>
        public Business OnPitch(int pitch) { return Businesses.Find(b => b.Pitch == pitch && b.Status != BusinessStatus.Closed); }

        internal BusinessesState Clone()
        {
            var c = (BusinessesState)MemberwiseClone();
            c.Businesses = Businesses.ConvertAll(b => b.Clone());
            c.Holding = Holding?.Clone();
            c.Trade = Trade?.Clone();
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Businesses.Count);
            foreach (Business b in Businesses) b.WriteTo(h);
            h.WriteLong(NextId);
            if (h.Hashing ? Holding != null : !(h is SaveWriter g && g.Schema < Saves.SaveCodec.FarmlandSchema)) // schema 39; hashed once a general manager is hired
            {
                h.WriteBool(Holding != null);
                Holding?.WriteTo(h);
            }
            if (h.Hashing ? Trade != null : !(h is SaveWriter tr && tr.Schema < Saves.SaveCodec.ItFirmSchema)) // schema 46; hashed once a wanted good has been made
            {
                h.WriteBool(Trade != null);
                Trade?.WriteTo(h);
            }
        }

        internal static BusinessesState ReadFrom(SaveReader r)
        {
            var s = new BusinessesState();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Businesses.Add(Business.ReadFrom(r));
            s.NextId = r.ReadLong();
            if (r.Schema >= Saves.SaveCodec.FarmlandSchema && r.ReadBool()) s.Holding = Holding.ReadFrom(r);
            if (r.Schema >= Saves.SaveCodec.ItFirmSchema && r.ReadBool()) s.Trade = TradeState.ReadFrom(r);
            return s;
        }
    }
}
