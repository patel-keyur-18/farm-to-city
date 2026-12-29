using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;

namespace Sim.View.Views
{
    /// <summary>
    /// A business's books (spec 016 §3.2, §7): the Books tab (this season's P&amp;L, cash in and out, what it owns and owes, past seasons,
    /// plan vs actual), a past season's report, and putting cash in or taking it out. Every number has a *Why?*.
    /// </summary>
    public static class BusinessBooksSheet
    {
        // The lines of a statement, for the *Why?* id.
        public const int Fees = 0, Sales = 1, Goods = 2, Margin = 3, Wages = 4, Power = 5, Repairs = 6, Depreciation = 7, Interest = 8, Profit = 9,
            CashStart = 10, CashIn = 11, CashOut = 12, CashEnd = 13, Cash = 14, Stock = 15, Fixed = 16, Debts = 17, Capital = 18, Kept = 19, Worth = 20,
            Rent = 21, // a shop's pitch (spec 017 §3.4)
            Tax = 22, Before = 23, Owed = 24, // spec 022 §3.2: the business tax, profit before it, tax owed to the town
            Receivable = 25, Payable = 26, // spec 028 §3.1: what customers owe it, what it owes suppliers on terms
            BridgeProfit = 27, BridgeWear = 28, BridgeCustomers = 29, BridgeSuppliers = 30, BridgeStock = 31, BridgeTax = 32, BridgeRunning = 33, BridgeOther = 34, // why cash moved, from profit
            Marketing = 35, BadDebt = 36, // spec 028 §3.10: a shop's marketing and what khata never paid
            Compliance = 37, // spec 042 §3.4: the pollution limits' filters and monitor
            MilkSales = 38, Feed = 39, Vet = 40, Animals = 41, // spec 043 §3.5: a dairy farm's milk, feed, vet and herd
            Selling = 42, // spec 039 §3.4: what moving its goods cost, or a truck's and a bus's diesel and wear
            Other = 43, // whatever else is in the profit (a loss on something sold): the rows always add up to it (Sprint 51)
            PlanOther = 44, // plan vs actual: rent, haulage, tax and the like, which the plan keeps in its total only
            Missed = 47, // spec 052 §3.5: goods promised to another city and bought elsewhere at your cost
            Light = 46, // spec 049 §3.10: electricity after 20:00, to the town
            Outside = 45; // an investor's or a partner's money in it (spec 028 §3.5): owed, but no loan

        internal static readonly string[] Names =
        {
            "fees", "sales", "goods", "margin", "wages", "power", "repairs", "depreciation", "interest", "profit",
            "cashStart", "cashIn", "cashOut", "cashEnd", "cash", "stock", "fixed", "debts", "capital", "kept", "worth", "rent", "tax", "before", "owed",
            "receivable", "payable", "bridgeProfit", "bridgeWear", "bridgeCustomers", "bridgeSuppliers", "bridgeStock", "bridgeTax", "bridgeRunning", "bridgeOther", "marketing", "badDebt", "compliance",
            "milk", "feed", "vet", "animals", "selling", "other", "planOther", "outside", "light", "missed",
        };

        private static readonly int[] PlanLines = { Fees, Sales, Goods, Wages, Power, Repairs, Depreciation, Interest, PlanOther, Profit };

        /// <summary>A line's *Why?* id: the business, how many seasons back (0 = this season so far), the line.</summary>
        public static long WhyId(Business b, int back, int line) { return b.Id * 100_000 + back * 100 + line; }

        internal static Business BusinessOf(ViewContext ctx, long id, out int back, out int line)
        {
            back = (int)(id / 100 % 1000);
            line = (int)(id % 100);
            return ctx.Sim.State.Businesses?.Find(id / 100_000);
        }

        /// <summary>This season so far (0), or the closed season <paramref name="back"/> seasons ago.</summary>
        internal static BusinessReport ReportOf(ViewContext ctx, Business b, int back)
        {
            return back == 0 || back > b.Reports.Count ? BusinessBooks.Report(b, ctx.Sim.Period) : b.Reports[b.Reports.Count - back];
        }

