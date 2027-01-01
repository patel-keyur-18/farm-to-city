using System.Collections.Generic;

namespace Sim.Core.Commands
{
    /// <summary>Why a command was rejected.</summary>
    public enum RejectReason
    {
        None = 0,
        TimeInPast,
        DevCommandsDisabled,
        InvalidStep,
        InvalidArgument,

        // Spec 002 (land)
        UnknownParcel,
        AlreadyOwned,
        NotAdjacent,
        InsufficientFunds,
        NotOwned,
        Protected,
        ParcelInUse,
        WouldStrandLand,

        // Spec 004 (goods and store)
        StoreFull,
        TraderFull,
        UnknownGood,
        NotProduce,
        InvalidQuantity,
        InsufficientStock,
        NotOffered,
        NotAnInput,
        OverCartCapacity,
        TripUnderway,
        AlreadyWentToday,
        FounderSick,

        // Spec 003 (crops, garden, trees, founder)
        UnknownTile,
        NotFarmTile,
        TileOccupied,
        UnknownCrop,
        OutOfSeason,
        UnknownFertiliser,
        SeedCannotBeSaved,
        NoSavedSeed,
        NoCrop,
        NotReady,
        UnknownBed,
        BedBusy,
        BedRested,
        UnknownSlot,
        SlotOccupied,
        UnknownTree,
        TerrainNotAllowed,
        NoTree,
        NoRipeFruit,
        UnknownPlan,
        UnknownOption,
        InvalidShare,
        NotGrowing,
        AlreadySprayed,
        NoPestThreat,
        NotSelectable,
        AlreadyTreatedToday,

        // Spec 005 (credit, ADR 0038)
        UnknownLender,
        InvalidAmount,
        BelowMinimum,
        InvalidTerm,
        ScoreTooLow,
        OverLimit,
        UnknownLoan,
        LoanClosed,
        LoanDefaulted,
        NoArrears,
        AlreadyRestructured,
        LenderDoesNotRestructure,
        LoanSecured,

        // Spec 009 (onboarding)
        UnknownChapter,
        UnknownStep,
        NotCurrentStep,

        // Spec 006 (people, ADR 0039)
        NoneAvailable,
        NotQuarters,
        NoRoom,
        TooManyHuts,
        NoHut,
        AlreadyPosted,
        UnknownApplicant,
        AlreadyInterviewed,
        NoEmptyHut,
        NoHand,
        NotLapsed,
        UnknownTarget,
        TooManyOrders,
        NoOrder,

        /// <summary>The village's land, or a neighbour's farm not for sale yet (spec 010 §3.1).</summary>
        NotForSale,

        // Spec 011 (the trader's truck and supermarket orders)
        /// <summary>The truck has left (full, or between midnight and 6:00): "back at 6:00".</summary>
        TraderAway,
        UnknownOrder,
        /// <summary>The order lapsed, or deliveries are closed (midnight to 6:00).</summary>
        OrderClosed,
        /// <summary>More than what's left of the order.</summary>
        OrderFilled,

        // Spec 012 (cattle)
        /// <summary>Before the era the shed unlocks in (the Hamlet).</summary>
        EraLocked,
        AlreadyBuilt,
        NoShed,
        ShedFull,
        UnknownAnimal,
        /// <summary>The feed room, the straw stack or the compost pit has no room.</summary>
        PlaceFull,

        // Spec 014 §3.10
        NoOffer,
        NoEmptyHouse,

        // Spec 016
        UnknownBusiness,
        CapitalTooLow,
        BusinessClosed,

        // Spec 015
        /// <summary>The business already has someone hired: let them go first.</summary>
        AlreadyStaffed,
        /// <summary>The reference is asked, or the person is known (a townsperson, a regular).</summary>
        AlreadyChecked,
        /// <summary>Nobody works there to let go.</summary>
        NoWorker,
        /// <summary>Already away on a course.</summary>
        OnCourse,
        /// <summary>No such HR event waiting (answered already, or the worker has gone).</summary>
        UnknownEvent,
        /// <summary>Off sick: back in a day or two.</summary>
        OffSick,
        /// <summary>Not someone you can offer work: under 18, retired, or already working in town (ADR 0083).</summary>
        NotAWorker,

