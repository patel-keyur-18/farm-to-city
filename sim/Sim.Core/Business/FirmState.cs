using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>
    /// The construction firm's season (spec 038 §3.4, US-305): the mason-days still in the pool, and by where the work came from (your own builds, the town's builders,
    /// outside contracts) the days used and the coins earned this season and last. A post gives <c>masonDaysPerPost</c> a season; the pool refills at each close.
    /// </summary>
    public sealed class FirmState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 32;

        /// <summary>The kinds of work, in the order the pool serves them.</summary>
        public const int Own = 0, Builders = 1, Outside = 2, Kinds = 3;

        /// <summary>Mason-days left this season.</summary>
        public long PoolLeft { get; internal set; }

        /// <summary>This season's days used and coins earned, by kind of work.</summary>
        public long[] Days { get; internal set; } = new long[Kinds];
        public long[] Earned { get; internal set; } = new long[Kinds];

        /// <summary>Last season's, for the sheet's comparison.</summary>
        public long[] LastDays { get; internal set; } = new long[Kinds];
        public long[] LastEarned { get; internal set; } = new long[Kinds];

        internal FirmState Clone()
        {
            return new FirmState { PoolLeft = PoolLeft, Days = (long[])Days.Clone(), Earned = (long[])Earned.Clone(), LastDays = (long[])LastDays.Clone(), LastEarned = (long[])LastEarned.Clone() };
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(PoolLeft);
            foreach (long[] a in new[] { Days, Earned, LastDays, LastEarned })
                foreach (long v in a) h.WriteLong(v);
        }

        internal static FirmState ReadFrom(SaveReader r)
        {
            var f = new FirmState { PoolLeft = r.ReadLong() };
            foreach (long[] a in new[] { f.Days, f.Earned, f.LastDays, f.LastEarned })
                for (int i = 0; i < Kinds; i++) a[i] = r.ReadLong();
            return f;
        }
    }
}
