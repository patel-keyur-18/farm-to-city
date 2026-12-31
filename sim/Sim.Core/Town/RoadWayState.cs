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

        // ---- traffic and the avenue (spec 053 §3.5, §3.6; save schema 46, hashed once a road has any) ----

        /// <summary>0 clear, 1 busy, 2 jammed, as it was read at the last close; and a worse step that waits because you were away.</summary>
        public int Traffic { get; internal set; }
        public bool TrafficHeld { get; internal set; }

        /// <summary>The grams your businesses' loads carried over it, this season and the one just closed.</summary>
        public long Hauled { get; internal set; }
        public long HauledLast { get; internal set; }

        public bool Avenue { get; internal set; }

        /// <summary>The work on the avenue: 0 none, 1 waiting for the district, 2 the masons at work; its job, and when that part ends.</summary>
        public int Widening { get; internal set; }
        public long WidenJob { get; internal set; }
        public long WidenAt { get; internal set; }

        // ---- traffic police (ADR 0381; save schema 48, hashed once a road has had any) ----

        /// <summary>From when they stand on the road (0 none): 6:00 on the morning after they were posted; and the job that brings them.</summary>
        public long PoliceAt { get; internal set; }
        public long PoliceJob { get; internal set; }

        /// <summary>The days they worked this season before they were last stopped: the close still pays them.</summary>
        public int PoliceDays { get; internal set; }

        /// <summary>When they went back to the station because the town couldn't pay them, for the bell; 0 once posted again.</summary>
        public long PoliceLeft { get; internal set; }

        private bool Unpoliced { get { return PoliceAt == 0 && PoliceJob == 0 && PoliceDays == 0 && PoliceLeft == 0; } }

        private bool Quiet { get { return Traffic == 0 && !TrafficHeld && Hauled == 0 && HauledLast == 0 && !Avenue && Widening == 0; } }

        internal bool IsDefault { get { return Quiet && Unpoliced && TenderPay == 0 && Status == WayStatus.Unpaved && Condition == 0 && RenewalDue == 0 && JobId == 0 && ProjectId == 0 && Paid == 0 && !Shared && !Held && HeldWhy == 0 && WornAt == 0; } }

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
            if (h.Hashing ? !Quiet : !(h is SaveWriter t46 && t46.Schema < SaveCodec.ItFirmSchema))
            {
                h.WriteInt(Traffic); h.WriteBool(TrafficHeld); h.WriteLong(Hauled); h.WriteLong(HauledLast); h.WriteBool(Avenue); h.WriteInt(Widening); h.WriteLong(WidenJob); h.WriteLong(WidenAt);
            }
            if (h.Hashing ? !Unpoliced : !(h is SaveWriter p48 && p48.Schema < SaveCodec.ManagerDaySchema)) { h.WriteLong(PoliceAt); h.WriteLong(PoliceJob); h.WriteInt(PoliceDays); h.WriteLong(PoliceLeft); }
        }

        internal static RoadWayState ReadFrom(SaveReader r)
        {
            var w = new RoadWayState { Status = (WayStatus)r.ReadInt(), Condition = r.ReadInt(), RenewalDue = r.ReadLong(), JobId = r.ReadLong(), ProjectId = r.ReadLong(), Paid = r.ReadLong(), Shared = r.ReadBool(), Held = r.ReadBool(), HeldWhy = r.ReadInt(), WornAt = r.ReadLong() };
            if (r.Schema >= PoliticsState.ConflictSchema) w.TenderPay = r.ReadLong();
            if (r.Schema >= SaveCodec.ItFirmSchema)
            {
                w.Traffic = r.ReadInt(); w.TrafficHeld = r.ReadBool(); w.Hauled = r.ReadLong(); w.HauledLast = r.ReadLong(); w.Avenue = r.ReadBool();
                w.Widening = r.ReadInt(); w.WidenJob = r.ReadLong(); w.WidenAt = r.ReadLong();
            }
            if (r.Schema >= SaveCodec.ManagerDaySchema) { w.PoliceAt = r.ReadLong(); w.PoliceJob = r.ReadLong(); w.PoliceDays = r.ReadInt(); w.PoliceLeft = r.ReadLong(); }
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
