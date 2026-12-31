using System;
using System.Collections.Generic;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>One town building's repair clock (spec 046): the season whose close pays its next big repair (−1 before it stands), how worn it is, a held step, and a repair under way.</summary>
    public sealed class RepairState
    {
        /// <summary>The save schema that added it (with spec 045's bills).</summary>
        public const int Schema = 41;

        public long Due { get; internal set; } = -1;

        /// <summary>0 in good order, 1 worn, 2 worn out.</summary>
        public int Step { get; internal set; }

        /// <summary>A step missed while you were away: it lands on your return.</summary>
        public bool Held { get; internal set; }

        /// <summary>When the repair under way is done, or 0.</summary>
        public long ReadyAt { get; internal set; }

        internal bool IsDefault { get { return Due < 0 && Step == 0 && !Held && ReadyAt == 0; } }

        internal RepairState Clone() { return (RepairState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h) { h.WriteLong(Due); h.WriteInt(Step); h.WriteBool(Held); h.WriteLong(ReadyAt); }

        internal static RepairState ReadFrom(SaveReader r) { return new RepairState { Due = r.ReadLong(), Step = r.ReadInt(), Held = r.ReadBool(), ReadyAt = r.ReadLong() }; }
    }

    /// <summary>
    /// Big repairs (US-342, spec 046, ADR 0338): every building the treasury keeps up needs one each <c>seasons</c>, a share of its price today. The town pays by itself at the close, once
    /// its departments and debts are paid; unpaid, the building gives 75%, then 50%, never less, and never while you are away.
    /// </summary>
    public static class RepairRules
    {
        public const int School = 0, Clinic = 1, Watchman = 2, Hall = 3, Playground = 4, Tower = 5, Drains = 6, Generator = 7, Grid = 8, Collection = 9, Recycling = 10,
            Treatment = 11, Sewage = 12, Secondary = 13, Police = 14, Fire = 15, Embankment = 16, SolarPark = 17, College = 18, Hospital = 19, Count = 20;

        /// <summary>The buildings a save has held since schema 41; those after them are written with what added them.</summary>
        internal const int FirstCount = 17;

        /// <summary>The slots a save holds for enlarging since schema 43, however many buildings come after.</summary>
        internal const int EnlargedCount = 18;

        /// <summary>The buildings' names in content and text keys, by index.</summary>
        public static readonly IReadOnlyList<string> Ids = Array.AsReadOnly(new[] { "school", "clinic", "watchman", "hall", "playground", "tower", "drains", "generator", "grid", "collection",
            "recycling", "treatment", "sewage", "secondary", "police", "fire", "embankment", "solar", "college", "hospital" });

        private static readonly int[] Utilities = { UtilityDef.Tower, UtilityDef.Drains, UtilityDef.Generator, UtilityDef.Grid, UtilityDef.Collection, UtilityDef.Recycling, UtilityDef.Treatment, UtilityDef.Sewage };

        public static RepairsDef Def(Simulation sim) { return sim.Config.Game?.Treasury?.Repairs; }

        public static bool On(Simulation sim) { return Def(sim) != null && sim.State.Township != null && TreasuryRules.IsOpen(sim); }

        public static RepairState Of(Simulation sim, int i) { return sim.State.Township.Repairs[i]; }

        /// <summary>A civic building's index here (watchman, hall, playground).</summary>
        public static int OfCivic(int civic) { return civic == CivicDef.Watchman ? Watchman : civic == CivicDef.Hall ? Hall : Playground; }

        public static int OfUtility(int utility) { return Tower + Array.IndexOf(Utilities, utility); }

        private static int CivicOf(int i) { return i == Watchman ? CivicDef.Watchman : i == Hall ? CivicDef.Hall : CivicDef.Playground; }

        /// <summary>The utility a building here is, or −1.</summary>
        internal static int UtilityAt(int i) { return IsUtility(i) ? Utilities[i - Tower] : -1; }

        private static bool IsUtility(int i) { return i >= Tower && i <= Sewage; }

        public static bool Stands(Simulation sim, int i)
        {
            if (IsUtility(i)) return UtilityRules.On(sim) && UtilityRules.Built(sim, Utilities[i - Tower]);
            switch (i)
            {
                case School: return SchoolRules.On(sim) && SchoolRules.IsOpen(sim);
                case Clinic: return ClinicRules.On(sim) && ClinicRules.IsOpen(sim);
                case Secondary: return SecondarySchoolRules.IsOpen(sim);
                case Police: return StationRules.IsOpen(sim, StationRules.Police);
                case Fire: return StationRules.IsOpen(sim, StationRules.Fire);
                case Embankment: return FloodRules.IsOpen(sim);
                case SolarPark: return SolarRules.IsOpen(sim);
                case College: return CollegeRules.IsOpen(sim);
                case Hospital: return HospitalRules.IsOpen(sim);
                default: return CivicRules.Built(sim, CivicOf(i));
            }
        }

        /// <summary>It stands and does its work: a tower or drains standing by, a generator the grid replaced and a watchman's post stood down don't age (§3.1).</summary>
        public static bool InUse(Simulation sim, int i)
        {
            return Stands(sim, i) && (IsUtility(i) ? UtilityRules.Active(sim, Utilities[i - Tower]) : i != Watchman || !CivicRules.StoodDown(sim, CivicDef.Watchman));
        }

        /// <summary>One big repair at today's prices: the content's share of what the building costs the town now (the town's share of one built with the district).</summary>
        public static long Price(Simulation sim, int i) { return Money.MulRate(Whole(sim, i), Def(sim).Share); }

        /// <summary>What the building costs the town today, its steps with it.</summary>
        public static long Whole(Simulation sim, int i) { return EnlargeRules.Grown(sim, i, Unenlarged(sim, i)); } // with its steps (spec 047 §3.5)

        /// <summary>What it cost to build, at today's prices and before any step.</summary>
        public static long Unenlarged(Simulation sim, int i)
        {
            long whole;
            if (IsUtility(i)) whole = UtilityRules.Cost(sim, Utilities[i - Tower]);
            else switch (i)
            {
                case School: whole = SchoolRules.Price(sim); break;
                case Clinic: whole = ClinicRules.Price(sim); break;
                case Secondary: whole = TreasuryRules.WorkCost(sim, SecondarySchoolRules.Def(sim).Work); break;
                case Police: whole = TreasuryRules.WorkCost(sim, StationRules.Def(sim, StationRules.Police).Work); break;
                case Fire: whole = TreasuryRules.WorkCost(sim, StationRules.Def(sim, StationRules.Fire).Work); break;
                case Embankment: whole = TreasuryRules.WorkCost(sim, FloodRules.Embankment(sim).Work); break;
                case SolarPark: whole = SolarRules.Share(sim); break;
                case College: whole = CollegeRules.Share(sim); break;
                case Hospital: whole = HospitalRules.Share(sim); break;
                default: whole = CivicRules.Cost(sim, CivicOf(i)) * (i == Watchman ? Math.Max(1, WatchPostRules.Built(sim)) : 1); break; // every post at once (ADR 0380)
            }
            return whole;
        }

        /// <summary>What the building gives for its wear: 1, then the content's <c>worn</c> and <c>wornOut</c>.</summary>
        public static Fixed Strength(Simulation sim, int i)
        {
            RepairsDef d = Def(sim);
            if (d == null || sim.State.Township == null) return Fixed.One;
            int step = Of(sim, i).Step;
            return step == 0 ? Fixed.One : step == 1 ? d.Worn : d.WornOut;
        }

        /// <summary>Seasons from this one to the close that pays it: 0 is this season's close, less is overdue.</summary>
        public static long SeasonsLeft(Simulation sim, int i) { return Of(sim, i).Due - sim.Period; }

        /// <summary>The buildings with a repair ahead or overdue, the soonest first, content order among equals.</summary>
        public static List<int> Coming(Simulation sim)
        {
            var list = new List<int>();
            if (!On(sim)) return list;
            for (int i = 0; i < Count; i++)
            {
                if (!InUse(sim, i) || Of(sim, i).Due < 0) continue;
                int at = list.Count;
                while (at > 0 && Of(sim, list[at - 1]).Due > Of(sim, i).Due) at--;
                list.Insert(at, i);
            }
            return list;
        }

        // ---- the clock ----

        /// <summary>Each hour: a building that has come to stand starts its clock, and a repair whose day is over is done.</summary>
        internal static void Hourly(Simulation sim)
        {
            if (!On(sim)) return;
            long now = sim.State.Clock.SimTime;
            for (int i = 0; i < Count; i++)
            {
                RepairState r = Of(sim, i);
                if (r.ReadyAt > 0 && now >= r.ReadyAt)
                {
                    r.ReadyAt = 0;
                    r.Step = 0;
                    sim.Emit(new RepairDone(now, i));
                }
            }
            Start(sim);
        }

        /// <summary>
        /// Starts the clock of every building that stands without one (§3.1, §3.6): a new one from now; in a town older than this rule each counts its age from the season it was
        /// built, and those due already, or within two seasons, take turns, the oldest first, from two seasons on.
        /// </summary>
        internal static void Start(Simulation sim)
        {
            var late = new List<int>();
            for (int i = 0; i < Count; i++)
            {
                RepairState r = Of(sim, i);
                if (r.Due >= 0 || !Stands(sim, i)) continue;
                long due = BuiltAt(sim, i) / sim.Clock.SecondsPerSeason + Def(sim).Seasons;
                r.Due = due >= sim.Period + Def(sim).Seasons - 1 ? sim.Period + Def(sim).Seasons : due; // built just now: from the season it opened, not the one it was ordered in
                if (r.Due >= sim.Period + 2) continue;
                int at = late.Count;
                while (at > 0 && Of(sim, late[at - 1]).Due > r.Due) at--;
                late.Insert(at, i);
            }
            for (int k = 0; k < late.Count; k++) Of(sim, late[k]).Due = sim.Period + 2 + k;
        }

        /// <summary>
        /// The close, when the departments and the debts are paid (§3.3): each due repair whole or not at all, the longest overdue first; an unpaid one drops the building a step, or holds it if you
        /// are away. A building out of use doesn't age.
        /// </summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            if (!On(sim)) return;
            for (int i = 0; i < Count; i++) if (Of(sim, i).Due >= 0 && Stands(sim, i) && !InUse(sim, i)) Of(sim, i).Due++;
            foreach (int i in Coming(sim))
            {
                RepairState r = Of(sim, i);
                if (r.Due > closing) break; // soonest first
                long price = Price(sim, i);
                if (TreasuryRules.State(sim).Ledger.CanAfford(price)) { Pay(sim, i, price, closing); continue; }
                if (sim.State.Clock.IsAway) r.Held = true;
                else Wear(sim, i);
            }
        }

        private static void Pay(Simulation sim, int i, long price, long period)
        {
            RepairState r = Of(sim, i);
            long now = sim.State.Clock.SimTime;
            TreasuryRules.State(sim).Ledger.Post(now, period, "ledger.townRepair", "repair:" + Ids[i], new Posting(Account.BigRepairs, price), new Posting(Account.Cash, -price));
            r.Due = sim.Period + Def(sim).Seasons;
            r.Held = false;
            r.ReadyAt = now + Def(sim).Hours * 3600L;
            sim.Emit(new RepairPaid(now, i, price));
        }

        private static void Wear(Simulation sim, int i)
        {
            RepairState r = Of(sim, i);
            r.Held = false;
            if (r.Step < 2) r.Step++;
            sim.Emit(new RepairMissed(sim.State.Clock.SimTime, i, r.Step));
        }

        /// <summary>Back from an away advance: each held step lands now, one at most a building.</summary>
        internal static void OnReturn(Simulation sim)
        {
            if (!On(sim)) return;
            for (int i = 0; i < Count; i++) if (Of(sim, i).Held) Wear(sim, i);
        }

        // ---- repair now (§3.5) ----

        public static RejectReason CanRepair(Simulation sim, int i)
        {
            if (!On(sim)) return RejectReason.NoTreasury;
            if (i < 0 || i >= Count || !InUse(sim, i) || Of(sim, i).Due < 0) return RejectReason.InvalidArgument;
            if (Of(sim, i).ReadyAt > 0) return RejectReason.RepairUnderWay;
            return SeasonsLeft(sim, i) > 1 ? RejectReason.RepairNotDue : RejectReason.None;
        }

        internal static RejectReason Repair(Simulation sim, int i, bool gift)
        {
            RejectReason why = CanRepair(sim, i);
            if (why != RejectReason.None) return why;
            long price = Price(sim, i);
            if (gift)
            {
                RejectReason given = TreasuryRules.Give(sim, Math.Max(price, TreasuryRules.Def(sim).GiftMinimum));
                if (given != RejectReason.None) return given;
            }
            else if (!TreasuryRules.State(sim).Ledger.CanAfford(price)) return RejectReason.InsufficientFunds;
            Pay(sim, i, price, sim.Period);
            return RejectReason.None;
        }

        // ---- what the pages and the bell say ----

        /// <summary>What the town would be missing for the repairs its next close should pay, up to and with this one (0: it has the money).</summary>
        public static long ShortFor(Simulation sim, int building)
        {
            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            long left = f.Cash + f.Income - f.Due;
            foreach (int i in Coming(sim))
            {
                left -= Price(sim, i);
                if (i == building) break;
            }
            return Math.Max(0, -left);
        }

        private static long BuiltAt(Simulation sim, int i)
        {
            if (i == School) return SchoolRules.State(sim).ReadyAt;
            if (i == Clinic) return ClinicRules.State(sim).ReadyAt;
            string work = IsUtility(i) ? UtilityRules.Def(sim, Utilities[i - Tower]).Work : i == Secondary ? SecondarySchoolRules.Def(sim).Work : i == Police ? StationRules.Def(sim, StationRules.Police).Work
                : i == Fire ? StationRules.Def(sim, StationRules.Fire).Work : i == Embankment ? FloodRules.Embankment(sim).Work : i == SolarPark ? SolarRules.Def(sim).Work : i == College ? CollegeRules.Def(sim).Work : i == Hospital ? HospitalRules.Def(sim).Work : CivicRules.Def(sim, CivicOf(i)).Work;
            foreach (WorkRecord w in TreasuryRules.State(sim).Works) if (w.WorkId == work) return w.At;
            return sim.State.Clock.SimTime;
        }
    }
}
