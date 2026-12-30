using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Finance
{
    public enum CompanyStatus
    {
        Trading = 0,

        /// <summary>Warned at a close (spec 053 §3.2): its price has halved and stands still until it fails or recovers at the next one.</summary>
        Trouble = 1,

        /// <summary>It failed: nothing to buy or sell until another company takes its place at the next close.</summary>
        Gone = 2,
    }

    /// <summary>One company of the share market (spec 053): its price, its news, and what you hold of it.</summary>
    public sealed class CompanyState
    {
        public string Id { get; internal set; }

        /// <summary>Which of its names it bears.</summary>
        public int Name { get; internal set; }
        public CompanyStatus Status { get; internal set; }

        /// <summary>The price of a share in coins, kept finer than it is traded (<see cref="ShareRules.Price"/>), and what it was before the trouble.</summary>
        public Fixed Price { get; internal set; }
        public Fixed Before { get; internal set; }

        /// <summary>The prices of the last days in hundredths of a coin, oldest first; the last is today's.</summary>
        public List<long> Past { get; internal set; } = new List<long>();

        /// <summary>The last news that moved it: the event (or <see cref="ShareRules.Warned"/>, <see cref="ShareRules.Mended"/>, <see cref="ShareRules.New"/>), the day, and by how much, in hundredths of a coin.</summary>
        public string News { get; internal set; }
        public long NewsDay { get; internal set; } = -1;
        public long NewsMove { get; internal set; }

        /// <summary>Your shares, those held since the last close (the ones that earn its next dividend), and what you paid for them with the fee.</summary>
        public long Shares { get; internal set; }
        public long Held { get; internal set; }
        public long Paid { get; internal set; }

        /// <summary>What its failure left you, until another company takes its place: the shares you had and what they paid.</summary>
        public long LostShares { get; internal set; }
        public long LostPaid { get; internal set; }

        internal CompanyState Clone() { var c = (CompanyState)MemberwiseClone(); c.Past = new List<long>(Past); return c; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteString(Id); h.WriteInt(Name); h.WriteInt((int)Status); h.WriteFixed(Price); h.WriteFixed(Before);
            h.WriteInt(Past.Count);
            foreach (long p in Past) h.WriteLong(p);
            h.WriteString(News ?? ""); h.WriteLong(NewsDay); h.WriteLong(NewsMove);
            h.WriteLong(Shares); h.WriteLong(Held); h.WriteLong(Paid); h.WriteLong(LostShares); h.WriteLong(LostPaid);
        }

        internal static CompanyState ReadFrom(SaveReader r)
        {
            var c = new CompanyState { Id = r.ReadString(), Name = r.ReadInt(), Status = (CompanyStatus)r.ReadInt(), Price = r.ReadFixed(), Before = r.ReadFixed() };
            for (int i = 0, n = r.ReadCount(); i < n; i++) c.Past.Add(r.ReadLong());
            string news = r.ReadString();
            c.News = news.Length == 0 ? null : news;
            c.NewsDay = r.ReadLong(); c.NewsMove = r.ReadLong();
            c.Shares = r.ReadLong(); c.Held = r.ReadLong(); c.Paid = r.ReadLong(); c.LostShares = r.ReadLong(); c.LostPaid = r.ReadLong();
            return c;
        }
    }

    /// <summary>The share market (spec 053 §4, save schema 47): it opens with the City and is hashed from then on.</summary>
    public sealed class SharesState
    {
        public List<CompanyState> Companies { get; internal set; } = new List<CompanyState>();

        /// <summary>The last day whose prices were set, and the last season whose rolls of trouble were made.</summary>
        public long Day { get; internal set; }
        public long Season { get; internal set; }

        internal SharesState Clone() { return new SharesState { Companies = Companies.ConvertAll(c => c.Clone()), Day = Day, Season = Season }; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteLong(Day); h.WriteLong(Season); h.WriteInt(Companies.Count);
            foreach (CompanyState c in Companies) c.WriteTo(h);
        }

        internal static SharesState ReadFrom(SaveReader r)
        {
            var s = new SharesState { Day = r.ReadLong(), Season = r.ReadLong() };
            for (int i = 0, n = r.ReadCount(); i < n; i++) s.Companies.Add(CompanyState.ReadFrom(r));
            return s;
        }
    }
}
