using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>A shopkeeper asking for units in the mall, until the next close (spec 051 §3.2).</summary>
    public sealed class MallName
    {
        public long Id { get; internal set; }

        /// <summary>The trade's content id and the shop's name.</summary>
        public string Trade { get; internal set; }
        public string Name { get; internal set; }

        internal MallName Clone() { return (MallName)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h) { h.WriteLong(Id); h.WriteString(Trade); h.WriteString(Name); }

        internal static MallName ReadFrom(SaveReader r) { return new MallName { Id = r.ReadLong(), Trade = r.ReadString(), Name = r.ReadString() }; }
    }

    /// <summary>One of the mall's tenants (spec 051 §3.2, §3.3), from the day you let to them.</summary>
    public sealed class MallTenant
    {
        public long Id { get; internal set; }
        public string Trade { get; internal set; }
        public string Name { get; internal set; }

        /// <summary>Its units are on the second floor.</summary>
        public bool Upstairs { get; internal set; }

        /// <summary>When it opens (24 hours after you let to it), and whether it has.</summary>
        public long OpensAt { get; internal set; }
        public bool Open { get; internal set; }

        /// <summary>The hours it traded with the lights on this season: its sales and its rent are for these.</summary>
        public long Hours { get; internal set; }

        /// <summary>The season its lease ends with, and its smallest rent a season, set when the lease began.</summary>
        public long LeaseTo { get; internal set; }
        public long Minimum { get; internal set; }

        /// <summary>Your answer in its last season: let them go when it ends (unanswered, it renews).</summary>
        public bool Ending { get; internal set; }
        public bool Answered { get; internal set; }

        /// <summary>Seasons running its rent was more than it can carry.</summary>
        public int Trouble { get; internal set; }

        /// <summary>Last season's sales and rent, and the season before's sales.</summary>
        public long Sales { get; internal set; }
        public long SalesBefore { get; internal set; }
        public long Rent { get; internal set; }

        internal MallTenant Clone() { return (MallTenant)MemberwiseClone(); }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Id); h.WriteString(Trade); h.WriteString(Name); h.WriteBool(Upstairs); h.WriteLong(OpensAt); h.WriteBool(Open); h.WriteLong(Hours); h.WriteLong(LeaseTo); h.WriteLong(Minimum);
            h.WriteBool(Ending); h.WriteBool(Answered); h.WriteInt(Trouble); h.WriteLong(Sales); h.WriteLong(SalesBefore); h.WriteLong(Rent);
        }

        internal static MallTenant ReadFrom(SaveReader r)
        {
            return new MallTenant
            {
                Id = r.ReadLong(), Trade = r.ReadString(), Name = r.ReadString(), Upstairs = r.ReadBool(), OpensAt = r.ReadLong(), Open = r.ReadBool(), Hours = r.ReadLong(), LeaseTo = r.ReadLong(), Minimum = r.ReadLong(),
                Ending = r.ReadBool(), Answered = r.ReadBool(), Trouble = r.ReadInt(), Sales = r.ReadLong(), SalesBefore = r.ReadLong(), Rent = r.ReadLong(),
            };
        }
    }

    /// <summary>The mall's tenants and who asks for a unit (spec 051 §3.1 to §3.3). Hashed once a mall exists (schema 45).</summary>
    public sealed class MallState
    {
        public List<MallTenant> Tenants { get; internal set; } = new List<MallTenant>();
        public List<MallName> Asking { get; internal set; } = new List<MallName>();
        public long NextId { get; internal set; } = 1;

        /// <summary>When the list of who asks was last drawn, or 0 before the day it opened.</summary>
        public long ListedAt { get; internal set; }

        /// <summary>Its opening hours so far this season, and whether it stands without power now.</summary>
        public long Hours { get; internal set; }
        public bool Dark { get; internal set; }

        /// <summary>What the families and the hotel's guests spent here last season, and whether a festival drew more.</summary>
        public long Money { get; internal set; }
        public bool Festive { get; internal set; }

        internal MallState Clone()
        {
            var c = (MallState)MemberwiseClone();
            c.Tenants = Tenants.ConvertAll(x => x.Clone());
            c.Asking = Asking.ConvertAll(x => x.Clone());
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Tenants.Count);
            foreach (MallTenant t in Tenants) t.WriteTo(h);
            h.WriteInt(Asking.Count);
            foreach (MallName n in Asking) n.WriteTo(h);
            h.WriteLong(NextId); h.WriteLong(ListedAt); h.WriteLong(Hours); h.WriteBool(Dark); h.WriteLong(Money); h.WriteBool(Festive);
        }

        internal static MallState ReadFrom(SaveReader r)
        {
            var s = new MallState();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Tenants.Add(MallTenant.ReadFrom(r));
            n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Asking.Add(MallName.ReadFrom(r));
            s.NextId = r.ReadLong(); s.ListedAt = r.ReadLong(); s.Hours = r.ReadLong(); s.Dark = r.ReadBool(); s.Money = r.ReadLong(); s.Festive = r.ReadBool();
            return s;
        }
    }
}
