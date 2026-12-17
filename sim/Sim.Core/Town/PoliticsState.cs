using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>The highway junction's progress (spec 040 §3.5).</summary>
    public enum JunctionStatus
    {
        None = 0,
        Building = 1,
        Built = 2,
    }

    /// <summary>
    /// What the Town's politics keep (save schema 35, Sprint 44): the highway junction now; the poll, the chair and the rival (spec 041) join it.
    /// Hashed once any of it is used, so a town that never reaches the Town hashes as before.
    /// </summary>
    public sealed class PoliticsState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 35;

        public JunctionStatus Junction { get; internal set; }
        public long JunctionJobId { get; internal set; }
        public long JunctionStartedAt { get; internal set; }
        public long JunctionReadyAt { get; internal set; }

        /// <summary>What the town paid for it, indexed at the press.</summary>
        public long JunctionCost { get; internal set; }

        internal bool IsDefault { get { return Junction == JunctionStatus.None; } }

        internal PoliticsState Clone() { return (PoliticsState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Junction);
            h.WriteLong(JunctionJobId);
            h.WriteLong(JunctionStartedAt);
            h.WriteLong(JunctionReadyAt);
            h.WriteLong(JunctionCost);
        }

        internal static PoliticsState ReadFrom(SaveReader r)
        {
            return new PoliticsState { Junction = (JunctionStatus)r.ReadInt(), JunctionJobId = r.ReadLong(), JunctionStartedAt = r.ReadLong(), JunctionReadyAt = r.ReadLong(), JunctionCost = r.ReadLong() };
        }
    }
}
