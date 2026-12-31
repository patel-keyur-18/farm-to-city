using System;
using System.Collections.Generic;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// Traffic on the six named roads (spec 053 §3.5, §3.6, US-328), from the City: at each close a road is clear, busy or jammed by the people whose nearest road it is and the lorry
    /// loads of your businesses over it, for each of its acres. A step a season at most, and never a worse one while you are away. A jam makes haulage dearer and buses slower. Buses that
    /// serve a road halve its people; an avenue takes twice as much.
    /// </summary>
    public static class TrafficRules
    {
        public const int Clear = 0, Busy = 1, Jammed = 2;
        public const string SanctionJob = "roadway.avenueSanction", WidenJob = "roadway.avenue";
        public const int Waiting = 1, Building = 2;

        public static TrafficDef Def(Simulation sim) { return RoadWayRules.Def(sim)?.Traffic; }

        public static AvenueDef Avenue(Simulation sim) { return RoadWayRules.Def(sim)?.Avenue; }

        public static bool On(Simulation sim) { return Def(sim) != null && Avenue(sim) != null && RoadWayRules.On(sim) && TownshipRules.CityReached(sim); }

        // ---- how full a road is ----

        /// <summary>
        /// The people whose home is nearest each road, by the way one walks (across and along the acres); the first in the content's order of two as near. A road whose lane is not laid yet
        /// is nobody's.
        /// </summary>
        public static int[] People(Simulation sim)
        {
            RoadsDef d = RoadWayRules.Def(sim);
            MapDef map = sim.Config.Game.Map;
            var n = new int[d.Roads.Count];
            if (sim.State.Citizens == null) return n;
            var near = new Dictionary<int, int>(); // the nearest road by home acre: many homes stand on one
            foreach (Household x in sim.State.Citizens.Households)
            {
                Building home = x.Away ? null : sim.State.Land.FindBuilding(x.HomeId);
                if (home == null || home.TileId < 0) continue;
                if (!near.TryGetValue(home.TileId, out int road)) near[home.TileId] = road = Nearest(sim, d, map, home.TileId);
                if (road >= 0) n[road] += x.Members.Count;
            }
            return n;
        }

        private static int Nearest(Simulation sim, RoadsDef d, MapDef map, int tile)
        {
            int best = -1, least = int.MaxValue, x = map.X(tile), y = map.Y(tile);
            for (int i = 0; i < d.Roads.Count; i++)
            {
                if (!BusRules.Laid(sim, i)) continue;
                foreach (int t in d.Roads[i].Tiles)
                {
                    int far = Math.Abs(map.X(t) - x) + Math.Abs(map.Y(t) - y);
                    if (far < least) { least = far; best = i; }
                }
            }
            return best;
        }

        /// <summary>What fills a road: its people, those your buses take off it, its lorry loads as people, and the sum for each acre.</summary>
        public struct Load
        {
            public int People, Acres;
            public bool Bus;

            /// <summary>Loads a day, to a tenth, and the room they take as people.</summary>
            public Fixed Lorries;
            public long LorryPeople;
            public int AnAcre;
        }

        /// <summary>How full a road is with the loads of a season (in grams), with or without your buses on it.</summary>
        public static Load Of(Simulation sim, int road, int people, long hauled, bool bus)
        {
            TrafficDef d = Def(sim);
            int acres = Math.Max(1, RoadWayRules.OpenAcres(sim, road)), days = sim.Clock.DaysPerSeason;
            long counted = bus ? (d.BusShare * Fixed.FromInt(people)).FloorToLong() : people, lorries = hauled * d.LoadPeople / (d.LoadGrams * days);
            return new Load { People = people, Acres = acres, Bus = bus, Lorries = Fixed.FromRatio(hauled, d.LoadGrams * days), LorryPeople = lorries, AnAcre = (int)((counted + lorries) / acres) };
        }

        /// <summary>A road as it is today: its people now, and the loads of the season just closed.</summary>
        public static Load Today(Simulation sim, int road) { return Of(sim, road, People(sim)[road], RoadWayRules.Of(sim, road).HauledLast, Served(sim, road)); }

        public static bool Served(Simulation sim, int road)
        {
            Business.Business b = BusRules.Of(sim);
            return BusRules.Working(sim, b) && BusRules.Has(b.Bus.Roads, road);
        }

        private static int Times(Simulation sim, int road) { return RoadWayRules.Of(sim, road).Avenue ? Avenue(sim).Times : 1; }

        /// <summary>Twice for an avenue, and a quarter more while traffic police stand there (ADR 0381).</summary>
        private static int Room(Simulation sim, int road, int people)
        {
            int n = people * Times(sim, road);
            return TrafficPoliceRules.Def(sim) != null && TrafficPoliceRules.Working(sim, road) ? TrafficPoliceRules.With(sim, n) : n;
        }

        /// <summary>From how many people an acre this road is busy, and jammed.</summary>
        public static int BusyFrom(Simulation sim, int road) { return Room(sim, road, Def(sim).Busy); }
        public static int JammedFrom(Simulation sim, int road) { return Room(sim, road, Def(sim).Jammed); }

        /// <summary>The step a load would be at, however long it has been so.</summary>
        public static int StepOf(Simulation sim, int road, int anAcre) { return anAcre >= JammedFrom(sim, road) ? Jammed : anAcre >= BusyFrom(sim, road) ? Busy : Clear; }

        /// <summary>Where a road stands: as it was read at the last close.</summary>
        public static int Step(Simulation sim, int road) { return On(sim) ? RoadWayRules.Of(sim, road).Traffic : Clear; }

        // ---- what a jam costs ----

        /// <summary>Haulage over a road and a truck's running cost there: a quarter more in a jam, on top of its condition.</summary>
        public static Fixed Haulage(Simulation sim, int road) { return Step(sim, road) == Jammed ? Fixed.One + Def(sim).JamHaulage : Fixed.One; }

        /// <summary>Bus trips on it: a quarter fewer in a jam.</summary>
        public static Fixed Bus(Simulation sim, int road) { return Step(sim, road) == Jammed ? Fixed.One - Def(sim).JamBus : Fixed.One; }

        /// <summary>A load of a business of yours went over these acres: it counts on each named road among them, once.</summary>
        internal static void Hauled(Simulation sim, List<int> route, long grams)
        {
            if (grams <= 0 || !On(sim)) return;
            RoadWayRules.Mend(sim);
            int seen = 0;
            foreach (int t in route)
            {
                int road = RoadWayRules.OfTile(sim, t);
                if (road < 0 || (seen & (1 << road)) != 0) continue;
                seen |= 1 << road;
                RoadWayRules.Of(sim, road).Hauled += grams;
            }
        }

        // ---- the close, and your return ----

        /// <summary>Each road is read: at most one step a season. A worse step waits while you are away; a better one doesn't.</summary>
        internal static void AtClose(Simulation sim)
        {
            if (!On(sim)) return;
            RoadWayRules.Mend(sim);
            int[] people = People(sim);
            for (int road = 0; road < RoadWayRules.Count(sim); road++)
            {
                RoadWayState w = RoadWayRules.Of(sim, road);
                w.HauledLast = w.Hauled;
                w.Hauled = 0;
                int at = StepOf(sim, road, Of(sim, road, people[road], w.HauledLast, Served(sim, road)).AnAcre);
                w.TrafficHeld = false;
                if (at > w.Traffic && sim.State.Clock.IsAway) w.TrafficHeld = true;
                else if (at != w.Traffic) Set(sim, road, w.Traffic + (at > w.Traffic ? 1 : -1));
            }
        }

        /// <summary>The road has more room than it had: a jam or a busy road it is enough for is over at once.</summary>
        internal static void Eased(Simulation sim, int road)
        {
            RoadWayState w = RoadWayRules.Of(sim, road);
            int at = StepOf(sim, road, Today(sim, road).AnAcre);
            w.TrafficHeld = false;
            if (at < w.Traffic) Set(sim, road, at);
        }

        private static void Set(Simulation sim, int road, int step)
        {
            RoadWayState w = RoadWayRules.Of(sim, road);
            bool worse = step > w.Traffic;
            w.Traffic = step;
            w.TrafficHeld = false;
            sim.Emit(new TrafficChanged(sim.State.Clock.SimTime, road, step, worse));
        }

        /// <summary>Back from an away advance: a worse step that waited lands now, one a road.</summary>
        internal static void OnReturn(Simulation sim)
        {
            if (!On(sim)) return;
            for (int road = 0; road < RoadWayRules.Count(sim); road++)
            {
                RoadWayState w = RoadWayRules.Of(sim, road);
                if (w.TrafficHeld && w.Traffic < Jammed) Set(sim, road, w.Traffic + 1);
            }
        }

        // ---- an avenue ----

        public static long Price(Simulation sim, int road) { return MarketRules.Indexed(sim, Avenue(sim).PricePerAcre * RoadWayRules.OpenAcres(sim, road)); }

        /// <summary>What the town pays now: all of it, or its share.</summary>
        public static long Charge(Simulation sim, int road, bool full) { long p = Price(sim, road); return full ? p : Money.MulRate(p, RoadWayRules.Def(sim).CouncilShare); }

        public static int Hours(Simulation sim, int road) { AvenueDef a = Avenue(sim); return Math.Max(a.MinHours, a.HoursPerAcre * RoadWayRules.OpenAcres(sim, road)); }

        /// <summary>Why a road cannot be widened now, before the money, or None.</summary>
        public static RejectReason CanWiden(Simulation sim, int road)
        {
            if (!On(sim) || road < 0 || road >= RoadWayRules.Count(sim)) return RejectReason.InvalidArgument;
            if (!TreasuryRules.IsOpen(sim)) return RejectReason.NoTreasury;
            RoadWayState w = RoadWayRules.Of(sim, road);
            if (w.Avenue) return RejectReason.AlreadyBuilt;
            if (w.Widening != 0 || w.Status == WayStatus.Sanctioning || w.Status == WayStatus.Building || w.Status == WayStatus.Repairing) return RejectReason.RoadBusy;
            if (w.Status != WayStatus.Paved) return RejectReason.PaveFirst;
            return w.Condition == (int)RoadCondition.Paved ? RejectReason.None : RejectReason.RepairFirst;
        }

        internal static RejectReason Widen(Simulation sim, int road, bool full, long gift)
        {
            RejectReason why = CanWiden(sim, road);
            if (why != RejectReason.None) return why;
            long now = sim.State.Clock.SimTime, charge = Charge(sim, road, full);
            RejectReason paid = RoadWayRules.Fund(sim, charge, gift);
            if (paid != RejectReason.None) return paid;
            TreasuryState t = TreasuryRules.State(sim);
            string work = "avenue_" + RoadWayRules.Def(sim).Roads[road].Id;
            t.Ledger.Post(now, sim.Period, "ledger.townWorks", "works:" + work, new Posting(Account.Buildings, charge), new Posting(Account.Cash, -charge));
            t.Works.Add(new WorkRecord { WorkId = work, Cost = charge, LifeSeasons = RoadWayRules.Def(sim).LifeSeasons, At = now });
            sim.Emit(new WorksCommissioned(now, work, charge));
            int wait = full ? 0 : RoadWayRules.Def(sim).SanctionDays * 24;
            if (wait > 0) Start(sim, road, Waiting, SanctionJob, wait);
            else Start(sim, road, Building, WidenJob, Hours(sim, road));
            return RejectReason.None;
        }

        private static void Start(Simulation sim, int road, int part, string job, int hours)
        {
            RoadWayState w = RoadWayRules.Of(sim, road);
            w.Widening = part;
            w.WidenAt = sim.State.Clock.SimTime + hours * 3600L;
            w.WidenJob = sim.ScheduleJob(job, road, w.WidenAt).Id;
        }

        /// <summary>The district says yes: the masons begin. The road stays open.</summary>
        internal sealed class Sanction : IJobHandler
        {
            public string JobType { get { return SanctionJob; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Job job)
            {
                int road = (int)job.TargetId;
                sim.CompleteJob(job);
                if (RoadWayRules.Of(sim, road).Widening == Waiting) Start(sim, road, Building, WidenJob, Hours(sim, road));
            }
        }

        /// <summary>The avenue is open: twice the room at once, so a jam it has room for is over.</summary>
        internal sealed class Widened : IJobHandler
        {
            public string JobType { get { return WidenJob; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Job job)
            {
                int road = (int)job.TargetId;
                sim.CompleteJob(job);
                RoadWayState w = RoadWayRules.Of(sim, road);
                if (w.Widening != Building) return;
                w.Widening = 0;
                w.WidenJob = 0; // WidenAt stays: the day it opened
                w.Avenue = true;
                w.Traffic = Math.Min(w.Traffic, StepOf(sim, road, Today(sim, road).AnAcre));
                w.TrafficHeld = false;
                sim.Emit(new AvenueOpened(sim.State.Clock.SimTime, road));
            }
        }
    }
}
