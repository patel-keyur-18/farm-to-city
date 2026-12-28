using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>The food plant's day as it settled at 19:00 (spec 042 §3.1): grams in and made by line, and the coins.</summary>
    public sealed class PlantDay
    {
        /// <summary>By line: your own input, the valley's, and what was made, grams.</summary>
        public long[] Own, Bought, Made;

        /// <summary>What the wholesaler, the village and your shops paid, what the input cost and the power (1/100 coin).</summary>
        public long Sales, Grain, Power;

        public PlantDay(int lines) { Own = new long[lines]; Bought = new long[lines]; Made = new long[lines]; }

        internal PlantDay Clone()
        {
            var c = (PlantDay)MemberwiseClone();
            c.Own = (long[])Own.Clone();
            c.Bought = (long[])Bought.Clone();
            c.Made = (long[])Made.Clone();
            return c;
        }

        public long OwnTotal { get { long n = 0; foreach (long v in Own) n += v; return n; } }
        public long BoughtTotal { get { long n = 0; foreach (long v in Bought) n += v; return n; } }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Own.Length);
            for (int i = 0; i < Own.Length; i++) { h.WriteLong(Own[i]); h.WriteLong(Bought[i]); h.WriteLong(Made[i]); }
            h.WriteLong(Sales); h.WriteLong(Grain); h.WriteLong(Power);
        }

        internal static PlantDay ReadFrom(SaveReader r)
        {
            int n = r.ReadCount();
            var d = new PlantDay(n);
            for (int i = 0; i < n; i++) { d.Own[i] = r.ReadLong(); d.Bought[i] = r.ReadLong(); d.Made[i] = r.ReadLong(); }
            d.Sales = r.ReadLong(); d.Grain = r.ReadLong(); d.Power = r.ReadLong();
            return d;
        }
    }

    /// <summary>
    /// A food plant's own state (spec 042 §3.1, ADR 0257): which lines are on and your own input a day for each (a change starts tomorrow: the day settles with
    /// what it began with), the day's capacity and power so far, whether the grid has stopped it, and the last day settled. Hashed once a plant exists (schema 36).
    /// </summary>
    public sealed class PlantState
    {
        public const int Schema = 36;

        /// <summary>The settings today's settlement runs on; a change is made to the <c>Next</c> ones and counts from the next settlement.</summary>
        public bool[] On { get; internal set; }

        /// <summary>Your own input a day by line, grams (milk: millilitres).</summary>
        public long[] Own { get; internal set; }

        public bool[] NextOn { get; internal set; }
        public long[] NextOwn { get; internal set; }

        /// <summary>The capacity added by the open hours so far today, and the power still to pay.</summary>
        public long CapToday { get; internal set; }
        public long PowerDue { get; internal set; }

        /// <summary>The grid has stopped it this hour (the alert is raised once, on the first idle hour after a working one).</summary>
        public bool Idle { get; internal set; }

        public PlantDay Last { get; internal set; }

        /// <summary>The textile mill has its own cleaning plant (spec 050 §3.6; save schema 45, hashed once built).</summary>
        public bool CleaningPlant { get; internal set; }

        internal PlantState(int lines)
        {
            On = new bool[lines];
            Own = new long[lines];
            for (int i = 0; i < lines; i++) On[i] = true;
            NextOn = (bool[])On.Clone();
            NextOwn = new long[lines];
            Last = new PlantDay(lines);
        }

        internal PlantState Clone()
        {
            var c = (PlantState)MemberwiseClone();
            c.On = (bool[])On.Clone();
            c.Own = (long[])Own.Clone();
            c.NextOn = (bool[])NextOn.Clone();
            c.NextOwn = (long[])NextOwn.Clone();
            c.Last = Last.Clone();
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(On.Length);
            for (int i = 0; i < On.Length; i++) { h.WriteBool(On[i]); h.WriteLong(Own[i]); h.WriteBool(NextOn[i]); h.WriteLong(NextOwn[i]); }
            h.WriteLong(CapToday); h.WriteLong(PowerDue); h.WriteBool(Idle);
            Last.WriteTo(h);
            if (h.Hashing ? CleaningPlant : !(h is SaveWriter c45 && c45.Schema < SaveCodec.CottonSchema)) h.WriteBool(CleaningPlant);
        }

        internal static PlantState ReadFrom(SaveReader r)
        {
            int n = r.ReadCount();
            var s = new PlantState(n);
            for (int i = 0; i < n; i++) { s.On[i] = r.ReadBool(); s.Own[i] = r.ReadLong(); s.NextOn[i] = r.ReadBool(); s.NextOwn[i] = r.ReadLong(); }
            s.CapToday = r.ReadLong(); s.PowerDue = r.ReadLong(); s.Idle = r.ReadBool();
            s.Last = PlantDay.ReadFrom(r);
            if (r.Schema >= SaveCodec.CottonSchema) s.CleaningPlant = r.ReadBool();
            return s;
        }
    }
}
