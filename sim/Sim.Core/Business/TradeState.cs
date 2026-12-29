using System.Collections.Generic;
using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>What your businesses made of a good another city wants, this season and last (spec 052 §3.3).</summary>
    public sealed class GoodMade
    {
        public string Good { get; internal set; }
        public long Now { get; internal set; }
        public long Last { get; internal set; }
    }

    /// <summary>A season contract with a city (spec 052 §3.3): the same amount each season for a year, at four prices fixed the day it was signed.</summary>
    public sealed class SeasonContract
    {
        public string Good { get; internal set; }

        /// <summary>The amount a season, in the good's smallest unit, and the price a kilo or piece in each season of the year (Spring first).</summary>
        public long Amount { get; internal set; }
        public Fixed[] Prices { get; internal set; }

        /// <summary>The first season it runs, and what has been delivered this season.</summary>
        public long From { get; internal set; }
        public long Delivered { get; internal set; }

        internal SeasonContract Clone() { var c = (SeasonContract)MemberwiseClone(); c.Prices = (Fixed[])Prices.Clone(); return c; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteString(Good); h.WriteLong(Amount); h.WriteInt(Prices.Length);
            foreach (Fixed p in Prices) h.WriteFixed(p);
            h.WriteLong(From); h.WriteLong(Delivered);
        }

        internal static SeasonContract ReadFrom(SaveReader r)
        {
            var c = new SeasonContract { Good = r.ReadString(), Amount = r.ReadLong(), Prices = new Fixed[r.ReadCount()] };
            for (int i = 0; i < c.Prices.Length; i++) c.Prices[i] = r.ReadFixed();
            c.From = r.ReadLong(); c.Delivered = r.ReadLong();
            return c;
        }
    }

    /// <summary>
    /// Trade with other cities (spec 052): each one's trust, what your businesses made of the goods they want, and the contracts running. It outlives the export house:
    /// a city remembers you. Hashed once a wanted good has been made (schema 46).
    /// </summary>
    public sealed class TradeState
    {
        public List<GoodMade> Made { get; internal set; } = new List<GoodMade>();
        public List<SeasonContract> Contracts { get; internal set; } = new List<SeasonContract>();

        /// <summary>Each city's trust in you, 0 to 100, in the content's order of the cities it was saved with.</summary>
        public List<KeyValuePair<string, int>> Trust { get; internal set; } = new List<KeyValuePair<string, int>>();

        /// <summary>The house's opening hours so far this season, for its plot's rent.</summary>
        public long PlotHours { get; internal set; }

        public int TrustOf(string city) { foreach (KeyValuePair<string, int> t in Trust) if (t.Key == city) return t.Value; return 0; }

        internal void SetTrust(string city, int value)
        {
            var t = new KeyValuePair<string, int>(city, value < 0 ? 0 : value > 100 ? 100 : value);
            int at = Trust.FindIndex(x => x.Key == city);
            if (at < 0) Trust.Add(t); else Trust[at] = t;
        }

        internal TradeState Clone()
        {
            var c = (TradeState)MemberwiseClone();
            c.Made = Made.ConvertAll(m => new GoodMade { Good = m.Good, Now = m.Now, Last = m.Last });
            c.Contracts = Contracts.ConvertAll(x => x.Clone());
            c.Trust = new List<KeyValuePair<string, int>>(Trust);
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Made.Count);
            foreach (GoodMade m in Made) { h.WriteString(m.Good); h.WriteLong(m.Now); h.WriteLong(m.Last); }
            h.WriteInt(Contracts.Count);
            foreach (SeasonContract c in Contracts) c.WriteTo(h);
            h.WriteInt(Trust.Count);
            foreach (KeyValuePair<string, int> t in Trust) { h.WriteString(t.Key); h.WriteInt(t.Value); }
            h.WriteLong(PlotHours);
        }

        internal static TradeState ReadFrom(SaveReader r)
        {
            var s = new TradeState();
            int n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Made.Add(new GoodMade { Good = r.ReadString(), Now = r.ReadLong(), Last = r.ReadLong() });
            n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Contracts.Add(SeasonContract.ReadFrom(r));
            n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Trust.Add(new KeyValuePair<string, int>(r.ReadString(), r.ReadInt()));
            s.PlotHours = r.ReadLong();
            return s;
        }
    }
}
