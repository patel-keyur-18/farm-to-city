using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    public enum RoadStatus
    {
        None = 0,
        Building = 1,
        Built = 2,
    }

    /// <summary>
    /// The Township's own state (spec 023 §4, save schema 20): the link road and the clinic with its doctor; the gate, the cohort and the civic posts join it
    /// by story. A town that has started nothing hashes as before, so the golden replays and older towns are unchanged.
    /// </summary>
    public sealed class TownshipState
    {
        public RoadState Road { get; internal set; } = new RoadState();

        /// <summary>The six named roads (spec 039, save schema 33).</summary>
        public RoadsState Roads { get; internal set; } = new RoadsState();

        /// <summary>The highway junction and, from US-164, the poll, the chair and the rival (spec 040 §3.5, spec 041, save schema 35); hashed once used.</summary>
        public PoliticsState Politics { get; internal set; } = new PoliticsState();

        /// <summary>The secondary school (spec 036 §3.6, save schema 37); hashed once used.</summary>
        public DistrictBuildState Secondary { get; internal set; } = new DistrictBuildState();

        /// <summary>The river (spec 042 §3.6, save schema 37).</summary>
        public RiverState River { get; internal set; } = new RiverState();

        /// <summary>The embankment (spec 043 §3.3, save schema 38).</summary>
        public DistrictBuildState Embankment { get; internal set; } = new DistrictBuildState();

        /// <summary>The solar park (spec 049 §3.4), the electricity used from it since the last close (at its full price), and in the season before.</summary>
        public DistrictBuildState Solar { get; internal set; } = new DistrictBuildState();

        /// <summary>The college and the hospital (spec 049 §3.2, §3.3, schema 44).</summary>
        public DistrictBuildState College { get; internal set; } = new DistrictBuildState();
        public DistrictBuildState Hospital { get; internal set; } = new DistrictBuildState();

        /// <summary>The City's title and the year it is read from (spec 053 §3.4, schema 47).</summary>
        public TitleState Titles { get; internal set; } = new TitleState();

        /// <summary>The City's goals met for good (spec 049 §3.6), a bitmask of <see cref="CityGateRules"/>.</summary>
        public int CityMet { get; internal set; }
        public long PowerUsed { get; internal set; }
        public long PowerLast { get; internal set; }

        private bool SolarDefault { get { return Solar.IsDefault && PowerUsed == 0 && PowerLast == 0; } }

        /// <summary>The residents at 6:00, the day's growth goes by (spec 047 §3.1, save schema 42); 0 before the Town's first morning; hashed once read.</summary>
        public int GrowthPeople { get; internal set; }

        /// <summary>The town buildings' repair clocks (spec 046, save schema 41), by <see cref="RepairRules"/>' index; hashed once one runs.</summary>
        public RepairState[] Repairs { get; internal set; } = NewRepairs();

        /// <summary>Each public building's enlarging (spec 047 §3.5), counted as <see cref="Repairs"/>.</summary>
        public EnlargeState[] Enlarged { get; internal set; } = NewEnlarged();

        /// <summary>The police station and the fire station (spec 043 §3.1, save schema 37), by <see cref="StationRules.Police"/> and <see cref="StationRules.Fire"/>.</summary>
        public DistrictBuildState[] Stations { get; internal set; } = { new DistrictBuildState(), new DistrictBuildState() };

        /// <summary>The Town's gate: the goals met and the surplus run (spec 036 §3.8, save schema 37); hashed once used.</summary>
        public TownGateState TownGate { get; internal set; } = new TownGateState();

        public ClinicState Clinic { get; internal set; } = new ClinicState();

        /// <summary>The gate's goals met so far, a <see cref="TownshipGoal"/> mask (spec 023 §3.4): a goal never un-meets.</summary>
        public int GateMet { get; internal set; }

        /// <summary>The old village (spec 023 §3.5), from the unlock.</summary>
        public CohortState Cohort { get; internal set; } = new CohortState();

        /// <summary>The watchman's post, the community hall and the playground (spec 023 §3.7), in <see cref="Definitions.CivicDef"/> order.</summary>
        public CivicPost[] Civic { get; internal set; } = NewCivic();

        /// <summary>The watchman's further posts, where the player put them (ADR 0380, save schema 48); hashed once one was built.</summary>
        public System.Collections.Generic.List<WatchPost> Posts { get; internal set; } = new System.Collections.Generic.List<WatchPost>();

        /// <summary>Each acre's land value multiplier as last read (spec 024 §3.1); empty until the Township's unlock reads it.</summary>
        public Fixed[] LandValues { get; internal set; } = new Fixed[0];

        /// <summary>Families the migration draw found no home for, remembered for the builders (spec 024 §3.3); when the next is due.</summary>
        public int TurnedAway { get; internal set; }
        public long NextTurnedAwayAt { get; internal set; }

        /// <summary>The season in which builders last bought a parcel (one a season across the town), or −1.</summary>
        public long BuiltSeason { get; internal set; } = -1;

        /// <summary>Parcels builders have bought so far and the homes they built, for the sheets.</summary>
        public int BuilderParcels { get; internal set; }
        public int BuilderHomes { get; internal set; }

        /// <summary>The ring's gravel lane sections the treasury has built, a bit for each <see cref="Definitions.LaneDef"/> in map order (spec 025 §3.4; schema 21).</summary>
        public int LanesBuilt { get; internal set; }

        /// <summary>The utilities the treasury has built, a bit for each <see cref="Definitions.UtilityDef"/> in order (spec 025 §3.1; schema 21).</summary>
        public int UtilitiesBuilt { get; internal set; }

        /// <summary>The buildings being made from the Township (spec 025 §3.2), in the order they began; the trader's day they draw from, and what it has sold today.</summary>
        public System.Collections.Generic.List<BuildProject> Projects { get; internal set; } = new System.Collections.Generic.List<BuildProject>();
        public long NextProjectId { get; internal set; }
        public long StockDay { get; internal set; } = -1;
        public long TakenBricks { get; internal set; }
        public long TakenCement { get; internal set; }
        public long TakenTimber { get; internal set; }

        /// <summary>Grams of steel the trader has sold today (schema 38).</summary>
        public long TakenSteel { get; internal set; }

        /// <summary>Bricks your kiln sold the trader this trader's day: they add to his stock for the whole town (US-243).</summary>
        public long KilnBricks { get; internal set; }

        /// <summary>The trader's day those bricks were sold on (−1 none yet).</summary>
        public long KilnDay { get; internal set; } = -1;

        /// <summary>Approval, reputation, crime and inequality as read at the last close (spec 026, schema 22); hashed once a close has read the town.</summary>
        public TownLifeState TownLife { get; internal set; } = new TownLifeState();

        /// <summary>The event engine (spec 027, save schema 22); default until the first 6:00 roll sees the Township.</summary>
        public EventsState Events { get; internal set; } = new EventsState();

        /// <summary>Crop, property and business insurance (spec 027 §3.5–§3.6, save schema 22); default until a policy is switched on.</summary>
        public InsuranceState Insurance { get; internal set; } = new InsuranceState();

        /// <summary>The trader's forward contracts (spec 027 §3.7, save schema 22); default until a staple is harvested at the Township.</summary>
        public ContractsState Contracts { get; internal set; } = new ContractsState();

        /// <summary>Sales between businesses on terms (spec 028 §3.1, save schema 23); default until a sale is made on terms or a term is set.</summary>
        public Business.InvoicesState Invoices { get; internal set; } = new Business.InvoicesState();

        /// <summary>The businesses sold (spec 028 §3.3, save schema 23); default until one is.</summary>
        public Business.ExitState Exit { get; internal set; } = new Business.ExitState();

        private bool ConstructionDefault { get { return Projects.Count == 0 && NextProjectId == 0 && StockDay == -1 && TakenBricks == 0 && TakenCement == 0 && TakenTimber == 0 && TakenSteel == 0 && KilnBricks == 0 && KilnDay == -1; } }

        private static RepairState[] NewRepairs()
        {
            var r = new RepairState[RepairRules.Count];
            for (int i = 0; i < r.Length; i++) r[i] = new RepairState();
            return r;
        }

        private static EnlargeState[] NewEnlarged()
        {
            var e = new EnlargeState[RepairRules.EnlargedCount];
            for (int i = 0; i < e.Length; i++) e[i] = new EnlargeState();
            return e;
        }

        private bool EnlargedDefault { get { foreach (EnlargeState e in Enlarged) if (!e.IsDefault) return false; return true; } }

        private bool RepairsDefault { get { foreach (RepairState r in Repairs) if (!r.IsDefault) return false; return true; } }

        private static CivicPost[] NewCivic() { return new[] { new CivicPost(), new CivicPost(), new CivicPost() }; }

        private bool CivicDefault { get { foreach (CivicPost p in Civic) if (!p.IsDefault) return false; return true; } }

        /// <summary>Nothing of the Township has started.</summary>
        internal bool IsDefault { get { return Road.Status == RoadStatus.None && Clinic.IsDefault && GateMet == 0 && !Cohort.Joined && CivicDefault && Posts.Count == 0 && LandValues.Length == 0 && TurnedAway == 0 && NextTurnedAwayAt == 0 && BuiltSeason == -1 && BuilderParcels == 0 && LanesBuilt == 0 && UtilitiesBuilt == 0 && ConstructionDefault && TownLife.IsDefault && Events.IsDefault && Insurance.IsDefault && Contracts.IsDefault && Invoices.IsDefault && Exit.IsDefault && Roads.IsDefault && Politics.IsDefault && Secondary.IsDefault && CityMet == 0 && TownGate.IsDefault && Stations[0].IsDefault && Stations[1].IsDefault && River.IsDefault && Embankment.IsDefault && RepairsDefault && EnlargedDefault && SolarDefault && College.IsDefault && Hospital.IsDefault && Titles.IsDefault; } }

        internal TownshipState Clone()
        {
            var civic = new CivicPost[Civic.Length];
            for (int i = 0; i < civic.Length; i++) civic[i] = Civic[i].Clone();
            return new TownshipState { Titles = Titles.Clone(), Road = Road.Clone(), Clinic = Clinic.Clone(), GateMet = GateMet, Cohort = Cohort.Clone(), Civic = civic, Posts = Posts.ConvertAll(x => x.Clone()), LandValues = (Fixed[])LandValues.Clone(), TurnedAway = TurnedAway, NextTurnedAwayAt = NextTurnedAwayAt, BuiltSeason = BuiltSeason, BuilderParcels = BuilderParcels, BuilderHomes = BuilderHomes, LanesBuilt = LanesBuilt, UtilitiesBuilt = UtilitiesBuilt, Projects = Projects.ConvertAll(x => x.Clone()), NextProjectId = NextProjectId, StockDay = StockDay, TakenBricks = TakenBricks, TakenCement = TakenCement, TakenTimber = TakenTimber, TakenSteel = TakenSteel, KilnBricks = KilnBricks, KilnDay = KilnDay, TownLife = TownLife.Clone(), Events = Events.Clone(), Insurance = Insurance.Clone(), Contracts = Contracts.Clone(), Invoices = Invoices.Clone(), Exit = Exit.Clone(), Roads = Roads.Clone(), Politics = Politics.Clone(), Secondary = Secondary.Clone(), TownGate = TownGate.Clone(), Stations = new[] { Stations[0].Clone(), Stations[1].Clone() }, River = River.Clone(), Embankment = Embankment.Clone(), Solar = Solar.Clone(), College = College.Clone(), Hospital = Hospital.Clone(), CityMet = CityMet, PowerUsed = PowerUsed, PowerLast = PowerLast, GrowthPeople = GrowthPeople, Repairs = System.Array.ConvertAll(Repairs, x => x.Clone()), Enlarged = System.Array.ConvertAll(Enlarged, x => x.Clone()) };
        }

        internal void WriteTo(IStateWriter h)
        {
            if (h.Hashing && IsDefault) return;
            Road.WriteTo(h);
            Clinic.WriteTo(h);
            h.WriteInt(GateMet);
            Cohort.WriteTo(h);
            foreach (CivicPost p in Civic) p.WriteTo(h);
            h.WriteInt(LandValues.Length);
            foreach (Fixed f in LandValues) h.WriteFixed(f);
            h.WriteInt(TurnedAway);
            h.WriteLong(NextTurnedAwayAt);
            h.WriteLong(BuiltSeason);
            h.WriteInt(BuilderParcels);
            h.WriteInt(BuilderHomes);
            if (h.Hashing ? LanesBuilt != 0 : !(h is SaveWriter lw && lw.Schema < MapMigration.RingSchema)) h.WriteInt(LanesBuilt); // schema 21; hashed once a lane stands
            if (h.Hashing ? UtilitiesBuilt != 0 : !(h is SaveWriter uw && uw.Schema < MapMigration.RingSchema)) h.WriteInt(UtilitiesBuilt); // schema 21; hashed once a utility stands
            if (h.Hashing ? !ConstructionDefault : !(h is SaveWriter kw && kw.Schema < MapMigration.RingSchema)) // schema 21; hashed once a building has been made
            {
                h.WriteInt(Projects.Count);
                foreach (BuildProject p in Projects) p.WriteTo(h);
                h.WriteLong(NextProjectId);
                h.WriteLong(StockDay);
                h.WriteLong(TakenBricks);
                h.WriteLong(TakenCement);
                h.WriteLong(TakenTimber);
                h.WriteLong(KilnBricks);
                h.WriteLong(KilnDay);
            }
            if (h.Hashing ? TakenSteel != 0 : !(h is SaveWriter w38 && w38.Schema < Business.HardwareState.Schema)) h.WriteLong(TakenSteel); // schema 38
            if (h.Hashing ? !TownLife.IsDefault : !(h is SaveWriter tw && tw.Schema < TownLifeSchema)) TownLife.WriteTo(h); // schema 22; hashed once a close has read the town
            if (h.Hashing ? !Events.IsDefault : !(h is SaveWriter ew && ew.Schema < TownLifeSchema)) Events.WriteTo(h); // schema 22; the engine, once it has seen the Township
            if (h.Hashing ? !Insurance.IsDefault : !(h is SaveWriter iw && iw.Schema < TownLifeSchema)) Insurance.WriteTo(h); // schema 22; once a policy was ever switched on
            if (h.Hashing ? !Contracts.IsDefault : !(h is SaveWriter xw && xw.Schema < TownLifeSchema)) Contracts.WriteTo(h); // schema 22; once a staple was harvested at the Township
            if (h.Hashing ? !Invoices.IsDefault : !(h is SaveWriter nw && nw.Schema < GrowthSchema)) Invoices.WriteTo(h); // schema 23; once a sale was made on terms
            if (h.Hashing ? !Exit.IsDefault : !(h is SaveWriter xw23 && xw23.Schema < GrowthSchema)) Exit.WriteTo(h); // schema 23; once a business was sold
            if (h.Hashing ? !Roads.IsDefault : !(h is SaveWriter rw && rw.Schema < RoadsState.Schema)) Roads.WriteTo(h); // schema 33; once a road has a state
            if (h.Hashing ? !Politics.IsDefault : !(h is SaveWriter pw && pw.Schema < PoliticsState.Schema)) Politics.WriteTo(h); // schema 35; once the junction or a poll has a state
            if (h.Hashing ? !Secondary.IsDefault : !(h is SaveWriter sw37 && sw37.Schema < DistrictBuildState.Schema)) Secondary.WriteTo(h); // schema 37; once the secondary school was commissioned
            if (h.Hashing ? !TownGate.IsDefault : !(h is SaveWriter gw37 && gw37.Schema < TownGateState.Schema)) TownGate.WriteTo(h); // schema 37; once the Town's gate has a goal met or a surplus
            if (h.Hashing ? !(Stations[0].IsDefault && Stations[1].IsDefault) : !(h is SaveWriter swS && swS.Schema < DistrictBuildState.Schema)) { Stations[0].WriteTo(h); Stations[1].WriteTo(h); } // schema 37; once a station was commissioned
            if (h.Hashing ? !River.IsDefault : !(h is SaveWriter swR && swR.Schema < DistrictBuildState.Schema)) River.WriteTo(h); // schema 37; once the river was read
            if (h.Hashing ? !Embankment.IsDefault : !(h is SaveWriter eb && eb.Schema < Business.HardwareState.Schema)) Embankment.WriteTo(h); // schema 38; once the embankment was commissioned
            if (h.Hashing ? !RepairsDefault : !(h is SaveWriter r41 && r41.Schema < RepairState.Schema)) for (int i = 0; i < RepairRules.FirstCount; i++) Repairs[i].WriteTo(h); // schema 41; once a repair clock runs
            if (h.Hashing ? GrowthPeople != 0 : !(h is SaveWriter g42 && g42.Schema < GrowthRules.Schema)) h.WriteInt(GrowthPeople); // schema 42; once a Town has had its first morning
            if (h.Hashing ? !EnlargedDefault : !(h is SaveWriter e43 && e43.Schema < SaveCodec.BigBuildingSchema)) foreach (EnlargeState e in Enlarged) e.WriteTo(h); // schema 43; once a building is enlarged
            if (h.Hashing ? !SolarDefault : !(h is SaveWriter s43 && s43.Schema < SaveCodec.BigBuildingSchema)) // schema 43; once the solar park is commissioned
            {
                Solar.WriteTo(h); h.WriteLong(PowerUsed); h.WriteLong(PowerLast); Repairs[RepairRules.SolarPark].WriteTo(h);
            }
            if (h.Hashing ? !(College.IsDefault && Repairs[RepairRules.College].IsDefault) : !(h is SaveWriter c44 && c44.Schema < SaveCodec.CitySchema)) { College.WriteTo(h); Repairs[RepairRules.College].WriteTo(h); } // schema 44; once the college is commissioned
            if (h.Hashing ? !(Hospital.IsDefault && Repairs[RepairRules.Hospital].IsDefault) : !(h is SaveWriter h44 && h44.Schema < SaveCodec.CitySchema)) { Hospital.WriteTo(h); Repairs[RepairRules.Hospital].WriteTo(h); } // and the hospital
            if (h.Hashing ? CityMet != 0 : !(h is SaveWriter m44 && m44.Schema < SaveCodec.CitySchema)) h.WriteInt(CityMet); // once a goal of the City is met
            if (h.Hashing ? !Titles.IsDefault : !(h is SaveWriter t47 && t47.Schema < SaveCodec.SharesSchema)) Titles.WriteTo(h); // schema 47; once a City has closed a season
            if (h.Hashing ? Posts.Count > 0 : !(h is SaveWriter p48 && p48.Schema < SaveCodec.ManagerDaySchema)) // schema 48; once a further watchman's post was built
            {
                h.WriteInt(Posts.Count);
                foreach (WatchPost p in Posts) p.WriteTo(h);
            }
        }

        /// <summary>The save schema that added town life (spec 026, Sprint 24).</summary>
        public const int TownLifeSchema = 22;

        /// <summary>The save schema that added business growth (spec 028, Sprint 25): invoices first.</summary>
        public const int GrowthSchema = 23;

        /// <summary>Save schema 24 (Sprint 26): the Chronicle, the Almanac, citizen stories, a kirana's marketing and khata, and the workplace (spec 028 §3.9).</summary>
        public const int WorkplaceSchema = 24;

        internal static TownshipState ReadFrom(SaveReader r)
        {
            var s = new TownshipState { Road = RoadState.ReadFrom(r), Clinic = ClinicState.ReadFrom(r), GateMet = r.ReadInt(), Cohort = CohortState.ReadFrom(r) };
            for (int i = 0; i < s.Civic.Length; i++) s.Civic[i] = CivicPost.ReadFrom(r);
            s.LandValues = new Fixed[r.ReadInt()];
            for (int i = 0; i < s.LandValues.Length; i++) s.LandValues[i] = r.ReadFixed();
            s.TurnedAway = r.ReadInt();
            s.NextTurnedAwayAt = r.ReadLong();
            s.BuiltSeason = r.ReadLong();
            s.BuilderParcels = r.ReadInt();
            s.BuilderHomes = r.ReadInt();
            if (r.Schema >= MapMigration.RingSchema)
            {
                s.LanesBuilt = r.ReadInt();
                s.UtilitiesBuilt = r.ReadInt();
                int n = r.ReadCount();
                for (int i = 0; i < n; i++) s.Projects.Add(BuildProject.ReadFrom(r));
                s.NextProjectId = r.ReadLong(); s.StockDay = r.ReadLong(); s.TakenBricks = r.ReadLong(); s.TakenCement = r.ReadLong(); s.TakenTimber = r.ReadLong(); s.KilnBricks = r.ReadLong(); s.KilnDay = r.ReadLong();
            }
            if (r.Schema >= Business.HardwareState.Schema) s.TakenSteel = r.ReadLong();
            if (r.Schema >= TownLifeSchema) { s.TownLife = TownLifeState.ReadFrom(r); s.Events = EventsState.ReadFrom(r); s.Insurance = InsuranceState.ReadFrom(r); s.Contracts = ContractsState.ReadFrom(r); }
            if (r.Schema >= GrowthSchema) { s.Invoices = Business.InvoicesState.ReadFrom(r); s.Exit = Business.ExitState.ReadFrom(r); }
            if (r.Schema >= RoadsState.Schema) s.Roads = RoadsState.ReadFrom(r);
            if (r.Schema >= PoliticsState.Schema) s.Politics = PoliticsState.ReadFrom(r);
            if (r.Schema >= DistrictBuildState.Schema) { s.Secondary = DistrictBuildState.ReadFrom(r); s.TownGate = TownGateState.ReadFrom(r); s.Stations = new[] { DistrictBuildState.ReadFrom(r), DistrictBuildState.ReadFrom(r) }; s.River = RiverState.ReadFrom(r); }
            if (r.Schema >= Business.HardwareState.Schema) s.Embankment = DistrictBuildState.ReadFrom(r);
            if (r.Schema >= RepairState.Schema) for (int i = 0; i < RepairRules.FirstCount; i++) s.Repairs[i] = RepairState.ReadFrom(r);
            if (r.Schema >= GrowthRules.Schema) s.GrowthPeople = r.ReadInt();
            if (r.Schema >= SaveCodec.BigBuildingSchema) for (int i = 0; i < s.Enlarged.Length; i++) s.Enlarged[i] = EnlargeState.ReadFrom(r);
            if (r.Schema >= SaveCodec.BigBuildingSchema) { s.Solar = DistrictBuildState.ReadFrom(r); s.PowerUsed = r.ReadLong(); s.PowerLast = r.ReadLong(); s.Repairs[RepairRules.SolarPark] = RepairState.ReadFrom(r); }
            if (r.Schema >= SaveCodec.CitySchema) { s.College = DistrictBuildState.ReadFrom(r); s.Repairs[RepairRules.College] = RepairState.ReadFrom(r); s.Hospital = DistrictBuildState.ReadFrom(r); s.Repairs[RepairRules.Hospital] = RepairState.ReadFrom(r); s.CityMet = r.ReadInt(); }
            if (r.Schema >= SaveCodec.SharesSchema) s.Titles = TitleState.ReadFrom(r);
            if (r.Schema >= SaveCodec.ManagerDaySchema) { int n = r.ReadCount(); for (int i = 0; i < n; i++) s.Posts.Add(WatchPost.ReadFrom(r)); }
            return s;
        }
    }

    /// <summary>The paved link road (spec 023 §3.3): petitioned, built by the district in <c>days</c>, never the player's.</summary>
    public sealed class RoadState
    {
        public RoadStatus Status { get; internal set; }

        public long StartedAt { get; internal set; }
        public long ReadyAt { get; internal set; }
        public long JobId { get; internal set; }

        /// <summary>The share given, indexed at the press.</summary>
        public long Share { get; internal set; }

        /// <summary>What the road earned you at the trader, this season and last (spec 023 §3.3): each sale's extra, kilos × the saving a kg × the price index.</summary>
        public long EarnedThis { get; internal set; }
        public long EarnedLast { get; internal set; }

        internal RoadState Clone() { return (RoadState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Status);
            h.WriteLong(StartedAt);
            h.WriteLong(ReadyAt);
            h.WriteLong(JobId);
            h.WriteLong(Share);
            h.WriteLong(EarnedThis);
            h.WriteLong(EarnedLast);
        }

        internal static RoadState ReadFrom(SaveReader r)
        {
            return new RoadState { Status = (RoadStatus)r.ReadInt(), StartedAt = r.ReadLong(), ReadyAt = r.ReadLong(), JobId = r.ReadLong(), Share = r.ReadLong(), EarnedThis = r.ReadLong(), EarnedLast = r.ReadLong() };
        }
    }
}
