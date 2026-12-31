using System.Collections.Generic;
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
            if (quantity > 0) TitleRules.Made(sim, sim.Config.Game.Market.Goods[good].Id, quantity); // spec 053 §3.4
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

        /// <summary>The price a city offers for that season of the year to come (ADR 0370): the usual price it is likely to be by then, and the same 8 to 12% more.</summary>
        public static Fixed OfferPrice(Simulation sim, int good, int season, int trust) { return MarketRules.ComingPrice(sim, good, season) * (Fixed.One + Between(Def(sim).PremiumLow, Def(sim).PremiumHigh, trust)); }

        /// <summary>A contract's average season of the year at usual prices: what the city pays, what your mill is paid, and the packing and freight.</summary>
        public struct Terms
        {
            public long City, Mill, Freight;

            /// <summary>What the wholesaler's cut would have been: your mill keeps it.</summary>
            public long MillKeeps;
            public long Left { get { return City - Mill - Freight; } }
        }

        /// <summary>At today's prices, for a plan; with <paramref name="coming"/>, over the year an offer is for.</summary>
        public static Terms Average(Simulation sim, int good, long amount, int trust, bool coming = false)
        {
            var t = new Terms();
            for (int k = 0; k < 4; k++)
            {
                t.City += MarketRules.Value(sim, good, amount, coming ? TitleRules.ContractPays(sim, OfferPrice(sim, good, k, trust)) : Price(sim, good, k, trust));
                t.Mill += MarketRules.Value(sim, good, amount, coming ? MarketRules.ComingPrice(sim, good, k) : MarketRules.UsualPrice(sim, good, k));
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
            foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types) if (MakesGood(t, good)) return t.IsPlant ? t.Plant.WholesaleShare : t.MillTrade.WholesaleShare;
            return Fixed.One;
        }

        /// <summary>This kind of business makes the good.</summary>
        public static bool MakesGood(BusinessTypeDef t, int good)
        {
            if (t.IsPlant) { foreach (PlantLine l in t.Plant.Lines) if (l.Output == good) return true; }
            else if (t.IsMillTrade) foreach (MillLine l in t.MillTrade.Lines) foreach (BusinessOutput o in l.Outputs) if (o.Good == good) return true;
            return false;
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
            c.Paid += city;
            c.Sent = q;
            c.SentDay = now / Day;
            State(sim).Book(Def(sim).For(good).Id).Paid += city;
            TitleRules.Paid(sim, city);
            return market;
        }

        // ---- the house ----

        internal static void Work(Simulation sim, Business b, BusinessTypeDef t, int hour)
        {
            if (hour == WarnHour) Warn(sim);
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

        // ---- the season's end (§3.5, §3.6) ----

        private static int GoodOf(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }

        /// <summary>The seasons past that are kept.</summary>
        private const int KeepSeasons = 8;

        /// <summary>What a city pays elsewhere for goods it must find in a hurry: the market of a season of the year, and a fifth more.</summary>
        public static Fixed Elsewhere(Simulation sim, int good, int season) { return MarketRules.RegionalPrice(sim, good, season) * (Fixed.One + Def(sim).Hurry); }

        /// <summary>What missing goods cost (§3.5): the city buys them elsewhere and you pay what that is over the contract's price; nothing when it is not dearer.</summary>
        public static long Missed(Simulation sim, SeasonContract c, long missing, int season)
        {
            int good = GoodOf(sim, c.Good);
            Fixed over = Elsewhere(sim, good, season) - c.Prices[season];
            return missing <= 0 || over <= Fixed.Zero ? 0 : MarketRules.Value(sim, good, missing, over);
        }

        /// <summary>Delivered in full: 99% counts.</summary>
        public static bool Full(long delivered, long amount) { return delivered >= amount - amount / 100; }

        /// <summary>
        /// The season has ended: each contract that ran in it is settled (what is missing is bought elsewhere at your cost), each city's trust moves once, a contract's new season
        /// begins, one that has run its year is over, and what was made becomes last season's.
        /// </summary>
        internal static void AtClose(Simulation sim, long closing)
        {
            TradeState s = State(sim);
            TradeDefs d = Def(sim);
            if (s == null || d == null) return;
            Business house = Of(sim);
            long now = sim.State.Clock.SimTime;
            int season = (int)(closing % ClockDef.SeasonsPerYear);
            long owed = s.Owed;
            s.Owed = 0;
            Pay(sim, house, owed, closing);
            var ended = new List<TradeRecord>();
            foreach (SeasonContract c in s.Contracts)
            {
                if (c.From > closing) continue;
                long missing = c.Amount - c.Delivered, cost = Missed(sim, c, missing, season);
                Pay(sim, house, cost, closing);
                ended.Add(new TradeRecord { Good = c.Good, Period = closing, Amount = c.Amount, Delivered = c.Delivered, Price = c.Prices[season], Elsewhere = missing > 0 ? Elsewhere(sim, GoodOf(sim, c.Good), season) : Fixed.Zero, Cost = cost });
            }
            foreach (CityDef city in d.Cities)
            {
                List<TradeRecord> its = ended.FindAll(x => d.For(GoodOf(sim, x.Good)) == city);
                if (its.Count == 0) continue;
                CityBook book = s.Book(city.Id);
                int before = book.Trust, down = 0;
                foreach (TradeRecord x in its)
                    if (!Full(x.Delivered, x.Amount)) down = System.Math.Max(down, (int)System.Math.Max(1L, Fixed.FromInt(d.TrustDown).MulRatio(x.Amount - x.Delivered, x.Amount).FloorToLong()));
                s.SetTrust(city.Id, down > 0 ? before - down : before + d.TrustUp);
                if (!s.Records.Exists(x => x.Ended && x.Period == closing && d.For(GoodOf(sim, x.Good)) == city)) // one ended early counted this season already
                {
                    book.Seasons++;
                    if (down == 0) book.Full++;
                }
                foreach (TradeRecord x in its) { x.TrustBefore = before; x.TrustAfter = book.Trust; }
            }
            s.Records.RemoveAll(x => x.Period <= closing - KeepSeasons);
            foreach (TradeRecord x in ended)
            {
                s.Records.Add(x);
                sim.Emit(new ContractSeason(now, x.Good, x.Period, x.Amount, x.Delivered, x.Cost, x.TrustBefore, x.TrustAfter));
            }
            foreach (SeasonContract c in s.Contracts)
                if (closing >= c.From + d.Seasons - 1) sim.Emit(new ContractEnded(now, c.Good, false, 0));
            s.Contracts.RemoveAll(c => closing >= c.From + d.Seasons - 1);
            foreach (SeasonContract c in s.Contracts) { c.Delivered = c.Paid = c.Sent = 0; c.SentDay = -1; }
            foreach (GoodMade m in s.Made) { m.Last = m.Now; m.Now = 0; }
        }

        /// <summary>The house pays a city, from its cash and then its overdraft; what it can't pay is owed and comes first at the next close.</summary>
        private static void Pay(Simulation sim, Business house, long amount, long period)
        {
            if (amount <= 0) return;
            long paid = 0;
            if (house != null)
            {
                BusinessBooks.Draw(sim, house, amount, period);
                paid = System.Math.Min(amount, house.Ledger.Cash);
                if (paid > 0) house.Ledger.Post(sim.State.Clock.SimTime, period, "ledger.exportMissed", "business:" + house.Id, new Posting(Account.ContractSettlement, paid), new Posting(Account.Cash, -paid));
            }
            State(sim).Owed += amount - paid;
        }

        // ---- offers (§3.3) ----

        /// <summary>
        /// Once every business has closed its season, the cities write: for a good with no contract, or one whose contract has just begun its last season (so the next year follows
        /// on), for a share of what you made last season. At most two a close: first those that follow a contract, then the largest in coins.
        /// </summary>
        internal static void Offer(Simulation sim)
        {
            TradeState s = State(sim);
            TradeDefs d = Def(sim);
            if (s == null || d == null) return;
            s.Offers.Clear(); // last season's stood until now
            if (Of(sim) == null) return;
            var list = new List<(TradeOffer offer, bool follows, long worth, int order)>();
            foreach (int good in Wanted(sim))
            {
                string id = sim.Config.Game.Market.Goods[good].Id;
                long made = MadeOf(sim, good)?.Last ?? 0;
                if (made <= 0 || s.Contracts.Exists(c => c.Good == id && c.From + d.Seasons - 1 > sim.Period)) continue;
                int trust = TrustFor(sim, good);
                long amount = Amount(sim, good, made, trust), worth = amount <= 0 ? 0 : Average(sim, good, amount, trust).City;
                if (worth <= 0 || worth < MarketRules.Indexed(sim, d.MinWorth)) continue;
                var o = new TradeOffer { Good = id, Amount = amount, Trust = trust, Prices = new Fixed[ClockDef.SeasonsPerYear] };
                for (int k = 0; k < o.Prices.Length; k++) o.Prices[k] = OfferPrice(sim, good, k, trust);
                list.Add((o, s.Contracts.Exists(c => c.Good == id), worth, list.Count));
            }
            list.Sort((a, b) => a.follows != b.follows ? (a.follows ? -1 : 1) : a.worth != b.worth ? b.worth.CompareTo(a.worth) : a.order.CompareTo(b.order));
            for (int i = 0; i < list.Count && i < d.Offers; i++) s.Offers.Add(list[i].offer);
            if (s.Offers.Count > 0) sim.Emit(new ContractsOffered(sim.State.Clock.SimTime, s.Offers.ConvertAll(o => o.Good)));
        }

        public static TradeOffer OfferFor(Simulation sim, string good) { return State(sim)?.Offers.Find(o => o.Good == good); }

        /// <summary>What an offer pays in each season of the year if you sign it now: a City of Trade's a little more (spec 053 §3.4).</summary>
        public static Fixed[] Prices(Simulation sim, TradeOffer o) { return System.Array.ConvertAll(o.Prices, p => TitleRules.ContractPays(sim, p)); }

        internal static RejectReason Sign(Simulation sim, string good)
        {
            TradeOffer o = OfferFor(sim, good);
            if (o == null) return RejectReason.UnknownOffer;
            Business house = Of(sim);
            if (house == null) return RejectReason.UnknownBusiness;
            if (house.Listed) return RejectReason.ExportForSale;
            TradeState s = State(sim);
            s.Offers.Remove(o);
            s.Contracts.Add(new SeasonContract { Good = o.Good, Amount = o.Amount, Prices = Prices(sim, o), From = sim.Period + 1 });
            sim.Emit(new ContractSigned(sim.State.Clock.SimTime, o.Good, o.Amount));
            return RejectReason.None;
        }

        internal static RejectReason Refuse(Simulation sim, string good)
        {
            TradeOffer o = OfferFor(sim, good);
            if (o == null) return RejectReason.UnknownOffer;
            State(sim).Offers.Remove(o);
            return RejectReason.None;
        }

        // ---- ending one (§3.7) ----

        /// <summary>The contract for a good that ends when you end it: the one that runs, else one signed and not yet begun.</summary>
        public static SeasonContract ToEnd(Simulation sim, int good) { string id = sim.Config.Game.Market.Goods[good].Id; return Running(sim, good) ?? State(sim)?.Contracts.Find(c => c.Good == id); }

        /// <summary>What ending a contract today costs: this season's part that is still to be sent, bought elsewhere.</summary>
        public static long EndCost(Simulation sim, SeasonContract c) { return c.From > sim.Period ? 0 : Missed(sim, c, c.Amount - c.Delivered, (int)(sim.Period % ClockDef.SeasonsPerYear)); }

        internal static RejectReason End(Simulation sim, string good)
        {
            int g = sim.Config.Game.Market.IndexOf(good);
            SeasonContract c = g < 0 || State(sim) == null ? null : ToEnd(sim, g);
            if (c == null) return RejectReason.NoContract;
            long cost = EndCost(sim, c);
            Pay(sim, Of(sim), cost, sim.Period);
            Over(sim, c, cost);
            return RejectReason.None;
        }

        // The city remembers: its trust, and the season as it stood.
        private static void Over(Simulation sim, SeasonContract c, long cost)
        {
            TradeState s = State(sim);
            int good = GoodOf(sim, c.Good), season = (int)(sim.Period % ClockDef.SeasonsPerYear);
            string city = Def(sim).For(good).Id;
            int before = s.TrustOf(city);
            s.SetTrust(city, before - Def(sim).EndTrust);
            s.Contracts.Remove(c);
            if (c.From <= sim.Period)
            {
                if (!s.Records.Exists(x => x.Ended && x.Period == sim.Period && Def(sim).For(GoodOf(sim, x.Good)).Id == city)) s.Book(city).Seasons++; // a season you had a contract, not sent in full
                s.Records.Add(new TradeRecord { Good = c.Good, Period = sim.Period, Amount = c.Amount, Delivered = c.Delivered, Price = c.Prices[season], Elsewhere = c.Delivered < c.Amount ? Elsewhere(sim, good, season) : Fixed.Zero, Cost = cost, TrustBefore = before, TrustAfter = s.TrustOf(city), Ended = true });
            }
            sim.Emit(new ContractEnded(sim.State.Clock.SimTime, c.Good, true, cost));
        }

        /// <summary>
        /// The house is closed or sold (§3.7): every contract ends as if you had ended it, and what is owed is paid from what its building brought, or on the overdraft whatever its
        /// limit, so that what it still can't pay becomes your loan like the rest of its debts.
        /// </summary>
        internal static void CloseDown(Simulation sim, Business b)
        {
            TradeState s = State(sim);
            if (s == null) return;
            s.Offers.Clear();
            long due = s.Owed;
            s.Owed = 0;
            foreach (SeasonContract c in s.Contracts.ToArray()) { long cost = EndCost(sim, c); due += cost; Over(sim, c, cost); }
            if (due <= 0) return;
            long now = sim.State.Clock.SimTime, draw = due - b.Ledger.Cash;
            string reference = "business:" + b.Id;
            if (draw > 0) b.Ledger.Post(now, sim.Period, "ledger.overdraftDrawn", reference, new Posting(Account.Cash, draw), new Posting(Account.Overdraft, -draw));
            b.Ledger.Post(now, sim.Period, "ledger.exportMissed", reference, new Posting(Account.ContractSettlement, due), new Posting(Account.Cash, -due));
        }

        // ---- falling behind (§3.5) ----

        private const int WarnHour = 19;

        /// <summary>The hour the mills settle and a contract is served.</summary>
        internal const int SettleHour = 18;

        /// <summary>
        /// What a contract would be short of at the season's end at the pace of the last days (§3.5): every evening left sends what the last one did. One evening with nothing (a festival,
        /// a day without power) is made up by a maker at work, up to what it makes in a day; two are a pace. 0 before its first evening, and within the 1% that counts as full.
        /// </summary>
        public static long Behind(Simulation sim, SeasonContract c)
        {
            int left = EveningsLeft(sim, SettleHour);
            if (c.From > sim.Period || left >= sim.Clock.DaysPerSeason) return 0;
            long t = sim.State.Clock.SimTime, last = t / Day - (t % Day / Hour > SettleHour ? 0 : 1);
            return Short(c, left, c.SentDay == last ? c.Sent : MissedOnce(sim, c, last) ? DayOf(sim, c, left) : 0);
        }

        private static long Short(SeasonContract c, int left, long pace)
        {
            long missing = c.Amount - c.Delivered - left * pace;
            return missing <= 0 || Full(c.Amount - missing, c.Amount) ? 0 : missing;
        }

        // Nothing left on this day, and something did the evening before, or it was the season's first.
        private static bool MissedOnce(Simulation sim, SeasonContract c, long day) { return c.SentDay == day - 1 || (c.SentDay < 0 && day % sim.Clock.DaysPerSeason == 0); }

        // What the makers of its good make in a day, last season's or this one's if they have grown; nothing when none of them is at work.
        private static long DayOf(Simulation sim, SeasonContract c, int left)
        {
            int good = GoodOf(sim, c.Good);
            if (!BusinessRules.Staffed(sim, Of(sim)) || !sim.State.Businesses.Businesses.Exists(b => b.Status == BusinessStatus.Open && MakesGood(BusinessRules.TypeOf(sim, b), good) && BusinessRules.Staffed(sim, b))) return 0;
            GoodMade m = MadeOf(sim, good);
            return m == null ? 0 : System.Math.Max(m.Last / sim.Clock.DaysPerSeason, m.Now / System.Math.Max(1, sim.Clock.DaysPerSeason - left));
        }

        /// <summary>The bell's days: a contract that falls behind is told once this few evenings are left.</summary>
        public static bool WarnTime(Simulation sim) { return EveningsLeft(sim, SettleHour) <= Def(sim).WarnDays; }

        // Two days before the close, once the evening's goods have left: each contract that will fall short, with what that would cost. One let off for a single evening is told on the next.
        private static void Warn(Simulation sim)
        {
            TradeState s = State(sim);
            int left = EveningsLeft(sim, SettleHour), days = Def(sim).WarnDays;
            if (s == null || left < 1 || left > days) return;
            long day = sim.State.Clock.SimTime / Day;
            foreach (SeasonContract c in s.Contracts)
            {
                if (left < days && !(c.SentDay < day && MissedOnce(sim, c, day - 1) && Short(c, left + 1, DayOf(sim, c, left + 1)) == 0)) continue;
                long missing = Behind(sim, c);
                if (missing > 0) sim.Emit(new ContractBehind(sim.State.Clock.SimTime, c.Good, missing, Missed(sim, c, missing, (int)(sim.Period % ClockDef.SeasonsPerYear))));
            }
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
