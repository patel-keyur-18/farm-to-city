using Sim.Core.Maths;
using Sim.Core.Saves;

namespace Sim.Core.Business
{
    /// <summary>A vegetable stall's day, for the evening round and its Why? (spec 037 §3.6, schema 39), all by good.</summary>
    public sealed class StallRound
    {
        /// <summary>Grams on the stall after the morning round, and the market's price then.</summary>
        public long[] Filled { get; internal set; }
        public Fixed[] MorningPrice { get; internal set; }

        /// <summary>At the evening round: grams sold since the morning round and grams still on the stall, for the goods it topped up.</summary>
        public long[] Sold { get; internal set; }
        public long[] Had { get; internal set; }

        /// <summary>Grams the evening round brought, and the price it paid at the market or would have.</summary>
        public long[] FromStore { get; internal set; }
        public long[] FromMarket { get; internal set; }
        public Fixed[] Price { get; internal set; }

        private static StallRound Empty(int goods)
        {
            return new StallRound { Filled = new long[goods], MorningPrice = new Fixed[goods], Sold = new long[goods], Had = new long[goods], FromStore = new long[goods], FromMarket = new long[goods], Price = new Fixed[goods] };
        }

        internal static StallRound After(Simulation sim, Business b)
        {
            var r = Empty(b.Stock.Length);
            for (int g = 0; g < b.Stock.Length; g++)
            {
                r.Filled[g] = b.Stock[g];
                r.MorningPrice[g] = Market.MarketRules.Uncut(sim, sim.State.Market.Price[g], g);
            }
            return r;
        }

        internal StallRound Clone()
        {
            return new StallRound
            {
                Filled = (long[])Filled.Clone(), MorningPrice = (Fixed[])MorningPrice.Clone(), Sold = (long[])Sold.Clone(), Had = (long[])Had.Clone(), FromStore = (long[])FromStore.Clone(),
                FromMarket = (long[])FromMarket.Clone(), Price = (Fixed[])Price.Clone()
            };
        }

        internal void WriteTo(IStateWriter h)
        {
            h.WriteInt(Filled.Length);
            for (int g = 0; g < Filled.Length; g++)
            {
                h.WriteLong(Filled[g]);
                h.WriteFixed(MorningPrice[g]);
                h.WriteLong(FromStore[g]);
                h.WriteLong(FromMarket[g]);
                h.WriteFixed(Price[g]);
                h.WriteLong(Sold[g]);
                h.WriteLong(Had[g]);
            }
        }

        internal static StallRound ReadFrom(SaveReader r, int goods)
        {
            var s = Empty(goods);
            int n = r.ReadCount();
            for (int i = 0; i < n; i++)
            {
                int at = r.Slot(ContentTable.Good, i);
                s.Filled[at] = r.ReadLong();
                s.MorningPrice[at] = r.ReadFixed();
                s.FromStore[at] = r.ReadLong();
                s.FromMarket[at] = r.ReadLong();
                s.Price[at] = r.ReadFixed();
                s.Sold[at] = r.ReadLong();
                s.Had[at] = r.ReadLong();
            }
            return s;
        }
    }
}
