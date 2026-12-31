using Sim.Core.People;

namespace Sim.Core.Events
{
    /// <summary>The founder gave the district the road's share (spec 023 §3.3); it builds the road by <see cref="ReadyAt"/>.</summary>
    public sealed class RoadPetitioned : SimEvent
    {
        public long Share { get; }
        public long ReadyAt { get; }

        public RoadPetitioned(long simTime, long share, long readyAt) : base(simTime)
        {
            Share = share;
            ReadyAt = readyAt;
        }

        protected override string Describe() { return "RoadPetitioned(share=" + Share + ", ready=" + ReadyAt + ")"; }
    }

    /// <summary>The paved link road is finished: the road tier is better for every price (spec 023 §3.3).</summary>
    public sealed class RoadBuilt : SimEvent
    {
        public RoadBuilt(long simTime) : base(simTime) { }

        protected override string Describe() { return "RoadBuilt"; }
    }

    /// <summary>The highway junction is finished: the trader's transport is the highway tier, and the town earns terminal fees (spec 040 §3.5).</summary>
    public sealed class HighwayOpened : SimEvent
    {
        public HighwayOpened(long simTime) : base(simTime) { }

        protected override string Describe() { return "HighwayOpened"; }
    }

    /// <summary>You gave the district the clinic's share (spec 023 §3.1); it stands by <see cref="ReadyAt"/>.</summary>
    public sealed class ClinicStarted : SimEvent
    {
        public long Share { get; }
        public long ReadyAt { get; }

        public ClinicStarted(long simTime, long share, long readyAt) : base(simTime)
        {
            Share = share;
            ReadyAt = readyAt;
        }

        protected override string Describe() { return "ClinicStarted(share=" + Share + ", ready=" + ReadyAt + ")"; }
    }

    /// <summary>The clinic stands (spec 023 §3.1). With the quarters built the doctor is on his way.</summary>
    public sealed class ClinicBuilt : SimEvent
    {
        public ClinicBuilt(long simTime) : base(simTime) { }

        protected override string Describe() { return "ClinicBuilt"; }
    }

    /// <summary>You started the doctor's quarters (spec 023 §3.1), an asset of yours at <see cref="Cost"/>.</summary>
    public sealed class QuartersStarted : SimEvent
    {
        public long Cost { get; }
        public long ReadyAt { get; }

        public QuartersStarted(long simTime, long cost, long readyAt) : base(simTime)
        {
            Cost = cost;
            ReadyAt = readyAt;
        }

        protected override string Describe() { return "QuartersStarted(cost=" + Cost + ", ready=" + ReadyAt + ")"; }
    }

    /// <summary>The doctor's quarters stand (spec 023 §3.1).</summary>
    public sealed class QuartersBuilt : SimEvent
    {
        public QuartersBuilt(long simTime) : base(simTime) { }

        protected override string Describe() { return "QuartersBuilt"; }
    }

    /// <summary>The clinic and the quarters both stand: the doctor arrives by <see cref="ArrivesAt"/> (a migrant, or his successor).</summary>
    public sealed class DoctorComing : SimEvent
    {
        public long ArrivesAt { get; }

        public DoctorComing(long simTime, long arrivesAt) : base(simTime) { ArrivesAt = arrivesAt; }

        protected override string Describe() { return "DoctorComing(at=" + ArrivesAt + ")"; }
    }

    /// <summary>The doctor has moved into the quarters and the clinic opens its doors (spec 023 §3.1).</summary>
    public sealed class DoctorArrived : SimEvent
    {
        public long CitizenId { get; }
        public int People { get; }
        public bool Returned { get; }

        public DoctorArrived(long simTime, long citizenId, int people, bool returned) : base(simTime)
        {
            CitizenId = citizenId;
            People = people;
            Returned = returned;
        }

        protected override string Describe() { return "DoctorArrived(citizen=" + CitizenId + ", people=" + People + (Returned ? ", returned" : "") + ")"; }
    }

