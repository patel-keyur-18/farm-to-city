using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>Where one of the six roads stands (spec 039 §3.1): not paved, waiting for the district's sanction, being built, paved, or being repaired.</summary>
    public enum WayStatus
    {
        Unpaved = 0,
        Sanctioning = 1,
        Building = 2,
        Paved = 3,
        Repairing = 4,
    }

    /// <summary>One road's state: its petition or build, its condition, its renewal clock and a step held while you were away (spec 039 §3.2).</summary>
    public sealed class RoadWayState
    {
        public WayStatus Status { get; internal set; }

        /// <summary>A <see cref="Sim.Core.Definitions.RoadCondition"/>; meaningful once paved.</summary>
        public int Condition { get; internal set; }

        /// <summary>The period whose opening close pays the renewal (spec 039 §3.2): paving or the last renewal + <c>renewalSeasons</c>.</summary>
        public long RenewalDue { get; internal set; }

        /// <summary>The sanction's or the repair's job while one waits, else 0; and the build's project while it works.</summary>
        public long JobId { get; internal set; }
        public long ProjectId { get; internal set; }

        /// <summary>What the treasury paid: the share or all of the paving (a petition), or the repair.</summary>
        public long Paid { get; internal set; }

        /// <summary>The district's share was taken (the petition waited for its sanction), not the whole price.</summary>
        public bool Shared { get; internal set; }

        /// <summary>A close fell while you were away with the road's upkeep or renewal unpaid: one step lands at your next live moment (spec 039 §3.2, G7).</summary>
        public bool Held { get; internal set; }

        /// <summary>The step's reason: 1 upkeep unpaid, 2 renewal unpaid.</summary>
        public int HeldWhy { get; internal set; }

        /// <summary>Season of the last step down (kept for the sheet's "worn since").</summary>
        public long WornAt { get; internal set; }

        /// <summary>A won tender (spec 041 §3.8, G29): the firm's price for the paving's masons, or 0 for none. The firm was paid at the commission; the build starts with it (save schema 36).</summary>
        public long TenderPay { get; internal set; }

        internal bool IsDefault { get { return TenderPay == 0 && Status == WayStatus.Unpaved && Condition == 0 && RenewalDue == 0 && JobId == 0 && ProjectId == 0 && Paid == 0 && !Shared && !Held && HeldWhy == 0 && WornAt == 0; } }

        internal RoadWayState Clone() { return (RoadWayState)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt((int)Status);
            h.WriteInt(Condition);
            h.WriteLong(RenewalDue);
            h.WriteLong(JobId);
            h.WriteLong(ProjectId);
            h.WriteLong(Paid);
            h.WriteBool(Shared);
            h.WriteBool(Held);
            h.WriteInt(HeldWhy);
            h.WriteLong(WornAt);
            if (h.Hashing ? TenderPay != 0 : !(h is SaveWriter w && w.Schema < PoliticsState.ConflictSchema)) h.WriteLong(TenderPay);
        }

        internal static RoadWayState ReadFrom(SaveReader r)
        {
            var w = new RoadWayState { Status = (WayStatus)r.ReadInt(), Condition = r.ReadInt(), RenewalDue = r.ReadLong(), JobId = r.ReadLong(), ProjectId = r.ReadLong(), Paid = r.ReadLong(), Shared = r.ReadBool(), Held = r.ReadBool(), HeldWhy = r.ReadInt(), WornAt = r.ReadLong() };
            if (r.Schema >= PoliticsState.ConflictSchema) w.TenderPay = r.ReadLong();
            return w;
        }
    }

    /// <summary>The six roads' state, in <c>roads.json</c>'s order (spec 039 §4, save schema 33). Empty until a Township town first needs it; hashed once any road has a state.</summary>
    public sealed class RoadsState
    {
        /// <summary>The save schema that added it.</summary>
        public const int Schema = 33;

        public List<RoadWayState> Ways { get; internal set; } = new List<RoadWayState>();

        internal bool IsDefault { get { foreach (RoadWayState w in Ways) if (!w.IsDefault) return false; return true; } }

        internal RoadsState Clone() { return new RoadsState { Ways = Ways.ConvertAll(x => x.Clone()) }; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Ways.Count);
            foreach (RoadWayState w in Ways) w.WriteTo(h);
        }

        internal static RoadsState ReadFrom(SaveReader r)
        {
            var s = new RoadsState();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Ways.Add(RoadWayState.ReadFrom(r));
            return s;
        }
    }
}
