using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.People;

namespace Sim.Core.Saves
{
    /// <summary>What a notification is about (spec 007 §3.5, ADR 0041), most important first.</summary>
    public enum NotifyKind
    {
        LoanMissed = 0,
        FinalNotice = 1,
        ContractLapsed = 2,
        CropReady = 3,
        BedReady = 4,
        FruitRipe = 5,
        HutBuilt = 6,
        HandsWork = 7,

        /// <summary>The supermarket's 6:00 orders (spec 011 §3.5); CropId lists the goods, comma-separated.</summary>
        OrdersPosted = 8,

        /// <summary>Straw or cattle feed will last less than 2 days (spec 012 §3.14); CropId is the good.</summary>
        FeedLow = 9,

        /// <summary>An animal fell ill; CropId is her name (spec 012 §3.14). Information.</summary>
        AnimalSick = 10,

        /// <summary>A calf was born and sold; CropId is the mother's name. Information.</summary>
        CalfBorn = 11,

        /// <summary>A family house is finished (spec 014 §7). Information.</summary>
        HouseBuilt = 12,

        /// <summary>A household couldn't pay the season's rent; CropId is its first member's name key.</summary>
        RentMissed = 13,

        /// <summary>A household left the town; CropId is its first member's name key.</summary>
        HouseholdLeft = 14,

        /// <summary>A hand retired (and went home if he lived alone); CropId is his name key. Information.</summary>
        HandRetired = 15,

        /// <summary>A family moved into a family house (spec 014 §3.10); CropId is the man's (or the hand's) name key. Information.</summary>
        FamilyMovedIn = 16,

        /// <summary>An HR event waits for the player (spec 015 §3.7); CropId is the worker's name key.</summary>
        HrEvent = 17,

        /// <summary>The village's school opened (spec 018 §5). Information.</summary>
        SchoolOpened = 18,

        /// <summary>The close would come up short and you haven't said what pays it (spec 019 §3.5). Needs you.</summary>
        CloseShort = 19,

        /// <summary>The town's close would leave a department unpaid (spec 021 §3.11). Names no money. Needs you.</summary>
        TreasuryShort = 20,

        /// <summary>The code of conduct begins: poll day (spec 041 §3.3). Information.</summary>
        PollDay = 21,

        /// <summary>A poll was held and its count waits to be seen (spec 041 §3.3). Information.</summary>
        PollHeld = 22,

        /// <summary>A festival's day begins (spec 026 §3.1); CropId is the festival's id. Information.</summary>
        FestivalDay = 23,

        /// <summary>A promise falls due, or a petition is about to go unanswered (ADR 0336); CropId is its topic. Needs you.</summary>
        PetitionDue = 24,

        /// <summary>A petition was answered or a promise kept; CropId is its topic. Information.</summary>
        PetitionDone = 25,

        /// <summary>A promise was broken or a petition went unanswered; CropId is its topic. Information.</summary>
        PetitionLapsed = 26,

        /// <summary>Other cities wrote with offers (spec 052 §5); CropId is the good, or null for two. Needs you.</summary>
        ContractsOffered = 27,

        /// <summary>A season contract will fall short (spec 052 §3.5); CropId is its good. Needs you.</summary>
        ContractBehind = 28,

        /// <summary>The season ends and a company you hold, in trouble, fails or recovers when you are next there (spec 053 §3.2); CropId is its name. Needs you.</summary>
        CompanyDecides = 29,
    }

    public enum NotifyImportance
    {
        Urgent = 0,
        NeedsYou = 1,
        Information = 2,
    }

    /// <summary>One thing that happens while the player is away: when (wall clock) and what.</summary>
    public readonly struct AbsenceItem
    {
        public long WallUtc { get; }
        public NotifyKind Kind { get; }

        /// <summary>The crop, garden crop, fruit or good it is about, a person's names as text keys ("name.ramesh|surname.patil"), or null.</summary>
        public string CropId { get; }

        /// <summary>Before a person's names: they lived alone, so it is about them and not a family.</summary>
        public const string Alone = "alone:";

        /// <summary>A house that is a big building of 16 flats (spec 047 §3.3): the note says so.</summary>
        public const string Big = "big";

        public AbsenceItem(long wallUtc, NotifyKind kind, string cropId)
        {
            WallUtc = wallUtc;
            Kind = kind;
            CropId = cropId;
        }
    }

