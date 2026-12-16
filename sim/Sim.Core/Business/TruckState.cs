using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>
    /// Your truck company's work (spec 039 §3.5, US-161): the rate preset for town hauls, the legs your own loads have taken today, and this season's and last season's legs, earnings and
    /// running cost by kind of work (your own loads, the town's hauls, outside hauls). Save schema 34, hashed once the company exists.
    /// </summary>
    public sealed class TruckState
    {
        public const int Own = 0, Town = 1, Outside = 2, Kinds = 3;

        /// <summary>The rate preset for town hauls (an index into the type's rates).</summary>
        public int Rate { get; internal set; }

        /// <summary>The day the counters below belong to (a sim day number), and the legs your own loads have taken from it.</summary>
        public long Day { get; internal set; }
        public int LegsToday { get; internal set; }

        /// <summary>The kilos your own businesses' loads have sent by truck that day, in grams: small loads share a trip.</summary>
        public long GramsToday { get; internal set; }

        /// <summary>This season's legs and coins earned by kind, and the diesel and wear paid.</summary>
        public long[] Legs { get; internal set; } = new long[Kinds];
        public long[] Earned { get; internal set; } = new long[Kinds];
        public long Cost { get; internal set; }

        /// <summary>Last season's, for the sheet's comparison.</summary>
        public long[] LastLegs { get; internal set; } = new long[Kinds];
        public long[] LastEarned { get; internal set; } = new long[Kinds];
        public long LastCost { get; internal set; }

        /// <summary>Mandi loads your truck has carried this season, and the cart hire it saved the farm (1/100 coin).</summary>
        public long MandiLoads { get; internal set; }
        public long MandiSaved { get; internal set; }
        public long LastMandiLoads { get; internal set; }
        public long LastMandiSaved { get; internal set; }

        internal TruckState Clone()
        {
            var c = (TruckState)MemberwiseClone();
            c.Legs = (long[])Legs.Clone(); c.Earned = (long[])Earned.Clone(); c.LastLegs = (long[])LastLegs.Clone(); c.LastEarned = (long[])LastEarned.Clone();
            return c;
        }

        internal void Close()
        {
            for (int k = 0; k < Kinds; k++) { LastLegs[k] = Legs[k]; LastEarned[k] = Earned[k]; Legs[k] = 0; Earned[k] = 0; }
            LastCost = Cost; Cost = 0;
            LastMandiLoads = MandiLoads; LastMandiSaved = MandiSaved; MandiLoads = 0; MandiSaved = 0;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Rate); h.WriteLong(Day); h.WriteInt(LegsToday); h.WriteLong(GramsToday);
            foreach (long[] a in new[] { Legs, Earned, LastLegs, LastEarned }) foreach (long v in a) h.WriteLong(v);
            h.WriteLong(Cost); h.WriteLong(LastCost);
            h.WriteLong(MandiLoads); h.WriteLong(MandiSaved); h.WriteLong(LastMandiLoads); h.WriteLong(LastMandiSaved);
        }

        internal static TruckState ReadFrom(SaveReader r)
        {
            var s = new TruckState { Rate = r.ReadInt(), Day = r.ReadLong(), LegsToday = r.ReadInt(), GramsToday = r.ReadLong() };
            foreach (long[] a in new[] { s.Legs, s.Earned, s.LastLegs, s.LastEarned }) for (int i = 0; i < Kinds; i++) a[i] = r.ReadLong();
            s.Cost = r.ReadLong(); s.LastCost = r.ReadLong();
            s.MandiLoads = r.ReadLong(); s.MandiSaved = r.ReadLong(); s.LastMandiLoads = r.ReadLong(); s.LastMandiSaved = r.ReadLong();
            return s;
        }
    }
}
