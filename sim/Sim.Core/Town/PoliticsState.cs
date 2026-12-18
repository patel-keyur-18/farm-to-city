using System.Collections.Generic;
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

    /// <summary>Lots you hold in one of the town's bonds, bought together: <see cref="Since"/> is the sim time its coupon last paid (spec 040 §3.7).</summary>
    public sealed class BondLot
    {
        public long DebtId { get; internal set; }
        public int Lots { get; internal set; }
        public long Since { get; internal set; }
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

        /// <summary>Your lots in the town's bonds (spec 040 §3.7), oldest first.</summary>
        public List<BondLot> Lots { get; internal set; } = new List<BondLot>();

        internal bool IsDefault { get { return Junction == JunctionStatus.None && Lots.Count == 0; } }

        internal PoliticsState Clone()
        {
            var c = (PoliticsState)MemberwiseClone();
            c.Lots = Lots.ConvertAll(l => new BondLot { DebtId = l.DebtId, Lots = l.Lots, Since = l.Since });
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Junction);
            h.WriteLong(JunctionJobId);
            h.WriteLong(JunctionStartedAt);
            h.WriteLong(JunctionReadyAt);
            h.WriteLong(JunctionCost);
            h.WriteInt(Lots.Count);
            foreach (BondLot l in Lots) { h.WriteLong(l.DebtId); h.WriteInt(l.Lots); h.WriteLong(l.Since); }
        }

        internal static PoliticsState ReadFrom(SaveReader r)
        {
            var p = new PoliticsState { Junction = (JunctionStatus)r.ReadInt(), JunctionJobId = r.ReadLong(), JunctionStartedAt = r.ReadLong(), JunctionReadyAt = r.ReadLong(), JunctionCost = r.ReadLong() };
            for (int i = 0, n = r.ReadCount(); i < n; i++) p.Lots.Add(new BondLot { DebtId = r.ReadLong(), Lots = r.ReadInt(), Since = r.ReadLong() });
            return p;
        }
    }
}
