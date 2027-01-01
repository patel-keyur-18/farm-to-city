using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.Core.Market
{
    /// <summary>Spec 004 §3.1's prices: the regional price, the trader's floor, the import ceiling and input prices.</summary>
    public static class MarketRules
    {
        /// <summary>basePrice × PriceIndex × seasonalFactor (a price-controlled good ignores the index), coins per unit.</summary>
        public static Fixed RegionalPrice(Simulation sim, int good) { return RegionalPrice(sim, good, (int)Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock)); }

        /// <summary>The same with a season's factor: at a close the market of the season that has just ended (spec 052 §3.5).</summary>
        internal static Fixed RegionalPrice(Simulation sim, int good, int season)
        {
            MarketDefs defs = sim.Config.Game.Market;
            GoodDef g = defs.Goods[good];
            Fixed index = g.PriceControlled ? Fixed.One : sim.State.Market.PriceIndex;
            Fixed p = g.BasePrice * index * defs.Region.SeasonalFactor(good, season) * Town.EventRules.PriceFactor(sim, good); // a boom or a slump (spec 027 §3.2)
            // Today's market (spec 011 §3.1b): produce only; inputs keep their seasonal price.
            return g.Kind == GoodKind.Produce && !g.PriceControlled ? p * sim.State.Market.DailyFactor[good] : p;
        }

        /// <summary>The usual price in a season (0 to 3): no event, no day's market. For a plan made for years.</summary>
        /// <summary>A good's usual price over the year: the mean of the four seasons'. What a shop's plan reckons with (ADR 0318's rule, ADR 0387).</summary>
        public static Fixed YearPrice(Simulation sim, int good)
        {
            Fixed sum = Fixed.Zero;
            for (int season = 0; season < 4; season++) sum += UsualPrice(sim, good, season);
            return sum.MulRatio(1, 4);
        }

        public static Fixed UsualPrice(Simulation sim, int good, int season)
        {
            GoodDef g = sim.Config.Game.Market.Goods[good];
            return g.BasePrice * (g.PriceControlled ? Fixed.One : sim.State.Market.PriceIndex) * sim.Config.Game.Market.Region.SeasonalFactor(good, season);
        }

        /// <summary>
        /// The usual price in that season of the year to come: today's usual price and the usual rise in prices (halfway between the least and the most) for each season until then, 1 for
        /// the next season and 4 for this one a year on. For a price agreed now and paid then.
        /// </summary>
        public static Fixed ComingPrice(Simulation sim, int good, int season)
        {
            int ahead = (int)((season - (sim.Period + 1) % 4 + 4) % 4) + 1;
            Fixed p = UsualPrice(sim, good, season), rise = Fixed.One + UsualRise(sim).MulRatio(1, 4);
            if (!sim.Config.Game.Market.Goods[good].PriceControlled) for (int n = 0; n < ahead; n++) p *= rise;
            return p;
        }

        /// <summary>How much prices usually rise in a year.</summary>
        public static Fixed UsualRise(Simulation sim) { EconomyDef e = sim.Config.Game.Market.Economy; return (e.InflationMinPerYear + e.InflationMaxPerYear).MulRatio(1, 2); }

        /// <summary>A price with a recession's fall taken back out: what your businesses pay, and what a stall of yours asks (only what you sell falls, ADR 0278).</summary>
        public static Fixed Uncut(Simulation sim, Fixed price, int good)
        {
            if (sim.Config.Game.Market.Goods[good].Kind != GoodKind.Produce || !Town.EventRules.RecessionOn(sim)) return price;
            return price / (Fixed.One - Town.EventRules.Def(sim).RecessionDef.Cut);
        }

        /// <summary>The regional price a buyer of yours pays.</summary>
        public static Fixed BuyRegional(Simulation sim, int good) { return Uncut(sim, RegionalPrice(sim, good), good); }

        /// <summary>
        /// What the cart now at the mandi will pay when it is back, at the prices of this moment (the sale itself is made at the price when
        /// it arrives, so this is a close estimate): the loads' value less the commission (the cart's hire was paid at departure). 0 with no trip.
        /// </summary>
        public static long MandiTripPays(Simulation sim)
        {
            MandiTrip trip = sim.State.Market.Trip;
            if (trip == null) return 0;
            long gross = 0;
            foreach (var load in trip.Carrying) gross += Value(sim, load.Key, load.Value, RegionalPrice(sim, load.Key));
            return gross - Finance.Money.MulRate(gross, sim.Config.Game.Market.Mandi.CommissionRate);
        }

        /// <summary>transportCostPerKg[roadTier] × weightKg × PriceIndex; the tier is the paved link road's once it is built (spec 023 §3.3).</summary>
        public static Fixed TransportCost(Simulation sim, int good)
        {
            MarketDefs defs = sim.Config.Game.Market;
            return Town.RoadRules.TransportPerKg(sim) * defs.Goods[good].WeightKg * sim.State.Market.PriceIndex;
        }

        /// <summary>The trader's buying price: P_regional − TransportCost, and a City of Farms' little more (spec 053 §3.4).</summary>
        public static Fixed Floor(Simulation sim, int good) { return Town.TitleRules.TraderPays(sim, good, RegionalPrice(sim, good) - TransportCost(sim, good)); }

        /// <summary>The import price: P_regional + TransportCost, never under what the trader pays you for the same good.</summary>
        public static Fixed Ceiling(Simulation sim, int good) { return AtLeast(BuyRegional(sim, good) + TransportCost(sim, good), Floor(sim, good)); }

        internal static Fixed AtLeast(Fixed price, Fixed least) { return price < least ? least : price; }

        /// <summary>The village dealer's price for an input: its P_regional, delivery included (spec 004 §3.1).</summary>
        public static Fixed InputPrice(Simulation sim, int good) { return BuyRegional(sim, good); }

        /// <summary>Value(q, P) for this good's unit size.</summary>
        public static long Value(Simulation sim, int good, long quantity, Fixed price)
        {
            return Money.Value(quantity, price, sim.Config.Game.Market.Goods[good].UnitSize);
        }

        /// <summary>
        /// A year-0 coin amount from content charged now: MulRate(amount, PriceIndex) (ADR 0034). Not for
        /// price-controlled goods, loans or book values.
        /// </summary>
        public static long Indexed(Simulation sim, long amount) { return Money.MulRate(amount, sim.State.Market.PriceIndex); }

        /// <summary>
        /// What the trader can still buy of a good today, in quantity units: the crop's room, and with the truck (spec 011
        /// §3.1) the load's room too, or 0 while the truck is away.
        /// </summary>
        public static long TraderCapacityLeft(Simulation sim, int good)
        {
            MarketState m = sim.State.Market;
            long room = sim.Config.Game.Market.Region.TraderBuyPerDay(good) - m.TraderBoughtToday[good];
            TruckDef truck = sim.Config.Game.Market.Truck;
            if (truck == null) return room;
            if (!TraderBuys(sim)) return 0;
            return System.Math.Max(0, System.Math.Min(room, truck.LoadGrams - m.TruckLoadToday));
        }

        /// <summary>
        /// Whether the trader buys now: always without a truck; with one, while it is here, and at any hour until the first
        /// session's first sale is done (spec 011 §3.1, §10 G6).
        /// </summary>
        public static bool TraderBuys(Simulation sim)
        {
            if (sim.Config.Game.Market.Truck == null || sim.State.Market.TruckHere) return true;
            Progress.GuidanceState g = sim.State.Guidance;
            if (g == null || g.Skipped) return false;
            var steps = sim.Config.Game.Onboarding.Steps;
            for (int i = 0; i < steps.Count; i++)
                if (steps[i].Id == "firstSale") return g.Step <= i;
            return false;
        }

        /// <summary>The hour of day now, 0–23 (spec 001).</summary>
        public static int HourOfDay(Simulation sim) { return (int)(sim.State.Clock.SimTime % ClockDef.SecondsPerDay / 3600); }

        /// <summary>Whether the stall is closed now, midnight to 6:00 (spec 011 §3.2); never without a truck.</summary>
        public static bool StallClosed(Simulation sim)
        {
            TruckDef truck = sim.Config.Game.Market.Truck;
            return truck != null && truck.StallPausedAtPass((HourOfDay(sim) + 1) % 24);
        }
    }
}
