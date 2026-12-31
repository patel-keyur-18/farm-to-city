using System;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Maths;
using Sim.Core.Scheduling;

namespace Sim.Core.Town
{
    /// <summary>
    /// Traffic police (US-366, ADR 0381): quick help on a full road. From the City, once the police station is open, two of its constables stand on a busy or jammed road from 6:00 the
    /// next morning, on at most <c>roads</c> roads at a time, and the road takes a share more people. The town pays them from Safety at the season's close, for the days they worked;
    /// a close that can't pay them in full sends them back to the station.
    /// </summary>
    public static class TrafficPoliceRules
    {
        public const string Job = "traffic.police";
        private const long Day = ClockDef.SecondsPerDay;

        public static TrafficPoliceDef Def(Simulation sim) { return TrafficRules.Def(sim)?.Police; }

        public static bool On(Simulation sim) { return TrafficRules.On(sim) && Def(sim) != null && StationRules.On(sim) && TreasuryRules.IsOpen(sim); }

        /// <summary>They are posted on the road: at work, or coming at 6:00.</summary>
        public static bool Posted(Simulation sim, int road) { return RoadWayRules.Of(sim, road).PoliceAt > 0; }

        /// <summary>They stand on the road now.</summary>
        public static bool Working(Simulation sim, int road) { long at = RoadWayRules.Of(sim, road).PoliceAt; return at > 0 && at <= sim.State.Clock.SimTime; }

        /// <summary>The roads they are posted on.</summary>
        public static int Roads(Simulation sim)
        {
            int n = 0;
            for (int road = 0; road < RoadWayRules.Count(sim); road++) if (Posted(sim, road)) n++;
            return n;
        }

        /// <summary>From so many people an acre with them there.</summary>
        internal static int With(Simulation sim, int people) { return (int)(Fixed.FromInt(people) * (Fixed.One + Def(sim).Room)).FloorToLong(); }

        // ---- the money ----

        private static LineDef Line(Simulation sim)
        {
            foreach (LineDef l in TreasuryRules.Def(sim).Lines) if (l.Requires == LineRequires.TrafficPolice) return l;
            return null;
        }

        /// <summary>One road's a whole season, at today's prices.</summary>
        public static long Fee(Simulation sim) { LineDef l = Line(sim); return l == null ? 0 : TreasuryRules.OneAmount(sim, l); }

        /// <summary>The season being paid: the one that is closing while the treasury closes, else this one.</summary>
        private static long Season(Simulation sim) { return TreasuryRules.State(sim).Closing ? sim.Period - 1 : sim.Period; }

        /// <summary>The days they have worked on a road this season up to the day <paramref name="last"/>, the first and the last with them.</summary>
        private static int Days(Simulation sim, int road, long last)
        {
            RoadWayState w = RoadWayRules.Of(sim, road);
            if (w.PoliceAt == 0) return w.PoliceDays;
            long first = Math.Max(w.PoliceAt / Day, Season(sim) * sim.Clock.DaysPerSeason);
            return w.PoliceDays + (int)Math.Max(0, last - first + 1);
        }

        /// <summary>The days they have worked so far, today with them.</summary>
        public static int Worked(Simulation sim, int road) { return Days(sim, road, Working(sim, road) ? sim.State.Clock.SimTime / Day : -1); }

        /// <summary>The days the season's close will pay for if nothing changes.</summary>
        public static int DaysDue(Simulation sim)
        {
            int n = 0;
            if (On(sim)) for (int road = 0; road < RoadWayRules.Count(sim); road++) n += Days(sim, road, (Season(sim) + 1) * sim.Clock.DaysPerSeason - 1);
            return n;
        }

        /// <summary>What so many days cost, at a season's fee.</summary>
        public static long For(Simulation sim, int days) { return Fee(sim) * days / sim.Clock.DaysPerSeason; }

        // ---- posting and stopping ----

