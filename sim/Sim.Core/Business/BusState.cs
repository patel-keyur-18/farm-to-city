using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>
    /// Your bus company's work (spec 039 §3.6, US-307): the fare preset, the roads ticked (a bit each, in roads.json's order), and this season's and last season's riders, those left waiting,
    /// the fares earned and the diesel paid. Save schema 34, hashed once the company exists.
    /// </summary>
    public sealed class BusState
    {
        public int Fare { get; internal set; }
        public int Roads { get; internal set; }

        public long Riders { get; internal set; }
        public long Waiting { get; internal set; }
        public long Earned { get; internal set; }
        public long Cost { get; internal set; }
        public long LastRiders { get; internal set; }
        public long LastWaiting { get; internal set; }
        public long LastEarned { get; internal set; }
        public long LastCost { get; internal set; }

        internal BusState Clone() { return (BusState)MemberwiseClone(); }

        internal void Close()
        {
            LastRiders = Riders; LastWaiting = Waiting; LastEarned = Earned; LastCost = Cost;
            Riders = 0; Waiting = 0; Earned = 0; Cost = 0;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Fare); h.WriteInt(Roads);
            h.WriteLong(Riders); h.WriteLong(Waiting); h.WriteLong(Earned); h.WriteLong(Cost);
            h.WriteLong(LastRiders); h.WriteLong(LastWaiting); h.WriteLong(LastEarned); h.WriteLong(LastCost);
        }

        internal static BusState ReadFrom(SaveReader r)
        {
            return new BusState
            {
                Fare = r.ReadInt(), Roads = r.ReadInt(), Riders = r.ReadLong(), Waiting = r.ReadLong(), Earned = r.ReadLong(), Cost = r.ReadLong(),
                LastRiders = r.ReadLong(), LastWaiting = r.ReadLong(), LastEarned = r.ReadLong(), LastCost = r.ReadLong(),
            };
        }
    }
}
