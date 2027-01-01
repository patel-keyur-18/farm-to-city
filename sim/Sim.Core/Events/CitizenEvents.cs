using Sim.Core.People;

namespace Sim.Core.Events
{
    /// <summary>A family house was started (spec 014 §3.4).</summary>
    public sealed class FamilyHouseStarted : SimEvent
    {
        public long ConstructionId { get; }
        public int TileId { get; }
        public long Cost { get; }
        public long ReadyAt { get; }

        public FamilyHouseStarted(long simTime, long constructionId, int tileId, long cost, long readyAt) : base(simTime)
        {
            ConstructionId = constructionId;
            TileId = tileId;
            Cost = cost;
            ReadyAt = readyAt;
        }

        protected override string Describe() { return "FamilyHouseStarted(id=" + ConstructionId + ", tile=" + TileId + ", cost=" + Cost + ")"; }
    }

    /// <summary>A family house is finished (spec 014 §3.4).</summary>
    public sealed class FamilyHouseBuilt : SimEvent
    {
        public long BuildingId { get; }
        public int TileId { get; }

        public FamilyHouseBuilt(long simTime, long buildingId, int tileId) : base(simTime)
        {
            BuildingId = buildingId;
            TileId = tileId;
        }

        protected override string Describe() { return "FamilyHouseBuilt(building=" + BuildingId + ", tile=" + TileId + ")"; }
    }

    /// <summary>A family house is being made pucca (spec 024 §3.7, US-152): yours (<see cref="Owner"/> 0) or a builder's (1).</summary>
    public sealed class HouseUpgradeStarted : SimEvent
    {
        public long BuildingId { get; }
        public int TileId { get; }
        public int Owner { get; }

        public HouseUpgradeStarted(long simTime, long buildingId, int tileId, int owner) : base(simTime)
        {
            BuildingId = buildingId;
            TileId = tileId;
            Owner = owner;
        }

        protected override string Describe() { return "HouseUpgradeStarted(building=" + BuildingId + ", tile=" + TileId + ", owner=" + Owner + ")"; }
    }

    /// <summary>A family house is pucca now (spec 024 §3.7, US-152).</summary>
    public sealed class HouseUpgraded : SimEvent
    {
        public long BuildingId { get; }
        public int TileId { get; }
        public int Owner { get; }

        public HouseUpgraded(long simTime, long buildingId, int tileId, int owner) : base(simTime)
        {
            BuildingId = buildingId;
            TileId = tileId;
            Owner = owner;
        }

        protected override string Describe() { return "HouseUpgraded(building=" + BuildingId + ", tile=" + TileId + ", owner=" + Owner + ")"; }
    }

    /// <summary>A household's lease was renewed (spec 014 §3.14, US-240): at the player's answer or, with none, the market rise.</summary>
    public sealed class LeaseRenewed : SimEvent
    {
        public long HouseholdId { get; }
        public long OldRent { get; }
        public long NewRent { get; }
        public LeaseChoice Choice { get; }
        public bool Answered { get; }

        public LeaseRenewed(long simTime, long householdId, long oldRent, long newRent, LeaseChoice choice, bool answered) : base(simTime)
        {
            HouseholdId = householdId;
            OldRent = oldRent;
            NewRent = newRent;
            Choice = choice;
            Answered = answered;
        }

        protected override string Describe() { return "LeaseRenewed(household=" + HouseholdId + ", " + OldRent + "→" + NewRent + ", " + Choice + (Answered ? ", answered" : ", default") + ")"; }
    }

    /// <summary>A lease enters its last season and a renewal card is due (spec 014 §3.14, US-240): the households asked, in id order, one event for the close.</summary>
    public sealed class LeasesOffered : SimEvent
    {
        public System.Collections.Generic.IReadOnlyList<long> HouseholdIds { get; }

        public LeasesOffered(long simTime, System.Collections.Generic.IReadOnlyList<long> householdIds) : base(simTime) { HouseholdIds = householdIds; }

        protected override string Describe() { return "LeasesOffered(" + string.Join(",", HouseholdIds) + ")"; }
    }

    /// <summary>A household paid the season's rent (spec 014 §3.4), Cr 4200.</summary>
    public sealed class RentPaid : SimEvent
    {
        public long HouseholdId { get; }
        public long Amount { get; }