        /// <summary>A line's amount on a report: income and costs as positive amounts, profit signed.</summary>
        public static long Amount(BusinessReport r, int line)
        {
            switch (line)
            {
                case Fees: return -r.Balance(Account.ServiceIncome);
                case Sales: return -r.Balance(Account.Sales);
                case Goods: return r.Balance(Account.CostOfGoodsSold);
                case Margin: return Amount(r, Fees) + Amount(r, Sales) + Amount(r, MilkSales) - Amount(r, Goods) - Amount(r, Feed) - Amount(r, Vet);
                case MilkSales: return -r.Balance(Account.MilkSales);
                case Feed: return r.Balance(Account.AnimalFeed);
                case Vet: return r.Balance(Account.VetAndBreeding);
                case Animals: return r.Balance(Account.Livestock);
                case Wages: return r.Balance(Account.HiredLabour);
                case Power: return r.Balance(Account.Power);
                case Repairs: return r.Balance(Account.Repairs);
                case Depreciation: return r.Balance(Account.Depreciation);
                case Interest: return r.Balance(Account.Interest);
                case Profit: return BusinessBooks.NetProfit(r);
                case CashStart: return r.Opening;
                case CashIn: return r.Inflows;
                case CashOut: return r.Outflows;
                case CashEnd: return r.Closing;
                case Cash: return r.Balance(Account.Cash);
                case Stock: return r.Balance(Account.BusinessStock);
                case Fixed: return r.Balance(Account.Buildings) + r.Balance(Account.Equipment) + r.Balance(Account.AccumulatedDepreciation);
                case Debts: return Owes(r) - Amount(r, Payable) - Amount(r, Owed) - Amount(r, Outside); // the overdraft and loans: the rest have rows of their own (Phase 3 Editor check, F2)
                case Outside: return -r.Balance(Account.OutsideEquity);
                case Capital: return -r.Balance(Account.OwnersCapital);
                case Kept: return -r.Balance(Account.RetainedEarnings) + BusinessBooks.NetProfit(r);
                case Rent: return r.Balance(Account.Rent);
                case Tax: return r.Balance(Account.BusinessTax);
                case Before: return BusinessBooks.NetProfit(r) + r.Balance(Account.BusinessTax);
                case Owed: return -r.Balance(Account.TaxOwed);
                case Receivable: return r.Balance(Account.OwedByBuyers);
                case Payable: return -r.Balance(Account.TradePayable);
                case Marketing: return r.Balance(Account.Marketing);
                case BadDebt: return r.Balance(Account.BadDebt);
                case Compliance: return r.Balance(Account.Compliance);
                case Light: return r.Balance(Account.EveningLight);
                case Missed: return r.Balance(Account.ContractSettlement);
                case Selling: return r.Balance(Account.TransportAndSelling);
                case Other: return Common(r) - Amount(r, Rent) - Amount(r, Marketing) - Amount(r, BadDebt) - Amount(r, Compliance) - Amount(r, Light) - Amount(r, Missed) - Amount(r, Selling) - Amount(r, Before);
                case PlanOther: return Common(r) - Amount(r, Profit);
                default: return Total(r, AccountGroup.Assets) - Total(r, AccountGroup.Liabilities);
            }
        }

        /// <summary>A line's amount on the report <paramref name="back"/> seasons ago, the why-cash-moved lines (spec 028 §3.1) from the change since the season before.</summary>
        public static long Amount(ViewContext ctx, Business b, int back, int line)
        {
            BusinessReport r = ReportOf(ctx, b, back);
            if (line < BridgeProfit || line > BridgeOther) return Amount(r, line);
            BusinessReport before = back + 1 <= b.Reports.Count ? ReportOf(ctx, b, back + 1) : null; // none: the business's first season
            long Was(Account a) { return before == null ? 0 : before.Balance(a); }
            long customers = -(r.Balance(Account.OwedByBuyers) - Was(Account.OwedByBuyers));
            long suppliers = -(r.Balance(Account.TradePayable) - Was(Account.TradePayable));
            long stock = -(r.Balance(Account.BusinessStock) - Was(Account.BusinessStock));
            long tax = -(r.Balance(Account.TaxOwed) - Was(Account.TaxOwed));
            long running = BusinessBooks.NetProfit(r) + r.Balance(Account.Depreciation) + customers + suppliers + stock + tax;
            switch (line)
            {
                case BridgeProfit: return BusinessBooks.NetProfit(r);
                case BridgeWear: return r.Balance(Account.Depreciation);
                case BridgeCustomers: return customers;
                case BridgeSuppliers: return suppliers;
                case BridgeStock: return stock;
                case BridgeTax: return tax;
                case BridgeRunning: return running;
                default: return r.Closing - r.Opening - running; // put in, borrowed or bought: the rest of what moved
            }
        }