    /// <summary>Health's allowance went unpaid at <see cref="Closes"/> closes: at the last he leaves (spec 023 §3.9).</summary>
    public sealed class DoctorUnpaid : SimEvent
    {
        public int Closes { get; }
        public int Of { get; }

        public DoctorUnpaid(long simTime, int closes, int of) : base(simTime)
        {
            Closes = closes;
            Of = of;
        }

        protected override string Describe() { return "DoctorUnpaid(" + Closes + " of " + Of + ")"; }
    }

    /// <summary>The doctor left at the Township's unpaid close; the clinic covers nobody and the quarters stay reserved (spec 023 §3.9).</summary>
    public sealed class DoctorLeft : SimEvent
    {
        public DoctorLeft(long simTime) : base(simTime) { }

        protected override string Describe() { return "DoctorLeft"; }
    }

    /// <summary>One of the Town's gate goals is met for good (spec 036 §3.8).</summary>
    public sealed class TownGoalMet : SimEvent
    {
        /// <summary>A <c>TownGateRules</c> goal bit.</summary>
        public int Goal { get; }

        public TownGoalMet(long simTime, int goal) : base(simTime) { Goal = goal; }

        protected override string Describe() { return "TownGoalMet(" + Goal + ")"; }
    }

    /// <summary>One of the City's gate goals is met for good (spec 049 §3.6).</summary>
    public sealed class CityGoalMet : SimEvent
    {
        /// <summary>A <c>CityGateRules</c> goal bit.</summary>
        public int Goal { get; }

        public CityGoalMet(long simTime, int goal) : base(simTime) { Goal = goal; }

        protected override string Describe() { return "CityGoalMet(" + Goal + ")"; }
    }

    /// <summary>One of the Township's gate goals is met for good (spec 023 §3.4): <see cref="Goal"/> is a <c>TownshipGoal</c> bit.</summary>
    public sealed class GateGoalMet : SimEvent
    {
        public int Goal { get; }

        public GateGoalMet(long simTime, int goal) : base(simTime) { Goal = goal; }

        protected override string Describe() { return "GateGoalMet(" + Goal + ")"; }
    }

    /// <summary>The old village joined the town at the Township's unlock (spec 023 §3.5).</summary>
    public sealed class CohortJoined : SimEvent
    {
        public int Households { get; }
        public int People { get; }

        public CohortJoined(long simTime, int households, int people) : base(simTime)
        {
            Households = households;
            People = people;
        }

        protected override string Describe() { return "CohortJoined(" + Households + " households, " + People + " people)"; }
    }

    /// <summary>A household of the old village left after two closes under 35 (spec 023 §3.5).</summary>
    public sealed class CohortHouseholdLeft : SimEvent
    {
        public int Households { get; }

        public CohortHouseholdLeft(long simTime, int households) : base(simTime) { Households = households; }

        protected override string Describe() { return "CohortHouseholdLeft(" + Households + " left)"; }
    }

    /// <summary>The treasury commissioned a civic building (spec 023 §3.7): <see cref="Civic"/> is an index of <c>CivicDef</c>.</summary>
    public sealed class CivicBuilt : SimEvent
    {
        public int Civic { get; }

        public CivicBuilt(long simTime, int civic) : base(simTime) { Civic = civic; }

        protected override string Describe() { return "CivicBuilt " + Civic; }
    }

    /// <summary>One of the watchman's further posts was taken down (ADR 0380).</summary>
    public sealed class WatchPostTakenDown : SimEvent
    {
        public int Civic { get; }
        public int TileId { get; }

        public WatchPostTakenDown(long simTime, int civic, int tileId) : base(simTime) { Civic = civic; TileId = tileId; }

        protected override string Describe() { return "WatchPostTakenDown " + Civic + " at " + TileId; }
    }

    /// <summary>A utility now stands (spec 025 §3.1, US-144): <see cref="Utility"/> is an index of <c>UtilityDef</c>.</summary>
    public sealed class UtilityBuilt : SimEvent
    {
        public int Utility { get; }