        /// <summary>Less warehouse space than your goods stored there need (spec 013 §3.4, ADR 0087).</summary>
        StockTooHigh,

        /// <summary>You don't own a godown to let (ADR 0087).</summary>
        NoGodown,

        // Spec 013 §3.1 (irrigation, ADR 0086, ADR 0087)
        /// <summary>More acres than the pump or the borewell waters.</summary>
        TooManyAcres,
        /// <summary>The acre is already on the other pumped source's list (one pumped source an acre).</summary>
        AlreadyWatered,
        /// <summary>A drip acre can't leave its pumped source's list: drip needs pumped water.</summary>
        DripNeedsWater,
        /// <summary>No pump or borewell waters the acre (drip), or no pump or borewell is built (choosing acres).</summary>
        NoWaterSource,

        /// <summary>Equipment (spec 013 §3.2): no such machine of yours; no room in the second shed for its bullocks; a bullock goes with its plough.</summary>
        UnknownMachine,
        NoShedRoom,
        PartOfMachine,
        /// <summary>Hiring out (US-256): a leased machine can't be let on; nobody to drive it.</summary>
        LeasedMachine,
        NoHandToDrive,

        // Spec 013 §3.3 (orchards, ADR 0090)
        NoOrchard,
        /// <summary>The orchard's trees bear: no crop between the rows now.</summary>
        TreesBearing,
        /// <summary>Only a short crop grows between a young orchard's rows.</summary>
        NotAnIntercrop,

        // Spec 017 (shops)
        /// <summary>Another shop stands on that pitch in the square.</summary>
        PitchTaken,

        // Spec 018 §3.1 (the school's adult class, ADR 0095 §4)
        /// <summary>There's no open school to hold the class.</summary>
        NoSchool,
        /// <summary>A class is running: one at a time.</summary>
        ClassRunning,
        /// <summary>Nobody aged 14 or older who can't read.</summary>
        NobodyToTeach,

        // Spec 018 §3.3 (the Codex)
        /// <summary>No such card in the Codex, or no Codex.</summary>
        UnknownCodexCard,
        /// <summary>The card was found already (each is found once), or isn't found yet to be read.</summary>
        CodexCardState,

        // Spec 018 §3.4 (advisors)
        /// <summary>No such advisor note, one said twice in a pass, or said where its content says it can't speak.</summary>
        UnknownAdvisorNote,

        // Spec 019 §3.5 (the savings deposit, ADR 0101 §2)
        /// <summary>More than the deposit holds.</summary>
        InsufficientDeposit,
        /// <summary>Less than the bank takes as a deposit (finance.json's savingsMinimum), or nothing.</summary>
        BelowSavingsMinimum,
        /// <summary>The close wouldn't come up short, so there is nothing for the savings to cover.</summary>
        NothingShort,

        // Spec 014 §3.14 (leases, US-240)
        /// <summary>No such household.</summary>
        UnknownHousehold,
        /// <summary>The household has no lease: it lives in a hut, or the house is part of a hand's pay.</summary>
        NoLease,
        /// <summary>The lease isn't in its last season, so there is nothing to answer yet.</summary>
        LeaseNotDue,

        // Spec 021 (the town treasury, ADR 0108)
        /// <summary>The treasury hasn't opened: the Township comes first.</summary>
        NoTreasury,
        /// <summary>A gift smaller than treasury.json's giftMinimum.</summary>
        BelowGiftMinimum,

        /// <summary>Lots of a town bond can be bought only in its first season (spec 040 §3.7).</summary>
        BondClosed,

        /// <summary>More lots than a quarter of the issue (spec 040 §3.7).</summary>
        OverBondCap,

        /// <summary>The code of conduct holds until the poll's close: no new works, policies, tax changes or town-paid festival (spec 041 §3.3).</summary>
        CodeOfConduct,

