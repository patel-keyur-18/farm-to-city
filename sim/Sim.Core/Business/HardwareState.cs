using Sim.Core.Saves;
using Sim.Core.Maths;

namespace Sim.Core.Business
{
    /// <summary>
    /// What a hardware store has handed out (spec 038 §3.6, ADR 0276): the materials taken from today's supply, by good (0 bricks, 1 cement,
    /// 2 timber, 3 steel), and your kiln's bricks left over this morning that it may take first. Hashed once a store exists (schema 38).
    /// </summary>
    public sealed class HardwareState
    {
        public const int Schema = 38;

        /// <summary>The trader's day the counts are for (−1: none yet).</summary>
        public long Day { get; internal set; } = -1;

        public long[] Taken { get; internal set; } = new long[4];

        /// <summary>Bricks still in your kiln's yard after the morning's sale to the trader, less what the store has since taken.</summary>
        public long KilnLeft { get; internal set; }

        internal HardwareState Clone()
        {
            var c = (HardwareState)MemberwiseClone();
            c.Taken = (long[])Taken.Clone();
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Day);
            for (int i = 0; i < Taken.Length; i++) h.WriteLong(Taken[i]);
            h.WriteLong(KilnLeft);
        }

        internal static HardwareState ReadFrom(SaveReader r)
        {
            var s = new HardwareState { Day = r.ReadLong() };
            for (int i = 0; i < s.Taken.Length; i++) s.Taken[i] = r.ReadLong();
            s.KilnLeft = r.ReadLong();
            return s;
        }
    }
}