        public UtilityBuilt(long simTime, int utility) : base(simTime) { Utility = utility; }

        protected override string Describe() { return "UtilityBuilt " + Utility; }
    }

    /// <summary>The grid replaced a standing generator: it is switched off and its upkeep and smoke stop (spec 025 §3.1).</summary>
    public sealed class GridConnected : SimEvent
    {
        public GridConnected(long simTime) : base(simTime) { }

        protected override string Describe() { return "GridConnected"; }
    }

    /// <summary>The treasury built a section of a ring lane (spec 025 §3.4): <see cref="Section"/> is an index of the map's lanes.</summary>
    public sealed class LaneBuilt : SimEvent
    {
        public int Section { get; }

        public LaneBuilt(long simTime, int section) : base(simTime) { Section = section; }

        protected override string Describe() { return "LaneBuilt " + Section; }
    }

    /// <summary>The Township opened the ring (spec 025 §3.4): the land past the village can be bought and built on.</summary>
    public sealed class RingOpened : SimEvent
    {
        public RingOpened(long simTime) : base(simTime) { }

        protected override string Describe() { return "RingOpened"; }
    }

    /// <summary>A post was advertised; a villager takes it at <see cref="At"/> (spec 023 §3.7).</summary>
    public sealed class PostAdvertised : SimEvent
    {
        public int Civic { get; }
        public long At { get; }

        public PostAdvertised(long simTime, int civic, long at) : base(simTime) { Civic = civic; At = at; }

        protected override string Describe() { return "PostAdvertised " + Civic + " " + At; }
    }

    /// <summary>A villager took a civic post (spec 023 §3.7).</summary>
    public sealed class PostFilled : SimEvent
    {
        public int Civic { get; }
        public PersonName Name { get; }

        public PostFilled(long simTime, int civic, PersonName name) : base(simTime) { Civic = civic; Name = name; }

        protected override string Describe() { return "PostFilled " + Civic + " " + Name; }
    }

    /// <summary>A civic post's wage went unpaid in full at a close; he leaves at the limit (spec 023 §3.7).</summary>
    public sealed class PostUnpaid : SimEvent
    {
        public int Civic { get; }
        public int Closes { get; }
        public int Limit { get; }

        public PostUnpaid(long simTime, int civic, int closes, int limit) : base(simTime) { Civic = civic; Closes = closes; Limit = limit; }

        protected override string Describe() { return "PostUnpaid " + Civic + " " + Closes + "/" + Limit; }
    }

    /// <summary>A civic post fell vacant (spec 023 §3.7): the villager left unpaid, or was let go.</summary>
    public sealed class PostVacated : SimEvent
    {
        public int Civic { get; }
        public PersonName Name { get; }
        public bool Unpaid { get; }

        public PostVacated(long simTime, int civic, PersonName name, bool unpaid) : base(simTime) { Civic = civic; Name = name; Unpaid = unpaid; }

        protected override string Describe() { return "PostVacated " + Civic + (Unpaid ? " unpaid" : " let go"); }
    }
}

namespace Sim.Core.Events
{
    /// <summary>A building began (spec 025 §3.2): <see cref="Owner"/> 0 yours, 1 the treasury's, 2 the builders'.</summary>
    public sealed class BuildStarted : SimEvent
    {
        public long ProjectId { get; }
        public string Kind { get; }
        public int Owner { get; }
        public int TileId { get; }

        public BuildStarted(long simTime, long projectId, string kind, int owner, int tileId) : base(simTime) { ProjectId = projectId; Kind = kind; Owner = owner; TileId = tileId; }

        protected override string Describe() { return "BuildStarted(" + ProjectId + ", " + Kind + ", owner=" + Owner + ", tile=" + TileId + ")"; }
    }

    /// <summary>A building is held: it is waiting for <see cref="Good"/> (0 bricks, 1 cement, 2 timber); raised once for each building (spec 025 §3.2).</summary>
    public sealed class BuildHeld : SimEvent
    {
        public long ProjectId { get; }
        public string Kind { get; }
        public int Owner { get; }
        public int TileId { get; }
        public int Good { get; }

