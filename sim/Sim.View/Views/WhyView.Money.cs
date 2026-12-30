using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.View.Views
{
    /// <summary>The money, market and credit sources (specs 004, 005).</summary>
    public static partial class WhyView
    {
        /// <summary>Today's cash movements by kind, in the order they first happened (spec 008 §3.3).</summary>
        private static WhyVm Cash(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.cash.title", Money(ctx, sim.State.Ledger.Cash));
            long dayStart = ctx.Now - ctx.Now % ClockDef.SecondsPerDay;
            var keys = new List<string>();
            var sums = new List<long>();
            foreach (JournalEntry e in sim.State.Ledger.Entries)
            {
                if (e.SimTime < dayStart) continue;
                long cash = 0;
                foreach (Posting p in e.Postings) if (p.Account == Account.Cash) cash += p.Amount;
                if (cash == 0) continue;
                int i = keys.IndexOf(e.DescriptionKey);
                if (i < 0) { keys.Add(e.DescriptionKey); sums.Add(cash); }
                else sums[i] += cash;
            }
            for (int i = 0; i < keys.Count; i++) vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(keys[i]), SignedMoney(ctx, sums[i])));
            if (keys.Count == 0) Text(vm, ctx, "why.cash.quiet");
            vm.Footnote = ctx.Strings.Get("why.cash.lesson");
            return vm;
        }

        private static string SignedMoney(ViewContext ctx, long money) { return (money > 0 ? "+" : "") + ctx.Fmt.Coins(money); }

        private static WhyVm StoreFill(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            long used = Store.UsedGrams(sim), capacity = Store.CapacityGrams(sim);
            WhyVm vm = New(ctx, "why.store.title", ctx.Strings.Get("store.fill", "used", ctx.Fmt.Kg(used), "capacity", ctx.Fmt.Kg(capacity)));
            if (Sim.Core.Farm.HomeRules.On(sim)) // the home holds it (spec 034 §3.3)
                Row(vm, ctx, "why.store.home", ctx.Fmt.Kg(Sim.Core.Farm.HomeRules.Step(sim).StoreCapacityKg * 1000), "home", ctx.Strings.Get("home.short." + Sim.Core.Farm.HomeRules.StepIndex(sim)));
            MarketState m = sim.State.Market;
            long[] dry = GodownRules.Dry(sim); // what is in town isn't in the hut (ADR 0087)
            for (int g = 0; g < sim.Config.Game.Market.Goods.Count; g++)
            {
                GoodDef good = sim.Config.Game.Market.Goods[g];
                long here = m.Stock[g] - (dry == null ? 0 : dry[g]);
                if (here == 0 || good.Place != GoodPlace.Store) continue;
                vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(good.NameKey), ctx.Fmt.Kg(Store.WeightGrams(good, here))));
            }
            Text(vm, ctx, "why.store.room");
            if (GodownRules.CapacityGrams(sim) > 0) Text(vm, ctx, "why.store.godown", "kg", ctx.Fmt.Kg(GodownRules.UsedGrams(sim)));
            vm.Footnote = ctx.Strings.Get("why.store.lesson");
            return vm;
        }

        /// <summary>A good's row in the Store: its trader price. id = the good's index.</summary>
        private static WhyVm Price(ViewContext ctx, long id) { return TraderPrice(ctx, id); }

        private static WhyVm Regional(ViewContext ctx, WhyVm vm, int g)
        {
            Simulation sim = ctx.Sim;
            GoodDef good = sim.Config.Game.Market.Goods[g];
            Season s = SeasonNow(ctx);
            Row(vm, ctx, "why.price.base", Price(ctx, good.BasePrice));
            if (!good.PriceControlled) Row(vm, ctx, "why.price.index", Effect(ctx, sim.State.Market.PriceIndex));
            else Text(vm, ctx, "why.price.controlled");
            Row(vm, ctx, "why.price.season", Effect(ctx, sim.Config.Game.Market.Region.SeasonalFactor(g, (int)s)), "season", SeasonName(ctx, s));
            if (sim.Config.Game.Market.Truck != null && good.Kind == GoodKind.Produce && !good.PriceControlled)
                Row(vm, ctx, "why.price.today", Effect(ctx, sim.State.Market.DailyFactorOf(g))); // spec 011 §3.1b
            Row(vm, ctx, "why.price.regional", Price(ctx, MarketRules.RegionalPrice(sim, g)));
            return vm;
        }

        private static WhyVm TraderPrice(ViewContext ctx, long id)
        {
            int g = (int)id;
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.traderPrice.title", Price(ctx, MarketRules.Floor(sim, g)), "good", ctx.Strings.Get(sim.Config.Game.Market.Goods[g].NameKey));
            Regional(ctx, vm, g);
            Row(vm, ctx, "why.price.transport", "−" + Price(ctx, MarketRules.TransportCost(sim, g)));
            Fixed title = MarketRules.Floor(sim, g) - (MarketRules.RegionalPrice(sim, g) - MarketRules.TransportCost(sim, g));
            if (title > Fixed.Zero) vm.Rows.Add(new WhyRowVm(TitleSheet.HeldName(ctx), "+" + Price(ctx, title))); // spec 053 §3.4: a City of Farms
            RoadNote(ctx, vm); // spec 023 §3.3: every trader price names the road
            vm.Footnote = ctx.Strings.Get("why.traderPrice.lesson");
            return vm;
        }

        private static WhyVm MarketPrice(ViewContext ctx, long id)
        {
            int g = (int)id;
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.marketPrice.title", Price(ctx, sim.State.Market.MarketPrice(g)), "good", ctx.Strings.Get(sim.Config.Game.Market.Goods[g].NameKey));
            Regional(ctx, vm, g);
            Row(vm, ctx, "why.marketPrice.floor", Price(ctx, MarketRules.Floor(sim, g)));
            Row(vm, ctx, "why.marketPrice.ceiling", Price(ctx, MarketRules.Ceiling(sim, g)));
            RoadNote(ctx, vm);
            long town = Sim.Core.People.HouseholdRules.TownDemandPerDay(sim, g);
            if (town > 0) Row(vm, ctx, "why.marketPrice.town", ctx.Fmt.Kg(town)); // spec 014 §3.7: your people buy here too
            Text(vm, ctx, sim.State.Market.OnOffer(g) > 0 ? "why.marketPrice.offered" : "why.marketPrice.demand");
            vm.Footnote = ctx.Strings.Get("why.marketPrice.lesson");
            return vm;
        }

        private static WhyVm TraderRoom(ViewContext ctx, long id)
        {
            int g = (int)id;
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.traderRoom.title", ctx.Fmt.Kg(MarketRules.TraderCapacityLeft(sim, g)));
            Row(vm, ctx, "why.traderRoom.day", ctx.Fmt.Kg(sim.Config.Game.Market.Region.TraderBuyPerDay(g)));
            Row(vm, ctx, "why.traderRoom.bought", ctx.Fmt.Kg(sim.State.Market.TraderBought(g)));
            TruckDef truck = sim.Config.Game.Market.Truck;
            if (truck != null)
                Row(vm, ctx, sim.State.Market.TruckHere ? "why.traderRoom.load" : "why.traderRoom.away",
                    ctx.Fmt.Kg(sim.State.Market.TruckHere ? truck.LoadGrams - sim.State.Market.TruckLoadToday : 0));
            vm.Footnote = ctx.Strings.Get("why.traderRoom.lesson");
            return vm;
        }

        private static WhyVm Spoilage(ViewContext ctx, long id)
        {
            int g = (int)id;
            Simulation sim = ctx.Sim;
            GoodDef good = sim.Config.Game.Market.Goods[g];
            long free = sim.State.Market.InStore(g) - sim.State.Market.OnOffer(g);
            WhyVm vm = New(ctx, "why.spoilage.title", ctx.Fmt.Kg(Store.WeightGrams(good, (Fixed.FromInt(free) * good.SpoilagePerDay).RoundToLong())));
            Row(vm, ctx, "why.spoils.rate", Pct(ctx, good.SpoilagePerDay));
            Text(vm, ctx, "why.spoilage.offer");
            vm.Footnote = ctx.Strings.Get("why.spoilage.lesson");
            return vm;
        }

        /// <summary>An input's stock in the Store. id = the good's index.</summary>
        private static WhyVm Input(ViewContext ctx, long id)
        {
            int g = (int)id;
            Simulation sim = ctx.Sim;
            GoodDef good = sim.Config.Game.Market.Goods[g];
            WhyVm vm = New(ctx, "why.input.title", ctx.Fmt.Kg(sim.State.Market.InStore(g)), "good", ctx.Strings.Get(good.NameKey));
            Row(vm, ctx, "why.input.booked", Money(ctx, sim.State.Market.StockCostOf(g)));
            Text(vm, ctx, "why.input.use");
            vm.Footnote = ctx.Strings.Get("why.input.lesson");
            return vm;
        }

        private static WhyVm InputPrice(ViewContext ctx, long id)
        {
            int g = (int)id;
            Simulation sim = ctx.Sim;
            WhyVm vm = New(ctx, "why.inputPrice.title", Price(ctx, MarketRules.InputPrice(sim, g)), "good", ctx.Strings.Get(sim.Config.Game.Market.Goods[g].NameKey));
            Regional(ctx, vm, g);
            vm.Footnote = ctx.Strings.Get("why.inputPrice.lesson");
            return vm;
        }

        /// <summary>The mandi sheet's sum (id = the row: 0 the mandi price, 1 commission, 2 trolley hire, 3 your time, 4 the trader).</summary>
        private static WhyVm Mandi(ViewContext ctx, long id)
        {
            MandiDef d = ctx.Sim.Config.Game.Market.Mandi;
            WhyVm vm = New(ctx, "why.mandi.title", null);
            Text(vm, ctx, "why.mandi." + id, "hours", ctx.Fmt.Integer(d.TripHours), "pct", Pct(ctx, d.CommissionRate), "kg", ctx.Fmt.Kg(d.CartCapacityGrams));
            Sim.Core.Market.MandiTrip trip = ctx.Sim.State.Market.Trip;
            if (id == 5 && trip != null) // the cart that is away: its loads
                foreach (var load in trip.Carrying)
                {
                    GoodDef good = ctx.Sim.Config.Game.Market.Goods[load.Key];
                    vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(good.NameKey), ctx.Fmt.Kg(Store.WeightGrams(good, load.Value))));
                }
            vm.Footnote = ctx.Strings.Get("why.mandi.lesson");
            return vm;
        }

        private static WhyVm NetWorth(ViewContext ctx, long id)
        {
            NetWorthSnapshot n = Reporting.NetWorth(ctx.Sim);
            WhyVm vm = New(ctx, "why.netWorth.title", Money(ctx, n.Total));
            Row(vm, ctx, "why.netWorth.cash", Money(ctx, n.Cash));
            if (n.Prepaid != 0) Row(vm, ctx, "why.netWorth.prepaid", Money(ctx, n.Prepaid));
            if (n.OwedByBuyers != 0) Row(vm, ctx, "why.netWorth.owed", Money(ctx, n.OwedByBuyers));
            Row(vm, ctx, "why.netWorth.land", Money(ctx, n.LandAtMarket));
            Row(vm, ctx, "why.netWorth.buildings", Money(ctx, n.BuildingsAtBook));
            if (n.TreesAtBook != 0) Row(vm, ctx, "why.netWorth.trees", Money(ctx, n.TreesAtBook));
            if (n.LivestockAtBook != 0) Row(vm, ctx, "why.netWorth.livestock", Money(ctx, n.LivestockAtBook));
            if (n.Businesses != 0) Row(vm, ctx, "why.netWorth.businesses", Money(ctx, n.Businesses));
            Row(vm, ctx, "why.netWorth.goods", Money(ctx, n.StoredGoods));
            if (n.LoanPrincipal + n.InterestPayable != 0) Row(vm, ctx, "why.netWorth.loans", "−" + Money(ctx, n.LoanPrincipal + n.InterestPayable));
            if (n.TaxOwed != 0) Row(vm, ctx, "why.netWorth.taxOwed", "−" + Money(ctx, n.TaxOwed));
            Row(vm, ctx, "why.netWorth.book", Money(ctx, n.BookEquity));
            vm.Footnote = ctx.Strings.Get("why.netWorth.lesson");
            return vm;
        }

        /// <summary>What a lender will lend (spec 005 §3.6). id = the lender's index.</summary>
        private static WhyVm CreditLimitWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            LenderDef l = sim.Config.Game.Credit.Lenders[(int)id];
            CreditLimit c = CreditRules.Limit(sim, (int)id);
            WhyVm vm = New(ctx, "why.credit.title", Money(ctx, c.Limit), "lender", ctx.Strings.Get(l.NameKey));
            if (l.BaseLimit > 0) Row(vm, ctx, "why.credit.base", Money(ctx, l.BaseLimit));
            if (l.Secured)
            {
                Row(vm, ctx, "why.credit.land", Money(ctx, Sim.Core.Finance.Money.MulRate(c.Collateral, l.CollateralLtv)), "pct", Pct(ctx, l.CollateralLtv));
                Text(vm, ctx, "why.credit.inherited");
            }
            if (l.IncomeMultiple > Fixed.Zero)
                Row(vm, ctx, "why.credit.income", Money(ctx, Sim.Core.Finance.Money.MulRate(System.Math.Max(0, c.AverageFarmProfit), l.IncomeMultiple)));
            if (c.EraCap > 0 && c.RawLimit > c.EraCap) Row(vm, ctx, "why.credit.cap", Money(ctx, c.EraCap));
            Row(vm, ctx, "why.credit.score", Effect(ctx, c.ScoreFactor), "score", ctx.Fmt.Integer(sim.State.Credit.Score));
            if (c.ScoreTooLow) Text(vm, ctx, "why.credit.tooLow");
            if (c.Owed > 0) Row(vm, ctx, "why.credit.owed", "−" + Money(ctx, c.Owed));
            Row(vm, ctx, "why.credit.rate", Pct(ctx, CreditRules.Rate(l, sim.State.Credit.Score)));
            vm.Footnote = ctx.Strings.Get("why.credit.lesson");
            return vm;
        }

        /// <summary>A loan's row. id = the loan's id.</summary>
        private static WhyVm LoanWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Loan loan = sim.State.Credit.Loans.Find(x => x.Id == id);
            LenderDef l = sim.Config.Game.Credit.Lenders[loan.Lender];
            WhyVm vm = New(ctx, "why.loan.title", Money(ctx, CreditRules.OwedNow(sim, loan)), "lender", ctx.Strings.Get(l.NameKey));
            Row(vm, ctx, "why.loan.borrowed", Money(ctx, loan.OriginalPrincipal));
            Row(vm, ctx, "why.loan.principal", Money(ctx, loan.Principal));
            Row(vm, ctx, "why.loan.rate", Pct(ctx, loan.Rate));
            Row(vm, ctx, "why.loan.left", ctx.Fmt.Integer(loan.Remaining));
            Text(vm, ctx, loan.Schedule == LoanSchedule.Bullet ? "why.loan.bullet" : "why.loan.instalments");
            if (loan.HasArrears) Row(vm, ctx, "why.loan.arrears", Money(ctx, loan.ArrearsPrincipal + loan.ArrearsInterest));
            vm.Footnote = ctx.Strings.Get("why.loan.lesson");
            return vm;
        }

        /// <summary>A borrow term row: id = lender × 1,000 + term in seasons. The amount is the sheet's.</summary>
        private static WhyVm BorrowWhy(ViewContext ctx, long id)
        {
            LenderDef l = ctx.Sim.Config.Game.Credit.Lenders[(int)(id / 1000)];
            WhyVm vm = New(ctx, "why.borrow.title", ctx.Strings.Plural("why.borrow.seasons", (int)(id % 1000)));
            Row(vm, ctx, "why.credit.rate", Pct(ctx, CreditRules.Rate(l, ctx.Sim.State.Credit.Score)));
            Text(vm, ctx, l.Schedule == LoanSchedule.Bullet ? "why.loan.bullet" : "why.loan.instalments");
            vm.Footnote = ctx.Strings.Get("why.borrow.lesson");
            return vm;
        }

        /// <summary>
        /// A *Your season* line (spec 019 §3.9): id = <see cref="MoneySheet.WhyId"/>. A line lists what its *Why?* holds; the totals show
        /// how they're made, and the cash line reconciles: cash at the start + profit + every *why your cash moved* line = cash now.
        /// </summary>
        private static WhyVm SeasonWhy(ViewContext ctx, long id)
        {
            bool last = id >= 1_000_000;
            int block = (int)(id % 1_000_000 / 10_000), line = (int)(id % 10_000);
            SeasonVm season = SeasonBook.Build(ctx, last);
            var s = ctx.Strings;
            if (block == MoneySheet.Totals)
            {
                if (line == MoneySheet.ProfitLine)
                {
                    WhyVm p = New(ctx, last ? "season.profitLast" : "season.profit", MoneySheet.Signed(ctx, season.Profit));
                    Row(p, ctx, "season.earned", Money(ctx, season.EarnedTotal));
                    Row(p, ctx, "season.spent", "−" + Money(ctx, season.SpentTotal));
                    Row(p, ctx, "season.farmProfit", MoneySheet.Signed(ctx, season.FarmProfit));
                    Text(p, ctx, "season.profit.why");
                    p.Footnote = s.Get("season.profit.lesson");
                    return p;
                }
                if (line == MoneySheet.CashLine)
                {
                    WhyVm c = New(ctx, "season.cashLine", Money(ctx, season.CashEnd));
                    Row(c, ctx, "season.cashStart", Money(ctx, season.CashStart));
                    Row(c, ctx, last ? "season.profitLast" : "season.profit", MoneySheet.Signed(ctx, season.Profit));
                    foreach (SeasonLineVm m in season.Moved) c.Rows.Add(new WhyRowVm(m.Label, MoneySheet.Signed(ctx, m.Amount)));
                    Row(c, ctx, last ? "season.cashEndLast" : "season.cashNow", Money(ctx, season.CashEnd));
                    c.Footnote = s.Get("season.cash.lesson");
                    return c;
                }
                WhyVm d = New(ctx, "season.dueTotal", Money(ctx, season.DueTotal));
                foreach (SeasonLineVm l in season.Due) d.Rows.Add(new WhyRowVm(l.Label, Money(ctx, l.Amount)));
                Row(d, ctx, "money.cash", Money(ctx, ctx.Sim.State.Ledger.Cash));
                long owed = ctx.Sim.State.Ledger.Balance(Account.OwedByBuyers);
                if (owed > 0) Row(d, ctx, "season.due.owed", Money(ctx, owed)); // coming at 6:00, maybe before the close, maybe after: not counted
                Text(d, ctx, "season.due.why");
                d.Footnote = s.Get("season.due.lesson");
                return d;
            }
            List<SeasonLineVm> lines = block == MoneySheet.EarnedBlock ? season.Earned : block == MoneySheet.SpentBlock ? season.Spent : block == MoneySheet.MovedBlock ? season.Moved : block == MoneySheet.OwnBlock ? season.Own : season.Due;
            if (line >= lines.Count) return new WhyVm { Title = s.Get("money.title"), Value = "" }; // the season moved on under an open sheet
            SeasonLineVm x = lines[line];
            WhyVm vm = new WhyVm { Title = x.Label, Value = block == MoneySheet.MovedBlock ? MoneySheet.Signed(ctx, x.Amount) : Money(ctx, x.Amount) };
            vm.Rows.AddRange(x.Why);
            if (!string.IsNullOrEmpty(x.WhyText)) vm.Rows.Add(new WhyRowVm(x.WhyText, null));
            return vm;
        }

        /// <summary>A season-report line (spec 008 §3.8): its plain text, then the accounts behind it. id = the report's period.</summary>
        private static WhyVm ReportLineWhy(ViewContext ctx, string line, long period)
        {
            if (line == "acct" || line == "cashrow" || line == "bs" || line == "people" || line == "year" || line == "hub") return StatementWhy(ctx, line, period);
            SeasonReport r = ctx.Sim.State.Finance.Reports.Find(x => x.Period == period) ?? ctx.Sim.State.Finance.Reports[ctx.Sim.State.Finance.Reports.Count - 1];
            WhyVm vm = new WhyVm { Title = ctx.Strings.Get("report." + line) };
            if (line == "netWorth")
            {
                NetWorthSnapshot n = r.NetWorth;
                vm.Value = Money(ctx, n.Total);
                Row(vm, ctx, "why.netWorth.cash", Money(ctx, n.Cash));
                if (n.Prepaid != 0) Row(vm, ctx, "why.netWorth.prepaid", Money(ctx, n.Prepaid));
                Row(vm, ctx, "why.netWorth.land", Money(ctx, n.LandAtMarket));
                Row(vm, ctx, "why.netWorth.buildings", Money(ctx, n.BuildingsAtBook));
                if (n.TreesAtBook != 0) Row(vm, ctx, "why.netWorth.trees", Money(ctx, n.TreesAtBook));
            if (n.LivestockAtBook != 0) Row(vm, ctx, "why.netWorth.livestock", Money(ctx, n.LivestockAtBook));
                Row(vm, ctx, "why.netWorth.goods", Money(ctx, n.StoredGoods));
                if (n.LoanPrincipal + n.InterestPayable != 0) Row(vm, ctx, "why.netWorth.loans", "−" + Money(ctx, n.LoanPrincipal + n.InterestPayable));
                if (n.TaxOwed != 0) Row(vm, ctx, "why.netWorth.taxOwed", "−" + Money(ctx, n.TaxOwed));
                if (n.Deposit != 0) Row(vm, ctx, "why.netWorth.deposit", Money(ctx, n.Deposit));
                if (n.TownBonds != 0) Row(vm, ctx, "why.netWorth.townBonds", Money(ctx, n.TownBonds));
                if (n.Shares != 0) Row(vm, ctx, "why.netWorth.shares", Money(ctx, n.Shares));
                BiggestChange(vm, ctx, r, "worth");
                vm.Footnote = ctx.Strings.Get("why.netWorth.lesson");
                return vm;
            }
            if (line == "cashFlow")
            {
                vm.Value = Money(ctx, r.CashFlow.Closing);
                Row(vm, ctx, "why.cashFlow.start", Money(ctx, r.CashFlow.Opening));
                Row(vm, ctx, "why.cashFlow.in", "+" + Money(ctx, r.CashFlow.Inflows));
                Row(vm, ctx, "why.cashFlow.out", "−" + Money(ctx, r.CashFlow.Outflows));
                if (r.CashFlow.PaidUpfront > 0) Text(vm, ctx, "report.cashFlow.why", "upfront", Money(ctx, r.CashFlow.PaidUpfront));
                return vm;
            }
            ReportLine l = r.Line(line);
            vm.Value = Money(ctx, l.Amount);
            foreach (KeyValuePair<Account, long> kv in r.ByAccount)
            {
                bool mine = false;
                foreach (Account a in l.Accounts) if (a == kv.Key) mine = true;
                if (mine && kv.Value != 0) vm.Rows.Add(new WhyRowVm(ctx.Strings.Get("account." + kv.Key), Money(ctx, kv.Value)));
            }
            if (vm.Rows.Count == 0) Text(vm, ctx, "why.report.none");
            if (line == "farmIncome" && r.HomeUse > 0)
                Text(vm, ctx, "report.homeUse.why", "homeUse", Money(ctx, r.HomeUse), "garden", Money(ctx, r.GardenHomeUse));
            if (line == "netResult" || line == "farmProfit") BiggestChange(vm, ctx, r, line);
            vm.Footnote = ctx.Strings.Get("why.report." + line);
            return vm;
        }
    
        /// <summary>Your godown in the mandi town (spec 013 §3.4, ADR 0087): its room, the slower spoilage, its books.</summary>
        private static WhyVm Godown(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            GodownDef d = GodownRules.Def(sim);
            Sim.Core.Land.Building b = GodownRules.Owned(sim);
            long price = MarketRules.Indexed(sim, sim.Config.Game.Buildings[d.Building].Value);
            WhyVm vm = New(ctx, "why.godown.title", ctx.Fmt.Kg(d.CapacityKg * 1000));
            Row(vm, ctx, "why.godown.room", ctx.Fmt.Kg(d.CapacityKg * 1000));
            Row(vm, ctx, "why.godown.spoils", ctx.Fmt.Percent(d.SpoilageFactor));
            if (b == null) Row(vm, ctx, "why.godown.price", ctx.Fmt.Coins(price), "life", ctx.Fmt.Integer(sim.Config.Game.Buildings[d.Building].UsefulLifeSeasons));
            else Row(vm, ctx, "why.godown.book", ctx.Fmt.Coins(b.BookValue), "life", ctx.Fmt.Integer(sim.Config.Game.Buildings[d.Building].UsefulLifeSeasons));
            Text(vm, ctx, "why.godown.goods");
            Text(vm, ctx, "why.godown.waits");
            vm.Footnote = ctx.Strings.Get("why.godown.lesson");
            return vm;
        }

        /// <summary>Letting your godown (ADR 0087): the rent, the chance, why it isn't let.</summary>
        private static WhyVm GodownLet(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            GodownDef d = GodownRules.Def(sim);
            GodownState st = sim.State.Godown;
            WhyVm vm = New(ctx, "why.godownLet.title", ctx.Fmt.Coins(GodownRules.LetRent(sim)));
            Row(vm, ctx, "why.godownLet.rent", ctx.Fmt.Coins(GodownRules.LetRent(sim)));
            Row(vm, ctx, "why.godownLet.chance", ctx.Fmt.Percent(d.TenantChance));
            Text(vm, ctx, "why.godownLet.goods");
            if (st.LastOutcome == LetOutcome.NoTenant) Text(vm, ctx, "godown.noTenant");
            if (st.LastOutcome == LetOutcome.YourGoods) Text(vm, ctx, "godown.yourGoods");
            vm.Footnote = ctx.Strings.Get("why.godownLet.lesson");
            return vm;
        }

        /// <summary>Space rented in the warehouse (ADR 0087): the rent a tonne, what it holds, against buying.</summary>
        private static WhyVm Warehouse(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            GodownDef d = GodownRules.Def(sim);
            GodownState st = sim.State.Godown;
            long price = MarketRules.Indexed(sim, sim.Config.Game.Buildings[d.Building].Value);
            long tenTonnes = GodownRules.SeasonRent(sim, (int)(d.CapacityKg / 1000));
            WhyVm vm = New(ctx, "why.warehouse.title", ctx.Strings.Get("why.warehouse.value", "t", ctx.Fmt.Integer(st.RentedTonnes)));
            Row(vm, ctx, "why.warehouse.rent", ctx.Fmt.Coins(GodownRules.SeasonRent(sim, 1)));
            Row(vm, ctx, "why.warehouse.stored", ctx.Fmt.Kg(GodownRules.InRentedGrams(sim)));
            Text(vm, ctx, "why.warehouse.how");
            Row(vm, ctx, "why.warehouse.vsBuy", ctx.Fmt.Integer(tenTonnes == 0 ? 0 : (price + tenTonnes - 1) / tenTonnes), "rent", ctx.Fmt.Coins(tenTonnes), "price", ctx.Fmt.Coins(price));
            vm.Footnote = ctx.Strings.Get("why.warehouse.lesson");
            return vm;
        }

        /// <summary>A good kept in town (ADR 0087): its spoilage there against the hut store. id = the good's index.</summary>
        private static WhyVm GodownGood(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            GoodDef good = sim.Config.Game.Market.Goods[(int)id];
            GodownDef d = GodownRules.Def(sim);
            long kept = GodownRules.Dry(sim)[(int)id];
            WhyVm vm = New(ctx, "why.godownGood.title", ctx.Fmt.Kg(Store.WeightGrams(good, kept)), "good", ctx.Strings.Get(good.NameKey));
            Row(vm, ctx, "why.godownGood.hut", ctx.Fmt.Kg(good.SpoilagePerDay.MulRatio(1_000_000, 1).RoundToLong()));
            Row(vm, ctx, "why.godownGood.town", ctx.Fmt.Kg((good.SpoilagePerDay * d.SpoilageFactor).MulRatio(1_000_000, 1).RoundToLong()));
            Text(vm, ctx, "why.godownGood.order");
            return vm;
        }
}
}
