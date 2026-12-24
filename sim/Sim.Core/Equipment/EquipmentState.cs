using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Equipment
{
    /// <summary>A machine of yours, bought or leased (spec 013 §3.2).</summary>
    public sealed class Machine
    {
        public long Id { get; internal set; }

        /// <summary>Index into <c>EquipmentDefs.Machines</c>.</summary>
        public int Kind { get; internal set; }
        public bool Leased { get; internal set; }
        public long Since { get; internal set; }

        /// <summary>Money: what it cost (bought), its depreciation so far and the seasons depreciated; book = cost − depreciated.</summary>
        public long Cost { get; internal set; }
        public long Depreciated { get; internal set; }
        public int SeasonsDepreciated { get; internal set; }

        /// <summary>The player's choice to pay maintenance at each close (on by default), and whether this season's was paid.</summary>
        public bool Maintain { get; internal set; } = true;
        public bool Maintained { get; internal set; } = true;

        /// <summary>Broken until this sim time (0 working); a repair not yet paid keeps it broken until it is.</summary>
        public long BrokenUntil { get; internal set; }
        public long RepairDue { get; internal set; }

        /// <summary>This season's diesel (or a lease's rent) couldn't be paid: it stands idle until the next close.</summary>
        public bool Unpaid { get; internal set; }

        /// <summary>The bank loan secured on it, or 0.</summary>
        public long LoanId { get; internal set; }

        /// <summary>Hired out to neighbours on the days it works (US-256, ADR 0137): off until the player switches it on. Schema 21.</summary>
        public bool HireOut { get; internal set; }

        /// <summary>
        /// A tempo's legs (US-245, ADR 0162, schema 23): the day (a sim day index) and the legs it made that day for you, and this season's legs for you and for neighbours.
        /// Hashed once it has made one.
        /// </summary>
        public long LegsDay { get; internal set; }
        public int LegsUsed { get; internal set; }
        public int OwnLegs { get; internal set; }
        public int LetOutLegs { get; internal set; }

        /// <summary>The day (sim day index) it last ran legs for neighbours at midnight: that day's daily pass doubles its chance of breaking.</summary>
        public long LetDay { get; internal set; }

        /// <summary>Who works it (spec 044, schema 40): the founder, a hand (<see cref="OperatorId"/>) or a hired worker (his place is this machine's).</summary>
        public OperatorKind Operator { get; internal set; }
        public long OperatorId { get; internal set; }

        /// <summary>An older town's machine keeps working unnamed until this sim time (spec 044 §3.8), else 0.</summary>
        public long GraceUntil { get; internal set; }

        /// <summary>The season (1-based, 0 none) whose diesel has been paid since it was bought: naming an operator pays it once.</summary>
        public long FuelledSeason { get; internal set; }

        private bool Manned { get { return Operator != OperatorKind.None || OperatorId != 0 || GraceUntil != 0 || FuelledSeason != 0; } }

        private bool TempoUsed { get { return LegsDay != 0 || LegsUsed != 0 || OwnLegs != 0 || LetOutLegs != 0 || LetDay != 0; } }

        internal Machine Clone() { return (Machine)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Id);
            h.WriteRef(ContentTable.Machine, Kind);
            h.WriteBool(Leased);
            h.WriteLong(Since);
            h.WriteLong(Cost);
            h.WriteLong(Depreciated);
            h.WriteInt(SeasonsDepreciated);
            h.WriteBool(Maintain);
            h.WriteBool(Maintained);
            h.WriteLong(BrokenUntil);
            h.WriteLong(RepairDue);
            h.WriteBool(Unpaid);
            h.WriteLong(LoanId);
            if (h.Hashing ? HireOut : !(h is SaveWriter hw && hw.Schema < MapMigration.RingSchema)) h.WriteBool(HireOut); // schema 21; hashed once it is on
            if (h.Hashing ? TempoUsed : !(h is SaveWriter t23 && t23.Schema < Town.TownshipState.GrowthSchema)) { h.WriteLong(LegsDay); h.WriteInt(LegsUsed); h.WriteInt(OwnLegs); h.WriteInt(LetOutLegs); h.WriteLong(LetDay); } // schema 23; hashed once a tempo has made a leg
            if (h.Hashing ? Manned : !(h is SaveWriter o40 && o40.Schema < SaveCodec.OperatorSchema)) { h.WriteInt((int)Operator); h.WriteLong(OperatorId); h.WriteLong(GraceUntil); h.WriteLong(FuelledSeason); } // schema 40; hashed once used
        }

        internal static Machine ReadFrom(SaveReader r)
        {
            var m = new Machine
            {
                Id = r.ReadLong(), Kind = r.ReadRef(ContentTable.Machine), Leased = r.ReadBool(), Since = r.ReadLong(), Cost = r.ReadLong(), Depreciated = r.ReadLong(),
                SeasonsDepreciated = r.ReadInt(), Maintain = r.ReadBool(), Maintained = r.ReadBool(), BrokenUntil = r.ReadLong(), RepairDue = r.ReadLong(),
                Unpaid = r.ReadBool(), LoanId = r.ReadLong(),
            };
            if (r.Schema >= MapMigration.RingSchema) m.HireOut = r.ReadBool();
            if (r.Schema >= Town.TownshipState.GrowthSchema) { m.LegsDay = r.ReadLong(); m.LegsUsed = r.ReadInt(); m.OwnLegs = r.ReadInt(); m.LetOutLegs = r.ReadInt(); m.LetDay = r.ReadLong(); }
            if (r.Schema >= SaveCodec.OperatorSchema) { m.Operator = (OperatorKind)r.ReadInt(); m.OperatorId = r.ReadLong(); m.GraceUntil = r.ReadLong(); m.FuelledSeason = r.ReadLong(); }
            if (m.Cost < 0 || m.Depreciated < 0 || m.Depreciated > m.Cost || m.RepairDue < 0) throw new SaveContentException("machine " + m.Id);
            return m;
        }
    }

    /// <summary>
    /// The equipment ladder's state (spec 013 §3.2): your machines, the machines hired for the day, and the Tools factor each growing
    /// crop was sown under (ADR 0089). Save schema 14's section after irrigation.
    /// </summary>
    public sealed class EquipmentState
    {
        /// <summary>In id order; at most one of each kind.</summary>
        public List<Machine> Machines { get; internal set; } = new List<Machine>();
        public long NextMachineId { get; internal set; } = 1;

        /// <summary>Per machine kind, hired until this sim time (midnight of the day it was hired), or 0.</summary>
        public long[] HiredUntil { get; internal set; } = new long[0];

        /// <summary>Crops sown under a machine, by crop id, with the Tools factor they were sown at (hand tools aren't listed).</summary>
        public List<KeyValuePair<long, Fixed>> SownTools { get; internal set; } = new List<KeyValuePair<long, Fixed>>();

        /// <summary>The machine kinds that can be hired for a day: the ox plough and the tractor (the tempo, after them, never is).</summary>
        public const int HiredKinds = 2;

        internal EquipmentState Clone()
        {
            var c = (EquipmentState)MemberwiseClone();
            c.Machines = Machines.ConvertAll(m => m.Clone());
            c.HiredUntil = (long[])HiredUntil.Clone();
            c.SownTools = new List<KeyValuePair<long, Fixed>>(SownTools);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Machines.Count);
            foreach (Machine m in Machines) m.WriteTo(h);
            h.WriteLong(NextMachineId);
            h.WriteInt(HiredKinds); // a machine added after these (the tempo, US-245) is never hired for a day: only the first kinds are kept
            for (int i = 0; i < HiredKinds; i++) h.WriteLong(HiredUntil[i]);
            h.WriteInt(SownTools.Count);
            foreach (KeyValuePair<long, Fixed> k in SownTools) { h.WriteLong(k.Key); h.WriteFixed(k.Value); }
        }

        internal static EquipmentState ReadFrom(SaveReader r, int kinds)
        {
            var s = new EquipmentState();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Machines.Add(Machine.ReadFrom(r));
            s.NextMachineId = r.ReadLong();
            int h = r.ReadCount();
            if (h != System.Math.Min(HiredKinds, kinds)) throw new SaveContentException("hired days for " + h + " machines, content has " + kinds);
            s.HiredUntil = new long[kinds];
            for (int i = 0; i < h; i++) s.HiredUntil[i] = r.ReadLong();
            int k = r.ReadCount();
            for (int i = 0; i < k; i++) s.SownTools.Add(new KeyValuePair<long, Fixed>(r.ReadLong(), r.ReadFixed()));
            return s;
        }
    }
}