        public RentPaid(long simTime, long householdId, long amount) : base(simTime)
        {
            HouseholdId = householdId;
            Amount = amount;
        }

        protected override string Describe() { return "RentPaid(household=" + HouseholdId + ", amount=" + Amount + ")"; }
    }

    /// <summary>A household couldn't pay the season's rent and is <see cref="Behind"/> seasons behind (spec 014 §3.4).</summary>
    public sealed class RentMissed : SimEvent
    {
        public long HouseholdId { get; }
        public long Amount { get; }
        public int Behind { get; }

        public RentMissed(long simTime, long householdId, long amount, int behind) : base(simTime)
        {
            HouseholdId = householdId;
            Amount = amount;
            Behind = behind;
        }

        protected override string Describe() { return "RentMissed(household=" + HouseholdId + ", amount=" + Amount + ", behind=" + Behind + ")"; }
    }

    /// <summary>A household left the town (spec 014 §3.10, §3.13).</summary>
    public sealed class HouseholdLeft : SimEvent
    {
        public long HouseholdId { get; }
        public int People { get; }
        public LeaveReason Reason { get; }

        /// <summary>Its first member's name (index into the names): the household is gone from the town when the event is read.</summary>
        public PersonName Name { get; }

        public HouseholdLeft(long simTime, long householdId, int people, LeaveReason reason, PersonName name) : base(simTime)
        {
            HouseholdId = householdId;
            Name = name;
            People = people;
            Reason = reason;
        }

        protected override string Describe() { return "HouseholdLeft(household=" + HouseholdId + ", people=" + People + ", " + Reason + ")"; }
    }

    /// <summary>A baby was born to a household (spec 014 §3.9).</summary>
    public sealed class CitizenBorn : SimEvent
    {
        public long CitizenId { get; }
        public PersonName Name { get; }
        public bool Female { get; }
        public long HouseholdId { get; }
        public long MotherId { get; }

        public CitizenBorn(long simTime, long citizenId, PersonName name, bool female, long householdId, long motherId) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            Female = female;
            HouseholdId = householdId;
            MotherId = motherId;
        }