        /// <summary>No count waits to be seen (spec 041 §5).</summary>
        NoCount,

        /// <summary>A rival holds the chair: the budget, taxes, policies, works, borrowing, the town plan, public appointments and petitions are theirs (spec 041 §3.6).</summary>
        NotTheChair,

        /// <summary>The motion of no confidence isn't due: too soon, the rival's share not low enough, or your name as an employer too low (spec 041 §3.7).</summary>
        MotionNotDue,

        /// <summary>No tender can be called for this work: it isn't built with masons, your firm can't take it, or the bid isn't on the menu (spec 041 §3.8).</summary>
        NoTender,

        /// <summary>No scandal waits to be seen (spec 041 §3.9).</summary>
        NoScandal,

        /// <summary>Changes wait for the council's vote: put them to it, or set them back (spec 041 §3.10).</summary>
        VoteNeeded,

        /// <summary>There is nothing to put to the council: no hostile council, no revision window or no changes (spec 041 §3.10).</summary>
        NoVote,
        /// <summary>No such capital work in the content.</summary>
        UnknownWork,
        /// <summary>No budget window is open: the budget is set at the opening and each Spring close, revised once at Monsoon (spec 021 §3.6).</summary>
        NoWindow,
        /// <summary>A budget outside 0 to budgetMaxOfNeeds of the department's needs now (spec 021 §3.6).</summary>
        OutOfRange,
        /// <summary>No rate has been set for the next season, so there is nothing to undo (spec 022 §3.4).</summary>
        NothingPending,

        /// <summary>Three policies are active already: repeal one first (spec 022 §3.6).</summary>
        SlotsFull,

        /// <summary>The policy is already enacted.</summary>
        AlreadyActive,

        /// <summary>A repealed policy waits a season before it can be enacted again.</summary>
        WaitAfterRepeal,

        /// <summary>The policy needs a building you haven't got (free meals need the school).</summary>
        NeedsBuilding,

        /// <summary>The policy isn't enacted, so there is nothing to repeal.</summary>
        NotActive,

        // Spec 023 (the Township, ADR 0116)
        /// <summary>Fewer households of yours than the petition needs (township.json's road.petitionHouseholds).</summary>
        TooFewHouseholds,

        /// <summary>The civic building's plot is taken: it is commissioned already (spec 023 §3.7).</summary>
        PlotTaken,

        /// <summary>The post's building isn't built, or has no post (spec 023 §3.7).</summary>
        NoBuilding,

        /// <summary>The post is advertised or filled already.</summary>
        AlreadyFilled,

        /// <summary>Nobody holds the post, so there is nobody to let go.</summary>
        NoStaff,

        // Spec 024 (land value, zoning, selling and leasing)
        /// <summary>Before the Township: land value, slow sales, zoning and leasing out begin with it (spec 024 §3.1).</summary>
        NoTownship,

        /// <summary>The acre is listed for sale: it is locked until it sells or the listing is taken off (spec 024 §3.4).</summary>
        Listed,

        /// <summary>The parcel is not listed for sale.</summary>
        NotListed,

        /// <summary>The parcel is not zoned for anything but farming.</summary>
        NotZoned,

        /// <summary>The parcel is already zoned so.</summary>
        AlreadyZoned,

        /// <summary>The parcel is leased out (or about to be): it is locked until the lease ends (spec 024 §3.6).</summary>
        Leased,

        /// <summary>The parcel is not leased out.</summary>
        NotLeased,

        /// <summary>The land is closed: the ring and the hills until the Township (spec 025 §3.4).</summary>
        LandClosed,

        // Spec 024 §3.7 (pucca upgrades, US-152)
        /// <summary>No such building.</summary>
        UnknownBuilding,

        // Spec 026 §3.2 (petitions, US-150)
        /// <summary>No such petition.</summary>
        UnknownPetition,

        /// <summary>The petition is already answered or ended.</summary>
        PetitionClosed,

