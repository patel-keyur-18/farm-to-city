using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.Core.History
{
    /// <summary>
    /// Writes the town's Chronicle (spec 029 §3, ADR 0165, 0166): every moment comes from an event or a state change the simulation already
    /// has, observed where it is emitted (so one drained between passes is never missed) and dated with its own time (so a moment while the
    /// app was closed keeps it). Nothing here changes any other state: a town with a Chronicle plays exactly as one without.
    /// </summary>
    public static class ChronicleRules
    {
        public static ChronicleState State(Simulation sim) { return sim.State.Chronicle; }

        public static ChronicleDefs Defs(Simulation sim) { return sim.Config.Game?.Chronicle; }

        public static bool On(Simulation sim) { return sim.State.Chronicle != null && Defs(sim) != null; }

        // ---- writing ----

        /// <summary>A <see cref="ChronicleKind.PollHeld"/> entry's result when the chair was won back by a motion, not a poll (after <see cref="Town.PollResult"/>'s values).</summary>
        public const long MotionResult = 4;

        /// <summary>A <see cref="ChronicleKind.PollHeld"/> entry's result for a poll lost while the same rival already held the chair.</summary>
        public const long KeptResult = 5;

        private static long KeptLost(Simulation sim, int result)
        {
            Town.PollRecord last = Town.ElectionRules.State(sim)?.Last;
            return result == (int)Town.PollResult.Lost && last != null && last.Chair >= 0 && last.Chair == last.Rival ? KeptResult : result;
        }

        /// <summary>
        /// Adds a line. A once-only kind is written once; a repeating kind at most once a season, the bigger one (by <paramref name="a"/>) kept;
        /// when the Chronicle is full the oldest line that is not pinned goes.
        /// </summary>
        internal static void Add(Simulation sim, ChronicleKind kind, long at, long a = 0, long b = 0, string id = "")
        {
            if (!On(sim)) return;
            ChronicleState s = State(sim);
            if (ChronicleDefs.Once(kind))
            {
                long bit = 1L << (int)kind;
                if ((s.Done & bit) != 0) return;
                s.Done |= bit;
            }
            else if (ChronicleDefs.Repeats(kind))
            {
                long season = at / sim.Clock.SecondsPerSeason;
                for (int i = s.Entries.Count - 1; i >= 0; i--)
                {
                    ChronicleEntry x = s.Entries[i];
                    if (x.At / sim.Clock.SecondsPerSeason < season) break;
                    if (x.Kind != kind) continue;
                    if (a <= x.A) return; // a bigger one of the kind is already this season's
                    x.At = at; x.A = a; x.B = b; x.Id = id;
                    sim.Emit(new ChronicleWritten(at, kind));
                    return;
                }
            }
            s.Entries.Add(new ChronicleEntry { At = at, Kind = kind, A = a, B = b, Id = id });
            int keep = Defs(sim).Keep;
            while (s.Entries.Count > keep)
            {
                int drop = s.Entries.FindIndex(x => !ChronicleDefs.Pinned(x.Kind));
                if (drop < 0) break; // every line is pinned: keep them all
                s.Entries.RemoveAt(drop);
            }
            sim.Emit(new ChronicleWritten(at, kind));
        }

        // ---- the start ----

        /// <summary>A new town's first line: the acres it began with (§3.2).</summary>
        internal static void Founding(Simulation sim)
        {
            if (!On(sim) || sim.State.Land == null) return;
            long acres = 0;
            foreach (Land.Parcel p in sim.State.Land.Parcels)
                if (p.Owned) acres += sim.Config.Game.Map.Parcels[p.Id].Tiles.Count;
            Add(sim, ChronicleKind.Founding, sim.State.Clock.SimTime, acres);
        }

        /// <summary>
        /// A town loaded from an older save (§3.1): "The Chronicle begins" now, and only what state can still say with a date (the eras it has
        /// reached and the school, clinic and road it has), dated now. Nothing else is invented.
        /// </summary>
        internal static void Begin(Simulation sim)
        {
            ChronicleState s = State(sim);
            if (s == null || !s.NeedsBegin) return;
            s.NeedsBegin = false;
            long now = sim.State.Clock.SimTime;
            Add(sim, ChronicleKind.Begins, now);
            if (sim.State.Era != null)
            {
                IReadOnlyList<EraDef> eras = sim.Config.Game.Onboarding.Eras;
                for (int i = 1; i <= sim.State.Era.Current && i < eras.Count; i++) AddEra(sim, eras[i].Id, now);
            }
            if (People.SchoolRules.State(sim)?.Status == SchoolStatus.Open) Add(sim, ChronicleKind.SchoolOpened, now);
            if (Town.ClinicRules.State(sim)?.Status == Town.ClinicStatus.Open) Add(sim, ChronicleKind.ClinicBuilt, now);
            if (Town.RoadRules.State(sim)?.Status == Town.RoadStatus.Built) Add(sim, ChronicleKind.RoadBuilt, now);
        }

        private static void AddEra(Simulation sim, string eraId, long at)
        {
            ChronicleKind kind;
            switch (eraId)
            {
                case "hamlet": kind = ChronicleKind.Hamlet; break;
                case "village": kind = ChronicleKind.Village; break;
                case "township": kind = ChronicleKind.Township; break;
                case "town": Add(sim, ChronicleKind.Town, at, Town.TownGateRules.Residents(sim), 0, eraId); return; // its line counts people: the gate is by residents
                case "city": Add(sim, ChronicleKind.City, at, Town.TownGateRules.Residents(sim), 0, eraId); return;
                default: return;
            }
            Add(sim, kind, at, Progress.EraRules.Households(sim), 0, eraId);
        }

        /// <summary>The kinds whose line keeps a person's name (A, packed) with their id (B).</summary>
        internal static bool KeepsName(ChronicleKind kind)
        {
            return kind == ChronicleKind.FirstSettler || kind == ChronicleKind.FirstChild || kind == ChronicleKind.FamilyBirth || kind == ChronicleKind.FirstLiterateChild || kind == ChronicleKind.FirstAdultReader;
        }

        // ---- the moments ----

        private static bool YourFlats(Simulation sim, long buildingId)
        {
            Land.Building b = sim.State.Land.FindBuilding(buildingId);
            return b != null && !b.Builders && Town.FlatRules.Divided(b);
        }

        /// <summary>The event hook (called from <c>Simulation.Emit</c>): turns the events the Chronicle keeps into lines.</summary>
        internal static void Observe(Simulation sim, SimEvent e)
        {
            if (!On(sim)) return;
            AlmanacRules.Observe(sim, e);
            switch (e)
            {
                case EraUnlocked x:
                    AddEra(sim, x.EraId, x.SimTime);
                    break;
                case CitizenBorn x: // the founder's family has its own line for every birth; the town's first child is a settler's (spec 035 §7)
                    if (Family(sim, x.HouseholdId)) Add(sim, ChronicleKind.FamilyBirth, x.SimTime, x.Name.Packed, x.CitizenId);
                    else Add(sim, ChronicleKind.FirstChild, x.SimTime, x.Name.Packed, x.CitizenId);
                    break;
                case CitizenMarried x:
                    if (Family(sim, x.HouseholdId)) Add(sim, ChronicleKind.FamilyWedding, x.SimTime, x.Village, x.CitizenId);
                    break;
                case FounderMarried x:
                    Add(sim, ChronicleKind.FounderWedding, x.SimTime, x.Village, x.Wife);
                    break;
                case CitizenLiterate x:
                    Add(sim, x.How == LiterateHow.School ? ChronicleKind.FirstLiterateChild : ChronicleKind.FirstAdultReader, x.SimTime, x.Name.Packed, x.CitizenId);
                    break;
                case FestivalHeld x:
                    Add(sim, ChronicleKind.FirstFestival, x.SimTime, x.Kind);
                    break;
                case SchoolOpened x:
                    Add(sim, ChronicleKind.SchoolOpened, x.SimTime);
                    break;
                case ClinicBuilt x:
                    Add(sim, ChronicleKind.ClinicBuilt, x.SimTime);
                    break;
                case RoadBuilt x:
                    Add(sim, ChronicleKind.RoadBuilt, x.SimTime);
                    break;
                case HomeUpgraded x:
                    Add(sim, ChronicleKind.HomeBuilt, x.SimTime, x.Step);
                    break;
                case MoodSet x:
                    Add(sim, ChronicleKind.PollHeld, x.SimTime, x.Share, KeptLost(sim, x.Result), Town.RivalRules.NamedBy(sim)); // a lost poll names the rival who holds the chair; one won back, the one you beat
                    break;
                case MotionCarried x:
                    Add(sim, ChronicleKind.PollHeld, x.SimTime, x.Share, MotionResult, Town.RivalRules.Def(sim).Rivals[x.Rival].Id); // the chair won back by a motion (US-310)
                    break;
                case TenderDecided x:
                    if (x.Won) Add(sim, ChronicleKind.TenderWon, x.SimTime, x.Percent, x.Price, x.WorkId);
                    break;
                case Scandal x:
                    Add(sim, ChronicleKind.ScandalBroke, x.SimTime, x.ScoreBefore);
                    break;
                case FamilyMovedIn x:
                    if (YourFlats(sim, x.HouseId)) Add(sim, ChronicleKind.FirstFlats, x.SimTime);
                    break;
                case HouseholdMovedBack x:
                    if (YourFlats(sim, x.BuildingId)) Add(sim, ChronicleKind.FirstFlats, x.SimTime);
                    break;
                case SolarParkOpened x: Add(sim, ChronicleKind.SolarPark, x.SimTime); break;
                case CollegeOpened x: Add(sim, ChronicleKind.College, x.SimTime); break;
                case HospitalOpened x: Add(sim, ChronicleKind.Hospital, x.SimTime); break;
                case ChildGraduated x: Add(sim, ChronicleKind.FamilyGraduate, x.SimTime, (long)x.Subject, x.CitizenId); break;
                case ContractSigned x: Add(sim, ChronicleKind.FirstContract, x.SimTime, 0, 0, x.GoodId); break;
                case ContractSeason x:
                {
                    string city = Business.ExportRules.Def(sim).For(sim.Config.Game.Market.IndexOf(x.GoodId)).Id;
                    if (x.TrustAfter == 100 && x.TrustBefore < 100 && !State(sim).Entries.Exists(e => e.Kind == ChronicleKind.FullTrust && e.Id == city)) Add(sim, ChronicleKind.FullTrust, x.SimTime, 0, 0, city); // once a city: two goods' seasons end together
                    break;
                }
                case TitleGiven x: Add(sim, ChronicleKind.Title, x.SimTime, 0, 0, x.Title); break;
                case BigBuildingDone x:
                    Add(sim, ChronicleKind.FirstBigBuilding, x.SimTime);
                    break;
                case OrchardBearing x:
                    Add(sim, ChronicleKind.FirstOrchard, x.SimTime, 0, 0, x.Tree);
                    break;
                case BusinessOpened x:
                {
                    Business.Business b = sim.State.Businesses?.Find(x.BusinessId);
                    if (b != null) Add(sim, ChronicleKind.BusinessFounded, x.SimTime, 0, b.Id, Business.BusinessRules.TypeOf(sim, b).Id); // the first of a season is kept
                    break;
                }
                case BusinessSold x:
                {
                    Business.SaleRecord rec = sim.State.Township?.Exit.Sales.Find(r => r.Id == x.SaleId);
                    Add(sim, ChronicleKind.BusinessSold, x.SimTime, x.Price, x.BusinessId, rec == null ? "" : rec.TypeId);
                    break;
                }
                case BusinessClosed x:
                    Add(sim, ChronicleKind.BusinessClosed, x.SimTime, x.ToYou, x.BusinessId, x.TypeId);
                    break;
                case FireRepaired x:
                    Add(sim, ChronicleKind.FireSurvived, x.SimTime, x.Cost);
                    break;
                case EpidemicEnded x:
                    Add(sim, ChronicleKind.EpidemicSurvived, x.SimTime, (Progress.EraRules.Households(sim) * x.FactorPercent + 99) / 100); // rounded up: a town with a household and an epidemic had at least one family ill
                    break;
                case LoanCleared x:
                    Add(sim, ChronicleKind.LoanCleared, x.SimTime, x.Amount, x.LoanId, x.LenderId);
                    break;
                case PetitionEnded x:
                    if (x.Status == Town.PetitionStatus.Kept) Add(sim, ChronicleKind.PetitionKept, x.SimTime, 0, x.Topic);
                    break;
                case CropHarvested x:
                    Harvested(sim, x);
                    break;
                case SeasonClosed x:
                    RecordHarvest(sim, x.SimTime);
                    AlmanacRules.Closed(sim, x);
                    break;
            }
        }

        private static bool Family(Simulation sim, long householdId) { return sim.State.Citizens?.Family != null && sim.State.Citizens.Family.Id == householdId; }

        /// <summary>The first settler (§3.2): the first citizen of the town who is not the founder's own household, as they arrive.</summary>
        internal static void Arrived(Simulation sim, Citizen c)
        {
            Add(sim, ChronicleKind.FirstSettler, sim.State.Clock.SimTime, c.Name.Packed, c.Id);
        }

        /// <summary>The first profit (§3.2): the first business season report above nothing.</summary>
        internal static void Profit(Simulation sim, Business.Business b)
        {
            Add(sim, ChronicleKind.FirstProfit, sim.State.Clock.SimTime, b.Id, 0, Business.BusinessRules.TypeOf(sim, b).Id);
        }

        // ---- a record harvest (§3.3) ----

        private static void Harvested(Simulation sim, CropHarvested e)
        {
            IReadOnlyList<CropDef> crops = sim.Config.Game.Farm.Crops;
            for (int i = 0; i < crops.Count && i < State(sim).SeasonGrams.Length; i++)
                if (crops[i].Id == e.CropId) { State(sim).SeasonGrams[i] += e.Grams; return; }
        }

        /// <summary>
        /// At each close: a crop whose season total is at least the floor and at least <c>recordRise</c> above its best earlier season is a
        /// record; one a season, the crop with the biggest rise. A crop's first season past the floor sets its mark and is not a record.
        /// The line keeps this season's grams and the old best.
        /// </summary>
        private static void RecordHarvest(Simulation sim, long at)
        {
            ChronicleState s = State(sim);
            ChronicleDefs d = Defs(sim);
            int best = -1;
            long bestRise = 0, bestGrams = 0, bestOld = 0;
            for (int i = 0; i < s.SeasonGrams.Length; i++)
            {
                long g = s.SeasonGrams[i], old = s.BestGrams[i];
                if (g >= d.RecordMinGrams)
                {
                    long rise = old > 0 ? (g - old) * 1000 / old : 0;
                    if (old > 0 && g >= old + Money.MulRate(old, d.RecordRise) && rise > bestRise) { best = i; bestRise = rise; bestGrams = g; bestOld = old; }
                    if (g > old) s.BestGrams[i] = g;
                }
                s.SeasonGrams[i] = 0;
            }
            if (best >= 0) Add(sim, ChronicleKind.RecordHarvest, at, bestGrams, bestOld, sim.Config.Game.Farm.Crops[best].Id);
        }
    }
}
