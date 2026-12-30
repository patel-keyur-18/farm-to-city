using System.Collections.Generic;
using Sim.Core.Maths;

namespace Sim.Core.Definitions
{
    /// <summary>Another city you can sell to by season contract (spec 052 §3.2), and the goods it wants, as indexes into the goods.</summary>
    public sealed class CityDef
    {
        public string Id { get; internal set; }
        public string NameKey { get; internal set; }
        public IReadOnlyList<int> Goods { get; internal set; }
    }

    /// <summary>Trade with other cities (spec 052, <c>trade.json</c>). Pairs run from no trust to full trust; money is year-0.</summary>
    public sealed class TradeDefs
    {
        /// <summary>Packing and freight, as a share of the contract's price.</summary>
        public Fixed FreightShare { get; internal set; }

        /// <summary>The part of last season's output a city asks for, and how far over the usual price it pays.</summary>
        public Fixed ShareLow { get; internal set; }
        public Fixed ShareHigh { get; internal set; }
        public Fixed PremiumLow { get; internal set; }
        public Fixed PremiumHigh { get; internal set; }

        /// <summary>What a city pays over the market for goods it must find in a hurry.</summary>
        public Fixed Hurry { get; internal set; }

        /// <summary>Trust gained by a full season, lost by one with nothing delivered, and lost by ending a contract early.</summary>
        public int TrustUp { get; internal set; }
        public int TrustDown { get; internal set; }
        public int EndTrust { get; internal set; }

        /// <summary>Offers a close, the least one is worth a season, how many seasons a contract runs, and how many days before a close a shortfall is told.</summary>
        public int Offers { get; internal set; }
        public long MinWorth { get; internal set; }
        public int Seasons { get; internal set; }
        public int WarnDays { get; internal set; }
        public IReadOnlyList<CityDef> Cities { get; internal set; }

        /// <summary>The city that wants a good, or null.</summary>
        public CityDef For(int good) { foreach (CityDef c in Cities) foreach (int g in c.Goods) if (g == good) return c; return null; }

        public int IndexOf(string city) { for (int i = 0; i < Cities.Count; i++) if (Cities[i].Id == city) return i; return -1; }
    }

    /// <summary>The export house's own number (spec 052 §3.1): the rent for the town's two acres.</summary>
    public sealed class ExportDef
    {
        public long PlotRent { get; internal set; }
    }
}