        /// <summary>Whether a business has traded on terms, so its books show what customers owe and why cash is not profit.</summary>
        internal static bool Trades(ViewContext ctx, Business b, BusinessReport r)
        {
            if (r.Balance(Account.OwedByBuyers) != 0 || r.Balance(Account.TradePayable) != 0) return true;
            foreach (BusinessReport x in b.Reports) if (x.Balance(Account.OwedByBuyers) != 0 || x.Balance(Account.TradePayable) != 0) return true;
            return false;
        }

        /// <summary>Income less the costs a plan names, before rent, haulage, tax and anything else.</summary>
        private static long Common(BusinessReport r)
        {
            long sum = Amount(r, Fees) + Amount(r, Sales) + Amount(r, MilkSales);
            foreach (int line in new[] { Goods, Feed, Vet, Wages, Power, Repairs, Depreciation, Interest }) sum -= Amount(r, line);
            return sum;
        }

        private static long Total(BusinessReport r, AccountGroup g)
        {
            long sum = 0;
            foreach (KeyValuePair<Account, long> kv in r.Balances)
                if (Accounts.GroupOf(kv.Key) == g) sum += kv.Value;
            return g == AccountGroup.Assets ? sum : -sum;
        }

        public static string Label(ViewContext ctx, Business b, int line)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            return ctx.Strings.Get(BusinessWords.Key(ctx, "books." + Names[line], t), "good", t.ByRecipe || t.IsKiln || t.IsTuition || t.Input < 0 ? "" : BusinessWords.Good(ctx, t.Input));
        }

        /// <summary>A business that sells what it makes and charges no grinding fees: the bakery, dairy, shops, kiln, tuition centre and the food plant.</summary>
        internal static bool NoFees(BusinessTypeDef t) { return t.ByRecipe || t.IsShop || t.IsKiln || t.IsTuition || t.IsPlant || t.IsDairyFarm || t.IsClinic || t.IsHotel || t.IsHardware || t.IsMall || t.IsIt || t.IsExport; }

        /// <summary>A service or farm business: its lines and its plan are its own, not the mill's.</summary>
        private static bool Service(BusinessTypeDef t) { return t.IsDairyFarm || t.IsClinic || t.IsHotel || t.IsMall || t.IsIt; }

        /// <summary>A business paid for work, not goods: the construction firm, trucks and buses sell and stock nothing.</summary>
        private static bool Works(BusinessTypeDef t) { return t.IsFirm || t.IsTruck || t.IsBus; }

        /// <summary>All it owes, whoever to.</summary>
        internal static long Owes(BusinessReport r) { return Total(r, AccountGroup.Liabilities); }

        /// <summary>All it owns.</summary>
        internal static long Owns(BusinessReport r) { return Total(r, AccountGroup.Assets); }

        /// <summary>A line of what it owns and owes, not of the season's profit or cash.</summary>
        internal static bool OnBalance(int line) { return (line >= Cash && line <= Worth) || (line >= Owed && line <= Payable) || line == Animals || line == Outside; }

        private static bool IsCost(int line) { return line == Goods || line == Tax || (line >= Wages && line <= Interest) || line == CashOut || line == Debts || line == Payable || line == Owed || line == Outside || line == Missed || line == Marketing || line == BadDebt || line == Compliance || line == Light || line == Feed || line == Vet || line == Rent || line == Selling || line == Other || line == PlanOther; }

        private static string Value(ViewContext ctx, int line, long amount)
        {
            if (IsCost(line) && amount < 0) return "+" + ctx.Fmt.Coins(-amount); // a cost that came out as a gain
            return (IsCost(line) && amount > 0 ? "−" : line >= BridgeWear && line <= BridgeTax && amount > 0 ? "+" : "") + ctx.Fmt.Coins(amount);
        }

        private static void Add(ViewContext ctx, SheetVm vm, Business b, BusinessReport r, int back, int line)
        {
            long amount = Amount(ctx, b, back, line);
            var l = new LineVm(Label(ctx, b, line), Value(ctx, line, amount), "booksLine", WhyId(b, back, line));
            if (line == Profit || line == Worth) l.NoteTone = amount > 0 ? Tone.Good : Tone.Warn;
            vm.Lines.Add(l);
        }