        // Spec 026 §3.1 (festivals, US-149)
        /// <summary>This season's festival is already scheduled or held.</summary>
        FestivalThisSeason,

        /// <summary>The venue isn't ready: the community hall has no caretaker.</summary>
        VenueNotReady,

        // Spec 027 §3.1 (events, US-154)
        /// <summary>The card has gone: answered, or its clock ran out and its default was taken.</summary>
        EventClosed,

        /// <summary>That choice can't be taken now (a repair the cash can't cover is not offered).</summary>
        ChoiceNotAvailable,

        // Spec 027 §3.6 (property insurance, US-155)
        /// <summary>No building of yours stands that a property policy could cover.</summary>
        NoBuildings,

        // Spec 027 §3.7 (forward contracts, US-156)
        /// <summary>No such offer.</summary>
        UnknownOffer,

        /// <summary>The offer was withdrawn at the close.</summary>
        OfferLapsed,

        /// <summary>The delivery season already holds the most contracts.</summary>
        TooManyContracts,

        /// <summary>That crop already has a contract for the season (or the offer is already accepted).</summary>
        AlreadyContracted,

        // Spec 025 §3.5 (hills and apples, US-147)
        /// <summary>The tree grows on hill land only.</summary>
        HillOnly,

        // Spec 028 §3.2 (managers, US-124)
        /// <summary>The business already has a manager (one a business), or has one and so is not run by you.</summary>
        HasManager,

        /// <summary>The business has no manager.</summary>
        NoManager,

        // Spec 028 §3.9 (supervisors, US-259)
        /// <summary>The place has fewer workers than the post needs (a supervisor needs 3 hands).</summary>
        TooFewWorkers,

        /// <summary>You already have a supervisor.</summary>
        HasSupervisor,

        /// <summary>You have no supervisor.</summary>
        NoSupervisor,

        // Spec 028 §3.3 (selling and branches, US-125)
        /// <summary>The business is already listed for sale.</summary>
        AlreadyListed,

        /// <summary>The business is not listed for sale.</summary>
        NotListedForSale,

        /// <summary>The business is still being built: only an open one is sold.</summary>
        NotOpen,

        /// <summary>The kind already has its first business and the most branches.</summary>
        TooManyBranches,

        /// <summary>There is only ever one of this kind (spec 038 §2): enlarge it instead.</summary>
        AlreadyHaveOne,

        /// <summary>No construction firm of yours is open (spec 038 §3.5).</summary>
        NoFirm,

        // Spec 028 §3.4 (investors, partners and buy-outs, US-247)
        /// <summary>The business already has that kind of outside owner (one investor and one partner a business).</summary>
        HasStake,

        /// <summary>Outside owners together would hold more than the most a business allows.</summary>
        OutsideCap,

        /// <summary>The business has no such outside owner.</summary>
        NoStake,

        /// <summary>An investor's share can be bought back only after the seasons it must stand.</summary>
        BuyBackTooEarly,

        // Spec 028 §3.8 (benefits and night shifts, US-258)
        /// <summary>Health cover needs the clinic, with its doctor in post.</summary>
        NoClinic,

        /// <summary>The night shift needs the grid (a generator will not do).</summary>
        NoGrid,

        /// <summary>This kind of business has no night shift (the mill, bakery, dairy and sweet shop have).</summary>
        NoNightShift,

        /// <summary>The business has not yet been too busy for its day shift, so no night shift is offered.</summary>
        NightNotOffered,

        /// <summary>It already runs a night shift, or has none to stop.</summary>
        NightState,

        // Spec 030 §3.1 (one business run by you, US-266)
        /// <summary>You already run a business yourself: your day has room for one.</summary>
        AlreadyRunOne,

        // Spec 034 §3.1 (names, US-288)
        /// <summary>A name breaks the rules: its length, or a character that isn't a Latin letter, space, hyphen, apostrophe or period.</summary>
        InvalidName,

        /// <summary>The town already has its names (the naming card is answered once).</summary>
        AlreadyNamed,

        /// <summary>The town has no names yet: the naming card comes first.</summary>
        NotNamed,

