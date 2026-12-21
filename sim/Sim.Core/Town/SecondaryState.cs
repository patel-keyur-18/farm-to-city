using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    public enum SecondaryStatus { None = 0, Building = 1, Open = 2 }

    /// <summary>
    /// The secondary school (spec 036 §3.6, ADR 0262, save schema 37): built by the district on the council's share (the treasury's, or your gift). Hashed once used,
    /// so a town that never builds it hashes as before.
    /// </summary>
    public sealed class SecondaryState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 37;

        public SecondaryStatus Status { get; internal set; }
        public long StartedAt { get; internal set; }
        public long ReadyAt { get; internal set; }
        public long JobId { get; internal set; }

        /// <summary>What the council's share cost, indexed at the press, and whether you gave it.</summary>
        public long Share { get; internal set; }
        public bool Gifted { get; internal set; }

        internal bool IsDefault { get { return Status == SecondaryStatus.None && StartedAt == 0 && ReadyAt == 0 && JobId == 0 && Share == 0 && !Gifted; } }

        internal SecondaryState Clone() { return (SecondaryState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Status);
            h.WriteLong(StartedAt);
            h.WriteLong(ReadyAt);
            h.WriteLong(JobId);
            h.WriteLong(Share);
            h.WriteBool(Gifted);
        }

        internal static SecondaryState ReadFrom(SaveReader r)
        {
            return new SecondaryState { Status = (SecondaryStatus)r.ReadInt(), StartedAt = r.ReadLong(), ReadyAt = r.ReadLong(), JobId = r.ReadLong(), Share = r.ReadLong(), Gifted = r.ReadBool() };
        }
    }
}