    /// <summary>A notification to schedule: its text is a string-table key for the kind, the count and the crop (spec 008).</summary>
    public sealed class PlannedNotification
    {
        public long WallUtc { get; internal set; }
        public NotifyKind Kind { get; internal set; }
        public int Count { get; internal set; }

        /// <summary>The crop when every grouped item is about the same one, else null ("3 fields are ready").</summary>
        public string CropId { get; internal set; }
        public NotifyImportance Importance { get { return NotificationPlanner.ImportanceOf(Kind); } }
    }

    /// <summary>
    /// Plans local notifications when the app goes to the background (spec 007 §3.5, ADR 0041): the away advance runs on a
    /// copy of the town up to the away cap, and its events become notifications, ranked urgent, needs you, information,
    /// grouped, kept out of quiet hours and within the platform's pending limit. Deterministic, so what it says will happen
    /// does happen if the player stays away. The real town is never touched.
    /// </summary>
    public static class NotificationPlanner
    {
        public static NotifyImportance ImportanceOf(NotifyKind kind)
        {
            if (kind <= NotifyKind.ContractLapsed) return NotifyImportance.Urgent;
            return kind == NotifyKind.HandsWork || kind == NotifyKind.AnimalSick || kind == NotifyKind.CalfBorn || kind == NotifyKind.HouseBuilt || kind == NotifyKind.HandRetired
                || kind == NotifyKind.FamilyMovedIn || kind == NotifyKind.SchoolOpened || kind == NotifyKind.PollDay || kind == NotifyKind.PollHeld || kind == NotifyKind.FestivalDay
                || kind == NotifyKind.PetitionDone || kind == NotifyKind.PetitionLapsed
                ? NotifyImportance.Information : NotifyImportance.NeedsYou;
        }

        public static List<PlannedNotification> Plan(Simulation sim, NotifyDef def, bool enabled, int utcOffsetMinutes)
        {
            if (!enabled) return new List<PlannedNotification>();
            return Group(Absence(sim), def, utcOffsetMinutes);
        }

        /// <summary>The events of an away advance to the cap, run on a copy of the state.</summary>
        public static List<SimEvent> SimulateAbsence(Simulation sim)
        {
            Simulation copy = Simulation.FromState(sim.Config, sim.State.Clone(withCommandLog: false));
            copy.Execute(new Sync(copy.State.Clock.LastWallUtc + sim.Clock.AwayCapSeconds));
            return copy.DrainEvents();
        }