        /// <summary>The three statements of a report: profit and loss, cash in and out, what it owns and owes.</summary>
        internal static void AddStatements(ViewContext ctx, SheetVm vm, Business b, BusinessReport r, int back)
        {
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get(back == 0 ? "books.pnlNow" : "books.pnl")));
            BusinessTypeDef type = BusinessRules.TypeOf(ctx.Sim, b);
            bool recipe = NoFees(type); // a bakery, dairy, shop, kiln or plant charges no fees
            foreach (int line in new[] { Fees, Sales, MilkSales, Goods, Feed, Vet, Margin })
            {
                if (line == Fees && recipe) continue;
                if ((line == MilkSales || line == Feed || line == Vet) && !type.IsDairyFarm) continue;
                if (line == Goods && Service(type) && Amount(r, Goods) == 0) continue;
                if ((line == Sales || line == Goods) && Works(type) && Amount(r, line) == 0) continue;
                Add(ctx, vm, b, r, back, line);
            }
            if (Amount(r, Wages) != 0 || b.Worker != WorkerKind.Founder) Add(ctx, vm, b, r, back, Wages);
            if (Amount(r, Rent) != 0) Add(ctx, vm, b, r, back, Rent);
            if (Amount(r, Selling) != 0) Add(ctx, vm, b, r, back, Selling);
            if (Amount(r, Missed) != 0) Add(ctx, vm, b, r, back, Missed);
            if (Amount(r, Marketing) != 0) Add(ctx, vm, b, r, back, Marketing);
            if (Amount(r, BadDebt) != 0) Add(ctx, vm, b, r, back, BadDebt);
            if (Amount(r, Compliance) != 0) Add(ctx, vm, b, r, back, Compliance);
            foreach (int line in new[] { Power, Repairs, Depreciation })
                if (line != Power || !type.IsShop || Amount(r, Power) != 0) Add(ctx, vm, b, r, back, line); // a shop that burns no gas has no line for it
            if (Amount(r, Light) != 0) Add(ctx, vm, b, r, back, Light);
            if (Amount(r, Interest) != 0) Add(ctx, vm, b, r, back, Interest);
            if (Amount(r, Other) != 0) Add(ctx, vm, b, r, back, Other);
            if (Amount(r, Tax) != 0) { Add(ctx, vm, b, r, back, Before); Add(ctx, vm, b, r, back, Tax); } // spec 022 §3.2: profit before tax, then the tax
            Add(ctx, vm, b, r, back, Profit);
            vm.Lines.Add(LineVm.Header(s.Get(back == 0 ? "books.cashFlowNow" : "books.cashFlow")));
            foreach (int line in new[] { CashStart, CashIn, CashOut, CashEnd })
                Add(ctx, vm, b, r, back, line);
            if (Trades(ctx, b, r)) // spec 028 §3.1: profit is not cash: what customers have not paid, what suppliers are owed
            {
                vm.Lines.Add(LineVm.Header(s.Get(back == 0 ? "books.bridgeNow" : "books.bridge")));
                foreach (int line in new[] { BridgeProfit, BridgeWear, BridgeCustomers, BridgeSuppliers, BridgeStock })
                    Add(ctx, vm, b, r, back, line);
                if (Amount(ctx, b, back, BridgeTax) != 0) Add(ctx, vm, b, r, back, BridgeTax);
                Add(ctx, vm, b, r, back, BridgeRunning);
                if (Amount(ctx, b, back, BridgeOther) != 0) Add(ctx, vm, b, r, back, BridgeOther);
            }
            vm.Lines.Add(LineVm.Header(s.Get(back == 0 ? "books.balanceNow" : "books.balance")));
            foreach (int line in new[] { Cash, Stock, Fixed })
                Add(ctx, vm, b, r, back, line);
            if (Amount(r, Animals) != 0) Add(ctx, vm, b, r, back, Animals);
            if (Amount(r, Receivable) != 0) Add(ctx, vm, b, r, back, Receivable);
            if (Amount(r, Payable) != 0) Add(ctx, vm, b, r, back, Payable);
            if (Amount(r, Debts) != 0) Add(ctx, vm, b, r, back, Debts);
            if (Amount(r, Owed) != 0) Add(ctx, vm, b, r, back, Owed);
            if (Amount(r, Outside) != 0) Add(ctx, vm, b, r, back, Outside);
            foreach (int line in new[] { Capital, Kept, Worth })
                Add(ctx, vm, b, r, back, line);
        }

        /// <summary>The Books tab: this season so far, past seasons (each opens its report), plan vs actual.</summary>
        internal static void AddBooks(ViewContext ctx, SheetVm vm, Business b)
        {
            var s = ctx.Strings;
            GrowthSheet.AddBooks(ctx, vm, b, BusinessRules.TypeOf(ctx.Sim, b)); // spec 028 §3.10: who owes the shop what
            AddStatements(ctx, vm, b, ReportOf(ctx, b, 0), 0);
            if (b.Reports.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("books.past")));
                for (int back = 1; back <= b.Reports.Count; back++)
                {
                    BusinessReport r = b.Reports[b.Reports.Count - back];
                    long profit = BusinessBooks.NetProfit(r);
                    vm.Lines.Add(new LineVm(ReportSheet.PeriodName(ctx, r.Period), s.Get("books.pastValue", "profit", ctx.Fmt.Coins(profit)), "booksLine", WhyId(b, back, Profit))
                    { Action = ActionVm.Open("season:" + back, s.Get("money.seeReport"), new SheetRequest("BusinessReport", b.Id, back.ToString(System.Globalization.CultureInfo.InvariantCulture))) });
                }
            }
            AddPlanVsActual(ctx, vm, b);
        }

        /// <summary>Full seasons closed since it was founded (the founding season is part of one).</summary>
        public static int FullSeasons(Simulation sim, Business b)
        {
            long founded = b.FoundedAt / sim.Clock.SecondsPerSeason;
            int n = 0;
            foreach (BusinessReport r in b.Reports)
                if (r.Period > founded) n++;
            return n;
        }

        /// <summary>
        /// Plan vs actual (spec 016 §3.3, AC-14): after 4 full seasons, each line's average a season against the plan made at founding,
        /// and in words why they differ.
        /// </summary>
        private static void AddPlanVsActual(ViewContext ctx, SheetVm vm, Business b)
        {
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("books.pva")));
            int full = FullSeasons(ctx.Sim, b);
            if (full < BusinessBooks.KeptReports)
            {
                vm.Lines.Add(new LineVm(s.Get("books.pvaWait", "n", ctx.Fmt.Integer(BusinessBooks.KeptReports)),
                    s.Get("books.pvaSoFar", "n", ctx.Fmt.Integer(full), "of", ctx.Fmt.Integer(BusinessBooks.KeptReports)), "booksPlan", WhyId(b, 0, Profit)));
                return;
            }
            bool dairy = BusinessRules.TypeOf(ctx.Sim, b).IsDairyFarm;
            foreach (int line in PlanLinesOf(ctx, b))
            {
                long plan = Planned(b.Plan, line, dairy), actual = Average(b, line);
                if ((line == Wages || line == Interest || line == PlanOther) && plan == 0 && actual == 0) continue;
                var l = new LineVm(Label(ctx, b, line), s.Get("books.pvaValue", "actual", Value(ctx, line, actual), "plan", Value(ctx, line, plan)), "booksPlan", WhyId(b, 0, line))
                { Note = Reason(ctx, b, line) };
                if (line == Profit) l.NoteTone = actual >= plan ? Tone.Good : Tone.Warn;
                vm.Lines.Add(l);
            }
        }

        /// <summary>The lines this business's plan is compared on.</summary>
        public static IEnumerable<int> PlanLinesOf(ViewContext ctx, Business b)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            if (t.IsDairyFarm) return new[] { Sales, MilkSales, Feed, Vet, Wages, Repairs, Depreciation, Interest, PlanOther, Profit };
            var lines = new List<int>();
            foreach (int line in PlanLines)
                if (!(line == Power && t.IsMall) && !(line == Fees && NoFees(t)) && !(line == Goods && Service(t)) && !((line == Sales || line == Goods) && Works(t))) lines.Add(line);
            return lines;
        }

        /// <summary>A plan's amount on a line. A dairy farm's plan keeps its milk as sales, the dung as the rest of its revenue, its feed as inputs and the vet as the rest of its costs.</summary>
        public static long Planned(BusinessPlan p, int line, bool dairy = false)
        {
            switch (line)
            {
                case Fees: return p.Fees;
                case Sales: return dairy ? p.Revenue - p.Sales : p.Sales;
                case MilkSales: return p.Sales;
                case Feed: return p.Input;
                case Vet: return p.Costs - p.Input - p.Wage - p.Repairs - p.Depreciation - p.Interest;
                case Goods: return p.Input;
                case Wages: return p.Wage;
                case Power: return p.Power;
                case Repairs: return p.Repairs;
                case Depreciation: return p.Depreciation;
                case Interest: return p.Interest;
                case PlanOther: return dairy ? 0 : p.Fees + p.Sales - p.Input - p.Wage - p.Power - p.Repairs - p.Depreciation - p.Interest - p.Profit;
                default: return p.Profit;
            }
        }

        /// <summary>A line's average a season over the kept (full) seasons.</summary>
        public static long Average(Business b, int line)
        {
            long sum = 0;
            foreach (BusinessReport r in b.Reports) sum += Amount(r, line);
            return b.Reports.Count == 0 ? 0 : sum / b.Reports.Count;
        }

        private static long AverageGrams(Business b, bool area)
        {
            long sum = 0;
            foreach (BusinessReport r in b.Reports) sum += area ? r.AreaGrams : r.OwnGrams;
            return b.Reports.Count == 0 ? 0 : sum / b.Reports.Count;
        }

        /// <summary>Within 5% of the plan.</summary>
        private static bool Near(long actual, long plan) { return System.Math.Abs(actual - plan) * 20 <= System.Math.Max(System.Math.Abs(plan), 1); }

        /// <summary>Over a quarter off the plan: more than prices alone would do.</summary>
        private static bool Far(long actual, long plan) { return System.Math.Abs(actual - plan) * 4 > System.Math.Abs(plan); }

        /// <summary>Why a line differs from the plan, in words: the grain that came, your wheat milled, who ran it, prices.</summary>
        public static string Reason(ViewContext ctx, Business b, int line)
        {
            var s = ctx.Strings;
            BusinessPlan p = b.Plan;
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            long plan = Planned(p, line, t.IsDairyFarm), actual = Average(b, line);
            if (Service(t) && line != Wages && line != Interest && line != Repairs && line != Depreciation && line != PlanOther && line != Profit) // nothing is ground: its takings and costs follow its own day
                return s.Get(Near(actual, plan) ? "books.why.asPlanned" : "books.why.moved." + t.Id);
            long area = AverageGrams(b, true), own = AverageGrams(b, false);
            string Kg(string key, long kg, long planned) { return s.Get(BusinessWords.Key(ctx, key, t), "kg", ctx.Fmt.Kg(kg), "plan", ctx.Fmt.Kg(planned)); }
            string Prices() { return s.Get(Near(actual, plan) ? "books.why.asPlanned" : "books.why.prices"); }
            bool Same(long kg, long planned) { return Near(kg, planned) && (Near(actual, plan) || System.Math.Abs(kg - planned) * 100 <= planned); } // a coin line off its plan is not laid on prices while the kilos moved too
            switch (line)
            {
                case Fees:
                    if (Works(t)) return s.Get(Near(actual, plan) ? "books.why.asPlanned" : actual > plan ? "books.why.moreWork" : "books.why.lessWork"); // paid by the job: no grain comes
                    if (Same(area, p.AreaGrams)) return Prices();
                    if (area > p.AreaGrams) return Kg("books.why.moreGrain", area, p.AreaGrams);
                    if (b.Fee > BusinessRules.Defs(ctx.Sim).NextVillageFee) return s.Get("books.why.feeHigh"); // some of the area walks on to the chakki (spec 017 §3.6)
                    if (b.CloseHour - b.OpenHour < t.CloseHour - t.OpenHour) return Kg("books.why.fewerHours", area, p.AreaGrams);
                    return Kg("books.why.lessGrain", area, p.AreaGrams);
                case Sales: case Goods:
                    if (own == 0 && p.OwnGrams > 0) return s.Get(BusinessWords.Key(ctx, "books.why.noOwn", t));
                    return Same(own, p.OwnGrams) ? Prices() : Kg("books.why.ownKg", own, p.OwnGrams);
                case Power:
                    if (Works(t)) return s.Get(Near(actual, plan) ? "books.why.asPlanned" : actual > plan ? "books.why.moreWork" : "books.why.lessWork");
                    return Same(area + own, p.AreaGrams + p.OwnGrams) ? Prices() : Kg("books.why.groundKg", area + own, p.AreaGrams + p.OwnGrams);
                case Wages:
                    if (plan > 0 && actual == 0) return s.Get(b.Worker == WorkerKind.Founder ? "books.why.ranYourself" : "books.why.nobody");
                    if (plan == 0 && actual > 0) return s.Get("books.why.hired");
                    return Far(actual, plan) ? s.Get(actual > plan ? "books.why.wagesUp" : "books.why.wagesDown") : Prices();
                case Repairs: case Depreciation:
                    return Far(actual, plan) && actual > plan ? s.Get("books.why.larger") : Prices();
                case Interest:
                    return Near(actual, plan) ? s.Get("books.why.asPlanned") : s.Get(actual < plan ? "books.why.owesLess" : "books.why.owesMore");
                case PlanOther:
                    return s.Get(Near(actual, plan) ? "books.why.asPlanned" : "books.why.other"); // tax on its profit, haulage on what it moved, rent
                case Profit:
                    if (Near(actual, plan)) return s.Get("books.why.asPlanned");
                    // The line that moved profit most the same way: income above plan or costs below it raise it.
                    int most = NoFees(t) ? Sales : Fees;
                    long biggest = 0;
                    foreach (int l in PlanLinesOf(ctx, b))
                    {
                        if (l == Profit) continue;
                        long effect = (Average(b, l) - Planned(p, l, t.IsDairyFarm)) * (IsCost(l) ? -1 : 1);
                        if ((effect > 0) == (actual > plan) && System.Math.Abs(effect) > biggest) { biggest = System.Math.Abs(effect); most = l; }
                    }
                    return s.Get(actual > plan ? "books.why.above" : "books.why.below", "amount", ctx.Fmt.Coins(System.Math.Abs(actual - plan)),
                        "line", Label(ctx, b, most).ToLowerInvariant());
                default: return Prices();
            }
        }
    }

    /// <summary>A business's closed season (spec 016 §7): its profit and loss, cash in and out, what it owned and owed.</summary>
    public static class BusinessReportSheet
    {
        public static SheetVm Build(ViewContext ctx, long id, string arg)
        {
            Business b = ctx.Sim.State.Businesses?.Find(id);
            int back = int.Parse(arg, System.Globalization.CultureInfo.InvariantCulture);
            if (b == null || back < 1 || back > b.Reports.Count) return new SheetVm { Icon = "business", Title = ctx.Reject(RejectReason.UnknownBusiness) };
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            BusinessReport r = b.Reports[b.Reports.Count - back];
            var vm = new SheetVm { Icon = t.Id, Title = ctx.Strings.Get("books.title", "name", BusinessWords.Name(ctx, t), "period", ReportSheet.PeriodName(ctx, r.Period)) };
            BusinessBooksSheet.AddStatements(ctx, vm, b, r, back);
            return vm;
        }
    }

    /// <summary>Putting your cash into a business or taking its cash out (spec 016 §3.2): amounts to choose, each with what it does.</summary>
    public static class BusinessCashSheet
    {
        public const string Put = "put", Take = "take";
        private static readonly long[] Steps = { 5_000_00, 10_000_00, 25_000_00, 50_000_00 };

        public static SheetVm Build(ViewContext ctx, long id, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(id);
            if (b == null) return new SheetVm { Icon = "coin", Title = ctx.Reject(RejectReason.UnknownBusiness) };
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            bool put = arg == Put;
            long have = put ? sim.State.Ledger.Cash : BusinessBooks.Drawable(b);
            var vm = new SheetVm
            {
                Icon = "coin", Title = s.Get(put ? "cashIn.title" : "cashOut.title", "name", BusinessWords.InSentence(ctx, t)),
                Subtitle = s.Get(put ? "cashIn.subtitle" : "cashOut.subtitle", "cash", ctx.Fmt.Coins(have)),
            };
            // Taking out, say what the next close will need: its worker's wage, paid upfront, and the repairs.
            if (!put && b.Status == BusinessStatus.Open && b.Worker != WorkerKind.Founder)
                vm.Subtitle = s.Get("cashOut.subtitleKeep", "cash", ctx.Fmt.Coins(have),
                    "keep", ctx.Fmt.Coins(BusinessRules.Wage(sim, t) + Money.MulRate(Sim.Core.Market.MarketRules.Indexed(sim, t.EquipmentValue), t.RepairsShare)));
            if (!put && OwnerRules.Liability(b) > 0)
                vm.Subtitle = s.Get("cashOut.subtitleOwners", "cash", ctx.Fmt.Coins(b.Ledger.Cash), "owners", ctx.Fmt.Coins(OwnerRules.Liability(b)), "free", ctx.Fmt.Coins(have));
            var amounts = new List<long>();
            foreach (long a in Steps)
                if (a <= have) amounts.Add(a);
            long all = have / (1000 * Money.Coin) * (1000 * Money.Coin); // all of it, to the 1,000 below
            if (!put && all > 0 && !amounts.Contains(all)) amounts.Add(all);
            foreach (long a in amounts)
            {
                long amount = a;
                string note = put ? s.Get("cashIn.note") : s.Get(amount <= BusinessBooks.CapitalIn(b) ? "cashOut.noteCapital" : "cashOut.noteIncome");
                vm.Lines.Add(new LineVm(ctx.Fmt.Coins(amount), note, put ? "cash" : "businessCash", put ? 0 : id)
                {
                    Action = ActionVm.Checked(ctx, (put ? "put:" : "take:") + amount, s.Get(put ? "cashIn.button" : "cashOut.button"), null, ActionKind.Primary,
                        at => put ? (Command)new PutCash(at, id, amount) : new TakeCash(at, id, amount)),
                });
            }
            if (amounts.Count == 0) vm.Lines.Add(new LineVm(s.Get(put ? "cashIn.none" : "cashOut.none"), ctx.Fmt.Coins(have), put ? "cash" : "businessCash", put ? 0 : id));
            return vm;
        }
    }

    /// <summary>
    /// Closing a business (spec 016 §3.10), before you do: its stock to the trader, the building and equipment at 60% of book value,
    /// its debts repaid, and what comes to you or becomes your loan.
    /// </summary>
    public static class BusinessCloseSheet
    {
        /// <summary>What closing now would raise and repay: stock, the sale, cash, debts; the net (to you when positive, your loan when not).</summary>
        public static void Figures(Simulation sim, Business b, out long stock, out long sale, out long debts, out long net)
        {
            stock = 0;
            for (int g = 0; g < b.Stock.Length; g++)
                if (b.Stock[g] > 0) stock += Sim.Core.Market.MarketRules.Value(sim, g, b.Stock[g], Sim.Core.Market.MarketRules.Floor(sim, g));
            long book = b.Ledger.Balance(Account.Buildings) + b.Ledger.Balance(Account.Equipment) + b.Ledger.Balance(Account.AccumulatedDepreciation);
            sale = Money.RoundToCoin(Money.MulRate(book, BusinessRules.Defs(sim).ClosingSaleShare));
            Loan loan = BusinessBooks.LoanOf(sim, b);
            debts = BusinessBooks.Overdrawn(b) + (loan != null && loan.IsOpen ? CreditRules.OwedNow(sim, loan) : 0);
            net = b.Ledger.Cash + stock + sale + Herd(sim, b) - debts;
        }

        /// <summary>What a dairy farm's animals fetch if it closes now (as closing sells them).</summary>
        public static long Herd(Simulation sim, Business b)
        {
            long herd = b.Ledger.Balance(Account.Livestock);
            return herd > 0 && b.Dairy != null ? Money.RoundToCoin(Money.MulRate(herd, sim.Config.Game.Livestock.Animals[b.Dairy.Sheds[0]].SellShare)) : 0;
        }

        public static SheetVm Build(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(id);
            if (b == null || b.Status == BusinessStatus.Closed) return new SheetVm { Icon = "business", Title = ctx.Reject(RejectReason.BusinessClosed) };
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            Figures(sim, b, out long stock, out long sale, out long debts, out long net);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("close.title", "name", BusinessWords.InSentence(ctx, t)), Subtitle = s.Get("close.subtitle") };
            vm.Lines.Add(new LineVm(s.Get("close.cash"), ctx.Fmt.Coins(b.Ledger.Cash), "businessClose", id));
            vm.Lines.Add(new LineVm(s.Get("close.stock"), ctx.Fmt.Coins(stock), "businessClose", id));
            vm.Lines.Add(new LineVm(s.Get("close.sale", "pct", ctx.Fmt.Percent(BusinessRules.Defs(sim).ClosingSaleShare)), ctx.Fmt.Coins(sale), "businessClose", id));
            long animals = Herd(sim, b);
            if (animals > 0) vm.Lines.Add(new LineVm(s.Get("close.animals"), ctx.Fmt.Coins(animals), "businessClose", id));
            if (debts > 0) vm.Lines.Add(new LineVm(s.Get("close.debts"), "−" + ctx.Fmt.Coins(debts), "businessClose", id));
            vm.Lines.Add(net >= 0
                ? new LineVm(s.Get("close.toYou"), ctx.Fmt.Coins(net), "businessClose", id) { NoteTone = Tone.Good }
                : new LineVm(s.Get("close.yourLoan", "seasons", ctx.Fmt.Integer(BusinessRules.Defs(sim).GuaranteeTermSeasons)), ctx.Fmt.Coins(-net), "businessClose", id) { NoteTone = Tone.Warn });
            vm.Actions.Add(ActionVm.Checked(ctx, "closeBusiness", s.Get("close.button", "name", BusinessWords.InSentence(ctx, t)), null, ActionKind.Danger, at => new CloseBusiness(at, id)));
            return vm;
        }
    }
}
