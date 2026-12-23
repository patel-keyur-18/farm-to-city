using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>A hotel's nights sold (spec 043 §3.4, ADR 0284): yesterday's and this season's. Hashed once a hotel exists (schema 38).</summary>
    public sealed class HotelState
    {
        public const int Schema = 38;

        /// <summary>The season the count is for.</summary>
        public long Period { get; internal set; }
        public long NightsSeason { get; internal set; }
        public long NightsYesterday { get; internal set; }
        /// <summary>What last night's rooms paid, at the rate of that checkout.</summary>
        public long TakingsYesterday { get; internal set; }

        internal HotelState Clone() { return (HotelState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Period);
            h.WriteLong(NightsSeason);
            h.WriteLong(NightsYesterday);
            h.WriteLong(TakingsYesterday);
        }

        internal static HotelState ReadFrom(SaveReader r)
        {
            return new HotelState { Period = r.ReadLong(), NightsSeason = r.ReadLong(), NightsYesterday = r.ReadLong(), TakingsYesterday = r.ReadLong() };
        }
    }
}
