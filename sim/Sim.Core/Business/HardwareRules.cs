using System;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The hardware store (spec 038 §3.6, ADR 0276): a day's supply of bricks, cement, timber and steel, bought from the district on credit at a share of the market price and paid
    /// for only as it sells. Your builds take what is left at that cost when they start, the builders take the store's share of each draw by price and stars, and the villages around
    /// buy each day. The council never buys from it (ADR 0226 §13). Goods are <see cref="ConstructionRules.Goods"/> in order.
    /// </summary>
    public static class HardwareRules
    {
        private static readonly Fixed Neutral = Fixed.FromRatio(5, 2);

        /// <summary>The hardware store's numbers, or null.</summary>
        public static HardwareDef Def(Simulation sim)
        {
            BusinessDefs d = BusinessRules.Defs(sim);
            if (d != null) foreach (BusinessTypeDef t in d.Types) if (t.IsHardware) return t.Hardware;
            return null;
        }

        /// <summary>Your store, open or not (one only), or null.</summary>
        public static Business Of(Simulation sim)
        {
            if (sim.State.Businesses == null) return null;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status != BusinessStatus.Closed && b.Hardware != null) return b;
            return null;
        }

        /// <summary>Your store if it can sell today: open and someone there.</summary>
        public static Business Working(Simulation sim)
        {
            Business b = Of(sim);
            return b != null && b.Status == BusinessStatus.Open && BusinessRules.Staffed(sim, b) ? b : null;
        }

        /// <summary>What the store can still hand out today of a good.</summary>
        public static long Left(Simulation sim, int good)
        {
            Business b = Working(sim);
            if (b == null) return 0;
            bool today = b.Hardware.Day == ConstructionRules.TraderDay(sim); // read only: a sheet asks too
            return Def(sim).Daily[good] - (today ? b.Hardware.Taken[good] : 0);
        }

        /// <summary>The store's share of the builders' and villages' custom against the trader, by price and stars (spec 017 §3.3 with price counting more).</summary>
        public static Fixed Share(Simulation sim, Business b) { return Share(sim, b.PriceFactor, b.Stars); }

        public static Fixed Share(Simulation sim, Fixed priceFactor, Fixed stars)
        {
            HardwareDef d = Def(sim);
            ShopDefs shops = sim.Config.Game.Shops;
            Fixed mine = Fixed.One + d.PriceWeight * (Fixed.One - priceFactor) + shops.WStars * (stars - Neutral) / Neutral;
            if (mine < shops.AttractionFloor) mine = shops.AttractionFloor;
            Fixed trader = Fixed.One + shops.WStars * (d.TraderStars - Neutral) / Neutral;
            return mine / (mine + trader);
        }

        /// <summary>The market value of <paramref name="qty"/> of a good today (1/100 coin).</summary>
        public static long Value(Simulation sim, int good, long qty) { return MarketRules.Indexed(sim, ConstructionRules.Value(ConstructionRules.Def(sim), good, qty)); }

        /// <summary>What the district charges the store for goods of this market value.</summary>
        public static long Cost(Simulation sim, long value) { return Money.MulRate(value, Def(sim).CostShare); }

        private static void Rollover(Simulation sim, Business b)
        {
            long day = ConstructionRules.TraderDay(sim);
            if (b.Hardware.Day == day) return;
            b.Hardware.Day = day;
            System.Array.Clear(b.Hardware.Taken, 0, b.Hardware.Taken.Length);
        }

        /// <summary>
        /// The store hands out <paramref name="qty"/> of a good at <paramref name="priceFactor"/> of market (your build: at its cost). Bricks left over from your
        /// kiln go first, bought at the same price as the district's (G21); the district is paid for the rest as it sells (G17).
        /// </summary>
        private static long Hand(Simulation sim, Business b, int good, long qty, long amount)
        {
            if (qty <= 0) return 0;
            Rollover(sim, b);
            b.Hardware.Taken[good] += qty;
            long cost = Cost(sim, Value(sim, good, qty));
            if (good == 0 && b.Hardware.KilnLeft > 0)
            {
                long k = Math.Min(qty, Math.Min(b.Hardware.KilnLeft, KilnRules.Yards(sim)));
                if (k > 0)
                {
                    KilnRules.SellToStore(sim, k, Cost(sim, Value(sim, 0, k)));
                    b.Hardware.KilnLeft -= k;
                }
            }
            Post(sim, b, amount, cost);
            return amount;
        }

        private static void Post(Simulation sim, Business b, long sales, long cost)
        {
            long t = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            if (sales > 0) b.Ledger.Post(t, sim.Period, "ledger.sales", reference, new Posting(Account.Cash, sales), new Posting(Account.Sales, -sales));
            if (cost > 0) b.Ledger.Post(t, sim.Period, "ledger.costOfGoods", reference, new Posting(Account.CostOfGoodsSold, cost), new Posting(Account.Cash, -cost));
        }

        /// <summary>Your build takes what it was quoted from the store, at its cost (G18).</summary>
        internal static void SellToYou(Simulation sim, long[] qty)
        {
            Business b = Working(sim);
            if (b == null) return;
            for (int g = 0; g < ConstructionRules.Goods; g++)
                if (qty[g] > 0) Hand(sim, b, g, qty[g], Cost(sim, Value(sim, g, qty[g])));
        }

        /// <summary>The builders' draw of a good takes <paramref name="qty"/> at the store's price; <paramref name="wanted"/> is the share they meant to buy (its stars).</summary>
        internal static void SellToBuilders(Simulation sim, int good, long qty, long wanted)
        {
            Business b = Working(sim);
            if (b == null) return;
            long asked = Value(sim, good, wanted), got = Value(sim, good, Math.Min(qty, wanted));
            b.SeasonCustomers += asked;
            b.SeasonServed += got;
            b.CustomersToday += asked;
            b.ServedToday += got;
            Hand(sim, b, good, qty, Money.MulRate(Value(sim, good, qty), b.PriceFactor));
        }

        /// <summary>What the villages around buy of the store in a day at its price and stars, at market value.</summary>
        public static long VillageValue(Simulation sim, Business b)
        {
            Fixed usual = Share(sim, Fixed.One, sim.Config.Game.Shops.StartStars);
            long value = Money.MulRate(MarketRules.Indexed(sim, Def(sim).VillageDaily), Share(sim, b) / usual);
            return EventRules.RecessionOn(sim) ? Money.MulRate(value, Fixed.One - EventRules.Def(sim).RecessionDef.Cut) : value; // shoppers spend less
        }

        /// <summary>At the store's closing hour: the villages around buy their day's goods, moved by price and stars against the usual (market price, a new store's stars).</summary>
        internal static void Villages(Simulation sim, Business b)
        {
            if (!b.OpenToday) return;
            long value = VillageValue(sim, b);
            if (value <= 0) return;
            b.CustomersToday += value;
            b.ServedToday += value;
            b.SeasonCustomers += value;
            b.SeasonServed += value;
            Post(sim, b, Money.MulRate(value, b.PriceFactor), Cost(sim, value));
        }

        /// <summary>After the morning's sale to the trader: what is still in the kiln's yard the store may take first today (G21).</summary>
        internal static void KilnLeftovers(Simulation sim)
        {
            Business b = Of(sim);
            if (b != null) b.Hardware.KilnLeft = KilnRules.Yards(sim);
        }

        /// <summary>Your build took bricks from the yard: what the store may still take of the leftovers is no more than what is there.</summary>
        internal static void KilnTaken(Simulation sim)
        {
            Business b = Of(sim);
            if (b != null) b.Hardware.KilnLeft = Math.Min(b.Hardware.KilnLeft, KilnRules.Yards(sim));
        }

        /// <summary>A season ahead as planned (spec 038 §3.6): the villages' custom at the usual price; the town's builds add to it.</summary>
        internal static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan)
        {
            HardwareDef d = t.Hardware;
            long sales = MarketRules.Indexed(sim, d.VillageDaily) * sim.Clock.DaysPerSeason, goods = Money.MulRate(sales, d.CostShare);
            long repairs = Money.MulRate(MarketRules.Indexed(sim, t.EquipmentValue), t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, t.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, t.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = runYourself ? 0 : BusinessRules.Wage(sim, t);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = goods + repairs + depreciation + wage + interest, cost = BusinessRules.Cost(sim, t);
            return new BusinessRules.Projection
            {
                Sales = sales, Wheat = goods, Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan, Revenue = sales, Costs = costs,
                Profit = sales - costs, Cost = cost, CashNeeded = cost + wage,
            };
        }
    }
}