        protected override string Describe() { return "CitizenBorn(citizen=" + CitizenId + ", household=" + HouseholdId + ")"; }
    }

    /// <summary>
    /// A citizen married (spec 014 §3.9, ADR 0070): a son's bride moved in (<see cref="SpouseId"/>; into a free house when
    /// <see cref="HomeHouseholdId"/> differs from <see cref="HouseholdId"/>), or a daughter moved to her husband's village.
    /// </summary>
    public sealed class CitizenMarried : SimEvent
    {
        public long CitizenId { get; }

        /// <summary>Index into the names: a daughter who married away may be gone from the town when the event is read.</summary>
        public PersonName Name { get; }
        public bool MovedAway { get; }
        public long SpouseId { get; }

        /// <summary>The bride's home village, or the one the daughter moved to.</summary>
        public int Village { get; }

        /// <summary>The parents' household, and the household the couple lives in.</summary>
        public long HouseholdId { get; }
        public long HomeHouseholdId { get; }

        public CitizenMarried(long simTime, long citizenId, PersonName name, bool movedAway, long spouseId, int village, long householdId, long homeHouseholdId) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            MovedAway = movedAway;
            SpouseId = spouseId;
            Village = village;
            HouseholdId = householdId;
            HomeHouseholdId = homeHouseholdId;
        }

        protected override string Describe()
        {
            return "CitizenMarried(citizen=" + CitizenId + ", away=" + MovedAway + ", spouse=" + SpouseId + ", home=" + HomeHouseholdId + ")";
        }
    }

    /// <summary>An elder passed away peacefully (spec 014 §3.9); <see cref="HouseEmpty"/> when they lived alone.</summary>
    public sealed class CitizenDied : SimEvent
    {
        public long CitizenId { get; }

        /// <summary>Index into the names: they may be gone from the record when the event is read.</summary>
        public PersonName Name { get; }
        public bool Female { get; }
        public int Age { get; }
        public long HouseholdId { get; }
        public bool HouseEmpty { get; }

        public CitizenDied(long simTime, long citizenId, PersonName name, bool female, int age, long householdId, bool houseEmpty) : base(simTime)
        {
            CitizenId = citizenId;
            Name = name;
            Female = female;
            Age = age;
            HouseholdId = householdId;
            HouseEmpty = houseEmpty;
        }

        protected override string Describe() { return "CitizenDied(citizen=" + CitizenId + ", age=" + Age + ", household=" + HouseholdId + ")"; }
    }

    /// <summary>A free family house is offered to a hand living alone (spec 014 §3.13): a card, Yes / Not now.</summary>
    public sealed class FamilyRequest : SimEvent
    {
        public long HandId { get; }
        public long HouseId { get; }

        public FamilyRequest(long simTime, long handId, long houseId) : base(simTime)
        {
            HandId = handId;
            HouseId = houseId;
        }

        protected override string Describe() { return "FamilyRequest(hand=" + HandId + ", house=" + HouseId + ")"; }
    }

    /// <summary>A family moved into a family house (spec 014 §3.10): strangers, or a hand's own family (<see cref="HandId"/> not 0).</summary>
    public sealed class FamilyMovedIn : SimEvent
    {
        public long HouseholdId { get; }
        public long HouseId { get; }
        public int People { get; }

        /// <summary>The man's name, or the hand's (index into the names).</summary>
        public PersonName Name { get; }
        public long HandId { get; }

        public FamilyMovedIn(long simTime, long householdId, long houseId, int people, PersonName name, long handId) : base(simTime)
        {
            HouseholdId = householdId;
            HouseId = houseId;
            People = people;
            Name = name;
            HandId = handId;
        }

        protected override string Describe() { return "FamilyMovedIn(household=" + HouseholdId + ", house=" + HouseId + ", people=" + People + ", hand=" + HandId + ")"; }
    }

    /// <summary>A business was founded and is being built (spec 016 §3.3).</summary>
    public sealed class BusinessFounded : SimEvent
    {
        public long BusinessId { get; }
        public string TypeId { get; }
        public int TileId { get; }
        public long Capital { get; }

        public BusinessFounded(long simTime, long businessId, string typeId, int tileId, long capital) : base(simTime)
        {
            BusinessId = businessId;
            TypeId = typeId;
            TileId = tileId;
            Capital = capital;
        }

        protected override string Describe() { return "BusinessFounded(id=" + BusinessId + ", " + TypeId + ", tile=" + TileId + ", capital=" + Capital + ")"; }
    }

    /// <summary>A business is built and open, with its worker (spec 016 §3.3, §3.6).</summary>
    public sealed class BusinessOpened : SimEvent
    {
        public long BusinessId { get; }
        public Business.WorkerKind Worker { get; }
        public long CitizenId { get; }

        public BusinessOpened(long simTime, long businessId, Business.WorkerKind worker, long citizenId) : base(simTime)
        {
            BusinessId = businessId;
            Worker = worker;
            CitizenId = citizenId;
        }

        protected override string Describe() { return "BusinessOpened(id=" + BusinessId + ", " + Worker + ", citizen=" + CitizenId + ")"; }
    }

    /// <summary>An hour's work at a business (spec 016 §3.4): the area's grain ground and the founder's own input, grams.</summary>
    /// <summary>A shop's or restaurant's team grew or shrank (ADR 0387).</summary>
    public sealed class HelpersChanged : SimEvent
    {
        public long BusinessId { get; }

        /// <summary>Everybody who works there now, its first worker included.</summary>
        public int Team { get; }
        public HelperChange How { get; }

        public HelpersChanged(long simTime, long businessId, int team, HelperChange how) : base(simTime)
        {
            BusinessId = businessId;
            Team = team;
            How = how;
        }

        protected override string Describe() { return "helpers " + How + " at " + BusinessId + ", team " + Team; }
    }

    /// <summary>Why a shop's team changed (ADR 0387).</summary>
    public enum HelperChange { Hired = 0, LetGo = 1, Unpaid = 2 }

    /// <summary>A crew's posts filled or emptied (spec 038 §3.1): the posts in all and your townspeople in them.</summary>
    public sealed class CrewChanged : SimEvent
    {
        public long BusinessId { get; }
        public int Posts { get; }
        public int FromTown { get; }

        public CrewChanged(long simTime, long businessId, int posts, int fromTown) : base(simTime)
        {
            BusinessId = businessId;
            Posts = posts;
            FromTown = fromTown;
        }

        protected override string Describe() { return "CrewChanged(id=" + BusinessId + ", posts=" + Posts + ", town=" + FromTown + ")"; }
    }

    /// <summary>A shop you let to has opened in the mall (spec 051 §3.2).</summary>
    public sealed class TenantMovedIn : SimEvent
    {
        public long BusinessId { get; }
        public long TenantId { get; }
        public string Name { get; }

        public TenantMovedIn(long simTime, long businessId, long tenantId, string name) : base(simTime) { BusinessId = businessId; TenantId = tenantId; Name = name; }

        protected override string Describe() { return "TenantMovedIn(" + BusinessId + "," + TenantId + ")"; }
    }

    /// <summary>A shop has left the mall at its lease's end: you let it go, or its rent was more than it could carry (spec 051 §3.2, §3.3).</summary>
    public sealed class TenantLeft : SimEvent
    {
        public long BusinessId { get; }
        public long TenantId { get; }
        public string Name { get; }
        public bool CouldNotPay { get; }

        public TenantLeft(long simTime, long businessId, long tenantId, string name, bool couldNotPay) : base(simTime) { BusinessId = businessId; TenantId = tenantId; Name = name; CouldNotPay = couldNotPay; }

        protected override string Describe() { return "TenantLeft(" + BusinessId + "," + TenantId + "," + CouldNotPay + ")"; }
    }

    /// <summary>A mall tenant's lease ends with the season that has just begun: renew it or let them go (spec 051 §3.2).</summary>
    public sealed class LeaseEnding : SimEvent
    {
        public long BusinessId { get; }
        public long TenantId { get; }
        public string Name { get; }

        public LeaseEnding(long simTime, long businessId, long tenantId, string name) : base(simTime) { BusinessId = businessId; TenantId = tenantId; Name = name; }

        protected override string Describe() { return "LeaseEnding(" + BusinessId + "," + TenantId + ")"; }
    }

    /// <summary>A client of the IT firm has walked away: its desks on projects earn nothing this season (spec 051 §3.5).</summary>
    public sealed class ClientLeft : SimEvent
    {
        public long BusinessId { get; }
        public int Desks { get; }

        public ClientLeft(long simTime, long businessId, int desks) : base(simTime) { BusinessId = businessId; Desks = desks; }

        protected override string Describe() { return "ClientLeft(" + BusinessId + "," + Desks + ")"; }
    }

    /// <summary>A textile mill has its own cleaning plant (spec 050 §3.6); the river's load falls from the next close.</summary>
    public sealed class CleaningPlantBuilt : SimEvent
    {
        public long BusinessId { get; }
        public long Cost { get; }

        public CleaningPlantBuilt(long simTime, long businessId, long cost) : base(simTime) { BusinessId = businessId; Cost = cost; }

        protected override string Describe() { return "CleaningPlantBuilt(" + BusinessId + "," + Cost + ")"; }
    }

    /// <summary>The food plant stopped for want of the grid (spec 042 §3.2): the first idle hour after a working one. The crew is paid all the same.</summary>
    public sealed class PlantIdle : SimEvent
    {
        public long BusinessId { get; }

        public PlantIdle(long simTime, long businessId) : base(simTime) { BusinessId = businessId; }

        protected override string Describe() { return "PlantIdle(" + BusinessId + ")"; }
    }

    /// <summary>The rice and oil mill's day, settled at 18:00 (spec 038 §3.3): bought grain in grams, the sales and what they left before wages.</summary>
    public sealed class MillSettled : SimEvent
    {
        public long BusinessId { get; }
        public long BoughtGrams { get; }
        public long Sales { get; }
        public long Margin { get; }

        public MillSettled(long simTime, long businessId, long boughtGrams, long sales, long margin) : base(simTime)
        {
            BusinessId = businessId;
            BoughtGrams = boughtGrams;
            Sales = sales;
            Margin = margin;
        }

        protected override string Describe() { return "MillSettled(id=" + BusinessId + ", bought=" + BoughtGrams + ", sales=" + Sales + ", margin=" + Margin + ")"; }
    }

    public sealed class BusinessWorked : SimEvent
    {
        public long BusinessId { get; }
        public long AreaGrams { get; }
        public long OwnGrams { get; }

        public BusinessWorked(long simTime, long businessId, long areaGrams, long ownGrams) : base(simTime)
        {
            BusinessId = businessId;
            AreaGrams = areaGrams;
            OwnGrams = ownGrams;
        }

        protected override string Describe() { return "BusinessWorked(id=" + BusinessId + ", area=" + AreaGrams + ", own=" + OwnGrams + ")"; }
    }

    /// <summary>A business couldn't pay its worker's wage at the close, even on its overdraft: the worker left (spec 016 §3.10).</summary>
    public sealed class WagesMissed : SimEvent
    {
        public long BusinessId { get; }
        public long Wage { get; }

        public WagesMissed(long simTime, long businessId, long wage) : base(simTime)
        {
            BusinessId = businessId;
            Wage = wage;
        }

        protected override string Describe() { return "WagesMissed(id=" + BusinessId + ", wage=" + Wage + ")"; }
    }

    /// <summary>
    /// A business closed (spec 016 §3.10): what came back to you, and what it still owed that became your loan (you guaranteed it).
    /// </summary>
    public sealed class BusinessClosed : SimEvent
    {
        public long BusinessId { get; }
        public string TypeId { get; }
        public long ToYou { get; }
        public long Guaranteed { get; }

        public BusinessClosed(long simTime, long businessId, string typeId, long toYou, long guaranteed) : base(simTime)
        {
            BusinessId = businessId;
            TypeId = typeId;
            ToYou = toYou;
            Guaranteed = guaranteed;
        }

        protected override string Describe() { return "BusinessClosed(id=" + BusinessId + ", " + TypeId + ", toYou=" + ToYou + ", guaranteed=" + Guaranteed + ")"; }
    }

    /// <summary>One big building of 16 flats stands on an acre (spec 047 §5), yours (0) or a builder's (1).</summary>
    public sealed class BigBuildingDone : SimEvent
    {
        public long BuildingId { get; }
        public int TileId { get; }
        public int Owner { get; }

        public BigBuildingDone(long simTime, long buildingId, int tileId, int owner) : base(simTime) { BuildingId = buildingId; TileId = tileId; Owner = owner; }

        protected override string Describe() { return "BigBuildingDone(building=" + BuildingId + ", tile=" + TileId + ", owner=" + Owner + ")"; }
    }

    /// <summary>A pucca house was divided into flats or joined into one (spec 037 §5).</summary>
    public sealed class HouseLayoutSet : SimEvent
    {
        public long BuildingId { get; }
        public int Layout { get; }

        public HouseLayoutSet(long simTime, long buildingId, int layout) : base(simTime) { BuildingId = buildingId; Layout = layout; }

        protected override string Describe() { return "HouseLayoutSet(building=" + BuildingId + ", layout=" + Layout + ")"; }
    }

    /// <summary>A family moved out while its home is worked on: to an empty home (<see cref="ToBuildingId"/>), or 0 to relatives (spec 037 §3.3).</summary>
    public sealed class HouseholdMovedOut : SimEvent
    {
        public long HouseholdId { get; }
        public long ToBuildingId { get; }
        public bool Yours { get; }

        public HouseholdMovedOut(long simTime, long householdId, long toBuildingId, bool yours) : base(simTime)
        {
            HouseholdId = householdId;
            ToBuildingId = toBuildingId;
            Yours = yours;
        }

        protected override string Describe() { return "HouseholdMovedOut(household=" + HouseholdId + ", to=" + ToBuildingId + ", yours=" + Yours + ")"; }
    }

    /// <summary>The works are done and the family is home again.</summary>
    public sealed class HouseholdMovedBack : SimEvent
    {
        public long HouseholdId { get; }
        public long BuildingId { get; }

        public HouseholdMovedBack(long simTime, long householdId, long buildingId) : base(simTime) { HouseholdId = householdId; BuildingId = buildingId; }

        protected override string Describe() { return "HouseholdMovedBack(household=" + HouseholdId + ", building=" + BuildingId + ")"; }
    }
}