        /// <summary>The one paid rename is used: the name is set for good.</summary>
        RenameUsed,

        // Spec 034 §3.3 (the founder's home, US-290)
        /// <summary>A home step is being built: one at a time.</summary>
        HomeBuilding,

        /// <summary>The haveli is built: there is no step after it.</summary>
        HomeTopStep,

        // Spec 035 (the founder's family, US-292)
        /// <summary>The founder is married already (he marries once).</summary>
        AlreadyMarried,

        /// <summary>The founder isn't married yet.</summary>
        NotMarried,

        // Spec 035 (US-294)
        /// <summary>Not one of the founder's household.</summary>
        NotFamily,

        /// <summary>A child: too young for that.</summary>
        NotAdult,

        /// <summary>No match waits for this person.</summary>
        NoMatch,

        // Spec 036 (land uses, the town plan and the estate, US-302)
        /// <summary>Homes and shops go only inside the town plan.</summary>
        NotInPlan,

        /// <summary>It would put industry against a home or a school, or a home against industry.</summary>
        BufferTouches,

        /// <summary>A building of another use stands there.</summary>
        Built,

        /// <summary>The land's use doesn't allow this.</summary>
        WrongUse,

        /// <summary>An industrial plot without the road, power or water this needs.</summary>
        PlotNotReady,

        /// <summary>The parcel doesn't touch the town plan.</summary>
        NotTouchingPlan,

        /// <summary>The parcel is already in the town plan.</summary>
        AlreadyInPlan,

        /// <summary>Not a plot of the industrial estate.</summary>
        NotEstatePlot,

        /// <summary>The estate plot is yours or leased already.</summary>
        EstatePlotTaken,

        /// <summary>More than one family lives in the house (spec 037 §3.3).</summary>
        HouseOccupied,

        /// <summary>The road is not in a state to be repaired or paved now (spec 039 §5): being built, not worn, or already paved.</summary>
        RoadBusy,

        /// <summary>The road is not worn and no renewal is due: nothing to repair (spec 039 §5).</summary>
        NotWorn,

        /// <summary>The town can't borrow yet: before the Town, or no treasury (spec 040 §2).</summary>
        NoBorrowing,

        /// <summary>The work costs too little for this kind of borrowing (spec 040 §3.1).</summary>
        WorkTooSmall,

        /// <summary>The council's credit grade takes no bond (spec 040 §3.3).</summary>
        RatingTooLow,

        /// <summary>The debts would cost more than 30% of the regular income (spec 040 §3.2).</summary>
        OverDebtLimit,

        /// <summary>The district's advance must be repaid first (spec 040 §3.4).</summary>
        DistrictOwed,
        /// <summary>A road the bus is told to serve has a section still unbuilt.</summary>
        RoadNotBuilt,
        /// <summary>The highway junction needs the main road paved (spec 040 §3.5).</summary>
        MainRoadNotPaved,
        /// <summary>A shop-house needs an acre that fronts a road (spec 037 §3.5).</summary>
        NotRoadFront,
        /// <summary>The shop-house's shop is yours, let or offered (spec 037 §3.5).</summary>
        ShopThere,

        /// <summary>The general manager and his group (spec 043 §3.6).</summary>
        NoGeneralManager,
        HasGeneralManager,
        HoldingFull,
        CannotJoinHolding,
        AlreadyInHolding,

        // Spec 043 §3.7 (scholarships, US-322)
        /// <summary>That graduate isn't on the card, or has no scholarship.</summary>
        NoScholarship,

        /// <summary>The subject needs its business, and nobody else on the way to that post.</summary>
        SubjectUnavailable,

        /// <summary>A machine's operator (spec 044): none named to take off it, and a hand whose contract has lapsed.</summary>
        NoOperator,
        HandLapsed,

        /// <summary>Recycling sorts what the collection post brings in (ADR 0304): the post first.</summary>
        NoCollection,

        /// <summary>The building's big repair isn't due yet, nor the season after this one (spec 046 §3.5).</summary>
        RepairNotDue,

