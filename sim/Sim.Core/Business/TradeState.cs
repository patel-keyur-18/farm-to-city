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

        /// <summary>What the city has paid for it this season, and the last evening something left: the day and how much.</summary>
        public long Paid { get; internal set; }
        public long SentDay { get; internal set; } = -1;
        public long Sent { get; internal set; }

        internal SeasonContract Clone() { var c = (SeasonContract)MemberwiseClone(); c.Prices = (Fixed[])Prices.Clone(); return c; }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteString(Good); h.WriteLong(Amount); h.WriteInt(Prices.Length);
            foreach (Fixed p in Prices) h.WriteFixed(p);
            h.WriteLong(From); h.WriteLong(Delivered); h.WriteLong(Paid); h.WriteLong(SentDay); h.WriteLong(Sent);
        }

        internal static SeasonContract ReadFrom(SaveReader r)
        {
            var c = new SeasonContract { Good = r.ReadString(), Amount = r.ReadLong(), Prices = new Fixed[r.ReadCount()] };
            for (int i = 0; i < c.Prices.Length; i++) c.Prices[i] = r.ReadFixed();
            c.From = r.ReadLong(); c.Delivered = r.ReadLong(); c.Paid = r.ReadLong(); c.SentDay = r.ReadLong(); c.Sent = r.ReadLong();
            return c;
        }
    }

    /// <summary>A city's offer (spec 052 §3.3): the amount a season and its four prices, fixed the day it came, at the trust the city had then. It stands until the next close.</summary>
    public sealed class TradeOffer
    {
        public string Good { get; internal set; }
        public long Amount { get; internal set; }
        public Fixed[] Prices { get; internal set; }
        public int Trust { get; internal set; }

        internal TradeOffer Clone() { var c = (TradeOffer)MemberwiseClone(); c.Prices = (Fixed[])Prices.Clone(); return c; }
    }

    /// <summary>What you are to another city: its trust in you, the seasons you had a contract with it and how many were full, and what it has paid.</summary>
    public sealed class CityBook
    {
        public string City { get; internal set; }
        public int Trust { get; internal set; }
        public int Seasons { get; internal set; }
        public int Full { get; internal set; }
        public long Paid { get; internal set; }

        internal CityBook Clone() { return (CityBook)MemberwiseClone(); }
    }

    /// <summary>One contract's season as it ended (spec 052 §3.5, §3.6): promised, delivered, what the shortfall cost, and how the city's trust moved that close. A contract ended early keeps the day's.</summary>
    public sealed class TradeRecord
    {
        public string Good { get; internal set; }
        public long Period { get; internal set; }
        public long Amount { get; internal set; }
        public long Delivered { get; internal set; }

        /// <summary>The price in the contract that season, and what the city paid elsewhere for the rest (0 with nothing missing).</summary>
        public Fixed Price { get; internal set; }
        public Fixed Elsewhere { get; internal set; }
        public long Cost { get; internal set; }
        public int TrustBefore { get; internal set; }
        public int TrustAfter { get; internal set; }
        public bool Ended { get; internal set; }

        internal TradeRecord Clone() { return (TradeRecord)MemberwiseClone(); }
    }

    /// <summary>
    /// Trade with other cities (spec 052): each one's trust, what your businesses made of the goods they want, the offers, the contracts running and the seasons past. It outlives the export house:
    /// a city remembers you. Hashed once a wanted good has been made (schema 46).
    /// </summary>
    public sealed class TradeState
    {
        public List<GoodMade> Made { get; internal set; } = new List<GoodMade>();
        public List<SeasonContract> Contracts { get; internal set; } = new List<SeasonContract>();

        public List<TradeOffer> Offers { get; internal set; } = new List<TradeOffer>();

        /// <summary>The seasons past, oldest first, the last 8.</summary>
        public List<TradeRecord> Records { get; internal set; } = new List<TradeRecord>();

        /// <summary>Each city you have dealt with; its trust runs from 0 to 100.</summary>
        public List<CityBook> Cities { get; internal set; } = new List<CityBook>();

        /// <summary>What the house could not pay of its shortfalls: paid first at the next close (§3.5).</summary>
        public long Owed { get; internal set; }

        /// <summary>The house's opening hours so far this season, for its plot's rent.</summary>
        public long PlotHours { get; internal set; }

        public CityBook BookOf(string city) { return Cities.Find(c => c.City == city); }

        public int TrustOf(string city) { return BookOf(city)?.Trust ?? 0; }

        internal CityBook Book(string city)
        {
            CityBook b = BookOf(city);
            if (b == null) Cities.Add(b = new CityBook { City = city });
            return b;
        }

        internal void SetTrust(string city, int value) { Book(city).Trust = value < 0 ? 0 : value > 100 ? 100 : value; }

        internal TradeState Clone()
        {
            var c = (TradeState)MemberwiseClone();
            c.Made = Made.ConvertAll(m => new GoodMade { Good = m.Good, Now = m.Now, Last = m.Last });
            c.Contracts = Contracts.ConvertAll(x => x.Clone());
            c.Offers = Offers.ConvertAll(x => x.Clone());
            c.Records = Records.ConvertAll(x => x.Clone());
            c.Cities = Cities.ConvertAll(x => x.Clone());
            return c;
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Made.Count);
            foreach (GoodMade m in Made) { h.WriteString(m.Good); h.WriteLong(m.Now); h.WriteLong(m.Last); }
            h.WriteInt(Contracts.Count);
            foreach (SeasonContract c in Contracts) c.WriteTo(h);
            h.WriteInt(Offers.Count);
            foreach (TradeOffer o in Offers) { h.WriteString(o.Good); h.WriteLong(o.Amount); h.WriteInt(o.Trust); h.WriteInt(o.Prices.Length); foreach (Fixed p in o.Prices) h.WriteFixed(p); }
            h.WriteInt(Records.Count);
            foreach (TradeRecord x in Records)
            {
                h.WriteString(x.Good); h.WriteLong(x.Period); h.WriteLong(x.Amount); h.WriteLong(x.Delivered); h.WriteFixed(x.Price); h.WriteFixed(x.Elsewhere);
                h.WriteLong(x.Cost); h.WriteInt(x.TrustBefore); h.WriteInt(x.TrustAfter); h.WriteBool(x.Ended);
            }
            h.WriteInt(Cities.Count);
            foreach (CityBook c in Cities) { h.WriteString(c.City); h.WriteInt(c.Trust); h.WriteInt(c.Seasons); h.WriteInt(c.Full); h.WriteLong(c.Paid); }
            h.WriteLong(Owed);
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
            for (int i = 0; i < n; i++)
            {
                var o = new TradeOffer { Good = r.ReadString(), Amount = r.ReadLong(), Trust = r.ReadInt(), Prices = new Fixed[r.ReadCount()] };
                for (int k = 0; k < o.Prices.Length; k++) o.Prices[k] = r.ReadFixed();
                s.Offers.Add(o);
            }
            n = r.ReadCount();
            for (int i = 0; i < n; i++)
                s.Records.Add(new TradeRecord
                {
                    Good = r.ReadString(), Period = r.ReadLong(), Amount = r.ReadLong(), Delivered = r.ReadLong(), Price = r.ReadFixed(), Elsewhere = r.ReadFixed(),
                    Cost = r.ReadLong(), TrustBefore = r.ReadInt(), TrustAfter = r.ReadInt(), Ended = r.ReadBool(),
                });
            n = r.ReadCount();
            for (int i = 0; i < n; i++) s.Cities.Add(new CityBook { City = r.ReadString(), Trust = r.ReadInt(), Seasons = r.ReadInt(), Full = r.ReadInt(), Paid = r.ReadLong() });
            s.Owed = r.ReadLong();
            s.PlotHours = r.ReadLong();
            return s;
        }
    }
}
