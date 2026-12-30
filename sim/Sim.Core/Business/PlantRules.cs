using System.Collections.Generic;
using System.Numerics;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The food processing plant (spec 042 §3.1, §3.2, US-162, ADR 0257). Each open hour adds capacity while the grid works; at the close the day settles:
    /// each line that is on takes your own input by its setting, then the valley's up to its daily limit and only while it pays, the best lines first
    /// until the day's capacity is full; the goods go to your kirana and the village (kept back), and the wholesaler pays for the rest.
    /// </summary>
    public static class PlantRules
    {
        private const long Hour = 3600;

        public static PlantDef Def(Simulation sim, Business b) { return BusinessRules.TypeOf(sim, b).Plant; }

        public static int Hours(BusinessTypeDef t) { return t.CloseHour - t.OpenHour; }

        /// <summary>The grid works now (spec 042 §3.2): without it the plant is idle that hour.</summary>
        public static bool Powered(Simulation sim) { return UtilityRules.On(sim) && UtilityRules.Working(sim, UtilityDef.Grid); }

        /// <summary>This kind has its power now: the grid, and for a City business the solar park too (spec 049 §3.4).</summary>
        public static bool Powered(Simulation sim, BusinessTypeDef t) { return Powered(sim) && (!t.Plant.NeedsSolar || SolarRules.Working(sim)); }

        /// <summary>What <paramref name="grams"/> of a line's input make of a good, in the good's own unit (cloth: metres).</summary>
        public static long Makes(Simulation sim, Fixed yield, int good, long grams) { return yield.MulRatio(grams, 1000 / sim.Config.Game.Market.Goods[good].UnitSize).RoundToLong(); }

        /// <summary>The weight it pays to have carried for this much of a line's input: the input, and what it makes where the kind pays for that too.</summary>
        public static long Carried(Simulation sim, PlantDef m, int line, long grams)
        {
            if (!m.HaulsOutput) return grams;
            PlantLine l = m.Lines[line];
            var goods = sim.Config.Game.Market.Goods;
            return grams + Store.WeightGrams(goods[l.Output], Makes(sim, l.Yield, l.Output, grams)) + (l.By < 0 ? 0 : Store.WeightGrams(goods[l.By], Makes(sim, l.ByYield, l.By, grams)));
        }

        /// <summary>Grams an hour: its size's day ÷ its hours, by the head's work (yours as rated).</summary>
        public static long HourCapacity(Simulation sim, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long rate = CrewRules.SizeOf(sim, b).Capacity / Hours(t);
            People.Worker w = BusinessRules.HiredWorker(sim, b);
            return w == null ? rate : People.WorkRules.RelativeOutput(sim, w).MulRatio(rate, 1).RoundToLong();
        }

        /// <summary>One open hour: the grid, then the capacity it adds.</summary>
        internal static void Work(Simulation sim, Business b, BusinessTypeDef t, int hour)
        {
            if (hour < t.OpenHour || hour >= t.CloseHour || !CrewRules.Paid(sim, b)) return;
            PlantState s = b.Plant;
            if (!Powered(sim, t))
            {
                if (!s.Idle) sim.Emit(new PlantIdle(sim.State.Clock.SimTime, b.Id));
                s.Idle = true;
                return;
            }
            s.Idle = false;
            s.CapToday += HourCapacity(sim, b);
        }

        // ---- the prices (today's, or with a season 0 to 3 its usual ones: the plan's) ----

        private static Fixed Price(Simulation sim, int good, int season) { return season < 0 ? MarketRules.RegionalPrice(sim, good) : MarketRules.UsualPrice(sim, good, season); }

        /// <summary>A kilo of a line's input bought: the regional price and the mandi's commission, or the neighbours' milk at the dairy's price.</summary>
        public static Fixed BuyPrice(Simulation sim, Business b, int line, int good)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            return BuyPrice(sim, t, line, good, b.Id);
        }

        public static Fixed BuyPrice(Simulation sim, BusinessTypeDef t, int line, int good, long businessId, int season = -1)
        {
            PlantLine l = t.Plant.Lines[line];
            if (l.Neighbours) return BusinessRules.NeighbourMilkPrice(sim, t);
            if (season >= 0) return Price(sim, good, season) * (Fixed.One + t.Plant.Commission);
            return MarketRules.BuyRegional(sim, good) * (Fixed.One + t.Plant.Commission) * EventRules.CostFactor(sim, EventEffect.Inputs, businessId);
        }

        /// <summary>What the goods of a kilo of input bring from the wholesaler (coins).</summary>
        public static Fixed Brings(Simulation sim, PlantDef m, PlantLine l, int season = -1)
        {
            Fixed worth = l.Yield * Price(sim, l.Output, season) * m.WholesaleShare;
            return l.By < 0 ? worth : worth + l.ByYield * Price(sim, l.By, season) * m.WholesaleShare;
        }

        /// <summary>What a kilo of input leaves before wages at today's prices (coins): the output's wholesale price × the yield, less its price and the power.</summary>
        public static Fixed MarginPerKg(Simulation sim, BusinessTypeDef t, int line, int good, long businessId, int season = -1)
        {
            PlantLine l = t.Plant.Lines[line];
            return Brings(sim, t.Plant, l, season) - BuyPrice(sim, t, line, good, businessId, season) - l.PowerPerKg * sim.State.Market.PriceIndex * SolarRules.Rate(sim);
        }

        public static Fixed MarginPerKg(Simulation sim, Business b, int line, int good) { return MarginPerKg(sim, BusinessRules.TypeOf(sim, b), line, good, b.Id); }

        /// <summary>
        /// The valley sends a fruit only in its own season (owner, 2026-12-20): a tree fruit is bought only while its tree fruits (<c>trees.json</c>: mango in summer, guava in
        /// the monsoon and winter, banana and papaya all year). Every other good is always there; your own store is not subject to it.
        /// </summary>
        public static bool InSeason(Simulation sim, int good, int season = -1)
        {
            foreach (var tree in sim.Config.Game.Farm.Trees)
                if (tree.FruitGood == good) return tree.FruitingSeasons[season < 0 ? (int)Calendar.SeasonAt(sim.State.Clock.SimTime, sim.Clock) : season];
            return true;
        }

        /// <summary>A line's inputs, cheapest first (by today's price).</summary>
        public static List<int> Order(Simulation sim, BusinessTypeDef t, int line, int season = -1)
        {
            var list = new List<int>(t.Plant.Lines[line].Inputs);
            list.Sort((a, c) => { int k = Price(sim, a, season).CompareTo(Price(sim, c, season)); return k != 0 ? k : a.CompareTo(c); });
            return list;
        }

        /// <summary>The best margin among a line's inputs.</summary>
        public static Fixed BestMargin(Simulation sim, BusinessTypeDef t, int line, long businessId, int season = -1)
        {
            Fixed best = Fixed.FromInt(-1_000_000);
            foreach (int g in t.Plant.Lines[line].Inputs) { if (!InSeason(sim, g, season)) continue; Fixed m = MarginPerKg(sim, t, line, g, businessId, season); if (m > best) best = m; }
            return best;
        }

        /// <summary>What your store can give a line of one input now: less what is offered for sale and what a forward contract holds.</summary>
        public static long FreeInStore(Simulation sim, int good)
        {
            return System.Math.Max(0, sim.State.Market.Stock[good] - sim.State.Market.Offered[good] - ContractRules.Held(sim, good));
        }

        // ---- the plan ----

        /// <summary>
        /// An average season of the year as planned (spec 042 §3.1; ADR 0318's rule, since an input's price swings from season to season): in each of the four, a day at its
        /// defaults at the season's usual prices, the lines best first until the capacity is full, each buying the valley's limit (your own crop is left out: it earns the same
        /// margin), against the head's wage, the crew's, repairs and wear.
        /// </summary>
        internal static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int size)
        {
            const int Seasons = 4;
            PlantDef m = t.Plant;
            int days = sim.Clock.DaysPerSeason;
            Fixed index = sim.State.Market.PriceIndex;
            CrewSize s = t.Crew.Sizes[size];
            long bought = 0, grain = 0, sales = 0, power = 0, carried = 0;
            for (int season = 0; season < Seasons; season++)
            {
                long room = s.Capacity;
                var order = new List<int>();
                for (int i = 0; i < m.Lines.Count; i++) order.Add(i);
                order.Sort((a, c) => { int k = BestMargin(sim, t, c, 0, season).CompareTo(BestMargin(sim, t, a, 0, season)); return k != 0 ? k : a.CompareTo(c); });
                foreach (int i in order)
                {
                    PlantLine l = m.Lines[i];
                    long q = System.Math.Min(room, Valley(l, size));
                    List<int> grown = Order(sim, t, i, season).FindAll(x => InSeason(sim, x, season));
                    if (q <= 0 || grown.Count == 0 || MarginPerKg(sim, t, i, grown[0], 0, season) <= Fixed.Zero) continue;
                    int g = grown[0];
                    room -= q;
                    bought += q;
                    grain += MarketRules.Value(sim, g, q, BuyPrice(sim, t, i, g, 0, season));
                    power += Money.Value(q, l.PowerPerKg * index * SolarRules.Rate(sim), 1000);
                    sales += MarketRules.Value(sim, l.Output, Makes(sim, l.Yield, l.Output, q), Price(sim, l.Output, season) * m.WholesaleShare);
                    if (l.By >= 0) sales += MarketRules.Value(sim, l.By, Makes(sim, l.ByYield, l.By, q), Price(sim, l.By, season) * m.WholesaleShare);
                    carried += Carried(sim, m, i, q);
                }
            }
            grain = grain * days / Seasons; power = power * days / Seasons; sales = sales * days / Seasons; bought = bought * days / Seasons; carried = carried * days / Seasons;
            long cost = BusinessRules.Cost(sim, t, -1, size);
            long repairs = Money.MulRate(cost, t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = (runYourself ? 0 : BusinessRules.Wage(sim, t)) + CrewRules.SeasonWage(sim, t, size);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long revenue = sales, costs = grain + power + repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                AreaGrams = 0, OwnGrams = bought, Carried = carried, Fees = 0, Sales = sales, Wheat = grain, Power = power, Repairs = repairs, Depreciation = depreciation, Wage = wage,
                Interest = interest, Loan = loan, Revenue = revenue, Costs = costs, Profit = revenue - costs, Cost = cost,
                CashNeeded = cost + wage, // no stock to fund: the input is paid from the day's sales
            };
        }

        /// <summary>The most of an input the valley sends a plant of this size in a day: the region's trade volume, once for a small plant, twice for a medium, three times for a large (spec 042 §3.1, owner 2026-12-20).</summary>
        public static long Valley(PlantLine l, int size) { return l.ValleyGrams * (size + 1); }

        // ---- the settlement ----

        /// <summary>19:00: the day's input in, made, sold and paid.</summary>
        internal static void Settle(Simulation sim, Business b, BusinessTypeDef t)
        {
            PlantState s = b.Plant;
            PlantDef m = t.Plant;
            long now = sim.State.Clock.SimTime;
            string reference = "business:" + b.Id;
            Fixed index = sim.State.Market.PriceIndex;
            var day = new PlantDay(m.Lines.Count) { Power = s.PowerDue };
            long room = s.CapToday, yours = 0, agent = 0, weight = 0;
            var order = new List<int>();
            for (int i = 0; i < m.Lines.Count; i++) order.Add(i);
            order.Sort((a, c) => { int k = BestMargin(sim, t, c, b.Id).CompareTo(BestMargin(sim, t, a, b.Id)); return k != 0 ? k : a.CompareTo(c); });
            var yoursByGood = new Dictionary<int, long>();
            foreach (int i in order)
            {
                PlantLine l = m.Lines[i];
                if (!s.On[i]) continue;
                long ownLeft = s.Own[i], boughtLeft = Valley(l, b.Crewed == null ? 0 : b.Crewed.Size), lineIn = 0, lineValue = 0, heldCost = 0;
                foreach (int g in Order(sim, t, i))
                {
                    if (room <= 0) break;
                    // your own input first: the neighbours' milk comes into the stock at the milking, a crop from your store
                    long ownQ;
                    if (l.Neighbours)
                    {
                        ownQ = System.Math.Min(room, b.Stock[g]);
                        if (ownQ > 0)
                        {
                            heldCost += b.StockCost[g] * ownQ / System.Math.Max(1, b.Stock[g]);
                            b.StockCost[g] -= b.StockCost[g] * ownQ / System.Math.Max(1, b.Stock[g]);
                            b.Stock[g] -= ownQ;
                        }
                    }
                    else
                    {
                        ownQ = System.Math.Min(System.Math.Min(room, ownLeft), FreeInStore(sim, g));
                        if (ownQ > 0)
                        {
                            long ownValue = MarketRules.Value(sim, g, ownQ, MarketRules.Floor(sim, g));
                            Store.Take(sim, g, ownQ);
                            SupplyRules.FromYou(sim, b, g, ownQ);
                            yours += ownValue;
                            lineValue += ownValue;
                            if (!yoursByGood.ContainsKey(g)) yoursByGood[g] = 0;
                            yoursByGood[g] += ownValue;
                            ownLeft -= ownQ;
                        }
                    }
                    if (ownQ > 0) { room -= ownQ; lineIn += ownQ; day.Own[i] += ownQ; }
                }
                foreach (int g in Order(sim, t, i))
                {
                    if (room <= 0 || boughtLeft <= 0) break;
                    if (l.Neighbours && g != BusinessRules.NeighbourMilkGood(sim)) continue; // the neighbours sell buffalo milk; a cow's comes only from your own herd
                    if (!InSeason(sim, g)) continue; // the valley has no mango in the monsoon
                    if (MarginPerKg(sim, b, i, g) <= Fixed.Zero) continue; // a line runs only while it pays
                    long q = System.Math.Min(room, boughtLeft);
                    long value = MarketRules.Value(sim, g, q, BuyPrice(sim, b, i, g));
                    SupplyRules.Bought(sim, b, g, q);
                    agent += value;
                    lineValue += value;
                    room -= q; boughtLeft -= q; lineIn += q; day.Bought[i] += q;
                }
                if (lineIn <= 0) continue;
                long made = Makes(sim, l.Yield, l.Output, lineIn);
                if (l.By >= 0) b.Stock[l.By] += Makes(sim, l.ByYield, l.By, lineIn); // the by-product carries no cost: the input's is the main good's
                weight += Carried(sim, m, i, lineIn);
                long cost = lineValue + heldCost;
                if (lineValue > 0) b.Ledger.Post(now, sim.Period, "ledger.millGrain", reference, new Posting(Account.BusinessStock, lineValue), new Posting(Account.TradePayable, -lineValue));
                b.Stock[l.Output] += made;
                b.StockCost[l.Output] += cost;
                day.Made[i] = made;
                ExportRules.Made(sim, l.Output, made);
                day.Power += Money.Value(lineIn, l.PowerPerKg * index * BusinessRules.CostFactor(sim, b) * SolarRules.Rate(sim), 1000);
            }
            day.Grain = yours + agent;
            day.Sales = SellAll(sim, b, m);

            // Pay from the day's takings (the overdraft if a day lost): your input, the commission agent's, the power.
            BusinessBooks.Draw(sim, b, yours + agent + day.Power);
            long mine = System.Math.Min(yours, b.Ledger.Cash);
            if (mine > 0)
            {
                b.Ledger.Post(now, sim.Period, "ledger.boughtFromFarm", reference, new Posting(Account.TradePayable, mine), new Posting(Account.Cash, -mine));
                sim.State.Ledger.Post(now, sim.Period, "ledger.soldToBusiness", reference, new Posting(Account.Cash, mine), new Posting(Account.CropSales, -mine));
                long left = mine;
                var goods = new List<int>(yoursByGood.Keys);
                goods.Sort();
                for (int k = 0; k < goods.Count; k++)
                {
                    long part = k == goods.Count - 1 ? left : yours == 0 ? 0 : (long)((BigInteger)mine * yoursByGood[goods[k]] / yours);
                    left -= part;
                    sim.State.Finance.Sales.Add(sim, goods[k], SoldTo.Business, part);
                }
            }
            long paid = System.Math.Min(agent, b.Ledger.Cash);
            if (paid > 0) b.Ledger.Post(now, sim.Period, "ledger.millGrainPaid", reference, new Posting(Account.TradePayable, paid), new Posting(Account.Cash, -paid));
            long power = System.Math.Min(day.Power, b.Ledger.Cash);
            if (power > 0) b.Ledger.Post(now, sim.Period, "ledger.power", reference, new Posting(Account.Power, power), new Posting(Account.Cash, -power));
            SolarRules.Used(sim, power);

            long carried = day.OwnTotal + day.BoughtTotal;
            HaulageRules.Charge(sim, b, weight); // the input it brought in, and the textile mill's goods out (spec 039 §3.4, spec 050 §3.5)
            b.OwnSeason += carried;
            s.Last = day;
            s.CapToday = s.PowerDue = 0;
            for (int i = 0; i < s.On.Length; i++) { s.On[i] = s.NextOn[i]; s.Own[i] = s.NextOwn[i]; } // a change counts from the next settlement
            if (carried > 0) sim.Emit(new MillSettled(now, b.Id, day.BoughtTotal, day.Sales, day.Sales - day.Grain - day.Power));
        }

        /// <summary>The wholesaler takes all but what your own shops and the village take of a good tomorrow; booked now, fetched in the morning.</summary>
        private static long SellAll(Simulation sim, Business b, PlantDef m)
        {
            long total = 0;
            foreach (BusinessOutput o in BusinessRules.TypeOf(sim, b).Outputs) // each line's good, then its by-product
            {
                int good = o.Good;
                total += ExportRules.Serve(sim, b, good); // another city's contract before anyone else (spec 052 §3.4)
                long keep = 0;
                if (BusinessRules.Defs(sim).VillageGoods.Contains(sim.Config.Game.Market.Goods[good].Id))
                    keep = sim.Config.Game.Market.Region.DemandPerDay(good);
                keep += ShopRules.YourShopsNeed(sim, good); // your tailor takes cloth the village would not
                long q = b.Stock[good] - keep;
                if (q <= 0) continue;
                long amount = MarketRules.Value(sim, good, q, Town.TitleRules.ClothSells(sim, good, MarketRules.RegionalPrice(sim, good) * m.WholesaleShare));
                amount = BusinessRules.SalePrice(sim, b, amount);
                BusinessRules.Sold(sim, b, good, q, amount);
                total += amount;
            }
            return total;
        }

        // ---- the mill's own cleaning plant (spec 050 §3.6) ----

        /// <summary>What a cleaning plant costs a mill of this size, today's prices.</summary>
        public static long CleaningCost(Simulation sim, BusinessTypeDef t, int size) { return Money.MulRate(BusinessRules.Cost(sim, t, -1, size), t.Plant.CleaningShare); }

        /// <summary>Its running cost a season, paid with the repairs.</summary>
        public static long CleaningUpkeep(Simulation sim, BusinessTypeDef t, int size) { return Money.MulRate(CleaningCost(sim, t, size), t.Plant.CleaningUpkeep); }

        internal static RejectReason BuildCleaning(Simulation sim, long businessId)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Plant == null || !Def(sim, b).Cleans) return RejectReason.UnknownBusiness;
            if (b.Status != BusinessStatus.Open) return RejectReason.BusinessClosed;
            if (b.Plant.CleaningPlant) return RejectReason.AlreadyBuilt;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long cost = CleaningCost(sim, t, System.Math.Max(b.Crewed.Size, b.Crewed.NextSize)); // one being enlarged is built for the size it will be
            if (cost > b.Ledger.Cash) return RejectReason.BusinessCash;
            long now = sim.State.Clock.SimTime;
            b.Ledger.Post(now, sim.Period, "ledger.cleaningPlant", "business:" + b.Id, new Posting(Account.Equipment, cost), new Posting(Account.Cash, -cost));
            b.Plant.CleaningPlant = true;
            sim.Emit(new CleaningPlantBuilt(now, b.Id, cost));
            return RejectReason.None;
        }

        // ---- commands ----

        internal static RejectReason SetLine(Simulation sim, long businessId, int line, bool on)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Plant == null || b.Status == BusinessStatus.Closed) return RejectReason.UnknownBusiness;
            if (line < 0 || line >= b.Plant.On.Length) return RejectReason.InvalidArgument;
            b.Plant.NextOn[line] = on;
            return RejectReason.None;
        }

        internal static RejectReason SetOwn(Simulation sim, long businessId, int line, long grams)
        {
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Plant == null || b.Status == BusinessStatus.Closed) return RejectReason.UnknownBusiness;
            if (line < 0 || line >= b.Plant.On.Length || grams < 0) return RejectReason.InvalidArgument;
            b.Plant.NextOwn[line] = grams;
            return RejectReason.None;
        }
    }
}
