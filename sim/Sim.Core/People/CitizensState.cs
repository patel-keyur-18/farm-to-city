using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.People
{
    /// <summary>What a member of the founder's family does with the day (spec 035 §3.3, §3.6).</summary>
    public enum FamilyWork
    {
        Fields = 0,
        Outside = 1,

        /// <summary>The wife only (G3): no hours on the fields.</summary>
        Home = 2,
    }

    /// <summary>A citizen's work (spec 014 §3.6).</summary>
    public enum CitizenJob
    {
        None = 0,

        /// <summary>The founder's resident hand: <see cref="Citizen.HandId"/>.</summary>
        Hand = 1,

        /// <summary>A day labourer in the region on about half the days (§3.6).</summary>
        Outside = 2,

        Retired = 3,

        /// <summary>Works at one of the founder's businesses: <see cref="Citizen.Employer"/> (spec 016 §3.6). A town job.</summary>
        Business = 4,

        /// <summary>Works your plough or tractor (spec 044 §3.2). A town job.</summary>
        Machine = 5,
    }

    /// <summary>Living in town, or kept in the family tree after leaving it (§3.3).</summary>
    public enum CitizenGone
    {
        Here = 0,
        Died = 1,
        Left = 2,

        /// <summary>A daughter who married into her husband's village (ADR 0070).</summary>
        MarriedAway = 3,
    }

    /// <summary>What a story line on the citizen card tells (§3.3).</summary>
    public enum StoryKind
    {
        Arrived = 0,
        Hired = 1,
        Married = 2,
        ChildBorn = 3,
        Retired = 4,
        Died = 5,
        Left = 6,
        Born = 7,
        MarriedAway = 8,
    }

    /// <summary>One line of a citizen's story: what, when, and who else (a spouse, a child), or 0.</summary>
    public readonly struct StoryLine
    {
        public StoryKind Kind { get; }
        public long At { get; }
        public long Other { get; }

        public StoryLine(StoryKind kind, long at, long other)
        {
            Kind = kind;
            At = at;
            Other = other;
        }
    }

    /// <summary>A person living on the founder's land (spec 014 §3.3), or one kept in the family tree after they went.</summary>
    public sealed class Citizen
    {
        public long Id { get; internal set; }

        /// <summary>First and family name (spec 048).</summary>
        public PersonName Name { get; internal set; }
        public bool Female { get; internal set; }

        /// <summary>The season index (t ÷ S) at which they were 0: age = (season − born) × lifeYearsPerSeason (§3.2). Negative for adults who arrived.</summary>
        public long BornSeason { get; internal set; }
        public long HouseholdId { get; internal set; }

        /// <summary>0 none, 1 primary (§3.3), 2 an adult class (spec 018 §3.2), 3 secondary (spec 036 §3.6), 4 a graduate of the college (spec 049 §3.2): literate when above 0.</summary>
        public int Education { get; internal set; }

        /// <summary>Seasons at the village's school (spec 018 §3.2, schema 15): literate after <c>primaryYears</c>.</summary>
        public int SchoolYears { get; internal set; }

        /// <summary>Seasons at the secondary school (spec 036 §3.6, schema 37): <c>Education</c> 3 after <c>years</c> of them.</summary>
        public int SecondaryYears { get; internal set; }

        /// <summary>Seasons left at the college (spec 049 §3.2, schema 44), 0 when not studying there; and what they study to be, or became.</summary>
        public int CollegeLeft { get; internal set; }
        public Town.ScholarSubject Subject { get; internal set; }

        public bool Literate { get { return Education > 0; } }

        /// <summary>Farming 0–100. A hand's own record (<see cref="Hand.Skill"/>) is the live one while he works for you.</summary>
        public Fixed Skill { get; internal set; }

        /// <summary>Crafting 0–100 (spec 015 §3.4, schema 11): the miller's and the baker's skill. A worker's own record is the live one while they work.</summary>
        public Fixed Crafting { get; internal set; }
        public int Trait1 { get; internal set; }
        public int Trait2 { get; internal set; }

        /// <summary>0.5–1.0 (§3.3).</summary>
        public Fixed Health { get; internal set; }
        public CitizenJob Job { get; internal set; }

        /// <summary>The <see cref="Hand"/> id while <see cref="Job"/> is Hand, else 0.</summary>
        public long HandId { get; internal set; }

        // Family by id (0 = unknown or none, §3.3).
        public long Father { get; internal set; }
        public long Mother { get; internal set; }
        public long Spouse { get; internal set; }

        /// <summary>The business they work at while <see cref="Job"/> is Business, else 0 (schema 10).</summary>
        public long Employer { get; internal set; }

        /// <summary>The home village they came from or went to (index into the villages), or −1.</summary>
        public int Village { get; internal set; } = -1;

        /// <summary>Hired as a day labourer by the founder until this time (§3.6), or 0.</summary>
        public long LabourUntil { get; internal set; }

        /// <summary>When the last labour hire ended (0 never): that day's outside work isn't paid as well.</summary>
        public long LabouredUntil { get; internal set; }

        public bool Labouring(long t) { return LabourUntil > t; }

        public CitizenGone Gone { get; internal set; }
        public long GoneAt { get; internal set; }

        public List<StoryLine> Story { get; internal set; } = new List<StoryLine>();

        public bool Living { get { return Gone == CitizenGone.Here; } }

        /// <summary>Seasons at a tuition centre (US-244, ADR 0161, schema 23): +1 farming and crafting each, up to the cap in all.</summary>
        public int TuitionSeasons { get; internal set; }

        /// <summary>The founder, as a parent (<see cref="Father"/>) of his own children (spec 035 §4): he is not a citizen (ADR 0003).</summary>
        public const long FounderId = -1;

        /// <summary>A name the player typed (spec 035 §3.7), or null: then <see cref="Name"/> names them.</summary>
        public string GivenName { get; internal set; }

        /// <summary>The founder's wife (spec 035 §3.3): never ages, never dies.</summary>
        public bool Ageless { get; internal set; }

        /// <summary>A member of the founder's family at home: what they do with the day (§3.3, §3.6).</summary>
        public FamilyWork FamilyWork { get; internal set; }

        /// <summary>The season a grown child's match was offered (§3.6), or −1.</summary>
        public long Match { get; internal set; } = -1;

        private bool FamilyUsed { get { return GivenName != null || Ageless || FamilyWork != FamilyWork.Fields || Match != -1; } }

        internal Citizen Clone()
        {
            var c = (Citizen)MemberwiseClone();
            c.Story = new List<StoryLine>(Story);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Id);
            Name.WriteTo(h);
            h.WriteBool(Female);
            h.WriteLong(BornSeason);
            h.WriteLong(HouseholdId);
            h.WriteInt(Education);
            h.WriteFixed(Skill);
            h.WriteRef(ContentTable.Trait, Trait1);
            h.WriteRef(ContentTable.Trait, Trait2);
            h.WriteFixed(Health);
            h.WriteInt((int)Job);
            h.WriteLong(HandId);
            h.WriteLong(Father);
            h.WriteLong(Mother);
            h.WriteLong(Spouse);
            h.WriteRef(ContentTable.Village, Village);
            h.WriteLong(LabourUntil);
            h.WriteLong(LabouredUntil);
            h.WriteInt((int)Gone);
            h.WriteLong(GoneAt);
            h.WriteInt(Story.Count);
            foreach (StoryLine s in Story)
            {
                h.WriteInt((int)s.Kind);
                h.WriteLong(s.At);
                h.WriteLong(s.Other);
            }
            if (!(h is SaveWriter sw && sw.Schema < 10) && (!h.Hashing || Employer != 0)) h.WriteLong(Employer); // hashed only once used
            if (!(h is SaveWriter sw11 && sw11.Schema < 11)) h.WriteFixed(Crafting);
            if (h.Hashing ? SchoolYears != 0 : !(h is SaveWriter sw15 && sw15.Schema < 15)) h.WriteInt(SchoolYears); // hashed only once used
            if (h.Hashing ? TuitionSeasons != 0 : !(h is SaveWriter sw23 && sw23.Schema < Town.TownshipState.GrowthSchema)) h.WriteInt(TuitionSeasons); // schema 23; hashed once used
            if (h.Hashing ? FamilyUsed : !(h is SaveWriter sw28 && sw28.Schema < Farm.FounderState.FamilySchema)) // schema 28 (spec 035); hashed once used
            {
                h.WriteString(GivenName ?? "");
                h.WriteBool(Ageless);
                h.WriteInt((int)FamilyWork);
                h.WriteLong(Match);
            }
            if (h.Hashing ? SecondaryYears != 0 : !(h is SaveWriter sw37 && sw37.Schema < Town.DistrictBuildState.Schema)) h.WriteInt(SecondaryYears); // schema 37; hashed once used
            if (h.Hashing ? CollegeLeft != 0 || Education == Town.CollegeRules.Level : !(h is SaveWriter sw44 && sw44.Schema < SaveCodec.CitySchema)) { h.WriteInt(CollegeLeft); h.WriteInt((int)Subject); } // schema 44; hashed once at the college
        }

        internal static Citizen ReadFrom(SaveReader r)
        {
            var c = new Citizen
            {
                Id = r.ReadLong(), Name = PersonName.ReadFrom(r), Female = r.ReadBool(), BornSeason = r.ReadLong(), HouseholdId = r.ReadLong(),
                Education = r.ReadInt(), Skill = r.ReadFixed(), Trait1 = r.ReadRef(ContentTable.Trait), Trait2 = r.ReadRef(ContentTable.Trait),
                Health = r.ReadFixed(), Job = (CitizenJob)r.ReadInt(), HandId = r.ReadLong(), Father = r.ReadLong(), Mother = r.ReadLong(),
                Spouse = r.ReadLong(), Village = r.ReadRef(ContentTable.Village), LabourUntil = r.ReadLong(), LabouredUntil = r.ReadLong(), Gone = (CitizenGone)r.ReadInt(), GoneAt = r.ReadLong(),
            };
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) c.Story.Add(new StoryLine((StoryKind)r.ReadInt(), r.ReadLong(), r.ReadLong()));
            if (r.Schema >= 10) c.Employer = r.ReadLong();
            if (r.Schema >= 11) c.Crafting = r.ReadFixed();
            if (r.Schema >= 15) c.SchoolYears = r.ReadInt();
            if (r.Schema >= Town.TownshipState.GrowthSchema) c.TuitionSeasons = r.ReadInt();
            if (r.Schema >= Farm.FounderState.FamilySchema)
            {
                string given = r.ReadString();
                c.GivenName = given.Length == 0 ? null : given;
                c.Ageless = r.ReadBool();
                c.FamilyWork = (FamilyWork)r.ReadInt();
                c.Match = r.ReadLong();
            }
            if (r.Schema >= Town.DistrictBuildState.Schema) c.SecondaryYears = r.ReadInt();
            if (r.Schema >= SaveCodec.CitySchema) { c.CollegeLeft = r.ReadInt(); c.Subject = (Town.ScholarSubject)r.ReadInt(); }
            return c;
        }
    }

    /// <summary>A family sharing a home (spec 014 §3.4): its season budget, needs and happiness.</summary>
    public sealed class Household
    {
        public long Id { get; internal set; }

        /// <summary>Living members' citizen ids, ascending.</summary>
        public List<long> Members { get; internal set; } = new List<long>();

        /// <summary>The <see cref="Land.Building"/> id of the hut or family house they live in.</summary>
        public long HomeId { get; internal set; }

        /// <summary>The flat they live in: 0 the whole house; 1 and 2 the ground floor, 3 and 4 the first (spec 037 §3.1).</summary>
        public int Flat { get; internal set; }

        // Moved out while their home is worked on (spec 037 §3.3). They keep the home, its lease and the flat.

        /// <summary>Where they lodge: −1 at home, 0 with relatives in the old village, else the building of an empty home of the same owner.</summary>
        public long AwayHomeId { get; internal set; } = -1;
        public int AwayFlat { get; internal set; }

        /// <summary>When the rent they miss was last counted.</summary>
        public long AwaySince { get; internal set; }

        /// <summary>The season of the last move out (its Belonging is lower), or −1.</summary>
        public long MovedSeason { get; internal set; } = -1;

        /// <summary>This season's rent that will not be asked, for the time away.</summary>
        public long RentCut { get; internal set; }

        public bool Away { get { return AwayHomeId >= 0; } }

        public long Savings { get; internal set; }

        /// <summary>It moved in and will order furniture once its savings cover it (ADR 0302, schema 40).</summary>
        public bool WantsFurniture { get; internal set; }

        // The season's budget (§3.5), set at each close.
        public long Income { get; internal set; }
        public long Food { get; internal set; }
        public long FoodNeed { get; internal set; }
        public Fixed FoodMet { get; internal set; } = Fixed.One;
        public long Rent { get; internal set; }
        public long Clothing { get; internal set; }
        public long HealthCare { get; internal set; }
        public long Schooling { get; internal set; }
        public long Leisure { get; internal set; }

        /// <summary>Set aside for the town's electricity and water at the close (spec 045, save schema 41).</summary>
        public long PowerBill { get; internal set; }
        public long WaterBill { get; internal set; }
        public long Saved { get; internal set; }

        /// <summary>The outside pay the budget expects this season, and what outside work and day labour have paid so far (§3.6).</summary>
        public long OutsideExpected { get; internal set; }
        public long Earned { get; internal set; }

        /// <summary>Seasons of rent not paid (§3.4).</summary>
        public int RentBehind { get; internal set; }

        // Needs met 0–1 and happiness 0–100 (§3.8), updated at each daily pass.
        public Fixed Survival { get; internal set; } = Fixed.One;
        public Fixed Security { get; internal set; }
        public Fixed Belonging { get; internal set; }
        public Fixed Growth { get; internal set; }
        public Fixed Happiness { get; internal set; }

        /// <summary>Season closes in a row below <c>leaveBelow</c> (§3.10).</summary>
        public int LowSeasons { get; internal set; }

        /// <summary>The season index through which the household mourns (§3.9), or −1.</summary>
        public long MourningSeason { get; internal set; } = -1;

        // Rent as a lease (US-240, spec 014 §3.14; save schema 18).

        /// <summary>The season the household first lived in the town: its years here make it patient before leaving unhappy (§3.14). −1 until set.</summary>
        public long SinceSeason { get; internal set; } = -1;

        /// <summary>The season the present lease began, and its fixed rent a season; 0 rent while the house is part of a hand's pay.</summary>
        public long LeaseStart { get; internal set; } = -1;
        public long LeaseRent { get; internal set; }

        /// <summary>The player's answer to the renewal offer in the lease's last season (a <see cref="LeaseChoice"/>), or none.</summary>
        public LeaseChoice Renewal { get; internal set; }

        /// <summary>Happiness a kind rent renewal earned (§3.14), through the season index <see cref="GoodwillUntil"/>.</summary>
        public int Goodwill { get; internal set; }
        public long GoodwillUntil { get; internal set; } = -1;

        internal Household Clone()
        {
            var c = (Household)MemberwiseClone();
            c.Members = new List<long>(Members);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Id);
            h.WriteInt(Members.Count);
            foreach (long m in Members) h.WriteLong(m);
            h.WriteLong(HomeId);
            h.WriteLong(Savings);
            h.WriteLong(Income);
            h.WriteLong(Food);
            h.WriteLong(FoodNeed);
            h.WriteFixed(FoodMet);
            h.WriteLong(Rent);
            h.WriteLong(Clothing);
            h.WriteLong(HealthCare);
            h.WriteLong(Schooling);
            h.WriteLong(Leisure);
            h.WriteLong(Saved);
            h.WriteLong(OutsideExpected);
            h.WriteLong(Earned);
            h.WriteInt(RentBehind);
            h.WriteFixed(Survival);
            h.WriteFixed(Security);
            h.WriteFixed(Belonging);
            h.WriteFixed(Growth);
            h.WriteFixed(Happiness);
            h.WriteInt(LowSeasons);
            h.WriteLong(MourningSeason);
            if (h.Hashing || !(h is SaveWriter lw) || lw.Schema >= 18)
            {
                h.WriteLong(SinceSeason);
                h.WriteLong(LeaseStart);
                h.WriteLong(LeaseRent);
                h.WriteInt((int)Renewal);
                h.WriteInt(Goodwill);
                h.WriteLong(GoodwillUntil);
            }
            if (h.Hashing ? Flat != 0 || AwayHomeId >= 0 || MovedSeason >= 0 || RentCut != 0 : !(h is SaveWriter fw && fw.Schema < 30)) // schema 30; hashed once used
            {
                h.WriteInt(Flat);
                h.WriteLong(AwayHomeId);
                h.WriteInt(AwayFlat);
                h.WriteLong(AwaySince);
                h.WriteLong(MovedSeason);
                h.WriteLong(RentCut);
            }
            if (h.Hashing ? WantsFurniture : !(h is SaveWriter f40 && f40.Schema < SaveCodec.OperatorSchema)) h.WriteBool(WantsFurniture); // schema 40; hashed while it waits
            if (h.Hashing ? PowerBill != 0 || WaterBill != 0 : !(h is SaveWriter b41 && b41.Schema < Town.RepairState.Schema)) { h.WriteLong(PowerBill); h.WriteLong(WaterBill); } // schema 41; hashed once billed
        }

        internal static Household ReadFrom(SaveReader r)
        {
            var x = new Household { Id = r.ReadLong() };
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) x.Members.Add(r.ReadLong());
            x.HomeId = r.ReadLong();
            x.Savings = r.ReadLong();
            x.Income = r.ReadLong();
            x.Food = r.ReadLong();
            x.FoodNeed = r.ReadLong();
            x.FoodMet = r.ReadFixed();
            x.Rent = r.ReadLong();
            x.Clothing = r.ReadLong();
            x.HealthCare = r.ReadLong();
            x.Schooling = r.ReadLong();
            x.Leisure = r.ReadLong();
            x.Saved = r.ReadLong();
            x.OutsideExpected = r.ReadLong();
            x.Earned = r.ReadLong();
            x.RentBehind = r.ReadInt();
            x.Survival = r.ReadFixed();
            x.Security = r.ReadFixed();
            x.Belonging = r.ReadFixed();
            x.Growth = r.ReadFixed();
            x.Happiness = r.ReadFixed();
            x.LowSeasons = r.ReadInt();
            x.MourningSeason = r.ReadLong();
            if (r.Schema >= 18)
            {
                x.SinceSeason = r.ReadLong();
                x.LeaseStart = r.ReadLong();
                x.LeaseRent = r.ReadLong();
                x.Renewal = (LeaseChoice)r.ReadInt();
                x.Goodwill = r.ReadInt();
                x.GoodwillUntil = r.ReadLong();
            }
            if (r.Schema >= 30)
            {
                x.Flat = r.ReadInt();
                x.AwayHomeId = r.ReadLong();
                x.AwayFlat = r.ReadInt();
                x.AwaySince = r.ReadLong();
                x.MovedSeason = r.ReadLong();
                x.RentCut = r.ReadLong();
            }
            if (r.Schema >= SaveCodec.OperatorSchema) x.WantsFurniture = r.ReadBool();
            if (r.Schema >= Town.RepairState.Schema) { x.PowerBill = r.ReadLong(); x.WaterBill = r.ReadLong(); }
            return x;
        }
    }

    /// <summary>The village's school (spec 018 §3.1): none yet, being built, open.</summary>
    public enum SchoolStatus
    {
        None = 0,
        Building = 1,
        Open = 2,
    }

    /// <summary>The school the founder gives the district (spec 018 §4; save schema 15).</summary>
    public sealed class SchoolState
    {
        public SchoolStatus Status { get; internal set; }

        /// <summary>When it was started and is (or was) ready; its build job while building.</summary>
        public long StartedAt { get; internal set; }
        public long ReadyAt { get; internal set; }
        public long JobId { get; internal set; }

        /// <summary>What it cost (indexed), given to the village.</summary>
        public long Cost { get; internal set; }

        /// <summary>The season its upkeep last went unpaid, or −1.</summary>
        public long UpkeepUnpaidPeriod { get; internal set; } = -1;

        /// <summary>The adult class (ADR 0095 §4): its pupils by id, when it ends (0 when none runs) and its job.</summary>
        public List<long> Class { get; internal set; } = new List<long>();
        public long ClassEndsAt { get; internal set; }
        public long ClassJobId { get; internal set; }

        internal SchoolState Clone()
        {
            var c = (SchoolState)MemberwiseClone();
            c.Class = new List<long>(Class);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Status);
            h.WriteLong(StartedAt);
            h.WriteLong(ReadyAt);
            h.WriteLong(JobId);
            h.WriteLong(Cost);
            h.WriteLong(UpkeepUnpaidPeriod);
            h.WriteInt(Class.Count);
            foreach (long id in Class) h.WriteLong(id);
            h.WriteLong(ClassEndsAt);
            h.WriteLong(ClassJobId);
        }

        internal static SchoolState ReadFrom(SaveReader r)
        {
            var s = new SchoolState
            {
                Status = (SchoolStatus)r.ReadInt(), StartedAt = r.ReadLong(), ReadyAt = r.ReadLong(), JobId = r.ReadLong(), Cost = r.ReadLong(),
                UpkeepUnpaidPeriod = r.ReadLong(),
            };
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Class.Add(r.ReadLong());
            s.ClassEndsAt = r.ReadLong();
            s.ClassJobId = r.ReadLong();
            return s;
        }
    }

    /// <summary>Citizens and households (spec 014 §4; save schema 9). Null when the content has no family house.</summary>
    public sealed class CitizensState
    {
        /// <summary>In id order: the living and the departed still linked to them (§3.3).</summary>
        public List<Citizen> Citizens { get; internal set; } = new List<Citizen>();

        /// <summary>In id order.</summary>
        public List<Household> Households { get; internal set; } = new List<Household>();
        public long NextCitizenId { get; internal set; } = 1;
        public long NextHouseholdId { get; internal set; } = 1;

        /// <summary>When the next family may arrive at an empty house (§3.10), or 0 when none is due.</summary>
        public long NextFamilyAt { get; internal set; }

        /// <summary>Family houses being built (§3.4), in id order; each becomes a building when its job ends.</summary>
        public List<Construction> Constructions { get; internal set; } = new List<Construction>();
        public long NextConstructionId { get; internal set; } = 1;

        /// <summary>A free family house offered to a hand living alone (§3.13): the hand, the house, when; 0 when none is open.</summary>
        public long OfferHandId { get; internal set; }
        public long OfferHouseId { get; internal set; }
        public long OfferAt { get; internal set; }

        /// <summary>The school (spec 018; schema 15, none in an older town).</summary>
        public SchoolState School { get; internal set; } = new SchoolState();

        /// <summary>Who you sponsor or sponsored (spec 043 §3.7, schema 39), in the order taken up.</summary>
        public List<Town.Scholarship> Scholars { get; internal set; } = new List<Town.Scholarship>();

        /// <summary>The graduates on this close's card (spec 043 §3.7).</summary>
        public List<long> ScholarOffers { get; internal set; } = new List<long>();

        /// <summary>The citizen with this id, or null. The list is in id order (ids only rise, and a citizen is added as he gets his), so it is halved, not walked (US-343).</summary>
        public Citizen Citizen(long id)
        {
            int lo = 0, hi = Citizens.Count - 1;
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                Citizen c = Citizens[mid];
                if (c.Id == id) return c;
                if (c.Id < id) lo = mid + 1; else hi = mid - 1;
            }
            return null;
        }

        /// <summary>
        /// The founder's household (spec 035 §3.1), null until his wedding. Kept outside <see cref="Households"/> so it is never one of the town's
        /// households (the era gates, happiness, budgets, rent, leases, leaving, the town basket); its members are citizens like any.
        /// </summary>
        public Household Family { get; internal set; }

        public Household Household(long id)
        {
            if (Family != null && Family.Id == id) return Family;
            int lo = 0, hi = Households.Count - 1; // in id order, as the citizens
            while (lo <= hi)
            {
                int mid = (lo + hi) >> 1;
                Household x = Households[mid];
                if (x.Id == id) return x;
                if (x.Id < id) lo = mid + 1; else hi = mid - 1;
            }
            return null;
        }

        /// <summary>A member of the founder's household (spec 035).</summary>
        public bool InFamily(Citizen c) { return Family != null && c.HouseholdId == Family.Id; }

        /// <summary>The citizen who is this hand, or null.</summary>
        public Citizen OfHand(long handId) { return Citizens.Find(c => c.Living && c.Job == CitizenJob.Hand && c.HandId == handId); }

        /// <summary>People living in the town (§3.10).</summary>
        public int Population
        {
            get
            {
                // Asked for every home, every hour: counted again only when somebody came, went or was forgotten (US-343). A copy counts for itself.
                if (_counted != Citizens || _countedList != Citizens.Count || _countedNext != NextCitizenId || _countedGone != _gone)
                {
                    int n = 0;
                    foreach (Citizen c in Citizens) if (c.Living) n++;
                    _living = n;
                    _counted = Citizens;
                    _countedList = Citizens.Count;
                    _countedNext = NextCitizenId;
                    _countedGone = _gone;
                }
                return _living;
            }
        }

        private int _living, _countedList;
        private long _countedNext, _gone, _countedGone;
        private List<Citizen> _counted;

        /// <summary>A citizen dies, leaves or marries away: the one way to stop living here, so that <see cref="Population"/> knows.</summary>
        internal void Depart(Citizen c, CitizenGone how)
        {
            c.Gone = how;
            _gone++;
        }

        internal CitizensState Clone()
        {
            var c = (CitizensState)MemberwiseClone();
            c.Citizens = Citizens.ConvertAll(x => x.Clone());
            c.Households = Households.ConvertAll(x => x.Clone());
            c.Constructions = Constructions.ConvertAll(x => x.Clone());
            c.School = School.Clone();
            c.Family = Family?.Clone();
            c.Scholars = Scholars.ConvertAll(x => x.Clone());
            c.ScholarOffers = new List<long>(ScholarOffers);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Citizens.Count);
            foreach (Citizen c in Citizens) c.WriteTo(h);
            h.WriteInt(Households.Count);
            foreach (Household x in Households) x.WriteTo(h);
            h.WriteLong(NextCitizenId);
            h.WriteLong(NextHouseholdId);
            h.WriteInt(Constructions.Count);
            foreach (Construction x in Constructions) x.WriteTo(h);
            h.WriteLong(NextConstructionId);
            h.WriteLong(NextFamilyAt);
            h.WriteLong(OfferHandId);
            h.WriteLong(OfferHouseId);
            h.WriteLong(OfferAt);
            // An older schema (migration tests) has no school; the hash counts it once started, so the golden replays stay as they were.
            if (h.Hashing ? School.Status != SchoolStatus.None : !(h is SaveWriter w && w.Schema < 15)) School.WriteTo(h);
            if (h.Hashing ? Family != null : !(h is SaveWriter w28 && w28.Schema < Farm.FounderState.FamilySchema)) // schema 28 (spec 035); hashed once married
            {
                h.WriteBool(Family != null);
                Family?.WriteTo(h);
            }
            if (h.Hashing ? Scholars.Count != 0 || ScholarOffers.Count != 0 : !(h is SaveWriter w39 && w39.Schema < SaveCodec.FarmlandSchema)) // schema 39; hashed once used
            {
                h.WriteInt(Scholars.Count);
                foreach (Town.Scholarship x in Scholars) x.WriteTo(h);
                h.WriteInt(ScholarOffers.Count);
                foreach (long id in ScholarOffers) h.WriteLong(id);
            }
        }

        internal static CitizensState ReadFrom(SaveReader r)
        {
            var s = new CitizensState();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Citizens.Add(People.Citizen.ReadFrom(r));
            n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Households.Add(People.Household.ReadFrom(r));
            s.NextCitizenId = r.ReadLong();
            s.NextHouseholdId = r.ReadLong();
            n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Constructions.Add(Construction.ReadFrom(r));
            s.NextConstructionId = r.ReadLong();
            s.NextFamilyAt = r.ReadLong();
            s.OfferHandId = r.ReadLong();
            s.OfferHouseId = r.ReadLong();
            s.OfferAt = r.ReadLong();
            if (r.Schema >= 15) s.School = SchoolState.ReadFrom(r); // schema 14: no school yet (spec 018 AC-10)
            if (r.Schema >= Farm.FounderState.FamilySchema && r.ReadBool()) s.Family = People.Household.ReadFrom(r);
            if (r.Schema >= SaveCodec.FarmlandSchema)
            {
                n = r.ReadCount();
                for (int i = 0; i < n; i++) s.Scholars.Add(Town.Scholarship.ReadFrom(r));
                n = r.ReadCount();
                for (int i = 0; i < n; i++) s.ScholarOffers.Add(r.ReadLong());
            }
            return s;
        }
    }
}
