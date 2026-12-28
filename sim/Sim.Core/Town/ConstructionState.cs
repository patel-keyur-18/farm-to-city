using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Town
{
    /// <summary>One building being made (spec 025 §3.2, US-145): paid for at its start, drawing materials from the trader's day, then built by its masons.</summary>
    public sealed class BuildProject
    {
        public const int Yours = 0, Town = 1, Builders = 2;

        public long Id { get; internal set; }

        /// <summary>The kind's id in <c>township.json</c> construction.</summary>
        public string Kind { get; internal set; }

        /// <summary>0 yours (a family house), 1 the treasury's (a civic work), 2 the builders' (a parcel's homes).</summary>
        public int Owner { get; internal set; }

        /// <summary>The site: the house's acre, the civic plot, or a builders' parcel's first home acre.</summary>
        public int Tile { get; internal set; }

        /// <summary>A builders' parcel, else −1; and how many homes it will hold.</summary>
        public int Parcel { get; internal set; } = -1;
        public int Units { get; internal set; } = 1;

        /// <summary>Your house's <see cref="Sim.Core.People.Construction"/> (the site on the map), else 0; for an upgrade, the id of the <see cref="Sim.Core.Land.Building"/> being made pucca.</summary>
        public long House { get; internal set; }

        /// <summary>Works on a standing home (made pucca, divided or joined): <see cref="House"/> is its building and its family moves out.</summary>
        public bool Upgrade { get { return Kind == Sim.Core.Definitions.UpgradeDef.Kind || Kind == Sim.Core.Definitions.UpgradeDef.Divide || Cleared > 0; } }

        /// <summary>For a big building (spec 047 §3.3): the houses taken down for it, and how many of them were pucca, their materials used again.</summary>
        public int Cleared { get; internal set; }
        public int Reused { get; internal set; }

        /// <summary>How the home will be let when the works are done (spec 037 §3.3).</summary>
        public Sim.Core.Land.HouseLayout Layout { get; internal set; }

        /// <summary>What was paid at the start (1/100 coin), the masons' part of it, and the masons reserved (empty: the district's gang).</summary>
        public long Paid { get; internal set; }
        public long MasonPay { get; internal set; }
        public List<long> Masons { get; internal set; } = new List<long>();
        public bool Gang { get { return Masons.Count == 0 && !ByFirm; } }

        public long Bricks { get; internal set; }
        public long Cement { get; internal set; }
        public long Timber { get; internal set; }

        /// <summary>Grams of steel got.</summary>
        public long Steel { get; internal set; }

        /// <summary>The build's hours, fixed at the start by its masons.</summary>
        public int Hours { get; internal set; }

        public bool Working { get; internal set; }
        public long StartedAt { get; internal set; }
        public long ReadyAt { get; internal set; }
        public long JobId { get; internal set; }

        /// <summary>The held alert was raised (once).</summary>
        public bool Alerted { get; internal set; }

        /// <summary>Your construction firm builds it (spec 038 §3.4): its mason-days came from the pool, its hours are a third.</summary>
        public bool ByFirm { get; internal set; }

        /// <summary>A house built to sell (spec 038 §3.5): its building waits for a family at the close.</summary>
        public bool ForSale { get; internal set; }

        /// <summary>The named road this build paves, as an index into <c>roads.json</c> plus one (spec 039 §3.1); 0 for any other build.</summary>
        public int Road { get; internal set; }

        internal BuildProject Clone()
        {
            var c = (BuildProject)MemberwiseClone();
            c.Masons = new List<long>(Masons);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Id);
            h.WriteString(Kind);
            h.WriteInt(Owner);
            h.WriteInt(Tile);
            h.WriteInt(Parcel);
            h.WriteInt(Units);
            h.WriteLong(House);
            h.WriteLong(Paid);
            h.WriteLong(MasonPay);
            h.WriteInt(Masons.Count);
            foreach (long m in Masons) h.WriteLong(m);
            h.WriteLong(Bricks);
            h.WriteLong(Cement);
            h.WriteLong(Timber);
            h.WriteInt(Hours);
            h.WriteBool(Working);
            h.WriteLong(StartedAt);
            h.WriteLong(ReadyAt);
            h.WriteLong(JobId);
            h.WriteBool(Alerted);
            if (h.Hashing ? Layout != Sim.Core.Land.HouseLayout.OneFamily : !(h is SaveWriter w && w.Schema < 30)) h.WriteInt((int)Layout); // schema 30
            if (h.Hashing ? ByFirm || ForSale : !(h is SaveWriter w32 && w32.Schema < 32)) { h.WriteBool(ByFirm); h.WriteBool(ForSale); } // schema 32
            if (h.Hashing ? Road != 0 : !(h is SaveWriter w33 && w33.Schema < RoadsState.Schema)) h.WriteInt(Road); // schema 33
            if (h.Hashing ? Steel != 0 : !(h is SaveWriter w38 && w38.Schema < Business.HardwareState.Schema)) h.WriteLong(Steel); // schema 38
            if (h.Hashing ? Cleared != 0 : !(h is SaveWriter w43 && w43.Schema < SaveCodec.BigBuildingSchema)) { h.WriteInt(Cleared); h.WriteInt(Reused); } // schema 43
        }

        internal static BuildProject ReadFrom(SaveReader r)
        {
            var p = new BuildProject { Id = r.ReadLong(), Kind = r.ReadString(), Owner = r.ReadInt(), Tile = r.ReadInt(), Parcel = r.ReadInt(), Units = r.ReadInt(), House = r.ReadLong(), Paid = r.ReadLong(), MasonPay = r.ReadLong() };
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) p.Masons.Add(r.ReadLong());
            p.Bricks = r.ReadLong(); p.Cement = r.ReadLong(); p.Timber = r.ReadLong();
            p.Hours = r.ReadInt(); p.Working = r.ReadBool(); p.StartedAt = r.ReadLong(); p.ReadyAt = r.ReadLong(); p.JobId = r.ReadLong(); p.Alerted = r.ReadBool();
            if (r.Schema >= 30) p.Layout = (Sim.Core.Land.HouseLayout)r.ReadInt();
            if (r.Schema >= 32) { p.ByFirm = r.ReadBool(); p.ForSale = r.ReadBool(); }
            if (r.Schema >= RoadsState.Schema) p.Road = r.ReadInt();
            if (r.Schema >= Business.HardwareState.Schema) p.Steel = r.ReadLong();
            if (r.Schema >= SaveCodec.BigBuildingSchema) { p.Cleared = r.ReadInt(); p.Reused = r.ReadInt(); }
            return p;
        }
    }
}
