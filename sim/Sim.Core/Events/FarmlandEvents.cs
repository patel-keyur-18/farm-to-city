namespace Sim.Core.Events
{
    /// <summary>A vegetable stall topped up for the evening (spec 037 §3.6): grams from your store or businesses and from the market, at the price of that hour.</summary>
    public sealed class StallEveningBuy : SimEvent
    {
        public long BusinessId { get; }
        public string Good { get; }
        public long FromStore { get; }
        public long FromMarket { get; }
        public Maths.Fixed Price { get; }

        public StallEveningBuy(long at, long businessId, string good, long fromStore, long fromMarket, Maths.Fixed price) : base(at)
        {
            BusinessId = businessId;
            Good = good;
            FromStore = fromStore;
            FromMarket = fromMarket;
            Price = price;
        }

        protected override string Describe()
        {
            return "StallEveningBuy " + BusinessId.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + Good + " " + FromStore.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + FromMarket.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + Price.Raw.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }

    /// <summary>The morning's milk round (spec 037 §3.6): what was sold door to door and for how much.</summary>
    public sealed class MilkRoundSold : SimEvent
    {
        public long Millilitres { get; }
        public long Amount { get; }

        /// <summary>What it brought over the co-op's price.</summary>
        public long Extra { get; }

        public MilkRoundSold(long at, long millilitres, long amount, long extra) : base(at)
        {
            Millilitres = millilitres;
            Amount = amount;
            Extra = extra;
        }

        protected override string Describe()
        {
            return "MilkRoundSold " + Millilitres.ToString(System.Globalization.CultureInfo.InvariantCulture) + " " + Amount.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