        /// <summary>The building's repair is under way (spec 046 §3.5).</summary>
        RepairUnderWay,

        // Spec 047 §5 (the big building, US-345)
        /// <summary>A shop-house stands on the acre.</summary>
        ShopStands,

        /// <summary>A big building stays one: it is never joined, divided or built again.</summary>
        StoreysStay,

        /// <summary>A house there waits for its buyer (spec 038 §3.5).</summary>
        HouseForSale,

        /// <summary>A home on the acre is being worked on.</summary>
        WorksUnderWay,

        /// <summary>The acre's land value is under what tall homes need.</summary>
        LandValueLow,

        /// <summary>The town's water, drains or power don't reach the acre, or don't work.</summary>
        NoTownWater,
        NoDrains,
        NoElectricity,

        /// <summary>A building is enlarged only once it stands (spec 047 §3.5).</summary>
        BuildFirst,

        /// <summary>A public building's steps come in order.</summary>
        StepBefore,

        /// <summary>This public building is being enlarged already.</summary>
        BeingEnlarged,

        /// <summary>Your child at the college (spec 049 §3.5): it isn't open, or Education is paid too little for a season to count.</summary>
        NoCollege,
        CollegeUnpaid,

        /// <summary>They haven't finished secondary school, aren't of the age, are there already, or have graduated.</summary>
        NeedsSecondary,
        NotCollegeAge,
        AtCollege,
        AlreadyGraduate,

        /// <summary>The business can't pay the wage from its own cash and overdraft.</summary>
        BusinessShort,

        /// <summary>It needs two free acres side by side on one plot (the textile mill, spec 050 G8).</summary>
        NeedsTwoAcres,

        /// <summary>The business hasn't this much in its own cash.</summary>
        BusinessCash,

        // Spec 052 §3.7 (season contracts, US-168)
        /// <summary>The export house is up for sale: no contract is signed for its buyer.</summary>
        ExportForSale,

        /// <summary>A contract with another city is running or signed: the export house is not sold.</summary>
        ContractRunning,

        /// <summary>No contract for that good.</summary>
        NoContract,

        // Spec 053 §3.6 (avenues, US-328)
        /// <summary>Only a paved road becomes an avenue.</summary>
        PaveFirst,

        /// <summary>Only a road in good condition becomes an avenue.</summary>
        RepairFirst,

        /// <summary>Shares are bought only with cash beyond what you owe on your own loans (spec 053 §3.3).</summary>
        SharesOnlyWithSpareCash,

        /// <summary>You have paid as much for one company's shares as you may (spec 053 §3.3).</summary>
        SharesFull,
        NotEnoughShares,

        /// <summary>It failed, and another takes its place when the season ends.</summary>
        CompanyGone,

        /// <summary>No choice of a title waits, or that one's goal was not reached (spec 053 §3.4).</summary>
        TitleNotEarned,

        /// <summary>You sold a business of this kind less than a year ago (ADR 0373).</summary>
        SoldRecently,

        /// <summary>From the Town, new industry goes on the industrial estate only (ADR 0379).</summary>
        EstateOnly,

        /// <summary>The watchman's further posts (ADR 0380): the first comes before them, they have all been built, or this isn't beside an open road.</summary>
        WatchPostFirst,
        WatchPostsFull,
        WatchPostSite,

        /// <summary>Traffic police (ADR 0381): no station to send them, all of them on other roads, a road that needs none, or one too full for them.</summary>
        NoPoliceStation,
        TrafficPoliceBusy,

        /// <summary>The shop has all the workers it can hold (ADR 0387).</summary>
        TeamFull,
        RoadClear,
        RoadTooFull,
    }

    /// <summary>The outcome of <c>Simulation.Execute</c>.</summary>
    public readonly struct CommandResult
    {
        public RejectReason Reason { get; }
        public bool Accepted { get { return Reason == RejectReason.None; } }

        private CommandResult(RejectReason reason) { Reason = reason; }

        public static readonly CommandResult Ok = new CommandResult(RejectReason.None);

        public static CommandResult Reject(RejectReason reason) { return new CommandResult(reason); }

        public override string ToString() { return Accepted ? "Ok" : "Rejected(" + Reason + ")"; }
    }

