using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The export house (spec 052 §3.1, §3.4, US-356): what your own mills and plants make goes to three other cities on season contracts. Each evening, when a mill settles its
    /// day, the contract's part leaves first: the house pays the mill the day's market price and the city pays the house the contract's, less packing and freight. With nobody
    /// running it nothing leaves.
    /// </summary>
    public static class ExportRules
    {
        private const long Hour = 3600, Day = 86_400;

        public static TradeDefs Def(Simulation sim) { return sim.Config.Game?.Trade; }

        public static TradeState State(Simulation sim) { return sim.State.Businesses?.Trade; }

        /// <summary>Your export house, open, or null.</summary>
        public static Business Of(Simulation sim) { return sim.State.Businesses?.Businesses.Find(b => b.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, b).IsExport); }

        /// <summary>Somebody runs it and it is not a day of rest: goods leave this evening.</summary>
        public static bool Working(Simulation sim, Business b) { return b != null && BusinessRules.Staffed(sim, b) && !EventRules.Shut(sim, b) && !FestivalRules.ClosedForFestival(sim, BusinessRules.TypeOf(sim, b), sim.State.Clock.SimTime - Hour); }

        // ---- what your businesses made (§3.3) ----

        /// <summary>A mill or plant has made some of a good; kept if another city wants it.</summary>
        internal static void Made(Simulation sim, int good, long quantity)
        {
            TradeDefs d = Def(sim);
            if (d == null || quantity <= 0 || d.For(good) == null) return;
            TradeState s = sim.State.Businesses.Trade ?? (sim.State.Businesses.Trade = new TradeState());
            string id = sim.Config.Game.Market.Goods[good].Id;
            GoodMade m = s.Made.Find(x => x.Good == id);
            if (m == null) s.Made.Add(m = new GoodMade { Good = id });
            m.Now += quantity;
        }

        public static GoodMade MadeOf(Simulation sim, int good) { string id = sim.Config.Game.Market.Goods[good].Id; return State(sim)?.Made.Find(x => x.Good == id); }

        /// <summary>What a first offer would be reckoned on: last season's output, or this one's so far while no season has closed on it.</summary>
        public static long Reckoned(Simulation sim, int good) { GoodMade m = MadeOf(sim, good); return m == null ? 0 : m.Last > 0 ? m.Last : m.Now; }

        // ---- an offer's terms (§3.3) ----

        private static Fixed Between(Fixed low, Fixed high, int trust) { return low + (high - low).MulRatio(trust, 100); }

        /// <summary>The amount a season a city asks for: a quarter of what you made with no trust, a half with full trust, in whole hundreds.</summary>
        public static long Amount(Simulation sim, int good, long made, int trust)
        {
            TradeDefs d = Def(sim);
            long step = 100 * sim.Config.Game.Market.Goods[good].UnitSize;
            return Between(d.ShareLow, d.ShareHigh, trust).MulRatio(made, 1).FloorToLong() / step * step;
        }

        /// <summary>The price a kilo or piece in a season of the year (0 Spring to 3 Winter): the usual price then, at today's price index, and 8 to 12% more.</summary>
        public static Fixed Price(Simulation sim, int good, int season, int trust) { TradeDefs d = Def(sim); return MarketRules.UsualPrice(sim, good, season) * (Fixed.One + Between(d.PremiumLow, d.PremiumHigh, trust)); }

        /// <summary>A contract's average season of the year at usual prices: what the city pays, what your mill is paid, and the packing and freight.</summary>
        public struct Terms
        {
            public long City, Mill, Freight;

            /// <summary>What the wholesaler's cut would have been: your mill keeps it.</summary>
            public long MillKeeps;
            public long Left { get { return City - Mill - Freight; } }
        }

        public static Terms Average(Simulation sim, int good, long amount, int trust)
        {
            var t = new Terms();
            for (int k = 0; k < 4; k++)
            {
                t.City += MarketRules.Value(sim, good, amount, Price(sim, good, k, trust));
                t.Mill += MarketRules.Value(sim, good, amount, MarketRules.UsualPrice(sim, good, k));
            }
            t.City /= 4;
            t.Mill /= 4;
            t.Freight = Money.MulRate(t.City, Def(sim).FreightShare);
            t.MillKeeps = Money.MulRate(t.Mill, Fixed.One - WholesaleShare(sim, good));
            return t;
        }

        // The part of the market price the wholesaler pays the kind of business that makes this good.
        private static Fixed WholesaleShare(Simulation sim, int good)
        {
            foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types)
            {
                if (t.IsPlant) { foreach (PlantLine l in t.Plant.Lines) if (l.Output == good) return t.Plant.WholesaleShare; }
                else if (t.IsMillTrade) foreach (MillLine l in t.MillTrade.Lines) foreach (BusinessOutput o in l.Outputs) if (o.Good == good) return t.MillTrade.WholesaleShare;
            }
            return Fixed.One;
        }

        /// <summary>Every good a city wants, in the cities' order.</summary>
        public static List<int> Wanted(Simulation sim)
        {
            var list = new List<int>();
            foreach (CityDef c in Def(sim).Cities) list.AddRange(c.Goods);
            return list;
        }

        /// <summary>The trust of the city that wants a good.</summary>
        public static int TrustFor(Simulation sim, int good) { return State(sim)?.TrustOf(Def(sim).For(good).Id) ?? 0; }

        /// <summary>The amount of a first contract for a good you make, or 0: none made, or worth less a season than a city writes for. With no trust named, its city's today.</summary>
        public static long First(Simulation sim, int good, int trust = -1)
        {
            if (trust < 0) trust = TrustFor(sim, good);
            long amount = Amount(sim, good, Reckoned(sim, good), trust);
            return amount > 0 && Average(sim, good, amount, trust).City >= MarketRules.Indexed(sim, Def(sim).MinWorth) ? amount : 0;
        }

        // ---- the evening (§3.4) ----

        /// <summary>The contract for a good that runs this season, or null.</summary>
        public static SeasonContract Running(Simulation sim, int good)
        {
            TradeState s = State(sim);
            if (s == null || s.Contracts.Count == 0) return null;
            string id = sim.Config.Game.Market.Goods[good].Id;
            return s.Contracts.Find(c => c.Good == id && c.From <= sim.Period && sim.Period < c.From + Def(sim).Seasons);
        }

        /// <summary>Evenings left this season, tonight's counted until it has passed.</summary>
        public static int EveningsLeft(Simulation sim, int settleHour)
        {
            long t = sim.State.Clock.SimTime, day = t / Day % sim.Clock.DaysPerSeason;
            return sim.Clock.DaysPerSeason - (int)day - (t % Day / Hour > settleHour ? 1 : 0);
        }

        /// <summary>
        /// A mill or plant settling its day serves the contract for a good before any other buyer: what the season still needs ÷ the evenings left, rounded up, so a day missed is
        /// spread over the rest. Returns what the mill was paid: the day's market price, in cash.
        /// </summary>
        internal static long Serve(Simulation sim, Business seller, int good)
        {
            SeasonContract c = Running(sim, good);
            if (c == null || c.Delivered >= c.Amount) return 0;
            Business house = Of(sim);
            if (!Working(sim, house)) return 0;
            int evenings = System.Math.Max(1, EveningsLeft(sim, 24)), season = (int)Calendar.From(sim.State.Clock.SimTime - 1, sim.Clock).Season;
            long q = System.Math.Min(seller.Stock[good], (c.Amount - c.Delivered + evenings - 1) / evenings);
            if (q <= 0) return 0;
            long market = MarketRules.Value(sim, good, q, MarketRules.RegionalPrice(sim, good)), city = MarketRules.Value(sim, good, q, c.Prices[season]), freight = Money.MulRate(city, Def(sim).FreightShare);
            if (BusinessBooks.CanSpend(sim, house) + city - freight < market) return 0; // a price so far over the contract's that it can't pay for the goods: the contract falls behind
            BusinessRules.Sold(sim, seller, good, q, market);
            long now = sim.State.Clock.SimTime;
            string reference = "business:" + house.Id;
            house.Ledger.Post(now, sim.Period, "ledger.exportSales", reference, new Posting(Account.Cash, city), new Posting(Account.Sales, -city));
            BusinessBooks.Draw(sim, house, market + freight);
            house.Ledger.Post(now, sim.Period, "ledger.exportGoods", reference, new Posting(Account.CostOfGoodsSold, market), new Posting(Account.Cash, -market));
            if (freight > 0) house.Ledger.Post(now, sim.Period, "ledger.exportFreight", reference, new Posting(Account.TransportAndSelling, freight), new Posting(Account.Cash, -freight));
            BusinessBooks.Sweep(sim, house);
            c.Delivered += q;
            return market;
        }

        // ---- the house ----

        internal static void Work(Simulation sim, Business b, BusinessTypeDef t, int hour)
        {
            if (hour < t.OpenHour || hour >= t.CloseHour) return;
            (sim.State.Businesses.Trade ?? (sim.State.Businesses.Trade = new TradeState())).PlotHours++;
            b.OpenToday |= BusinessRules.OpenAt(sim, b, hour);
        }

        /// <summary>The town's land for the hours it was open: at each close, and when the house is closed or sold partway.</summary>
        internal static void PayPlot(Simulation sim, Business b, long period)
        {
            TradeState s = State(sim);
            if (s == null || s.PlotHours == 0) return;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long season = (long)(t.CloseHour - t.OpenHour) * sim.Clock.DaysPerSeason, rent = Money.MulRate(MarketRules.Indexed(sim, t.Export.PlotRent), Fixed.FromRatio(System.Math.Min(s.PlotHours, season), season));
            s.PlotHours = 0;
            BusinessBooks.Draw(sim, b, rent, period);
            rent = System.Math.Min(rent, b.Ledger.Cash);
            if (rent <= 0) return;
            b.Ledger.Post(sim.State.Clock.SimTime, period, "ledger.exportPlot", "business:" + b.Id, new Posting(Account.Rent, rent), new Posting(Account.Cash, -rent));
            TreasuryRules.CreditPitchRent(sim, b.Id, rent, period);
        }

        /// <summary>The season has ended: a contract's new season begins, one that has run its year is over, and what was made becomes last season's.</summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            TradeState s = State(sim);
            if (s == null || Def(sim) == null) return;
            foreach (SeasonContract c in s.Contracts) c.Delivered = 0;
            s.Contracts.RemoveAll(c => closing >= c.From + Def(sim).Seasons - 1);
            foreach (GoodMade m in s.Made) { m.Last = m.Now; m.Now = 0; }
        }

        /// <summary>The plan (§3.1): an average season of the year with a first contract for each good you make, against its head, the plot and wear.</summary>
        public static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int trust = -1)
        {
            var p = new BusinessRules.Projection();
            foreach (int good in Wanted(sim))
            {
                long amount = First(sim, good, trust);
                if (amount == 0) continue;
                Terms c = Average(sim, good, amount, trust < 0 ? TrustFor(sim, good) : trust);
                p.Sales += c.City;
                p.Wheat += c.Mill; // the goods, at the market price your mills are paid
                p.Haulage += c.Freight;
                p.OwnGrams++;
            }
            p.Rent = MarketRules.Indexed(sim, t.Export.PlotRent);
            p.Wage = runYourself ? 0 : BusinessRules.Wage(sim, t);
            p.Depreciation = MarketRules.Indexed(sim, t.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, t.EquipmentValue) / t.EquipmentLifeSeasons;
            p.Loan = loan;
            p.Interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            p.Revenue = p.Sales;
            p.Costs = p.Wheat + p.Haulage + p.Rent + p.Wage + p.Depreciation + p.Interest;
            p.Profit = p.Revenue - p.Costs;
            p.Cost = BusinessRules.Cost(sim, t);
            p.CashNeeded = p.Cost + BusinessRules.Wage(sim, t);
            return p;
        }

        /// <summary>What your mills would keep a season on those first contracts: the wholesaler's cut.</summary>
        public static long MillsKeep(Simulation sim)
        {
            long sum = 0;
            foreach (int good in Wanted(sim)) { long amount = First(sim, good); if (amount > 0) sum += Average(sim, good, amount, TrustFor(sim, good)).MillKeeps; }
            return sum;
        }
    }
}