        public BuildHeld(long simTime, long projectId, string kind, int owner, int tileId, int good) : base(simTime) { ProjectId = projectId; Kind = kind; Owner = owner; TileId = tileId; Good = good; }

        protected override string Describe() { return "BuildHeld(" + ProjectId + ", " + Kind + ", good=" + Good + ")"; }
    }

    /// <summary>A building is finished and its masons are paid (spec 025 §3.2).</summary>
    public sealed class BuildFinished : SimEvent
    {
        public long ProjectId { get; }
        public string Kind { get; }
        public int Owner { get; }
        public int TileId { get; }

        public BuildFinished(long simTime, long projectId, string kind, int owner, int tileId) : base(simTime) { ProjectId = projectId; Kind = kind; Owner = owner; TileId = tileId; }

        protected override string Describe() { return "BuildFinished(" + ProjectId + ", " + Kind + ", owner=" + Owner + ", tile=" + TileId + ")"; }
    }

    /// <summary>The town was read at a close (spec 026 §3.4, §3.5, §3.6): the mean of the five reputation scores, crime and the inequality ratio (whole units; known only from 10 households).</summary>
    public sealed class ReputationRead : SimEvent
    {
        public long Mean { get; }
        public long Crime { get; }
        public bool RatioKnown { get; }
        public long Ratio { get; }

        public ReputationRead(long simTime, long mean, long crime, bool ratioKnown, long ratio) : base(simTime)
        {
            Mean = mean;
            Crime = crime;
            RatioKnown = ratioKnown;
            Ratio = ratio;
        }

        protected override string Describe() { return "ReputationRead(mean " + Mean + ", crime " + Crime + (RatioKnown ? ", ratio " + Ratio : "") + ")"; }
    }

    /// <summary>Your households raised a petition at a close (spec 026 §3.2): its topic, the side of the town and how many families.</summary>
    public sealed class PetitionRaised : SimEvent
    {
        public int Id { get; }
        public int Topic { get; }
        public int Side { get; }
        public int Households { get; }

        public PetitionRaised(long simTime, int id, int topic, int side, int households) : base(simTime) { Id = id; Topic = topic; Side = side; Households = households; }

        protected override string Describe() { return "PetitionRaised(" + Id + ", topic " + Topic + ", side " + Side + ", " + Households + " families)"; }
    }

    /// <summary>A petition ended (spec 026 §3.2): done, kept, declined, ignored or broken, and what it did to approval.</summary>
    public sealed class PetitionEnded : SimEvent
    {
        public int Id { get; }
        public int Topic { get; }
        public Town.PetitionStatus Status { get; }
        public int Points { get; }

        public PetitionEnded(long simTime, int id, int topic, Town.PetitionStatus status, int points) : base(simTime) { Id = id; Topic = topic; Status = status; Points = points; }

        protected override string Describe() { return "PetitionEnded(" + Id + ", topic " + Topic + ", " + Status + ", approval " + Points + ")"; }
    }

    /// <summary>The coming close will break a promise, or end a petition nobody answered, unless something is done (ADR 0336): sent two days and one day before it.</summary>
    public sealed class PetitionDue : SimEvent
    {
        public int Id { get; }
        public int Topic { get; }
        public bool Promised { get; }
        public int Days { get; }

        public PetitionDue(long simTime, int id, int topic, bool promised, int days) : base(simTime) { Id = id; Topic = topic; Promised = promised; Days = days; }

        protected override string Describe() { return "PetitionDue(" + Id + ", topic " + Topic + (Promised ? ", promised" : ", unanswered") + ", " + Days + " days)"; }
    }

    /// <summary>Approval moved (spec 026 §3.3): at a close, when a petition was answered between closes, or when you declined one.</summary>
    public sealed class ApprovalMoved : SimEvent
    {
        public long From { get; }
        public long To { get; }

        public ApprovalMoved(long simTime, long from, long to) : base(simTime) { From = from; To = to; }

