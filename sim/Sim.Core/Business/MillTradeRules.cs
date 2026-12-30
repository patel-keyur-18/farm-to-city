using System.Numerics;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The rice and oil mill (spec 038 §3.3, US-304). Each open hour adds capacity: the villagers' grain first (milled for a fee, taken home).
    /// At 18:00 the rest is filled with your grain and the valley's, split between paddy and mustard, and settled: the wholesaler pays, then
    /// you, the commission agent and the power are paid, so the mill needs no cash for stock.
    /// </summary>
    public static class MillTradeRules
    {
        private const long Hour = 3600;
        private const int HundredPercent = 100;

        public static int Hours(BusinessTypeDef t) { return t.CloseHour - t.OpenHour; }

        /// <summary>Grams an hour: its size's day ÷ its hours, by the head's work (yours as rated).</summary>
        public static long HourCapacity(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long rate = CrewRules.SizeOf(sim, b).Capacity / Hours(t);
            People.Worker w = BusinessRules.HiredWorker(sim, b);
            return w == null ? rate : People.WorkRules.RelativeOutput(sim, w).MulRatio(rate, 1).RoundToLong();
        }

        /// <summary>Villagers come while your fee is no dearer than the next village's mill, with its tolerance (spec 016 §3.5b).</summary>
        public static bool VillagersCome(Simulation sim, Business b) { return VillagersCome(sim, b.Fee); }

        internal static bool VillagersCome(Simulation sim, Fixed fee)
        {
            BusinessDefs d = BusinessRules.Defs(sim);
            return fee * d.NextVillageFee <= d.NextVillageFee + d.FeeTolerance;
        }

        /// <summary>The villagers' grain a day for a line.</summary>
        public static long AreaGramsPerDay(Simulation sim, Business b, MillLine l)
        {
            return VillagersCome(sim, b) ? (l.AreaKgPerPersonPerDay * Fixed.FromInt(1000)).RoundToLong() * BusinessRules.AreaPeople(sim) : 0;
        }

        /// <summary>One open hour's work: the villagers' grain, then the capacity left for the day's settlement.</summary>
        internal static void Work(Simulation sim, Business b, BusinessTypeDef t, int hour)
        {
            if (hour < t.OpenHour || hour >= t.CloseHour || !CrewRules.Paid(sim, b)) return;
            long now = sim.State.Clock.SimTime, capacity = HourCapacity(sim, b), came = 0, taken = 0;
            Fixed index = sim.State.Market.PriceIndex;
            CrewState s = b.Crewed;
            for (int i = 0; i < t.MillTrade.Lines.Count; i++)
            {
                MillLine l = t.MillTrade.Lines[i];
                long arrives = AreaGramsPerDay(sim, b, l) / Hours(t), q = System.Math.Min(capacity - taken, arrives);
                came += arrives;
                if (q <= 0) continue;
                taken += q;
                long fees = Money.Value(q, l.Fee * b.Fee * index, 1000);
                if (fees > 0) b.Ledger.Post(now, sim.Period, "ledger.grindingFees", "business:" + b.Id, new Posting(Account.Cash, fees), new Posting(Account.ServiceIncome, -fees));
                s.PowerDue += Money.Value(q, l.PowerPerKg * index * BusinessRules.CostFactor(sim, b) * Town.SolarRules.Rate(sim), 1000);
                if (i == 0) s.AreaPaddyToday += q;
                else s.AreaSecondToday += q;
                b.AreaSeason += q;
            }
            s.CapToday += capacity - taken;
            b.CustomersToday += came; // what came to it and what it milled: its stars (ADR 0092)
            b.ServedToday += taken;
        }

        /// <summary>What a kilo of the line's bought grain leaves before wages at today's prices (coins): below 0 it loses.</summary>
        public static Fixed MarginPerKg(Simulation sim, Business b, int line) { return MarginPerKg(sim, BusinessRules.TypeOf(sim, b), line, b.Id); }

        /// <summary>The same for a mill not yet founded (<paramref name="businessId"/> 0): the research sheet's figure.</summary>
        public static Fixed MarginPerKg(Simulation sim, BusinessTypeDef t, int line, long businessId)
        {
            MillTradeDef m = t.MillTrade;
            MillLine l = m.Lines[line];
            Fixed margin = Fixed.Zero - BuyPrice(sim, businessId, m, l.Input) - l.PowerPerKg * sim.State.Market.PriceIndex * Town.SolarRules.Rate(sim);
            foreach (BusinessOutput o in l.Outputs) margin += o.Yield * MarketRules.RegionalPrice(sim, o.Good) * m.WholesaleShare;
            return margin;
        }

        public static bool Buys(Simulation sim, Business b, int line) { return !b.Crewed.BuyOnlyIfPays || MarginPerKg(sim, b, line) > Fixed.Zero; }

        private static Fixed BuyPrice(Simulation sim, long businessId, MillTradeDef m, int good)
        {
            return MarketRules.BuyRegional(sim, good) * (Fixed.One + m.Commission) * EventRules.CostFactor(sim, EventEffect.Inputs, businessId); // a supplier's strike reaches the mill's grain too
        }

        /// <summary>What your store can give the mill of a grain now: its daily setting, less what a stall holds and a contract needs.</summary>
        public static long YoursNow(Simulation sim, Business b, int line)
        {
            int good = BusinessRules.TypeOf(sim, b).MillTrade.Lines[line].Input;
            long setting = line == 0 ? b.OwnPerDay : b.Crewed.OwnSecondPerDay;
            long free = sim.State.Market.Stock[good] - sim.State.Market.Offered[good] - ContractRules.Held(sim, good);
            return System.Math.Max(0, System.Math.Min(setting, free));
        }

        /// <summary>What the last settled day made of a good, by the yields.</summary>
        public static long Made(Simulation sim, Business b, int good)
        {
            var lines = BusinessRules.TypeOf(sim, b).MillTrade.Lines;
            long q = 0;
            for (int i = 0; i < lines.Count; i++)
                foreach (BusinessOutput o in lines[i].Outputs)
                    if (o.Good == good) q += o.Yield.MulRatio(i == 0 ? b.Crewed.Last.PaddyGrams : b.Crewed.Last.MustardGrams, 1).RoundToLong();
            return q;
        }

        /// <summary>
        /// A season as planned (spec 038 §3.3): the villagers' fees and a full day of bought grain at today's prices, split as it starts,
        /// against the head's wage (none when you run it), the crew's, repairs and wear. Your own grain is left out: it earns the same margin.
        /// </summary>
        internal static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int size)
        {
            MillTradeDef m = t.MillTrade;
            int days = sim.Clock.DaysPerSeason;
            Fixed index = sim.State.Market.PriceIndex;
            CrewSize s = t.Crew.Sizes[size];
            long fees = 0, area = 0, grain = 0, sales = 0, power = 0, bought = 0;
            for (int i = 0; i < m.Lines.Count; i++)
            {
                MillLine l = m.Lines[i];
                long villagers = (l.AreaKgPerPersonPerDay * Fixed.FromInt(1000)).RoundToLong() * BusinessRules.AreaPeople(sim) * days; // at the usual fee
                long q = (long)((BigInteger)s.Capacity * (i == 0 ? m.DefaultShare : HundredPercent - m.DefaultShare) / HundredPercent) * days - villagers;
                area += villagers;
                bought += q;
                fees += Money.Value(villagers, l.Fee * index, 1000);
                grain += MarketRules.Value(sim, l.Input, q, MarketRules.BuyRegional(sim, l.Input) * (Fixed.One + m.Commission));
                power += Money.Value(q + villagers, l.PowerPerKg * index * Town.SolarRules.Rate(sim), 1000);
                foreach (BusinessOutput o in l.Outputs)
                    sales += MarketRules.Value(sim, o.Good, o.Yield.MulRatio(q, 1).RoundToLong(), MarketRules.RegionalPrice(sim, o.Good) * m.WholesaleShare);
            }
            long cost = BusinessRules.Cost(sim, t, -1, size);
            long repairs = Money.MulRate(cost, t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = (runYourself ? 0 : BusinessRules.Wage(sim, t)) + CrewRules.SeasonWage(sim, t, size);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long revenue = fees + sales, costs = grain + power + repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                AreaGrams = area, OwnGrams = bought, Fees = fees, Sales = sales, Wheat = grain, Power = power, Repairs = repairs, Depreciation = depreciation, Wage = wage,
                Interest = interest, Loan = loan, Revenue = revenue, Costs = costs, Profit = revenue - costs, Cost = cost,
                CashNeeded = cost + wage, // no stock to fund: the grain is paid from the day's sales
            };
        }

        /// <summary>18:00: the day's grain in, milled, sold and paid (§3.3's order and settlement).</summary>
        internal static void Settle(Simulation sim, Business b, BusinessTypeDef t)
        {
            CrewState s = b.Crewed;
            MillTradeDef m = t.MillTrade;
            long now = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            Fixed index = sim.State.Market.PriceIndex;
            var day = new MillDay { AreaGrams = s.AreaPaddyToday + s.AreaSecondToday, AreaPaddyGrams = s.AreaPaddyToday, Power = s.PowerDue };
            long first = (long)((BigInteger)s.CapToday * s.ShareToday / HundredPercent);
            long yours = 0, agent = 0;
            var yoursByLine = new long[m.Lines.Count];
            for (int i = 0; i < m.Lines.Count; i++)
            {
                MillLine l = m.Lines[i];
                long room = i == 0 ? first : s.CapToday - first;
                long own = System.Math.Min(room, YoursNow(sim, b, i));
                long bought = Buys(sim, b, i) ? room - own : 0;
                if (own + bought <= 0) continue;
                long ownValue = MarketRules.Value(sim, l.Input, own, MarketRules.Floor(sim, l.Input));
                long boughtValue = MarketRules.Value(sim, l.Input, bought, BuyPrice(sim, b.Id, m, l.Input));
                if (own > 0)
                {
                    Store.Take(sim, l.Input, own);
                    SupplyRules.FromYou(sim, b, l.Input, own);
                }
                SupplyRules.Bought(sim, b, l.Input, bought);
                yours += ownValue;
                yoursByLine[i] = ownValue;
                agent += boughtValue;
                day.OwnGrams += own;
                day.BoughtGrams += bought;
                if (i == 0) day.PaddyGrams = own + bought;
                else day.MustardGrams = own + bought;
                long value = ownValue + boughtValue;
                if (value > 0) b.Ledger.Post(now, sim.Period, "ledger.millGrain", reference, new Posting(Account.BusinessStock, value), new Posting(Account.TradePayable, -value));
                Into(sim, b, l, own + bought, value);
                day.Power += Money.Value(own + bought, l.PowerPerKg * index * BusinessRules.CostFactor(sim, b) * Town.SolarRules.Rate(sim), 1000);
            }
            day.Grain = yours + agent;
            day.Sales = SellAll(sim, b, m);

            // Pay from the day's takings (the overdraft if a day lost): your grain, the commission agent's, the power.
            BusinessBooks.Draw(sim, b, yours + agent + day.Power);
            long mine = System.Math.Min(yours, b.Ledger.Cash);
            if (mine > 0)
            {
                b.Ledger.Post(now, sim.Period, "ledger.boughtFromFarm", reference, new Posting(Account.TradePayable, mine), new Posting(Account.Cash, -mine));
                sim.State.Ledger.Post(now, sim.Period, "ledger.soldToBusiness", reference, new Posting(Account.Cash, mine), new Posting(Account.CropSales, -mine));
                // Each grain under its own good: what the mill paid you, shared by what each line's own grain was worth.
                long left = mine;
                for (int i = 0; i < m.Lines.Count; i++)
                {
                    long part = i == m.Lines.Count - 1 ? left : yours == 0 ? 0 : (long)((BigInteger)mine * yoursByLine[i] / yours);
                    left -= part;
                    sim.State.Finance.Sales.Add(sim, m.Lines[i].Input, SoldTo.Business, part);
                }
            }
            long paid = System.Math.Min(agent, b.Ledger.Cash);
            if (paid > 0) b.Ledger.Post(now, sim.Period, "ledger.millGrainPaid", reference, new Posting(Account.TradePayable, paid), new Posting(Account.Cash, -paid));
            long power = System.Math.Min(day.Power, b.Ledger.Cash);
            if (power > 0) b.Ledger.Post(now, sim.Period, "ledger.power", reference, new Posting(Account.Power, power), new Posting(Account.Cash, -power));
            Town.SolarRules.Used(sim, power);

            HaulageRules.Charge(sim, b, day.OwnGrams + day.BoughtGrams); // the grain it brought in (spec 039 §3.4); the villagers' own comes free
            b.OwnSeason += day.OwnGrams + day.BoughtGrams;
            s.Last = day;
            s.CapToday = s.AreaPaddyToday = s.AreaSecondToday = s.PowerDue = 0;
            s.ShareToday = s.Share;
            if (day.AreaGrams + day.OwnGrams + day.BoughtGrams > 0) sim.Emit(new MillSettled(now, b.Id, day.BoughtGrams, day.Sales, day.Sales - day.Grain - day.Power));
        }

        /// <summary>The grain into its outputs by the yields, its cost shared by weight.</summary>
        private static void Into(Simulation sim, Business b, MillLine l, long grams, long cost)
        {
            long total = 0, given = 0;
            foreach (BusinessOutput o in l.Outputs) total += o.Yield.MulRatio(grams, 1).RoundToLong();
            for (int i = 0; i < l.Outputs.Count; i++)
            {
                long q = l.Outputs[i].Yield.MulRatio(grams, 1).RoundToLong();
                long c = i == l.Outputs.Count - 1 ? cost - given : total == 0 ? 0 : (long)((BigInteger)cost * q / total);
                b.Stock[l.Outputs[i].Good] += q;
                b.StockCost[l.Outputs[i].Good] += c;
                ExportRules.Made(sim, l.Outputs[i].Good, q);
                given += c;
            }
        }

        /// <summary>The wholesaler takes all but what your own shops and the village take of a good tomorrow; booked now, fetched in the morning.</summary>
        private static long SellAll(Simulation sim, Business b, MillTradeDef m)
        {
            long total = 0;
            foreach (MillLine l in m.Lines)
                foreach (BusinessOutput o in l.Outputs)
                {
                    total += ExportRules.Serve(sim, b, o.Good); // another city's contract before anyone else (spec 052 §3.4)
                    long keep = 0;
                    if (BusinessRules.Defs(sim).VillageGoods.Contains(sim.Config.Game.Market.Goods[o.Good].Id))
                        keep = sim.Config.Game.Market.Region.DemandPerDay(o.Good) + ShopRules.YourShopsNeed(sim, o.Good);
                    long q = b.Stock[o.Good] - keep;
                    if (q <= 0) continue;
                    long amount = MarketRules.Value(sim, o.Good, q, MarketRules.RegionalPrice(sim, o.Good) * m.WholesaleShare);
                    amount = BusinessRules.SalePrice(sim, b, amount);
                    BusinessRules.Sold(sim, b, o.Good, q, amount);
                    total += amount;
                }
            return total;
        }
    }
}