    /// <summary>
    /// A request to change the state (spec 001 §5). Commands are immutable, so the command log can be
    /// replayed exactly. Like a command object in CQRS: the only way state changes.
    /// </summary>
    public abstract class Command
    {
        internal abstract CommandResult Apply(Simulation sim);
    }

    /// <summary>
    /// A command stamped with the sim time it applies at (spec 001 §3.3). It runs after every item due at
    /// or before <see cref="At"/>; a stamp earlier than the current sim time is rejected with TimeInPast.
    /// Game commands from later specs derive from this.
    /// </summary>
    public abstract class TimedCommand : Command
    {
        public long At { get; }

        protected TimedCommand(long at) { At = at; }

        /// <summary>Validates against the state at <see cref="At"/> and applies the effect.</summary>
        protected abstract CommandResult ApplyAt(Simulation sim);

        internal sealed override CommandResult Apply(Simulation sim)
        {
            if (At < sim.State.Clock.SimTime) return CommandResult.Reject(RejectReason.TimeInPast);
            sim.AdvanceLive(At);
            RejectReason conduct = Town.ElectionRules.Guard(sim, this);
            if (conduct != RejectReason.None) return CommandResult.Reject(conduct);
            return ApplyAt(sim);
        }

        /// <summary>
        /// Applies the effect at the current sim time from inside a pass, without advancing time or logging: a hand's
        /// standing orders reuse the player's commands this way (spec 006 §3.8). Deterministic from the state.
        /// </summary>
        internal CommandResult ApplyNow(Simulation sim) { return ApplyAt(sim); }
    }

    /// <summary>One accepted command and the sim time it was executed at.</summary>
    public readonly struct CommandLogEntry
    {
        public long SimTime { get; }
        public Command Command { get; }

        public CommandLogEntry(long simTime, Command command)
        {
            SimTime = simTime;
            Command = command;
        }
    }

    /// <summary>Every accepted command, in order (spec 001 §4). Input for replay; not part of the state hash.</summary>
    public sealed class CommandLog
    {
        private readonly List<CommandLogEntry> _entries = new List<CommandLogEntry>();

        public IReadOnlyList<CommandLogEntry> Entries { get { return _entries; } }

        /// <summary>
        /// The state at the last checkpoint, as a save file without a log (spec 007 §3.2): replay starts here, or from the new
        /// game while this is null. Not hashed: like the log, it's history, not state.
        /// </summary>
        public byte[] Base { get; internal set; }

        internal void Add(long simTime, Command command) { _entries.Add(new CommandLogEntry(simTime, command)); }

        /// <summary>A live Sync from <paramref name="fromWallUtc"/>: extends the last entry when it is the run just before it (spec 007 §3.2).</summary>
        internal void AddLive(long simTime, long fromWallUtc, long toWallUtc)
        {
            int last = _entries.Count - 1;
            if (last >= 0 && _entries[last].Command is LiveRun run && run.ToWallUtc == fromWallUtc)
            {
                // Entries are shared between clones: replace the run, never change it.
                _entries[last] = new CommandLogEntry(_entries[last].SimTime, new LiveRun(run.FromWallUtc, toWallUtc, run.SimSeconds + (toWallUtc - fromWallUtc)));
                return;
            }
            _entries.Add(new CommandLogEntry(simTime, new LiveRun(fromWallUtc, toWallUtc, toWallUtc - fromWallUtc)));
        }

        /// <summary>The checkpoint: the base becomes <paramref name="baseSave"/> and the log restarts empty.</summary>
        internal void Checkpoint(byte[] baseSave)
        {
            Base = baseSave;
            _entries.Clear();
        }

        internal CommandLog Clone()
        {
            var c = new CommandLog { Base = Base };
            c._entries.AddRange(_entries);
            return c;
        }
    }
}