        protected override string Describe() { return "ApprovalMoved(" + From + " to " + To + ")"; }
    }

    /// <summary>A festival was scheduled (spec 026 §3.1): its kind (a season), venue, who paid, the day and the cost.</summary>
    public sealed class FestivalScheduled : SimEvent
    {
        public int Kind { get; }
        public int Venue { get; }
        public int Payer { get; }
        public long Day { get; }
        public long Cost { get; }

        public FestivalScheduled(long simTime, int kind, int venue, int payer, long day, long cost) : base(simTime) { Kind = kind; Venue = venue; Payer = payer; Day = day; Cost = cost; }

        protected override string Describe() { return "FestivalScheduled(kind " + Kind + ", venue " + Venue + ", payer " + Payer + ", day " + Day + ", cost " + Cost + ")"; }
    }

    /// <summary>A festival's day is over (spec 026 §3.1): kept in the record, and for the Chronicle (spec 029).</summary>
    public sealed class FestivalHeld : SimEvent
    {
        public int Kind { get; }
        public int Venue { get; }
        public int Payer { get; }
        public long Day { get; }
        public long Cost { get; }

        public FestivalHeld(long simTime, int kind, int venue, int payer, long day, long cost) : base(simTime) { Kind = kind; Venue = venue; Payer = payer; Day = day; Cost = cost; }

        protected override string Describe() { return "FestivalHeld(kind " + Kind + ", venue " + Venue + ", payer " + Payer + ", day " + Day + ", cost " + Cost + ")"; }
    }
}

namespace Sim.Core.Events
{
    /// <summary>The district sanctioned a road's paving after its wait (spec 039 §3.1): <see cref="Road"/> is an index of <c>roads.json</c>.</summary>
    public sealed class RoadSanctioned : SimEvent
    {
        public int Road { get; }

        public RoadSanctioned(long simTime, int road) : base(simTime) { Road = road; }

        protected override string Describe() { return "RoadSanctioned " + Road; }
    }

    /// <summary>One of the six roads was paved (spec 039 §3.1).</summary>
    public sealed class RoadPaved : SimEvent
    {
        public int Road { get; }

        public RoadPaved(long simTime, int road) : base(simTime) { Road = road; }

        protected override string Describe() { return "RoadPaved " + Road; }
    }

    /// <summary>A road was resurfaced: its renewal paid at a close, or <i>Repair now</i> finished (spec 039 §3.2).</summary>
    public sealed class RoadRenewed : SimEvent
    {
        public int Road { get; }

        public RoadRenewed(long simTime, int road) : base(simTime) { Road = road; }

        protected override string Describe() { return "RoadRenewed " + Road; }
    }

    /// <summary>A road dropped a step (spec 039 §3.2): <see cref="Condition"/> is the new <c>RoadCondition</c>, <see cref="Why"/> 1 for unpaid upkeep, 2 for an unpaid renewal; <see cref="Held"/> when the step was held while you were away.</summary>
    public sealed class RoadWorn : SimEvent
    {
        public int Road { get; }
        public int Condition { get; }
        public int Why { get; }
        public bool Held { get; }

        public RoadWorn(long simTime, int road, int condition, int why, bool held) : base(simTime) { Road = road; Condition = condition; Why = why; Held = held; }

        protected override string Describe() { return "RoadWorn " + Road + " " + Condition + " " + Why + (Held ? " held" : ""); }
    }

    /// <summary>One of the six roads is clear (0), busy (1) or jammed (2) now (spec 053 §3.5); <see cref="Worse"/> when it filled.</summary>
    public sealed class TrafficChanged : SimEvent
    {
        public int Road { get; }
        public int Step { get; }
        public bool Worse { get; }

        public TrafficChanged(long simTime, int road, int step, bool worse) : base(simTime) { Road = road; Step = step; Worse = worse; }

        protected override string Describe() { return "TrafficChanged(" + Road + "," + Step + ")"; }
    }

    public enum TrafficPoliceChange { Posted, Started, Stopped, Unpaid }

