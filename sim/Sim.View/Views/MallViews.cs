using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>
    /// The mall on screen (spec 051 §3.1 to §3.4, §7, US-354, Preview 86): its plan, its page with the season's rents and its shops, who asks for a unit, a shop's own page
    /// with its lease, their cards and every *Why?*.
    /// </summary>
    public static class MallSheets
    {
        public const string Why = "mall", TenantWhy = "mallTenant", NameWhy = "mallName", AskKind = "MallAsking", TenantKind = "MallTenant", Place = "mall_plot";

        private const int Rents = 1, Costs = 2, Left = 3, Empty = 4, Floor = 5, Plot = 6, Solar = 7, Nobody = 8, PlanRents = 9, Guards = 10, Land = 11, Keep = 12, Interest = 13, PlanLeft = 14, PlanCost = 15, Pays = 16, Own = 17, Dark = 18, Works = 19;
        private const int This = 1, Last = 2, Minimum = 3, Sold = 4, Lease = 5, Jobs = 6, Stays = 7;

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(Money.RoundToCoin(amount)); }

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        private static LineVm Row(ViewContext ctx, string key, string value, long id, int row, string icon) { return Named(ctx.Strings.Get(key), value, id, row, icon); }

        private static LineVm Named(string label, string value, long id, int row, string icon) { return new LineVm(label, value, Why, id * 100 + row) { Icon = icon }; }

        private static LineVm Banner(string text, Tone tone) { return new LineVm(text, null) { Banner = true, NoteTone = tone, Dim = tone == Tone.Plain }; }

        public static BusinessTypeDef Type(Simulation sim) { foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types) if (t.IsMall) return t; return null; }

        public static string Trade(ViewContext ctx, string id) { return ctx.Strings.Get("mall.trade." + id); }

        public static string Icon(string trade) { return "trade_" + trade; }

        private static string Units(ViewContext ctx, MallTradeDef t, bool upstairs) { return ctx.Strings.Plural(upstairs ? "mall.unitsUp" : "mall.unitsGround", t.Units); }

        /// <summary>"in 3 days" to the season's end, "today" on its last.</summary>
        private static string Ends(ViewContext ctx)
        {
            long left = (ctx.Sim.Clock.SecondsPerSeason - ctx.Now % ctx.Sim.Clock.SecondsPerSeason - 1) / ClockDef.SecondsPerDay;
            return left <= 0 ? ctx.Strings.Get("mall.today") : ctx.Strings.Plural("mall.inDays", left);
        }

        private static string MoreVisitors(ViewContext ctx, MallTradeDef t) { return ctx.Fmt.Percent(t.Crowd); }

        // ---- before you spend (the plan) ----

        internal static SheetVm Plan(ViewContext ctx, int type, bool loan)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            long borrow = BusinessWords.LoanFor(sim, t, loan), id = loan ? 1 : 0;
            BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, 0, t.Fee, borrow);
            List<MallTradeDef> shops = MallRules.Best(sim, t.Mall, (int)t.Crew.Sizes[0].Capacity);
            int small = shops.FindAll(x => !x.Anchor).Count, units = 0;
            foreach (MallTradeDef x in shops) units += x.Units;
            var vm = new SheetVm { Icon = t.Id, Title = BusinessWords.Name(ctx, t), Subtitle = s.Get("mall.planLine") };
            vm.Lines.Add(LineVm.Header(s.Get("mall.needs")));
            bool ready = MallRules.Lacks(sim, t) == RejectReason.None;
            var plot = Row(ctx, "mall.plot", s.Get(ready ? "mall.plotReady" : UtilityRules.Working(sim, UtilityDef.Grid) ? "mall.plotWater" : "mall.plotGrid"), id, Plot, "field");
            if (!ready) plot.NoteTone = Tone.Warn;
            vm.Lines.Add(plot);
            vm.Lines.Add(Row(ctx, "mall.solar", s.Get(SolarRules.Working(sim) ? "mall.solarOn" : "mall.solarOff"), id, Solar, "solar_panel"));
            vm.Lines.Add(Row(ctx, "mall.nobody", s.Get("mall.nobodyValue"), id, Nobody, "population"));
            long all = t.Crew.Sizes[0].Capacity;
            vm.Lines.Add(LineVm.Header(units >= all ? s.Get("mall.season", "n", Int(ctx, all)) : s.Get("mall.seasonPart", "n", Int(ctx, units), "of", Int(ctx, all))));
            vm.Lines.Add(Named(s.Get("mall.planRents", "n", Int(ctx, small)), "+" + Coins(ctx, p.Sales), id, PlanRents, "coin"));
            vm.Lines.Add(Row(ctx, "mall.guards", "−" + Coins(ctx, p.Wage), id, Guards, "population"));
            vm.Lines.Add(Row(ctx, "mall.land", "−" + Coins(ctx, p.Rent), id, Land, "field"));
            vm.Lines.Add(Row(ctx, "mall.keep", "−" + Coins(ctx, p.Repairs + p.Depreciation + p.Light), id, Keep, "gear"));
            if (p.Interest > 0) vm.Lines.Add(Row(ctx, "mall.interest", "−" + Coins(ctx, p.Interest), id, Interest, "coin"));
            LineVm left = Row(ctx, "mall.left", (p.Profit > 0 ? "+" : "") + Coins(ctx, p.Profit), id, PlanLeft, null);
            left.Total = true;
            vm.Lines.Add(left);
            vm.Lines.Add(Row(ctx, "mall.cost", s.Get("mall.costValue", "amount", Coins(ctx, p.Cost), "days", Int(ctx, t.BuildHours / 24)), id, PlanCost, "coin"));
            vm.Lines.Add(Row(ctx, "mall.pays", p.Profit <= 0 ? s.Get("plan.never") : s.Get("mall.paysValue", "n", Int(ctx, (p.Cost + p.Profit - 1) / p.Profit)), id, Pays, "savings"));
            var funding = new LineVm(s.Get("plan.funding"), loan ? s.Get("plan.fundingLoan", "amount", Coins(ctx, borrow)) : s.Get("plan.fundingCash"), "planLoan", BusinessWords.PlanId(type, false, loan)) { Icon = "coin" };
            string refused = loan ? null : BusinessPlanSheet.LoanRefused(ctx, t);
            funding.Action = new ActionVm("funding", s.Get("plan.change"), null, ActionKind.Open, refused == null, refused, null, new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(false, !loan)));
            vm.Lines.Add(funding);
            vm.Lines.Add(LineVm.Header(s.Get("mall.ownShops")));
            LineVm own = Row(ctx, "mall.takes", null, id, Own, "kirana");
            own.Note = s.Get("mall.takesNote", "n", InHundred(ctx, Fixed.Zero, t));
            vm.Lines.Add(own);
            string tid = t.Id, lender = BusinessRules.Defs(sim).LenderId;
            int term = BusinessRules.Defs(sim).TermSeasons;
            long capital = p.CashNeeded - borrow;
            vm.Actions.Add(ActionVm.Checked(ctx, "buildMall", s.Get("mall.build"), Coins(ctx, capital), ActionKind.Primary,
                at => new FoundBusiness(at, tid, -1, capital, false, loan ? new Financing(lender, borrow, term) : null)));
            return vm;
        }

        // About how many of a hundred customers a tenant of the mall takes from a shop that sells the same, over the village's shop hours.
        private static string InHundred(ViewContext ctx, Fixed now, BusinessTypeDef t)
        {
            ShopDefs d = ShopRules.Defs(ctx.Sim);
            int all = d.CloseHour - d.OpenHour, both = System.Math.Min(d.CloseHour, t.CloseHour) - System.Math.Max(d.OpenHour, t.OpenHour);
            Fixed share = now > Fixed.Zero ? now : t.Mall.RivalShare.MulRatio(both, all);
            return Int(ctx, (share.MulRatio(100, 1) + Fixed.FromRatio(499, 1000)).RoundToLong());
        }

        /// <summary>The plan, for a tap on the town's empty plot once the City has come; null for any other acre and before.</summary>
        internal static SheetVm OfPlot(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim) == null || sim.State.Businesses == null ? null : Type(sim);
            if (t == null || !BusinessRules.Unlocked(sim, t)) return null;
            foreach (int p in MallRules.Plot(sim)) if (p == tileId) return Plan(ctx, BusinessRules.Defs(sim).IndexOfType(t.Id), false);
            return null;
        }

        /// <summary>Tapping the town's plot before the City (spec 051 §3.1): kept for a mall.</summary>
        internal static void FillPlot(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim) == null ? null : Type(sim);
            if (t == null) return;
            var s = ctx.Strings;
            bool open = BusinessRules.Unlocked(sim, t);
            string again = ExitSheet.Again(ctx, t); // you sold one less than a year ago (ADR 0373)
            vm.Actions.Add(new ActionVm("mallPlan", s.Get("mall.seePlan"), null, ActionKind.Open, open && again == null, open ? again : s.Get("businesses.locked.city"), null, new SheetRequest("BusinessPlan", BusinessRules.Defs(sim).IndexOfType(t.Id), BusinessWords.PlanArg(false, false))));
        }

        // ---- its page ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            if (b.Status == BusinessStatus.Building)
            {
                vm.Lines.Add(Banner(s.Get("mall.beingBuilt", "n", Int(ctx, t.Mall.OpeningNames)), Tone.Plain));
                vm.Lines.Add(Row(ctx, "mall.land", s.Get("mall.aSeason", "amount", Coins(ctx, MarketRules.Indexed(sim, t.Mall.PlotRent))), id, Land, "field"));
                return;
            }
            if (b.Mall.Dark && !MallRules.Lit(sim))
                vm.Lines.Add(new LineVm(s.Get("mall.dark"), null, Why, id * 100 + Dark) { Banner = true, NoteTone = Tone.Warn, Note = s.Get(PlantRules.Powered(sim) ? "mall.darkSolar" : "mall.darkGrid") });
            long rents = 0, costs = Formatter.WholeCoins(MallRules.CostsThisSeason(sim, b));
            foreach (MallTenant x in b.Mall.Tenants) rents += Formatter.WholeCoins(MallRules.RentThisSeason(sim, b, x));
            long left = rents - costs;
            vm.Lines.Add(new LineVm(null, null)
            {
                Figures = new List<FigureVm>
                {
                    new FigureVm { Label = s.Get("mall.figRents"), Value = Int(ctx, rents), WhyKey = Why, WhyId = id * 100 + Rents },
                    new FigureVm { Label = s.Get("mall.figCosts"), Value = Int(ctx, costs), WhyKey = Why, WhyId = id * 100 + Costs },
                    new FigureVm { Label = s.Get("mall.figLeft"), Value = (left > 0 ? "+" : "") + Int(ctx, left), Tone = left > 0 ? Tone.Good : Tone.Warn, WhyKey = Why, WhyId = id * 100 + Left },
                },
            });
            if (b.Listed)
                vm.Lines.Add(new LineVm(s.Get("earn.forSale"), s.Get(b.Rushed ? "exit.listedRushed" : "exit.listedWait", "left", ctx.Fmt.Duration(System.Math.Max(0, b.CompletesAt - ctx.Now))), "businessSale", b.Id)
                    { Icon = "coin", Action = ActionVm.Open("sellExpand", s.Get("action.see"), new SheetRequest(ExitSheet.Kind, b.Id)) });
            string text = b.Mall.Tenants.Count == 0 ? s.Get("mall.noShops") : s.Get("mall.payLine", "when", Ends(ctx));
            if (b.Reports.Count > 0)
            {
                long was = Formatter.WholeCoins(BusinessBooks.NetProfit(b.Reports[b.Reports.Count - 1]));
                if (was != 0) text += " " + s.Get("earn.last", "amount", (was > 0 ? "+" : "") + Int(ctx, was));
            }
            vm.Lines.Add(Banner(text, b.Mall.Tenants.Count == 0 || left <= 0 ? Tone.Warn : Tone.Good));

            int units = MallRules.Units(sim, b), let = MallRules.LetUnits(sim, b);
            vm.Lines.Add(LineVm.Header(s.Get("mall.shopsHeader", "n", Int(ctx, let), "of", Int(ctx, units))));
            if (let < units)
            {
                int asking = b.Mall.Asking.Count;
                LineVm empty = Named(s.Plural("mall.empty", units - let), asking == 0 ? s.Get(MallRules.AnyWouldCome(sim, b) ? "mall.othersLater" : "mall.nobodyAsks") : s.Plural("mall.ask", asking), id, Empty, "mall");
                if (asking > 0) empty.Action = new ActionVm("mallAsk", s.Get("mall.seeWho"), null, ActionKind.Primary, true, null, null, new SheetRequest(AskKind, id));
                vm.Lines.Add(empty);
            }
            foreach (MallTenant x in b.Mall.Tenants)
            {
                MallTradeDef d = MallRules.Trade(sim, b, x.Trade);
                var row = new LineVm(x.Name, s.Get(d.Anchor ? "mall.rentFixed" : "mall.rentShare", "amount", Coins(ctx, MallRules.RentThisSeason(sim, b, x)), "pct", ctx.Fmt.Percent(t.Mall.RentShare)), TenantWhy, x.Id * 100 + This) { Icon = Icon(x.Trade) };
                if (!x.Open) row.Note = s.Get("mall.movingIn", "time", ctx.Fmt.Duration(System.Math.Max(0, x.OpensAt - ctx.Now)));
                else if (MallRules.LastSeason(sim, x))
                {
                    row.Note = s.Get(MallRules.Leaving(sim, b, x) ? "mall.cannotPay" : x.Ending ? "mall.leaves" : "mall.leaseEnds", "when", Ends(ctx));
                    if (MallRules.Leaving(sim, b, x) || x.Ending) row.NoteTone = Tone.Warn;
                }
                else if (x.Trouble > 0) { row.Note = s.Get("mall.hard"); row.NoteTone = Tone.Warn; }
                row.Action = new ActionVm("tenant:" + x.Id, s.Get("action.see"), null, ActionKind.Secondary, true, null, null, new SheetRequest(TenantKind, x.Id)); // tan: the green one is the empty units'
                vm.Lines.Add(row);
            }
            AddFloor(ctx, vm, b, t);
        }

        private static void AddFloor(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (b.Crewed.Size > 0) return;
            vm.Lines.Add(LineVm.Header(s.Get("mall.building")));
            if (b.Crewed.NextSize >= 0) { vm.Lines.Add(Row(ctx, "mall.floor", s.Get("mall.floorWorks"), b.Id, Works, "mall_1")); return; }
            long id = b.Id, more = t.Crew.Sizes[1].Capacity - t.Crew.Sizes[0].Capacity;
            LineVm row = Row(ctx, "mall.floor", s.Get("mall.floorValue", "n", Int(ctx, more), "amount", Coins(ctx, FloorCost(sim, t))), id, Floor, "mall_1");
            row.Note = s.Get("mall.floorNote", "n", Int(ctx, FloorTakes(sim, t)), "of", Int(ctx, more));
            row.Action = ActionVm.Checked(ctx, "enlarge", s.Get("mall.build"), null, ActionKind.Secondary, at => new EnlargeBusiness(at, id, 1));
            vm.Lines.Add(row);
        }

        private static long FloorCost(Simulation sim, BusinessTypeDef t) { return BusinessRules.Cost(sim, t, -1, 1) - BusinessRules.Cost(sim, t); }

        /// <summary>How many of the second floor's units shops would take today.</summary>
        private static int FloorTakes(Simulation sim, BusinessTypeDef t)
        {
            int n = 0;
            foreach (MallTradeDef x in MallRules.Best(sim, t.Mall, (int)t.Crew.Sizes[1].Capacity)) n += x.Units;
            return System.Math.Max(0, n - (int)t.Crew.Sizes[0].Capacity);
        }

        // ---- who asks ----

        /// <summary>Your shops that a trade would take customers from, each with what it would earn less a season.</summary>
        private static List<KeyValuePair<string, long>> Hurts(ViewContext ctx, MallTradeDef t)
        {
            var list = new List<KeyValuePair<string, long>>();
            foreach (Business b in ctx.Sim.State.Businesses.Businesses)
            {
                if (b.Status != BusinessStatus.Open) continue;
                BusinessTypeDef k = BusinessRules.TypeOf(ctx.Sim, b);
                bool sells = false;
                foreach (ShopKind r in t.Rivals) if (r == k.Kind) sells = true;
                long loss = sells ? MallRules.Loss(ctx.Sim, b) : 0;
                if (loss > 0) list.Add(new KeyValuePair<string, long>(BusinessWords.InSentence(ctx, k), loss));
            }
            return list;
        }

        public static SheetVm Asking(ViewContext ctx, long businessId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Mall == null || b.Status != BusinessStatus.Open) return new SheetVm { Icon = "business", Title = s.Get("reject.UnknownBusiness") };
            int units = MallRules.Units(sim, b), free = units - MallRules.LetUnits(sim, b);
            var vm = new SheetVm { Icon = b.Crewed.Size > 0 ? "mall_1" : "mall", Title = s.Get("mall.askTitle"), Subtitle = s.Get("mall.askLine", "n", Int(ctx, free), "of", Int(ctx, units)) };
            vm.Lines.Add(Banner(s.Get(b.Mall.Asking.Count == 0 ? "mall.askNone" : "mall.askWait"), Tone.Plain));
            foreach (MallName n in b.Mall.Asking)
            {
                MallTradeDef t = MallRules.Trade(sim, b, n.Trade);
                long nameId = n.Id, rent = MallRules.RentNew(sim, b, t);
                var row = new LineVm(n.Name, s.Get(t.Anchor ? "mall.askFixed" : "mall.askShare", "amount", Coins(ctx, rent)), NameWhy, n.Id * 100 + This) { Icon = Icon(n.Trade) };
                string note = s.Get("mall.askNote", "trade", Trade(ctx, n.Trade), "units", t.GroundOnly ? Units(ctx, t, false) : s.Plural("mall.units", t.Units));
                if (t.Crowd > Fixed.Zero) note += ". " + s.Get("mall.brings", "pct", MoreVisitors(ctx, t));
                foreach (KeyValuePair<string, long> h in Hurts(ctx, t)) note += " " + s.Get("mall.hurts", "shop", h.Key, "amount", Coins(ctx, h.Value));
                row.Note = note;
                bool fits = MallRules.Fits(sim, b, t, out _);
                ActionVm act = ActionVm.Checked(ctx, "let:" + n.Id, s.Get("mall.let"), null, ActionKind.Secondary, at => new LetUnit(at, businessId, nameId));
                row.Action = fits ? act : new ActionVm(act.Id, act.Label, null, ActionKind.Secondary, false, s.Get(t.GroundOnly ? "mall.needsGround" : "mall.needsUnits", "n", Int(ctx, t.Units)), null);
                vm.Lines.Add(row);
            }
            return vm;
        }

        // ---- a shop ----

        private static MallTenant Find(Simulation sim, long tenantId, out Business b)
        {
            b = MallRules.Of(sim);
            return b?.Mall.Tenants.Find(x => x.Id == tenantId);
        }

        public static SheetVm Tenant(ViewContext ctx, long tenantId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            MallTenant x = Find(sim, tenantId, out Business b);
            if (x == null) return new SheetVm { Icon = "mall", Title = s.Get("mall.goneTitle"), Subtitle = s.Get("mall.goneLine") };
            MallTradeDef t = MallRules.Trade(sim, b, x.Trade);
            MallDef d = MallRules.Def(sim, b);
            var vm = new SheetVm { Icon = Icon(x.Trade), Title = x.Name, Subtitle = s.Get("mall.askNote", "trade", Trade(ctx, x.Trade), "units", Units(ctx, t, x.Upstairs)) };
            bool last = MallRules.LastSeason(sim, x), leaving = MallRules.Leaving(sim, b, x);
            if (!x.Open) vm.Lines.Add(Banner(s.Get("mall.movingIn", "time", ctx.Fmt.Duration(System.Math.Max(0, x.OpensAt - ctx.Now))), Tone.Plain));
            else if (leaving) vm.Lines.Add(Banner(s.Get(last ? "mall.badNow" : "mall.badLater", "pct", Of(ctx, x.Rent, x.Sales), "limit", ctx.Fmt.Percent(d.TroubleShare), "when", Ends(ctx)), Tone.Warn));
            else if (last && x.Ending) vm.Lines.Add(Banner(s.Get("mall.goes", "when", Ends(ctx)), Tone.Warn));
            else if (last) vm.Lines.Add(Banner(s.Get(x.Answered ? "mall.stays" : "mall.lastSeason", "when", Ends(ctx), "n", Int(ctx, d.LeaseSeasons)), x.Answered ? Tone.Good : Tone.Plain));
            else if (x.Trouble > 0) vm.Lines.Add(Banner(s.Get("mall.hardLine", "pct", Of(ctx, x.Rent, x.Sales), "limit", ctx.Fmt.Percent(d.TroubleShare)), Tone.Warn));

            vm.Lines.Add(LineVm.Header(s.Get("mall.itsRent")));
            vm.Lines.Add(TenantRow(ctx, "mall.thisSeason", Coins(ctx, MallRules.RentThisSeason(sim, b, x)), x, This, "coin"));
            if (x.Rent > 0) vm.Lines.Add(TenantRow(ctx, "mall.lastRent", t.Anchor ? Coins(ctx, x.Rent) : s.Get("mall.ofSales", "amount", Coins(ctx, x.Rent), "pct", Of(ctx, x.Rent, x.Sales)), x, Last, "coin"));
            if (!t.Anchor && x.Open) vm.Lines.Add(TenantRow(ctx, "mall.never", s.Get("mall.aSeason", "amount", Coins(ctx, x.Minimum)), x, Minimum, "coin"));
            if (last && !leaving && !t.Anchor) vm.Lines.Add(TenantRow(ctx, "mall.ifStays", s.Get("mall.aSeason", "amount", Coins(ctx, NewMinimum(sim, b, x))), x, Stays, "coin"));
            vm.Lines.Add(LineVm.Header(s.Get("mall.itsShop")));
            if (x.Sales > 0) vm.Lines.Add(TenantRow(ctx, "mall.sold", Coins(ctx, x.Sales), x, Sold, "business"));
            if (t.Crowd > Fixed.Zero) vm.Lines.Add(new LineVm(s.Get("mall.crowdRow"), s.Get("mall.crowdValue", "pct", MoreVisitors(ctx, t)), TenantWhy, x.Id * 100 + This) { Icon = "population" });
            long after = x.LeaseTo - sim.Period;
            vm.Lines.Add(TenantRow(ctx, "mall.lease", !x.Open ? s.Plural("mall.leaseNew", d.LeaseSeasons) : last ? s.Get("mall.leaseNow", "when", Ends(ctx)) : s.Plural("mall.leaseLeft", after), x, Lease, "deed"));
            vm.Lines.Add(TenantRow(ctx, "mall.jobs", Int(ctx, t.Units * d.JobsPerUnit), x, Jobs, "population"));
            if (last && !leaving)
            {
                long id = b.Id;
                if (!x.Answered || x.Ending) vm.Actions.Add(ActionVm.Checked(ctx, "keepShop", s.Get("mall.keepThem"), null, ActionKind.Primary, at => new AnswerLease(at, id, tenantId, true)));
                if (!x.Ending) vm.Actions.Add(ActionVm.Checked(ctx, "endShop", s.Get("mall.letGo"), null, ActionKind.Secondary, at => new AnswerLease(at, id, tenantId, false)));
            }
            return vm;
        }

        private static LineVm TenantRow(ViewContext ctx, string key, string value, MallTenant x, int row, string icon) { return new LineVm(ctx.Strings.Get(key), value, TenantWhy, x.Id * 100 + row) { Icon = icon }; }

        private static long NewMinimum(Simulation sim, Business b, MallTenant x) { MallDef d = MallRules.Def(sim, b); return Money.MulRate(MallRules.Expected(sim, b, x), d.RentShare * d.MinimumShare); }

        /// <summary>A rent as whole per cent of sales.</summary>
        private static string Of(ViewContext ctx, long rent, long sales) { return ctx.Fmt.Percent(sales <= 0 ? Fixed.Zero : Fixed.FromRatio(rent, sales)); }

        // ---- the cards ----

        internal static void FoundCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, FoundBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Subtitle = s.Get("mall.cardWhere");
            vm.Rows.Add(new ConfirmRowVm(s.Get("hotel.cardBuilding"), Coins(ctx, BusinessRules.Cost(sim, t))));
            if (vm.LoanTaken > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("plan.loan"), "− " + Coins(ctx, vm.LoanTaken)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), Coins(ctx, after.State.Ledger.Cash), total: true));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.land"), s.Get("mall.aSeason", "amount", Coins(ctx, MarketRules.Indexed(sim, t.Mall.PlotRent)))));
        }

        internal static string FoundNote(ViewContext ctx, BusinessTypeDef t) { return ctx.Strings.Plural("confirm.readyDays", t.BuildHours / 24) + " " + ctx.Strings.Get("mall.cardAsk", "n", Int(ctx, t.Mall.OpeningNames)); }

        internal static void EnlargeCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, EnlargeBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Title = s.Get("mall.floorTitle");
            vm.Subtitle = BusinessWords.Name(ctx, t);
            BusinessRules.Projection one = MallRules.Projected(sim, t, 0, 0), two = MallRules.Projected(sim, t, 0, 1);
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.fromWallet"), Coins(ctx, sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.readyIn"), s.Plural("mall.days", t.Crew.Sizes[1].Hours / 24)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.wouldTake"), s.Get("mall.wouldTakeValue", "n", Int(ctx, FloorTakes(sim, t)), "of", Int(ctx, t.Crew.Sizes[1].Capacity - t.Crew.Sizes[0].Capacity))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.rentsThen"), s.Get("mall.fromTo", "from", Coins(ctx, one.Revenue), "to", Coins(ctx, two.Revenue))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.leftThen"), s.Get("mall.fromTo", "from", Coins(ctx, one.Profit), "to", Coins(ctx, two.Profit)), total: true));
        }

        internal static string EnlargeNote(ViewContext ctx, BusinessTypeDef t)
        {
            long empty = t.Crew.Sizes[1].Capacity - t.Crew.Sizes[0].Capacity - FloorTakes(ctx.Sim, t);
            return ctx.Strings.Get("mall.staysOpen") + (empty > 0 ? " " + ctx.Strings.Plural("mall.mayBeEmpty", empty) : "");
        }

        internal static void LetCard(ViewContext ctx, ConfirmCardVm vm, LetUnit c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(c.BusinessId);
            MallName n = b.Mall.Asking.Find(x => x.Id == c.NameId);
            MallTradeDef t = MallRules.Trade(sim, b, n.Trade);
            MallDef d = MallRules.Def(sim, b);
            vm.Title = s.Get("mall.letTitle", "name", n.Name);
            vm.Subtitle = Trade(ctx, n.Trade);
            MallRules.Fits(sim, b, t, out bool up);
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.unitsRow"), Units(ctx, t, up)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.rentRow"), Coins(ctx, MallRules.RentNew(sim, b, t))));
            long loss = 0;
            foreach (KeyValuePair<string, long> h in Hurts(ctx, t)) loss += h.Value;
            if (loss > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("mall.lossRow"), "− " + Coins(ctx, loss)));
            if (t.Crowd > Fixed.Zero) vm.Rows.Add(new ConfirmRowVm(s.Get("mall.othersRow"), s.Get("mall.othersValue", "pct", MoreVisitors(ctx, t))));
            else vm.Rows.Add(new ConfirmRowVm(s.Get("mall.never"), Coins(ctx, Money.MulRate(MallRules.ExpectedNew(sim, b, t), d.RentShare * d.MinimumShare))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.lease"), s.Plural("mall.seasons", d.LeaseSeasons)));
        }

        internal static string LetNote(ViewContext ctx, LetUnit c)
        {
            Simulation sim = ctx.Sim;
            Business b = sim.State.Businesses.Find(c.BusinessId);
            MallTradeDef t = MallRules.Trade(sim, b, b.Mall.Asking.Find(x => x.Id == c.NameId).Trade);
            string note = ctx.Strings.Get("mall.opensTomorrow");
            var names = new List<string>();
            foreach (KeyValuePair<string, long> h in Hurts(ctx, t)) names.Add(ctx.Strings.Get("mall.yours", "shop", h.Key));
            return names.Count == 0 ? note : note + " " + ctx.Strings.Get("mall.shopThere", "n", InHundred(ctx, Fixed.Zero, BusinessRules.TypeOf(sim, b)), "shops", names.Count == 1 ? names[0] : ctx.Strings.Get("mall.and", "a", names[0], "b", names[1]));
        }

        internal static void EndCard(ViewContext ctx, ConfirmCardVm vm, AnswerLease c)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            MallTenant x = Find(sim, c.TenantId, out Business b);
            vm.Title = s.Get("mall.endTitle", "name", x.Name);
            vm.Subtitle = Trade(ctx, x.Trade);
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.endLoses"), Coins(ctx, MallRules.RentAhead(sim, b, x))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.endWhen"), Ends(ctx)));
        }

        // ---- the bell ----

        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            Business b = MallRules.Of(sim);
            if (b == null) return;
            var s = ctx.Strings;
            SheetRequest page = new SheetRequest("Business", b.Id);
            if (b.Mall.Dark && !MallRules.Lit(sim)) list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = s.Get("mall.alertDark"), Action = ActionVm.Open("mall:" + b.Id, s.Get("action.open"), page) });
            foreach (MallTenant x in b.Mall.Tenants)
                if (MallRules.LastSeason(sim, x) && !x.Answered)
                    list.Add(new AlertVm { Level = AlertLevel.Decision, Text = s.Get(MallRules.Leaving(sim, b, x) ? "mall.alertLeaves" : "mall.alertLease", "name", x.Name, "when", Ends(ctx)), Action = ActionVm.Open("tenant:" + x.Id, s.Get("action.see"), new SheetRequest(TenantKind, x.Id)) });
            int free = MallRules.Units(sim, b) - MallRules.LetUnits(sim, b);
            if (free > 0 && b.Mall.Asking.Count > 0) list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get("mall.alertAsk", "units", s.Plural("mall.empty", free)), Action = ActionVm.Open("mallAsk:" + b.Id, s.Get("mall.seeWho"), new SheetRequest(AskKind, b.Id)) });
        }

        /// <summary>The away card's one line for the shops that left the mall, or null.</summary>
        public static LineVm Gone(ViewContext ctx, IReadOnlyList<SimEvent> events)
        {
            var left = new List<TenantLeft>();
            foreach (SimEvent e in events) if (e is TenantLeft l) left.Add(l);
            if (left.Count == 0) return null;
            string text = left.Count == 1 ? Away(ctx, left[0]) : ctx.Strings.Get("mall.awayLeftMany", "names", ProgressSheet.And(ctx, left.ConvertAll(l => l.Name)));
            return new LineVm(ctx.Strings.Get("business.mall"), text, "away", (long)AwayRow.Town) { Icon = "mall" };
        }

        /// <summary>What the card, or the message when you are here, says of a shop that moved in or left.</summary>
        public static string Away(ViewContext ctx, SimEvent e)
        {
            return e is TenantMovedIn m ? ctx.Strings.Get("mall.awayIn", "name", m.Name) : e is TenantLeft l ? ctx.Strings.Get(l.CouldNotPay ? "mall.awayCould" : "mall.awayLeft", "name", l.Name) : ctx.Strings.Get("mall.awayLease", "name", ((LeaseEnding)e).Name);
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            BusinessTypeDef t = Type(sim);
            MallDef d = t.Mall;
            Business b = sim.State.Businesses?.Find(id / 100);
            if (b?.Mall == null || row >= PlanRents && row != Land && row != Dark && row != Works) b = null;
            BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, 0, t.Fee, id / 100 == 1 && b == null ? BusinessWords.LoanFor(sim, t, true) : 0);
            string value = null;
            if (b != null && (row == Rents || row == Costs || row == Left))
            {
                long rents = 0, costs = Formatter.WholeCoins(MallRules.CostsThisSeason(sim, b));
                foreach (MallTenant x in b.Mall.Tenants) rents += Formatter.WholeCoins(MallRules.RentThisSeason(sim, b, x));
                value = Int(ctx, row == Rents ? rents : row == Costs ? costs : rents - costs);
            }
            else if (row == PlanRents) value = Coins(ctx, p.Sales);
            else if (row == Guards) value = Coins(ctx, p.Wage);
            else if (row == Land) value = Coins(ctx, MarketRules.Indexed(sim, d.PlotRent));
            else if (row == Keep) value = Coins(ctx, p.Repairs + p.Depreciation + p.Light);
            else if (row == Interest) value = Coins(ctx, p.Interest);
            else if (row == PlanLeft) value = Coins(ctx, p.Profit);
            else if (row == PlanCost) value = Coins(ctx, p.Cost);
            WhyVm vm = WhyView.Words(ctx, "why.mall.title." + row, value, "why.mall." + row,
                "clothes", ctx.Fmt.Percent(d.ClothingShare), "leisure", ctx.Fmt.Percent(d.LeisureShare), "people", Int(ctx, TreasuryRules.IsOpen(sim) ? TreasuryRules.Residents(sim) : sim.State.Citizens?.Population ?? 0), "each", Coins(ctx, MarketRules.Indexed(sim, d.GuardsPerUnit)),
                "repairs", ctx.Fmt.Percent(t.RepairsShare), "share", ctx.Fmt.Percent(d.RentShare), "names", Int(ctx, d.Names), "take", ctx.Fmt.Percent(d.RivalShare), "open", Int(ctx, t.OpenHour) + ":00", "close", Int(ctx, t.CloseHour) + ":00", "seasons", Int(ctx, t.BuildingLifeSeasons));
            if (row == Left || row == PlanLeft) vm.Footnote = s.Get("why.mall.lesson");
            return vm;
        }

        internal static WhyVm WhyTenant(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            MallTenant x = Find(sim, id / 100, out Business b);
            if (x == null) return WhyView.Words(ctx, "mall.goneTitle", null, "mall.goneLine");
            MallDef d = MallRules.Def(sim, b);
            if (row == This) return Rent(ctx, b, x.Name, MallRules.Trade(sim, b, x.Trade), b.Mall.Tenants.IndexOf(x), MallRules.RentThisSeason(sim, b, x), x.Open ? x.Minimum : 0, b.Mall.Tenants.ConvertAll(y => MallRules.Part(sim, b, y)));
            string value = row == Last ? Coins(ctx, x.Rent) : row == Minimum ? Coins(ctx, x.Minimum) : row == Sold ? Coins(ctx, x.Sales) : row == Stays ? Coins(ctx, NewMinimum(sim, b, x)) : null;
            return WhyView.Words(ctx, "why.mallTenant.title." + row, value, "why.mallTenant." + row, "share", ctx.Fmt.Percent(d.RentShare), "of", ctx.Fmt.Percent(d.MinimumShare), "limit", ctx.Fmt.Percent(d.TroubleShare),
                "jobs", Int(ctx, d.JobsPerUnit), "n", Int(ctx, d.LeaseSeasons), "name", x.Name);
        }

        internal static WhyVm WhyName(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Business b = MallRules.Of(sim);
            MallName n = b?.Mall.Asking.Find(x => x.Id == id / 100);
            if (n == null) return WhyView.Words(ctx, "mall.goneTitle", null, "mall.goneLine");
            MallTradeDef t = MallRules.Trade(sim, b, n.Trade);
            return Rent(ctx, b, n.Name, t, -1, MallRules.RentNew(sim, b, t), 0, null);
        }

        /// <summary>A rent, step by step (spec 051 §3.3): the families' money, the crowd, this shop's part of it, and your share; at = −1 for a shop not here yet, else
        /// <paramref name="parts"/> are the parts of this season each shop here trades.</summary>
        private static WhyVm Rent(ViewContext ctx, Business b, string name, MallTradeDef t, int at, long rent, long minimum, List<Fixed> parts)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            MallDef d = MallRules.Def(sim, b);
            if (t.Anchor) return WhyView.Words(ctx, "why.mallTenant.title.fixed", Coins(ctx, rent), "why.mallTenant.fixed", "name", name, "pct", MoreVisitors(ctx, t));
            var shops = new List<MallTradeDef>();
            foreach (MallTenant x in b.Mall.Tenants) shops.Add(MallRules.Trade(sim, b, x.Trade));
            if (at < 0) { at = shops.Count; shops.Add(t); }
            long all = MallRules.MoneyAhead(sim, d), families = MallRules.MoneyFor(sim, d, 0);
            List<Fixed> weights = MallRules.Weights(d, shops);
            Fixed sum = Fixed.Zero, part = parts == null ? Fixed.One : parts[at];
            for (int i = 0; i < weights.Count; i++) sum += parts == null ? weights[i] : weights[i] * parts[i];
            if (sum < d.FullWeight) sum = d.FullWeight;
            var vm = new WhyVm { Title = s.Get("why.mallTenant.title.rent", "name", name), Value = Coins(ctx, rent) };
            vm.Rows.Add(new WhyRowVm(s.Get("why.mallTenant.families"), Coins(ctx, families), s.Get("why.mallTenant.familiesNote", "clothes", ctx.Fmt.Percent(d.ClothingShare), "leisure", ctx.Fmt.Percent(d.LeisureShare))));
            if (all > families) vm.Rows.Add(new WhyRowVm(s.Get("why.mallTenant.guests"), "+" + Coins(ctx, all - families)));
            for (int i = 0; i < shops.Count; i++)
                if (shops[i].Crowd > Fixed.Zero)
                    vm.Rows.Add(new WhyRowVm(s.Get("why.mallTenant.crowd", "trade", Trade(ctx, shops[i].Id).ToLowerInvariant()), "+" + ctx.Fmt.Percent(parts == null ? shops[i].Crowd : shops[i].Crowd * parts[i]),
                        s.Get(parts == null || parts[i] == Fixed.One ? "why.mallTenant.crowdNote" : "why.mallTenant.crowdPart")));
            int before = 0;
            for (int i = 0; i < at; i++) if (shops[i] == t) before++;
            vm.Rows.Add(new WhyRowVm(s.Get("why.mallTenant.part", "name", name), s.Get("why.mallTenant.partValue", "n", Int(ctx, weights[at].MulRatio(100, 1).RoundToLong()), "of", Int(ctx, sum.MulRatio(100, 1).RoundToLong())), s.Get(before > 0 ? "why.mallTenant.partAgain" : "why.mallTenant.partNote", "trade", Trade(ctx, t.Id).ToLowerInvariant())));
            vm.Rows.Add(new WhyRowVm(s.Get("why.mallTenant.sells", "name", name), Coins(ctx, Money.MulRate(all, MallRules.Crowd(d, shops, false, parts) * weights[at] / sum))));
            vm.Rows.Add(new WhyRowVm(s.Get("why.mallTenant.yours"), s.Get("why.mallTenant.yoursValue", "pct", ctx.Fmt.Percent(d.RentShare)), minimum > 0 ? s.Get("why.mallTenant.yoursNote", "amount", Coins(ctx, minimum)) : null));
            if (part < Fixed.One) vm.Rows.Add(new WhyRowVm(s.Get("why.mallTenant.season"), ctx.Fmt.Percent(part), s.Get("why.mallTenant.seasonNote")));
            vm.Footnote = s.Get("why.mall.lesson");
            return vm;
        }
    }
}