        /// <summary>Why they can't be posted on a road now, or None.</summary>
        public static RejectReason CanPost(Simulation sim, int road)
        {
            if (!On(sim)) return RejectReason.EraLocked;
            if (road < 0 || road >= RoadWayRules.Count(sim) || !Sim.Core.Business.BusRules.Laid(sim, road)) return RejectReason.InvalidArgument;
            if (!StationRules.IsOpen(sim, StationRules.Police)) return RejectReason.NoPoliceStation;
            if (Posted(sim, road)) return RejectReason.AlreadyFilled;
            if (Roads(sim) >= Def(sim).Roads) return RejectReason.TrafficPoliceBusy;
            int now = TrafficRules.Today(sim, road).AnAcre;
            if (TrafficRules.Step(sim, road) == TrafficRules.Clear && now < TrafficRules.BusyFrom(sim, road)) return RejectReason.RoadClear;
            return now >= With(sim, TrafficRules.JammedFrom(sim, road)) ? RejectReason.RoadTooFull : RejectReason.None;
        }

        /// <summary>6:00 on the next morning.</summary>
        public static long Starts(Simulation sim)
        {
            long t = sim.State.Clock.SimTime, six = t - t % Day + Def(sim).Hour * 3600L;
            return six > t ? six : six + Day;
        }

        internal static RejectReason Post(Simulation sim, int road)
        {
            RejectReason why = CanPost(sim, road);
            if (why != RejectReason.None) return why;
            RoadWayState w = RoadWayRules.Of(sim, road);
            w.PoliceAt = Starts(sim);
            w.PoliceJob = sim.ScheduleJob(Job, road, w.PoliceAt).Id;
            w.PoliceLeft = 0;
            sim.Emit(new TrafficPoliceChanged(sim.State.Clock.SimTime, road, TrafficPoliceChange.Posted));
            return RejectReason.None;
        }

        /// <summary>Back to the station at once. The road's word is read again at the season's close; the days they worked are paid there.</summary>
        internal static RejectReason Stop(Simulation sim, int road)
        {
            if (!On(sim) || road < 0 || road >= RoadWayRules.Count(sim) || !Posted(sim, road)) return RejectReason.NoStaff;
            Leave(sim, road, TrafficPoliceChange.Stopped);
            return RejectReason.None;
        }

        private static void Leave(Simulation sim, int road, TrafficPoliceChange how)
        {
            RoadWayState w = RoadWayRules.Of(sim, road);
            w.PoliceDays = Worked(sim, road);
            if (w.PoliceJob != 0) sim.CancelJob(w.PoliceJob);
            w.PoliceJob = 0;
            w.PoliceAt = 0;
            w.PoliceLeft = how == TrafficPoliceChange.Unpaid ? sim.State.Clock.SimTime : 0;
            sim.Emit(new TrafficPoliceChanged(sim.State.Clock.SimTime, road, how));
        }

        /// <summary>They take their places: more room at once, so a jam it is enough for is over.</summary>
        internal sealed class Begin : IJobHandler
        {
            public string JobType { get { return Job; } }
            public SystemOrder System { get { return SystemOrder.Population; } }

            public void OnDue(Simulation sim, Scheduling.Job job)
            {
                int road = (int)job.TargetId;
                sim.CompleteJob(job);
                RoadWayState w = RoadWayRules.Of(sim, road);
                if (w.PoliceAt == 0) return;
                w.PoliceJob = 0;
                sim.Emit(new TrafficPoliceChanged(sim.State.Clock.SimTime, road, TrafficPoliceChange.Started));
                TrafficRules.Eased(sim, road);
            }
        }

        // ---- the close ----

        /// <summary>The treasury's close has paid the lines: not in full, and they go back to the station. The days start again from none.</summary>
        internal static void NotePaid(Simulation sim, long[] amounts, long[] paid)
        {
            LineDef line = On(sim) ? Line(sim) : null;
            if (line == null) return;
            int i = 0;
            while (TreasuryRules.Def(sim).Lines[i] != line) i++;
            for (int road = 0; road < RoadWayRules.Count(sim); road++)
            {
                if (paid[i] < amounts[i] && Posted(sim, road)) Leave(sim, road, TrafficPoliceChange.Unpaid);
                RoadWayRules.Of(sim, road).PoliceDays = 0;
            }
        }
    }
}