    /// <summary>Traffic police were posted on a road, took their places, were stopped, or left because the town couldn't pay them (ADR 0381).</summary>
    public sealed class TrafficPoliceChanged : SimEvent
    {
        public int Road { get; }
        public TrafficPoliceChange How { get; }

        public TrafficPoliceChanged(long simTime, int road, TrafficPoliceChange how) : base(simTime) { Road = road; How = how; }

        protected override string Describe() { return "TrafficPoliceChanged(" + Road + " " + How + ")"; }
    }

    /// <summary>One of the six roads is an avenue now (spec 053 §3.6).</summary>
    public sealed class AvenueOpened : SimEvent
    {
        public int Road { get; }

        public AvenueOpened(long simTime, int road) : base(simTime) { Road = road; }

        protected override string Describe() { return "AvenueOpened(" + Road + ")"; }
    }

    /// <summary>The district's police station (0) or fire station (1) opened with its staff (spec 043 §3.1).</summary>
    public sealed class StationOpened : SimEvent
    {
        public int Station { get; }

        public StationOpened(long simTime, int station) : base(simTime) { Station = station; }

        protected override string Describe() { return "StationOpened(" + Station + ")"; }
    }

    /// <summary>The solar park works (spec 049 §3.4).</summary>
    public sealed class SolarParkOpened : SimEvent
    {
        public SolarParkOpened(long simTime) : base(simTime) { }

        protected override string Describe() { return "SolarParkOpened"; }
    }

    /// <summary>The hospital opened (spec 049 §3.3).</summary>
    public sealed class HospitalOpened : SimEvent
    {
        public HospitalOpened(long simTime) : base(simTime) { }

        protected override string Describe() { return "HospitalOpened"; }
    }

    /// <summary>The college opened (spec 049 §3.2): no scholarship is offered from now, and those on offer (<see cref="Withdrawn"/>) are gone.</summary>
    public sealed class CollegeOpened : SimEvent
    {
        public int Withdrawn { get; }

        public CollegeOpened(long simTime, int withdrawn) : base(simTime) { Withdrawn = withdrawn; }

        protected override string Describe() { return "CollegeOpened(withdrawn=" + Withdrawn + ")"; }
    }

    /// <summary>A child of yours finished the college (spec 049 §3.5).</summary>
    public sealed class ChildGraduated : SimEvent
    {
        public long CitizenId { get; }
        public Town.ScholarSubject Subject { get; }

        public ChildGraduated(long simTime, long citizenId, Town.ScholarSubject subject) : base(simTime) { CitizenId = citizenId; Subject = subject; }

        protected override string Describe() { return "ChildGraduated(" + CitizenId + ", " + Subject + ")"; }
    }

    /// <summary>A child of yours came home from the college with nothing finished: the fee couldn't be paid (spec 049 §3.5).</summary>
    public sealed class ChildCameHome : SimEvent
    {
        public long CitizenId { get; }

        public ChildCameHome(long simTime, long citizenId) : base(simTime) { CitizenId = citizenId; }

        protected override string Describe() { return "ChildCameHome(" + CitizenId + ")"; }
    }

    /// <summary>A public building was enlarged (spec 047 §3.5): the building as <c>RepairRules</c> counts them, and what it serves from now.</summary>
    public sealed class BuildingEnlarged : SimEvent
    {
        public int Building { get; }
        public int Places { get; }

        public BuildingEnlarged(long simTime, int building, int places) : base(simTime) { Building = building; Places = places; }

        protected override string Describe() { return "BuildingEnlarged(" + Town.RepairRules.Ids[Building] + " " + Places + ")"; }
    }

    /// <summary>The river turned: 0 clean, 1 murky, 2 foul (spec 042 §3.6).</summary>
    public sealed class RiverTurned : SimEvent
    {
        public int State { get; }

        public RiverTurned(long simTime, int state) : base(simTime) { State = state; }

        protected override string Describe() { return "RiverTurned(" + State + ")"; }
    }
}
