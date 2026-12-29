using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>The export house's pages (spec 052 §3.1, §7, US-356), as Preview 88: its plan from what your mills made, and its page with its contracts.</summary>
    public static class ExportSheets
    {
        public const string Why = "export", PlanWhy = "exportPlan", GoodWhy = "exportGood", Place = "export_plot";

        // Rows of its page (the *Why?* id is the row), and of its plan (what is planned × 100 + the row).
        private const int Freight = 0, MadeSoFar = 1, Wants = 2;
        private const int Plot = 20, Contracts = 21, HeadPay = 22, Rent = 23, Wear = 24, Interest = 25, Left = 26, MillsKeep = 27, FullTrust = 28, Who = 29, Building = 30, FirstPay = 31, Payback = 32, Costs = 33, Hours = 34;

        // A good's *Why?* (its index × 10 + what is asked): a first contract, or the one that runs.
        private const int First = 0, Now = 1;

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(Money.RoundToCoin(amount)); }

        /// <summary>A round figure for what is only expected: hundreds of coins.</summary>
        private static string About(ViewContext ctx, long amount) { long step = 100 * Money.Coin; return ctx.Fmt.Coins((amount + (amount < 0 ? -step : step) / 2) / step * step); }

        private static GoodDef Good(ViewContext ctx, int good) { return ctx.Sim.Config.Game.Market.Goods[good]; }

        /// <summary>An amount as people say it: cloth in metres, the rest in kilos.</summary>
        public static string Amount(ViewContext ctx, int good, long quantity) { return Good(ctx, good).Unit == GoodUnit.Each ? ctx.Strings.Get("export.metres", "n", Int(ctx, quantity)) : ctx.Strings.Get("export.kilos", "n", Int(ctx, quantity / Good(ctx, good).UnitSize)); }

        public static string City(ViewContext ctx, int good) { return ctx.Strings.Get(ExportRules.Def(ctx.Sim).For(good).NameKey); }

        private static string Route(ViewContext ctx, int good) { return ctx.Strings.Get("export.route", "good", ctx.Strings.Get(Good(ctx, good).NameKey), "city", City(ctx, good)); }

        public static BusinessTypeDef Type(Simulation sim) { foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types) if (t.IsExport) return t; return null; }

        private static bool Makes(ViewContext ctx, CityDef c) { foreach (int g in c.Goods) if (ExportRules.Reckoned(ctx.Sim, g) > 0) return true; return false; }

        // ---- before you spend ----

        internal static SheetVm Plan(ViewContext ctx, int type, bool self, bool loan)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            string runBlocked = RunOne.Blocked(ctx, "runone.plan");
            if (runBlocked != null) self = false;
            long borrow = BusinessWords.LoanFor(sim, t, loan), id = (self ? 2 : 0) + (loan ? 1 : 0);
            BusinessRules.Projection p = ExportRules.Projected(sim, t, self, borrow);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("export.planTitle"), Subtitle = s.Get("export.planLine") };
            bool any = p.OwnGrams > 0;
            if (!any)
            {
                bool some = ExportRules.Wanted(sim).Exists(g => ExportRules.Reckoned(sim, g) > 0);
                vm.Lines.Add(new LineVm(s.Get(some ? "export.tooLittle" : "export.makeNothing"), null) { Banner = true, NoteTone = Tone.Warn });
            }
            vm.Lines.Add(new LineVm(s.Get("export.plot"), s.Get("export.plotWhere"), PlanWhy, id * 100 + Plot) { Icon = "field", Note = s.Get("export.plotNote", "rent", Coins(ctx, MarketRules.Indexed(sim, t.Export.PlotRent))) });
            vm.Lines.Add(LineVm.Header(s.Get(any ? "export.first" : "export.wants")));
            foreach (CityDef c in ExportRules.Def(sim).Cities)
            {
                if (!Makes(ctx, c)) { vm.Lines.Add(new LineVm(s.Get("export.none." + c.Id), s.Get("export.youMakeNone"), Why, Wants) { Icon = Good(ctx, c.Goods[0]).Id, Note = s.Get("export.maker." + c.Id) }); continue; }
                foreach (int good in c.Goods)
                {
                    long made = ExportRules.Reckoned(sim, good), amount = ExportRules.First(sim, good);
                    if (made == 0) continue;
                    string from = s.Get(ExportRules.MadeOf(sim, good).Last > 0 ? "export.madeLast" : "export.madeNow", "n", Amount(ctx, good, made));
                    int trust = ExportRules.TrustFor(sim, good);
                    var row = new LineVm(Route(ctx, good), amount == 0 ? s.Get("export.little") : s.Get("export.firstValue", "n", Amount(ctx, good, amount), "left", Int(ctx, About(ExportRules.Average(sim, good, amount, trust).Left))), GoodWhy, good * 10 + First) { Icon = Good(ctx, good).Id };
                    row.Note = amount == 0 ? s.Get("export.madeOnly", "from", from) : s.Get(trust == 0 ? "export.quarter" : "export.part", "from", from, "pct", ctx.Fmt.Percent(Share(sim, trust)));
                    vm.Lines.Add(row);
                }
            }
            if (p.OwnGrams > ExportRules.Def(sim).Offers) vm.Lines.Add(new LineVm(s.Get("export.twoOffers", "n", Int(ctx, ExportRules.Def(sim).Offers)), null) { Dim = true });
            vm.Lines.Add(LineVm.Header(s.Get(any ? "export.season" : "export.seasonNone")));
            void Add(string label, long amount, int row) { vm.Lines.Add(new LineVm(label, (amount > 0 ? "+" : "") + Coins(ctx, amount), PlanWhy, id * 100 + row)); }
            if (any) Add(s.Get("export.contracts"), p.Sales - p.Wheat - p.Haulage, Contracts);
            if (!self) Add(s.Get("export.head"), -p.Wage, HeadPay);
            Add(s.Get("it.planRent"), -p.Rent, Rent);
            Add(s.Get("it.planWear"), -p.Depreciation, Wear);
            if (p.Interest > 0) Add(s.Get("plan.interest"), -p.Interest, Interest);
            vm.Lines.Add(new LineVm(s.Get("it.left"), (p.Profit > 0 ? "+" : "") + Coins(ctx, p.Profit), PlanWhy, id * 100 + Left) { Total = true, NoteTone = p.Profit > 0 ? Tone.Good : Tone.Warn });
            if (self)
            {
                BusinessPlanSheet.HoursOff(sim, t, out int hours, out long value); // what your day there would earn elsewhere (spec 016 §6)
                vm.Lines.Add(new LineVm(s.Get("plan.hours"), s.Get("plan.hoursValue", "hours", Int(ctx, hours), "value", Coins(ctx, value)), PlanWhy, id * 100 + Hours));
            }
            if (any)
            {
                vm.Lines.Add(new LineVm(s.Get("export.millsKeep"), "+" + About(ctx, ExportRules.MillsKeep(sim)), PlanWhy, id * 100 + MillsKeep) { Icon = "textile_mill", Note = s.Get("export.millsKeepNote") });
                vm.Lines.Add(new LineVm(s.Get("export.fullTrust"), s.Get("export.fullTrustValue", "left", About(ctx, ExportRules.Projected(sim, t, self, borrow, 100).Profit)), PlanWhy, id * 100 + FullTrust) { Icon = "star", Note = s.Get("export.fullTrustNote", "pct", ctx.Fmt.Percent(ExportRules.Def(sim).PremiumHigh), "n", Int(ctx, Seasons(sim))) });
            }
            vm.Lines.Add(LineVm.Header(s.Get("plan.money")));
            var who = new LineVm(s.Get("plan.who"), self ? s.Get("plan.whoYou", "role", s.Get("business.role." + t.Worker)) : s.Get("it.planHead"), PlanWhy, id * 100 + Who);
            who.Action = new ActionVm("who", s.Get("plan.change"), null, ActionKind.Open, runBlocked == null, runBlocked, null, new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(!self, loan)));
            vm.Lines.Add(who);
            var funding = new LineVm(s.Get("plan.funding"), loan ? s.Get("plan.fundingLoan", "amount", Coins(ctx, borrow)) : s.Get("plan.fundingCash"), "planLoan", BusinessWords.PlanId(type, self, loan));
            string refused = loan ? null : BusinessPlanSheet.LoanRefused(ctx, t);
            funding.Action = new ActionVm("funding", s.Get("plan.change"), null, ActionKind.Open, refused == null, refused, null, new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(self, !loan)));
            vm.Lines.Add(funding);
            vm.Lines.Add(new LineVm(s.Get("export.building"), Coins(ctx, p.Cost), PlanWhy, id * 100 + Building));
            vm.Lines.Add(new LineVm(s.Get("export.firstPay"), Coins(ctx, p.CashNeeded - p.Cost), PlanWhy, id * 100 + FirstPay));
            vm.Lines.Add(new LineVm(s.Get("plan.payback"), PaysBack(ctx, p), PlanWhy, id * 100 + Payback) { Note = any ? s.Get("export.counting") : null });
            string tid = t.Id, lender = BusinessRules.Defs(sim).LenderId;
            int term = BusinessRules.Defs(sim).TermSeasons;
            long capital = p.CashNeeded - borrow;
            bool run = self;
            vm.Actions.Add(ActionVm.Checked(ctx, "buildExport", s.Get("mall.build"), Coins(ctx, capital), ActionKind.Primary, at => new FoundBusiness(at, tid, -1, capital, run, loan ? new Financing(lender, borrow, term) : null)));
            return vm;
        }

        private static long About(long amount) { return (amount / Money.Coin + 50) / 100 * 100; }

        private static Fixed Share(Simulation sim, int trust) { TradeDefs d = ExportRules.Def(sim); return d.ShareLow + (d.ShareHigh - d.ShareLow).MulRatio(trust, 100); }

        // Full seasons from no trust to all of it.
        private static int Seasons(Simulation sim) { int up = ExportRules.Def(sim).TrustUp; return (100 + up - 1) / up; }

        // The house's own profit and what your mills keep because of it.
        private static string PaysBack(ViewContext ctx, BusinessRules.Projection p)
        {
            long profit = p.Profit + (p.OwnGrams > 0 ? ExportRules.MillsKeep(ctx.Sim) : 0);
            return profit <= 0 ? ctx.Strings.Get("plan.never") : ctx.Strings.Plural("plan.seasons", (p.Cost + profit - 1) / profit);
        }

        /// <summary>From the City a tap on the empty plot opens its plan; null for any other acre and before.</summary>
        internal static SheetVm OfPlot(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim) == null || sim.State.Businesses == null ? null : Type(sim);
            if (t == null || !BusinessRules.Unlocked(sim, t)) return null;
            foreach (int p in LandUseRules.TownPlot(sim, t)) if (p == tileId) return Plan(ctx, BusinessRules.Defs(sim).IndexOfType(t.Id), false, false);
            return null;
        }

        /// <summary>Tapping the plot before the City: kept for an export house.</summary>
        internal static void FillPlot(ViewContext ctx, SheetVm vm)
        {
            BusinessTypeDef t = BusinessRules.Defs(ctx.Sim) == null ? null : Type(ctx.Sim);
            if (t == null) return;
            bool open = BusinessRules.Unlocked(ctx.Sim, t);
            vm.Actions.Add(new ActionVm("exportPlan", ctx.Strings.Get("mall.seePlan"), null, ActionKind.Open, open, open ? null : ctx.Strings.Get("businesses.locked.city"), null, new SheetRequest("BusinessPlan", BusinessRules.Defs(ctx.Sim).IndexOfType(t.Id), BusinessWords.PlanArg(false, false))));
        }

        // ---- its page ----

        private static List<SeasonContract> Running(Simulation sim) { TradeState st = ExportRules.State(sim); return st == null ? new List<SeasonContract>() : st.Contracts.FindAll(c => c.From <= sim.Period); }

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            List<SeasonContract> running = Running(sim);
            bool open = b.Status == BusinessStatus.Open;
            if (!open) vm.Lines.Add(new LineVm(s.Get("export.beingBuilt"), null) { Banner = true, NoteTone = Tone.Plain, Dim = true });
            else if (running.Count > 0 || BusinessBooks.Report(b, sim.Period).Balance(Account.Sales) != 0)
            {
                var top = new SheetVm();
                BusinessEarnings.Add(ctx, top, b, t);
                bool nobody = b.Worker == WorkerKind.None;
                if (nobody) top.Lines.RemoveAll(l => l.Banner);
                vm.Lines.AddRange(top.Lines);
                if (nobody) vm.Lines.Add(new LineVm(s.Get("export.nobody"), null) { Banner = true, NoteTone = Tone.Warn, Action = ActionVm.Open("hireHead", s.Get("business.workerHire"), new SheetRequest("Word", b.Id)) });
            }
            else vm.Lines.Add(new LineVm(s.Get("export.noContract", "when", Ends(ctx)), null) { Banner = true, NoteTone = Tone.Plain, Dim = true });

            if (running.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("export.yours")));
                foreach (SeasonContract c in running) vm.Lines.Add(Contract(ctx, b, c));
            }
            else
            {
                vm.Lines.Add(LineVm.Header(s.Get("export.madeHeader")));
                foreach (CityDef c in ExportRules.Def(sim).Cities)
                {
                    if (!Makes(ctx, c)) { vm.Lines.Add(new LineVm(s.Get("export.none." + c.Id), s.Get("export.youMakeNone"), Why, Wants) { Icon = Good(ctx, c.Goods[0]).Id, Note = s.Get("export.maker." + c.Id) }); continue; }
                    foreach (int good in c.Goods)
                    {
                        GoodMade m = ExportRules.MadeOf(sim, good);
                        if (m == null || m.Now + m.Last == 0) continue;
                        long offer = ExportRules.First(sim, good);
                        vm.Lines.Add(new LineVm(Route(ctx, good), s.Get("export.soFar", "n", Amount(ctx, good, m.Now)), Why, MadeSoFar) { Icon = Good(ctx, good).Id, Note = offer == 0 ? s.Get("export.little") : s.Get("export.wouldOffer", "n", Amount(ctx, good, offer)) });
                    }
                }
            }
            vm.Lines.Add(LineVm.Header(s.Get("export.house")));
        }

        private static LineVm Contract(ViewContext ctx, Business b, SeasonContract c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int good = sim.Config.Game.Market.IndexOf(c.Good);
            int left = ExportRules.EveningsLeft(sim, 18), passed = sim.Clock.DaysPerSeason - left;
            long after = c.From + ExportRules.Def(sim).Seasons - 1 - sim.Period, missing = c.Amount - c.Delivered;
            bool behind = c.Delivered < c.Amount / sim.Clock.DaysPerSeason * passed;
            var row = new LineVm(Route(ctx, good), s.Get("export.delivered", "n", Amount(ctx, good, c.Delivered), "of", Amount(ctx, good, c.Amount)), GoodWhy, good * 10 + Now) { Icon = c.Good };
            if (missing > 0 && (b.Worker == WorkerKind.None || left == 0)) { row.Note = left == 0 ? s.Get("export.short", "n", Amount(ctx, good, missing)) : s.Get("export.waitsForHead"); row.NoteTone = Tone.Warn; }
            else if (behind) { row.Note = s.Plural("export.behind", left, "n", Amount(ctx, good, (missing + left - 1) / left)); row.NoteTone = Tone.Warn; }
            else row.Note = (missing <= 0 ? s.Get("export.allSent") : s.Get("export.onTime")) + " · " + (after == 0 ? s.Get("export.lastSeason") : s.Plural("export.moreSeasons", after));
            return row;
        }

        /// <summary>What sending goods costs, under the house's money.</summary>
        internal static void AddFreight(ViewContext ctx, SheetVm vm)
        {
            vm.Lines.Add(new LineVm(ctx.Strings.Get("export.freight"), ctx.Strings.Get("export.freightValue", "pct", ctx.Fmt.Percent(ExportRules.Def(ctx.Sim).FreightShare)), Why, Freight) { Icon = "truck", Note = ctx.Strings.Get("export.freightNote") });
        }

        private static string Ends(ViewContext ctx)
        {
            long S = ctx.Sim.Clock.SecondsPerSeason;
            return ctx.Fmt.Duration((ctx.Now / S + 1) * S - ctx.Now);
        }

        internal static void FoundCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, FoundBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Subtitle = BusinessWords.Name(ctx, t);
            long building = BusinessRules.Cost(sim, t);
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.building"), Coins(ctx, building)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("export.firstPay"), Coins(ctx, c.Capital + vm.LoanTaken - building)));
            if (vm.LoanTaken > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("plan.loan"), "− " + Coins(ctx, vm.LoanTaken)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), Coins(ctx, after.State.Ledger.Cash), total: true));
        }

        internal static string FoundNote(ViewContext ctx, BusinessTypeDef t) { return ctx.Strings.Plural("confirm.readyDays", t.BuildHours / 24) + " " + ctx.Strings.Get("export.cardNote"); }

        /// <summary>The bell: nobody runs it while a contract waits for its goods.</summary>
        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Business b = ExportRules.Of(ctx.Sim);
            if (b == null || b.Worker != WorkerKind.None || !Running(ctx.Sim).Exists(c => c.Delivered < c.Amount)) return;
            list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = ctx.Strings.Get("export.alertNobody"), Action = ActionVm.Open("export:" + b.Id, ctx.Strings.Get("action.open"), new SheetRequest("Business", b.Id)) });
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            TradeDefs d = ExportRules.Def(ctx.Sim);
            return WhyView.Words(ctx, "why.export.title." + id, id == Freight ? ctx.Fmt.Percent(d.FreightShare) : null, "why.export." + id,
                "pct", ctx.Fmt.Percent(d.FreightShare), "low", ctx.Fmt.Percent(d.ShareLow), "high", ctx.Fmt.Percent(d.ShareHigh), "least", Coins(ctx, MarketRules.Indexed(ctx.Sim, d.MinWorth)));
        }

        /// <summary>A contract, a metre or a kilo at a time (Preview 88): what the city pays, what your mill is paid, the freight, and what is left.</summary>
        internal static WhyVm WhyOfGood(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int good = (int)(id / 10), trust = ExportRules.TrustFor(sim, good);
            TradeDefs d = ExportRules.Def(sim);
            SeasonContract c = id % 10 == Now ? ExportRules.Running(sim, good) : null;
            long amount = c != null ? c.Amount : ExportRules.First(sim, good);
            var vm = new WhyVm { Title = s.Get("why.exportGood.title", "route", Route(ctx, good)) };
            if (amount == 0) return WhyView.Words(ctx, "why.exportGood.littleTitle", null, "why.exportGood.little", "least", Coins(ctx, MarketRules.Indexed(sim, d.MinWorth)));
            string unit = s.Get(Good(ctx, good).Unit == GoodUnit.Each ? "export.aMetre" : "export.aKilo");
            Fixed city, mill;
            if (c == null)
            {
                ExportRules.Terms a = ExportRules.Average(sim, good, amount, trust);
                vm.Value = s.Get("export.about", "left", About(ctx, a.Left));
                city = Fixed.Zero; mill = Fixed.Zero;
                for (int k = 0; k < 4; k++) { city += ExportRules.Price(sim, good, k, trust); mill += MarketRules.UsualPrice(sim, good, k); }
                city = city.MulRatio(1, 4); mill = mill.MulRatio(1, 4);
            }
            else
            {
                city = c.Prices[(int)Sim.Core.Time.Calendar.From(ctx.Now, sim.Clock).Season];
                mill = MarketRules.RegionalPrice(sim, good);
            }
            Fixed freight = city * d.FreightShare, left = city - mill - freight;
            if (c != null) vm.Value = s.Get("export.about", "left", About(ctx, MarketRules.Value(sim, good, amount, left > Fixed.Zero ? left : Fixed.Zero - left) * (left < Fixed.Zero ? -1 : 1)));
            string P(Fixed f) { return s.Get("unit.paiseCoins", "amount", ctx.Fmt.Decimal2(f)); }
            string pct = ctx.Fmt.Percent(d.PremiumLow + (d.PremiumHigh - d.PremiumLow).MulRatio(trust, 100));
            vm.Rows.Add(new WhyRowVm(s.Get(c == null ? "why.exportGood.city" : "why.exportGood.cityFixed", "city", City(ctx, good), "unit", unit, "pct", pct), P(city)));
            vm.Rows.Add(new WhyRowVm(s.Get(c == null ? "why.exportGood.mill" : "why.exportGood.millToday", "unit", unit), "−" + P(mill)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.freight", "unit", unit, "pct", ctx.Fmt.Percent(d.FreightShare)), "−" + P(freight)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.left", "unit", unit), P(left)));
            vm.Rows.Add(new WhyRowVm(s.Get("why.exportGood.season", "n", Amount(ctx, good, amount)), vm.Value));
            vm.Footnote = s.Get("why.exportGood.lesson");
            return vm;
        }

        internal static WhyVm WhyPlan(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = Type(sim);
            TradeDefs d = ExportRules.Def(sim);
            int row = (int)(id % 100), plan = (int)(id / 100);
            bool self = (plan & 2) != 0, loan = (plan & 1) != 0;
            BusinessRules.Projection p = ExportRules.Projected(sim, t, self, BusinessWords.LoanFor(sim, t, loan));
            string value = row == Contracts ? Coins(ctx, p.Sales - p.Wheat - p.Haulage) : row == HeadPay || row == Who || row == FirstPay ? Coins(ctx, BusinessRules.Wage(sim, t)) : row == Rent || row == Plot ? Coins(ctx, p.Rent) : row == Wear ? Coins(ctx, p.Depreciation)
                : row == Interest ? Coins(ctx, p.Interest) : row == Left ? Coins(ctx, p.Profit) : row == MillsKeep ? About(ctx, ExportRules.MillsKeep(sim)) : row == Building ? Coins(ctx, p.Cost) : row == Payback ? PaysBack(ctx, p) : null;
            WhyVm vm = WhyView.Words(ctx, "why.export.title." + row, value, "why.export." + row, "rent", Coins(ctx, p.Rent), "wage", Coins(ctx, BusinessRules.Wage(sim, t)), "low", ctx.Fmt.Percent(d.ShareLow), "high", ctx.Fmt.Percent(d.ShareHigh),
                "from", ctx.Fmt.Percent(d.PremiumLow), "to", ctx.Fmt.Percent(d.PremiumHigh), "up", Int(ctx, d.TrustUp), "building", Int(ctx, t.BuildingLifeSeasons), "equipment", Int(ctx, t.EquipmentLifeSeasons), "open", Int(ctx, t.OpenHour) + ":00", "close", Int(ctx, t.CloseHour) + ":00");
            if (row == Left || row == FullTrust) vm.Footnote = ctx.Strings.Get("why.export.lesson");
            return vm;
        }
    }
}
