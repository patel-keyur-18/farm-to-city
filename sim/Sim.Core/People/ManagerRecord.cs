using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.People
{
    /// <summary>What a manager is to be judged on (spec 028 §3.2): the season's profit, or its sales.</summary>
    public enum ManagerTarget
    {
        Profit = 0,
        Growth = 1,
    }

    /// <summary>
    /// A business's settings at one moment (save schema 48): what a manager's report compares, the season's end against its start (spec 028 §3.2).
    /// </summary>
    public sealed class ManagerDay
    {
        public int Open { get; internal set; }
        public int Close { get; internal set; }

        /// <summary>The price factor of a shop, tuition centre or hardware store; the fee of a mill; the rate's step of a hotel.</summary>
        public Fixed Price { get; internal set; }
        public int Quality { get; internal set; }

        /// <summary>Its own input a day (a dairy's or tea stall's milk, a mill's wheat), and whether it buys the rest.</summary>
        public long Own { get; internal set; }
        public bool Buys { get; internal set; }

        /// <summary>The rice and oil mill's share on paddy, or the IT firm's desks on projects.</summary>
        public int Split { get; internal set; }

        /// <summary>A plant's lines that run, or a restaurant's dishes that are off, a bit each.</summary>
        public int Lines { get; internal set; }

        /// <summary>Grams a day made of each good, or put out.</summary>
        public long[] Goods { get; internal set; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Open); h.WriteInt(Close); h.WriteFixed(Price); h.WriteInt(Quality); h.WriteLong(Own); h.WriteBool(Buys); h.WriteInt(Split); h.WriteInt(Lines);
            h.WriteInt(Goods.Length);
            foreach (long g in Goods) h.WriteLong(g);
        }

        internal static ManagerDay ReadFrom(SaveReader r)
        {
            var d = new ManagerDay
            {
                Open = r.ReadInt(), Close = r.ReadInt(), Price = r.ReadFixed(), Quality = r.ReadInt(), Own = r.ReadLong(), Buys = r.ReadBool(), Split = r.ReadInt(), Lines = r.ReadInt(),
                Goods = new long[r.Count(ContentTable.Good)],
            };
            for (int i = 0, n = r.ReadCount(); i < n; i++) d.Goods[r.Slot(ContentTable.Good, i)] = r.ReadLong();
            return d;
        }
    }

    /// <summary>
    /// What makes a <see cref="Worker"/> a manager (spec 028 §3.2, save schema 23): his style, the target you set, the days of this season
    /// he mis-set, how often he missed in a row, and the report of the last close. A manager is hired, paid, renewed and asked for a raise
    /// like any worker (spec 015); he runs the business where a worker works it.
    /// </summary>
    public sealed class ManagerRecord
    {
        /// <summary>Index into <see cref="Definitions.ManagersDef.Styles"/> (the list only ever grows).</summary>
        public int Style { get; internal set; }
        public ManagerTarget Target { get; internal set; }

        /// <summary>Misses in a row (two lower his motivation).</summary>
        public int Misses { get; internal set; }

        /// <summary>Days of this season he has run, and the ones he mis-set; whether today is one.</summary>
        public int Days { get; internal set; }
        public int MisDays { get; internal set; }
        public bool MisToday { get; internal set; }

        /// <summary>The day (t ÷ day) he last set things, so a catch-up never sets one day twice.</summary>
        public long SetDay { get; internal set; } = -1;

        // The last close's report (period 0: none yet).
        public long ReportPeriod { get; internal set; }
        public ManagerTarget ReportTarget { get; internal set; }
        public long ReportGoal { get; internal set; }
        public long ReportResult { get; internal set; }
        public bool ReportMet { get; internal set; }
        public int ReportDays { get; internal set; }
        public int ReportMisDays { get; internal set; }

        /// <summary>The profit share he was paid for that season, and what he asked for after it (a raise), 0 when none.</summary>
        public long ReportShare { get; internal set; }

        /// <summary>The business's settings when he came or at the last close, and at that report its start and its end; null in a town saved before schema 48. Never changed once taken.</summary>
        public ManagerDay Began { get; internal set; }
        public ManagerDay ReportWas { get; internal set; }
        public ManagerDay ReportDay { get; internal set; }

        internal ManagerRecord Clone() { return (ManagerRecord)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Style); h.WriteInt((int)Target); h.WriteInt(Misses); h.WriteInt(Days); h.WriteInt(MisDays); h.WriteBool(MisToday); h.WriteLong(SetDay);
            h.WriteLong(ReportPeriod); h.WriteInt((int)ReportTarget); h.WriteLong(ReportGoal); h.WriteLong(ReportResult); h.WriteBool(ReportMet);
            h.WriteInt(ReportDays); h.WriteInt(ReportMisDays); h.WriteLong(ReportShare);
            if (h is SaveWriter w && w.Schema < SaveCodec.ManagerDaySchema) return;
            foreach (ManagerDay d in new[] { Began, ReportWas, ReportDay })
            {
                h.WriteBool(d != null);
                d?.WriteTo(h);
            }
        }

        internal static ManagerRecord ReadFrom(SaveReader r)
        {
            var m = new ManagerRecord
            {
                Style = r.ReadInt(), Target = (ManagerTarget)r.ReadInt(), Misses = r.ReadInt(), Days = r.ReadInt(), MisDays = r.ReadInt(), MisToday = r.ReadBool(), SetDay = r.ReadLong(),
                ReportPeriod = r.ReadLong(), ReportTarget = (ManagerTarget)r.ReadInt(), ReportGoal = r.ReadLong(), ReportResult = r.ReadLong(), ReportMet = r.ReadBool(),
                ReportDays = r.ReadInt(), ReportMisDays = r.ReadInt(), ReportShare = r.ReadLong(),
            };
            if (r.Schema < SaveCodec.ManagerDaySchema) return m;
            m.Began = r.ReadBool() ? ManagerDay.ReadFrom(r) : null;
            m.ReportWas = r.ReadBool() ? ManagerDay.ReadFrom(r) : null;
            m.ReportDay = r.ReadBool() ? ManagerDay.ReadFrom(r) : null;
            return m;
        }
    }
}