        /// <summary>What would be worth a notification during a full absence, at wall-clock times.</summary>
        public static List<AbsenceItem> Absence(Simulation sim)
        {
            long simTime = sim.State.Clock.SimTime, wall = sim.State.Clock.LastWallUtc;
            List<SimEvent> events = SimulateAbsence(sim);
            var items = new List<AbsenceItem>();
            if (Town.FestivalRules.On(sim) && Town.FestivalRules.State(sim).FestivalOn) // its day is a plain fact of the clock: no event starts it
            {
                long starts = Town.FestivalRules.State(sim).FestivalDay * ClockDef.SecondsPerDay - simTime;
                if (starts > 0 && starts <= sim.Clock.AwayCapSeconds) items.Add(new AbsenceItem(wall + starts, NotifyKind.FestivalDay, Town.FestivalRules.Def(sim).Kinds[Town.FestivalRules.State(sim).FestivalKind].Id));
            }
            long close = (simTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason - simTime;
            if (sim.State.Finance?.Shares != null && close <= sim.Clock.AwayCapSeconds) // it waits for you, so no event of the absence tells it
                foreach (Finance.CompanyState c in sim.State.Finance.Shares.Companies)
                    if (c.Status == Finance.CompanyStatus.Trouble && c.Shares > 0) items.Add(new AbsenceItem(wall + close, NotifyKind.CompanyDecides, Finance.ShareRules.NameOf(sim, c)));
            for (int i = 0; i < events.Count; i++)
            {
                SimEvent e = events[i];
                long at = wall + (e.SimTime - simTime);
                switch (e)
                {
                    case CloseShortAhead _: items.Add(new AbsenceItem(at, NotifyKind.CloseShort, null)); break;
                    case TreasuryShortAhead _: items.Add(new AbsenceItem(at, NotifyKind.TreasuryShort, null)); break;
                    case PetitionDue pd: items.Add(new AbsenceItem(at, NotifyKind.PetitionDue, Topic(pd.Topic))); break;
                    case PetitionEnded pe when !Town.ElectionRules.InOpposition(sim):
                        items.Add(new AbsenceItem(at, pe.Points > 0 ? NotifyKind.PetitionDone : NotifyKind.PetitionLapsed, Topic(pe.Topic)));
                        break;
                    case ContractsOffered co: items.Add(new AbsenceItem(at, NotifyKind.ContractsOffered, co.Goods.Count == 1 ? co.Goods[0] : null)); break;
                    case ContractBehind cb: items.Add(new AbsenceItem(at, NotifyKind.ContractBehind, cb.GoodId)); break;
                    case ConductStarted _: items.Add(new AbsenceItem(at, NotifyKind.PollDay, null)); break;
                    case VoteCounted _: items.Add(new AbsenceItem(at, NotifyKind.PollHeld, null)); break;
                    case LoanPaymentMissed _: items.Add(new AbsenceItem(at, NotifyKind.LoanMissed, null)); break;
                    case FinalNotice _: items.Add(new AbsenceItem(at, NotifyKind.FinalNotice, null)); break;
                    case ContractLapsed _: items.Add(new AbsenceItem(at, NotifyKind.ContractLapsed, null)); break;
                    case HandHutBuilt _: items.Add(new AbsenceItem(at, NotifyKind.HutBuilt, null)); break;
                    case BedReady b: items.Add(new AbsenceItem(at, NotifyKind.BedReady, b.GardenCropId)); break;
                    case CropReady c:
                        if (!HandWillTake(events, i, OrderTargetKind.Field, c.TileId)) items.Add(new AbsenceItem(at, NotifyKind.CropReady, c.CropId));
                        break;
                    case FruitRipe f:
                        if (!HandWillTake(events, i, OrderTargetKind.Tree, f.SlotId)) items.Add(new AbsenceItem(at, NotifyKind.FruitRipe, f.TreeId));
                        break;
                    case OrchardRipe r: // an orchard's batch, like a tree's (ADR 0090)
                        if (!HandWillTake(events, i, OrderTargetKind.Field, r.TileId)) items.Add(new AbsenceItem(at, NotifyKind.FruitRipe, r.Tree));
                        break;
                    case OrdersPosted p:
                        var goods = new List<string>();
                        foreach (Market.SupermarketOrder so in p.Orders) goods.Add(sim.Config.Game.Market.Goods[so.Good].Id);
                        items.Add(new AbsenceItem(at, NotifyKind.OrdersPosted, string.Join(",", goods)));
                        break;
                    case FeedLow f: items.Add(new AbsenceItem(at, NotifyKind.FeedLow, f.Good)); break;
                    case AnimalSick a: items.Add(new AbsenceItem(at, NotifyKind.AnimalSick, Livestock.LivestockRules.Find(sim, a.AnimalId)?.Name)); break;
                    case CalfBorn b: items.Add(new AbsenceItem(at, NotifyKind.CalfBorn, Livestock.LivestockRules.Find(sim, b.AnimalId)?.Name)); break;
                    case Events.BigBuildingDone big when big.Owner == 0: items.Add(new AbsenceItem(at, NotifyKind.HouseBuilt, AbsenceItem.Big)); break;
                    case Events.FamilyHouseBuilt _: items.Add(new AbsenceItem(at, NotifyKind.HouseBuilt, null)); break;
                    case Events.SchoolOpened _: items.Add(new AbsenceItem(at, NotifyKind.SchoolOpened, null)); break;
                    case Events.RentMissed m: items.Add(new AbsenceItem(at, NotifyKind.RentMissed, Person(sim, sim.State.Citizens.Household(m.HouseholdId)?.Members[0] ?? 0))); break;
                    case Events.HouseholdLeft l: items.Add(new AbsenceItem(at, NotifyKind.HouseholdLeft, (l.People == 1 ? AbsenceItem.Alone : "") + Person(sim, l.Name))); break;
                    case Events.CitizenRetired r: items.Add(new AbsenceItem(at, NotifyKind.HandRetired, Person(sim, r.Name))); break;
                    case Events.FamilyMovedIn f: items.Add(new AbsenceItem(at, NotifyKind.FamilyMovedIn, Person(sim, f.Name))); break;
                    case HrEventRaised h:
                        IStaff w = WorkRules.Find(sim, h.Place, h.WorkerId);
                        PersonName name = w is Hand hand ? hand.Name : w is Worker k ? k.Name : new PersonName(-1);
                        items.Add(new AbsenceItem(at, NotifyKind.HrEvent, name.First < 0 ? null : Person(sim, name)));
                        break;
                    case OrderExecuted o:
                        if (o.Action == OrderAction.Harvested || o.Action == OrderAction.Picked) items.Add(new AbsenceItem(at, NotifyKind.HandsWork, o.GoodId));
                        break;
                }
            }
            return items;
        }

        private static string Topic(int topic) { return topic.ToString(System.Globalization.CultureInfo.InvariantCulture); }

        /// <summary>A person for a note's text: the first name's text key, then "|" and the family name's when they have one (the founder's people are never the subject of a note).</summary>
        private static string Person(Simulation sim, PersonName n)
        {
            PeopleDefs p = sim.Config.Game.People;
            return p.Names[n.First].NameKey + (n.Family >= 0 ? "|" + p.FamilyNames[n.Family].NameKey : "");
        }

        private static string Person(Simulation sim, long citizenId)
        {
            People.Citizen c = sim.State.Citizens?.Citizen(citizenId);
            return c == null ? null : Person(sim, c.Name);
        }

        /// <summary>True when a standing order harvests or picks the target later in the same absence: then it isn't "ready" for the player.</summary>
        private static bool HandWillTake(List<SimEvent> events, int from, OrderTargetKind kind, long target)
        {
            for (int i = from + 1; i < events.Count; i++)
                if (events[i] is OrderExecuted o && o.Kind == kind && o.Target == target && (o.Action == OrderAction.Harvested || o.Action == OrderAction.Picked))
                    return true;
            return false;
        }

        /// <summary>
        /// Items moved out of quiet hours, grouped by kind (information within <c>infoGroupMinutes</c>, others within
        /// <c>groupWindowMinutes</c> of a group's first item), the most important first up to <c>maxPending</c>, in time order.
        /// </summary>
        public static List<PlannedNotification> Group(IReadOnlyList<AbsenceItem> items, NotifyDef def, int utcOffsetMinutes)
        {
            var moved = new List<AbsenceItem>(items.Count);
            foreach (AbsenceItem i in items) moved.Add(new AbsenceItem(OutOfQuiet(i.WallUtc, def, utcOffsetMinutes), i.Kind, i.CropId));
            moved.Sort((a, b) => a.WallUtc != b.WallUtc ? a.WallUtc.CompareTo(b.WallUtc) : a.Kind.CompareTo(b.Kind));

            var groups = new List<PlannedNotification>();
            foreach (AbsenceItem i in moved)
            {
                long window = 60L * (ImportanceOf(i.Kind) == NotifyImportance.Information ? def.InfoGroupMinutes : def.GroupWindowMinutes);
                PlannedNotification g = null;
                for (int k = groups.Count - 1; k >= 0; k--)
                    if (groups[k].Kind == i.Kind && i.WallUtc - groups[k].WallUtc <= window) { g = groups[k]; break; }
                if (g == null) groups.Add(new PlannedNotification { WallUtc = i.WallUtc, Kind = i.Kind, Count = 1, CropId = i.CropId });
                else
                {
                    g.Count++;
                    if (g.CropId != i.CropId) g.CropId = null;
                }
            }

            groups.Sort((a, b) => a.Importance != b.Importance ? a.Importance.CompareTo(b.Importance) : a.WallUtc.CompareTo(b.WallUtc));
            if (groups.Count > def.MaxPending) groups.RemoveRange(def.MaxPending, groups.Count - def.MaxPending);
            groups.Sort((a, b) => a.WallUtc != b.WallUtc ? a.WallUtc.CompareTo(b.WallUtc) : a.Kind.CompareTo(b.Kind));
            return groups;
        }

        /// <summary>A time inside quiet hours (device local time) moves to the end of them.</summary>
        public static long OutOfQuiet(long wallUtc, NotifyDef def, int utcOffsetMinutes)
        {
            long local = wallUtc + utcOffsetMinutes * 60L;
            long day = local - Mod(local, 86400);
            long minute = Mod(local, 86400) / 60;
            int from = def.QuietFromMinute, to = def.QuietToMinute;
            bool wraps = from > to;
            bool quiet = wraps ? (minute >= from || minute < to) : (minute >= from && minute < to);
            if (!quiet) return wallUtc;
            long end = day + to * 60L;
            if (wraps && minute >= from) end += 86400; // the evening part: quiet ends the next morning
            return end - utcOffsetMinutes * 60L;
        }

        private static long Mod(long a, long m) { long r = a % m; return r < 0 ? r + m : r; }
    }
}
