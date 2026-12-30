using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Text;

namespace Sim.View.Views
{
    /// <summary>The IT firm's pages (spec 051 §3.5, §7, US-355), as Preview 87: before you spend, the plan, its desks and work, and the card when a client walks away.</summary>
    public static class ItSheets
    {
        public const string Why = "itFirm", PlanWhy = "itFirmPlan", CardKind = "ItClient", Place = "it_plot";

        // Rows of its page and its card (the *Why?* id is the business's id × 100 + the row), and those shared with the pages before it stands.
        private const int Pays = 0, Costs = 1, Left = 2, Usual = 3, Lost = 4, Own = 5, Others = 6, Bigger = 7, Desks = 8, Cash = 9, NoPower = 10;

        // Rows of the pages before you spend (the *Why?* id is what is planned × 100 + the row).
        private const int Plot = 20, Graduates = 21, Outsiders = 22, Head = 23, Size = 24, Steady = 25, OwnPay = 26, OthersPay = 27, HeadPay = 28, Power = 29, Rent = 30, Repairs = 31, Wear = 32, Interest = 33, PlanLeft = 34, Building = 35, Ahead = 36, Payback = 37, Hours = 38;

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(Money.RoundToCoin(amount)); }

        private static string Whole(ViewContext ctx, long amount) { return Int(ctx, Money.RoundToCoin(amount) / Money.Coin); }

        private static string Signed(ViewContext ctx, long amount) { return (amount > 0 ? "+" : "") + Coins(ctx, amount); }

        private static LineVm Row(ViewContext ctx, string key, string value, string why, long id, int row, string icon) { return new LineVm(ctx.Strings.Get(key), value, why, id * 100 + row) { Icon = icon }; }

        public static BusinessTypeDef Type(Simulation sim) { foreach (BusinessTypeDef t in BusinessRules.Defs(sim).Types) if (t.IsIt) return t; return null; }

        public static string Picture(BusinessTypeDef t, int size) { return t.Id + MillSheets.PictureSuffix(size); }

        public static string Title(ViewContext ctx, BusinessTypeDef t, int size) { return ctx.Strings.Get("it.title", "name", BusinessWords.Name(ctx, t), "n", Int(ctx, t.Crew.Sizes[size].Capacity)); }

        private static string Ends(ViewContext ctx)
        {
            long S = ctx.Sim.Clock.SecondsPerSeason, left = (ctx.Now / S + 1) * S - ctx.Now;
            return ctx.Fmt.Duration(left);
        }

        /// <summary>"1 season in 5", or "2 seasons in 5" in a recession.</summary>
        private static string Chance(ViewContext ctx, BusinessTypeDef t)
        {
            int n = (int)(ItFirmRules.Chance(ctx.Sim, t.It) * Fixed.FromInt(5) + Fixed.FromRatio(1, 100)).RoundToLong();
            return ctx.Strings.Plural("it.seasonsIn5", System.Math.Max(1, n));
        }

        // What a plan's *Why?* needs to know: its size, who runs it, the loan.
        private static long PlanId(int size, bool self, bool loan) { return size * 4L + (self ? 2 : 0) + (loan ? 1 : 0); }

        // ---- before you spend ----

        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Icon = Picture(t, 1);
            vm.Title = s.Get("it.researchTitle");
            RejectReason lacks = LandUseRules.TownPlotLacks(sim, t);
            LineVm plot = Row(ctx, "it.plot", s.Get(lacks == RejectReason.None ? "it.plotReady" : UtilityRules.Working(sim, UtilityDef.Grid) ? "it.plotWater" : "it.plotGrid"), PlanWhy, 0, Plot, "field");
            plot.Note = s.Get("it.plotNote", "rent", Coins(ctx, MarketRules.Indexed(sim, t.It.PlotRent)));
            if (lacks != RejectReason.None) plot.NoteTone = Tone.Warn;
            vm.Lines.Add(plot);
            if (!SolarRules.Working(sim)) vm.Lines.Add(new LineVm(s.Get("it.noSolar"), null, PlanWhy, NoPower) { Banner = true, NoteTone = Tone.Warn });
            LineVm own = Row(ctx, "it.looking", Int(ctx, LookingNow(ctx, t)), PlanWhy, 0, Graduates, "village_college");
            own.Note = s.Get("it.lookingNote", "wage", Coins(ctx, ItFirmRules.OwnWage(sim, t)));
            vm.Lines.Add(own);
            LineVm others = Row(ctx, "it.others", s.Get("it.aSeasonEach", "wage", Coins(ctx, ItFirmRules.OutsiderWage(sim, t))), PlanWhy, 0, Outsiders, "population");
            others.Note = s.Get("it.othersNote");
            vm.Lines.Add(others);
            vm.Lines.Add(Row(ctx, "it.head", s.Get("it.headValue", "wage", Coins(ctx, BusinessRules.Wage(sim, t))), PlanWhy, 0, Head, "person_hand_f"));
            vm.Lines.Add(LineVm.Header(s.Get("it.sizes")));
            for (int z = 0; z < t.Crew.Sizes.Count; z++)
            {
                int desks = (int)t.Crew.Sizes[z].Capacity;
                BusinessRules.Projection p = ItFirmRules.Projected(sim, t, false, 0, z), all = ItFirmRules.Projected(sim, t, false, 0, z, desks);
                var row = new LineVm(s.Get("it.desks", "n", Int(ctx, desks)), s.Get(p.Profit < 0 ? "it.sizeLoses" : "it.sizeLeaves", "cost", Coins(ctx, p.Cost), "left", Coins(ctx, System.Math.Abs(p.Profit))), PlanWhy, PlanId(z, false, false) * 100 + Size)
                    { Icon = Picture(t, z) };
                if (p.OwnGrams < desks) row.Note = s.Get("it.sizeFull", "left", Coins(ctx, all.Profit));
                row.Action = ActionVm.Open("plan:" + z, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(false, false, z)));
                vm.Lines.Add(row);
            }
            return vm;
        }

        private static int LookingNow(ViewContext ctx, BusinessTypeDef t)
        {
            IReadOnlyList<int> plot = LandUseRules.TownPlot(ctx.Sim, t);
            return plot.Count == 0 ? 0 : ItFirmRules.Looking(ctx.Sim, plot[0]).Count;
        }

        internal static SheetVm Plan(ViewContext ctx, int type, bool self, bool loan, int size)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            string runBlocked = RunOne.Blocked(ctx, "runone.plan");
            if (runBlocked != null) self = false;
            long borrow = BusinessWords.LoanFor(sim, t, loan), id = PlanId(size, self, loan);
            int desks = (int)t.Crew.Sizes[size].Capacity;
            BusinessRules.Projection p = ItFirmRules.Projected(sim, t, self, borrow, size), all = ItFirmRules.Projected(sim, t, self, borrow, size, desks);
            var vm = new SheetVm { Icon = Picture(t, size), Title = s.Get("it.planTitle"), Subtitle = s.Get("it.planLine", "n", Int(ctx, desks)) };
            var who = new LineVm(s.Get("plan.who"), self ? s.Get("plan.whoYou", "role", s.Get("business.role." + t.Worker)) : s.Get("it.planHead"), PlanWhy, id * 100 + Head);
            var other = new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(!self, loan, size));
            who.Action = new ActionVm("who", s.Get("plan.change"), null, ActionKind.Open, runBlocked == null, runBlocked, null, other);
            vm.Lines.Add(who);
            var funding = new LineVm(s.Get("plan.funding"), loan ? s.Get("plan.fundingLoan", "amount", Coins(ctx, borrow)) : s.Get("plan.fundingCash"), "planLoan", BusinessWords.PlanId(type, self, loan, size));
            string refused = loan ? null : BusinessPlanSheet.LoanRefused(ctx, t);
            funding.Action = new ActionVm("funding", s.Get("plan.change"), null, ActionKind.Open, refused == null, refused, null, new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(self, !loan, size)));
            vm.Lines.Add(funding);
            vm.Lines.Add(LineVm.Header(s.Get("it.planSeason")));
            void Add(string label, long amount, int row) { vm.Lines.Add(new LineVm(label, (amount > 0 ? "+" : "") + Coins(ctx, amount), PlanWhy, id * 100 + row)); }
            Add(s.Get("it.planSteady", "n", Int(ctx, desks), "pay", Whole(ctx, MarketRules.Indexed(sim, t.It.SteadyPay))), p.Sales, Steady);
            if (p.OwnGrams > 0) Add(s.Get("it.planOwn", "n", Int(ctx, p.OwnGrams), "wage", Whole(ctx, ItFirmRules.OwnWage(sim, t))), -p.OwnGrams * ItFirmRules.OwnWage(sim, t), OwnPay);
            if (p.AreaGrams > 0) Add(s.Get("it.planOthers", "n", Int(ctx, p.AreaGrams), "wage", Whole(ctx, ItFirmRules.OutsiderWage(sim, t))), -p.AreaGrams * ItFirmRules.OutsiderWage(sim, t), OthersPay);
            if (!self) Add(s.Get("it.planHeadPay"), -BusinessRules.Wage(sim, t), HeadPay);
            Add(s.Get(SolarRules.Working(sim) ? "it.planPowerSolar" : "it.planPower", "pct", ctx.Fmt.Percent(Fixed.One - SolarRules.Rate(sim))), -p.Power, Power);
            Add(s.Get("it.planRent"), -p.Rent, Rent);
            Add(s.Get("it.planRepairs"), -p.Repairs, Repairs);
            Add(s.Get("it.planWear"), -p.Depreciation, Wear);
            if (p.Interest > 0) Add(s.Get("plan.interest"), -p.Interest, Interest);
            vm.Lines.Add(new LineVm(s.Get("it.left"), Signed(ctx, p.Profit), PlanWhy, id * 100 + PlanLeft) { Total = true, NoteTone = p.Profit > 0 ? Tone.Good : Tone.Warn });
            if (self)
            {
                BusinessPlanSheet.HoursOff(sim, t, out int hours, out long value); // what your day there would earn elsewhere (spec 016 §6)
                vm.Lines.Add(new LineVm(s.Get("plan.hours"), s.Get("plan.hoursValue", "hours", Int(ctx, hours), "value", Coins(ctx, value)), PlanWhy, id * 100 + Hours));
            }
            vm.Lines.Add(LineVm.Header(s.Get("plan.money")));
            vm.Lines.Add(new LineVm(s.Get("it.building"), Coins(ctx, p.Cost), PlanWhy, id * 100 + Building));
            vm.Lines.Add(new LineVm(s.Get("it.payAhead"), Coins(ctx, p.Wage), PlanWhy, id * 100 + Ahead));
            vm.Lines.Add(new LineVm(s.Get("plan.payback"), BusinessPlanSheet.Payback(ctx, p), PlanWhy, id * 100 + Payback) { Note = p.OwnGrams < desks ? s.Get("it.paybackFull", "seasons", BusinessPlanSheet.Payback(ctx, all)) : null });
            string tid = t.Id, lender = BusinessRules.Defs(sim).LenderId;
            int term = BusinessRules.Defs(sim).TermSeasons;
            long capital = p.CashNeeded - borrow;
            bool run = self;
            vm.Actions.Add(ActionVm.Checked(ctx, "buildIt", s.Get("mall.build"), Coins(ctx, capital), ActionKind.Primary, at => new FoundBusiness(at, tid, -1, capital, run, loan ? new Financing(lender, borrow, term) : null, -1, size)));
            return vm;
        }

        /// <summary>From the City a tap on the empty plot opens its first page (spec 051 §3.5); null for any other acre and before.</summary>
        internal static SheetVm OfPlot(ViewContext ctx, int tileId)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim) == null || sim.State.Businesses == null ? null : Type(sim);
            if (t == null || !BusinessRules.Unlocked(sim, t)) return null;
            foreach (int p in LandUseRules.TownPlot(sim, t)) if (p == tileId) return BusinessResearchSheet.Build(ctx, BusinessRules.Defs(sim).IndexOfType(t.Id));
            return null;
        }

        /// <summary>Tapping the plot before the City: kept for an IT firm.</summary>
        internal static void FillPlot(ViewContext ctx, SheetVm vm)
        {
            BusinessTypeDef t = BusinessRules.Defs(ctx.Sim) == null ? null : Type(ctx.Sim);
            if (t == null) return;
            bool open = BusinessRules.Unlocked(ctx.Sim, t);
            string again = ExitSheet.Again(ctx, t); // you sold one less than a year ago (ADR 0373)
            vm.Actions.Add(new ActionVm("itPlan", ctx.Strings.Get("mall.seePlan"), null, ActionKind.Open, open && again == null, open ? again : ctx.Strings.Get("businesses.locked.city"), null, new SheetRequest("BusinessResearch", BusinessRules.Defs(ctx.Sim).IndexOfType(t.Id))));
        }

        // ---- its page ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            bool building = b.Status == BusinessStatus.Building;
            if (building) vm.Lines.Add(new LineVm(s.Get("it.beingBuilt"), null) { Banner = true, NoteTone = Tone.Plain, Dim = true });
            else AddFigures(ctx, vm, b);
            AddWork(ctx, vm, b, t);
            int desks = ItFirmRules.Desks(sim, b), own = b.Crewed.Members.Count;
            vm.Lines.Add(LineVm.Header(building ? s.Get("it.whoWill") : s.Get("it.who", "n", Int(ctx, ItFirmRules.People(b)), "of", Int(ctx, desks))));
            LineVm mine = Row(ctx, "it.own", building ? s.Get("it.ownWaiting", "n", Int(ctx, System.Math.Min(desks, ItFirmRules.Looking(sim, b.TileId).Count)), "wage", Coins(ctx, ItFirmRules.OwnWage(sim, t))) : s.Get("it.peopleEach", "n", Int(ctx, own), "wage", Coins(ctx, ItFirmRules.OwnWage(sim, t))), Why, id, Own, "village_college");
            mine.Note = s.Get("it.ownNote");
            vm.Lines.Add(mine);
            bool on = b.It.Bring;
            LineVm others = Row(ctx, on ? "it.bringOn" : "it.bringOff", building || b.It.Outsiders == 0 ? s.Get("it.aSeasonEach", "wage", Coins(ctx, ItFirmRules.OutsiderWage(sim, t))) : s.Get("it.desksEach", "n", Int(ctx, b.It.Outsiders), "wage", Coins(ctx, ItFirmRules.OutsiderWage(sim, t))), Why, id, Others, "population");
            others.Note = s.Get(on ? "it.bringNote" : b.It.Outsiders > 0 ? "it.bringEnding" : "it.bringOffNote");
            others.Action = ActionVm.Checked(ctx, "bring", s.Get(on ? "it.turnOff" : "it.turnOn"), null, ActionKind.Secondary, at => new SetOutsiders(at, id, !on));
            vm.Lines.Add(others);
            vm.Lines.Add(LineVm.Header(s.Get("it.firm")));
        }

        private static void AddFigures(ViewContext ctx, SheetVm vm, Business b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            if (!ItFirmRules.Powered(sim)) vm.Lines.Add(new LineVm(s.Get("it.idle"), null, Why, id * 100 + NoPower) { Banner = true, NoteTone = Tone.Warn, Note = s.Get(PlantRules.Powered(sim) ? "mall.darkSolar" : "mall.darkGrid") });
            ItFirmRules.Ahead a = ItFirmRules.ThisSeason(sim, b);
            long pays = In(a), costs = Out(a), left = pays - costs;
            vm.Lines.Add(new LineVm(null, null)
            {
                Figures = new List<FigureVm>
                {
                    new FigureVm { Label = s.Get("it.figPays"), Value = Int(ctx, pays), WhyKey = Why, WhyId = id * 100 + Pays },
                    new FigureVm { Label = s.Get("mall.figCosts"), Value = Int(ctx, costs), WhyKey = Why, WhyId = id * 100 + Costs },
                    new FigureVm { Label = s.Get("it.left"), Value = (left > 0 ? "+" : "") + Int(ctx, left), Tone = left > 0 ? Tone.Good : Tone.Warn, WhyKey = Why, WhyId = id * 100 + Left },
                },
            });
            if (b.Listed)
                vm.Lines.Add(new LineVm(s.Get("earn.forSale"), s.Get(b.Rushed ? "exit.listedRushed" : "exit.listedWait", "left", ctx.Fmt.Duration(System.Math.Max(0, b.CompletesAt - ctx.Now))), "businessSale", b.Id)
                    { Icon = "coin", Action = ActionVm.Open("sellExpand", s.Get("action.see"), new SheetRequest(ExitSheet.Kind, b.Id)) });
            int people = ItFirmRules.People(b);
            string text = people == 0 ? s.Get(CrewRules.Paid(sim, b) ? "it.nobody" : "it.unpaid") : b.It.Left ? s.Get("it.clientLeft", "desks", s.Plural("it.onProjects", ItFirmRules.OnProjects(b, b.It.Projects)), "when", Ends(ctx)) : s.Get("it.payLine", "when", Ends(ctx));
            vm.Lines.Add(new LineVm(text, null) { Banner = true, NoteTone = people == 0 || b.It.Left || left <= 0 ? Tone.Warn : Tone.Good });
        }

        /// <summary>How many desks do projects from the next close, and what a usual season and a bad one then leave.</summary>
        private static void AddWork(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            long id = b.Id;
            int desks = ItFirmRules.Desks(ctx.Sim, b), set = b.It.NextProjects;
            vm.Lines.Add(LineVm.Header(s.Get(b.Status == BusinessStatus.Building ? "it.workFirst" : "it.work")));
            vm.Lines.Add(new LineVm(s.Get("it.workNote"), null) { Dim = true });
            var picks = new List<ActionVm>();
            foreach (int n in Choices(desks, set))
            {
                int projects = n;
                picks.Add(ShopSheet.Pick("desks:" + n, n == 0 ? s.Get("it.none") : n == desks ? s.Get("it.all", "n", Int(ctx, n)) : Int(ctx, n), null, at => new SetDesks(at, id, projects)));
            }
            bool managed = ManagerSheet.Sets(ctx, b);
            vm.Lines.Add(new LineVm(managed ? s.Get("it.onProjectsRow") : null, managed ? set == 0 ? s.Get("it.none") : set == desks ? s.Get("it.all", "n", Int(ctx, set)) : Int(ctx, set) : null, Why, id * 100 + Desks) { Tabs = picks, TabOn = "desks:" + set });
            ItFirmRules.Ahead usual = ItFirmRules.Next(ctx.Sim, b, set, false);
            LineVm good = Row(ctx, "it.usual", s.Get("it.leftOver", "amount", SignedInt(ctx, In(usual) - Out(usual))), Why, id, Usual, "coin");
            good.Note = s.Get("it.usualNote", "pays", ctx.Fmt.Coins(In(usual) * Money.Coin));
            vm.Lines.Add(good);
            if (set == 0) return;
            ItFirmRules.Ahead bad = ItFirmRules.Next(ctx.Sim, b, set, true);
            LineVm lost = Row(ctx, "it.lost", s.Get("it.leftOver", "amount", SignedInt(ctx, In(bad) - Out(bad))), Why, id, Lost, "coin");
            lost.Note = s.Get("it.lostNote", "chance", Chance(ctx, t), "desks", s.Plural("it.theDesks", set));
            lost.NoteTone = Tone.Warn;
            vm.Lines.Add(lost);
        }

        /// <summary>None, a quarter, a half, three quarters and all of the desks, with the number in use if a smaller firm left another.</summary>
        internal static List<int> Choices(int desks, int set)
        {
            var list = new List<int>();
            for (int k = 0; k <= 4; k++) list.Add((desks * k + 2) / 4);
            if (!list.Contains(set)) { list.Add(set); list.Sort(); }
            return list;
        }

        // Whole coins a part, so the rows under a *Why?* add up to its figure.
        private static long W(long amount) { return Formatter.WholeCoins(amount); }

        private static long In(ItFirmRules.Ahead a) { return W(a.Steady) + W(a.Projects); }

        private static long Out(ItFirmRules.Ahead a) { return W(a.Own) + W(a.Others) + W(a.Head) + W(a.Power) + W(a.Plot) + W(a.Repairs) + W(a.Wear) + W(a.Interest); }

        private static string SignedInt(ViewContext ctx, long coins) { return (coins > 0 ? "+" : "") + Int(ctx, coins); }

        /// <summary>Make it bigger, under the firm's money.</summary>
        internal static void AddBigger(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            long id = b.Id;
            int next = b.Crewed.Size + 1;
            if (b.Status != BusinessStatus.Open) return;
            if (b.Crewed.NextSize >= 0) { vm.Lines.Add(new LineVm(s.Get("it.growing", "n", Int(ctx, t.Crew.Sizes[b.Crewed.NextSize].Capacity)), null, Why, id * 100 + Bigger) { Icon = Picture(t, b.Crewed.NextSize) }); return; }
            if (next >= t.Crew.Sizes.Count) return;
            var row = new LineVm(s.Get("it.bigger", "n", Int(ctx, t.Crew.Sizes[next].Capacity)), Coins(ctx, BusinessRules.Cost(ctx.Sim, t, -1, next) - BusinessRules.Cost(ctx.Sim, t, -1, b.Crewed.Size)), Why, id * 100 + Bigger) { Icon = Picture(t, next) };
            row.Note = s.Get(next == 2 ? "it.biggerBlock" : "it.biggerNote");
            row.Action = ActionVm.Checked(ctx, "enlarge", s.Get("mall.build"), null, ActionKind.Secondary, at => new EnlargeBusiness(at, id, next));
            vm.Lines.Add(row);
        }

        // ---- the cards ----

        internal static void FoundCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, FoundBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Subtitle = Title(ctx, t, c.Size);
            long building = BusinessRules.Cost(sim, t, -1, c.Size);
            vm.Rows.Add(new ConfirmRowVm(s.Get("it.building"), Coins(ctx, building)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("it.payAhead"), Coins(ctx, c.Capital + vm.LoanTaken - building)));
            if (vm.LoanTaken > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("plan.loan"), "− " + Coins(ctx, vm.LoanTaken)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), Coins(ctx, after.State.Ledger.Cash), total: true));
        }

        internal static string FoundNote(ViewContext ctx, BusinessTypeDef t) { return ctx.Strings.Plural("confirm.readyDays", t.BuildHours / 24) + " " + ctx.Strings.Get("it.cardNote"); }

        internal static void EnlargeCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, EnlargeBusiness c, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Title = s.Get("it.biggerQ", "n", Int(ctx, t.Crew.Sizes[c.Size].Capacity));
            vm.Subtitle = Title(ctx, t, b.Crewed.Size);
            vm.Rows.Add(new ConfirmRowVm(s.Get("mall.fromWallet"), Coins(ctx, sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), Coins(ctx, after.State.Ledger.Cash), total: true));
            BusinessRules.Projection p = ItFirmRules.Projected(sim, t, b.Worker == WorkerKind.Founder, 0, c.Size);
            vm.Rows.Add(new ConfirmRowVm(s.Get("it.biggerPay"), Coins(ctx, p.Wage)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("it.biggerLeaves"), Signed(ctx, p.Profit)));
        }

        internal static string EnlargeNote(ViewContext ctx, BusinessTypeDef t) { return ctx.Strings.Plural("confirm.readyDays", t.BuildHours / 24) + " " + ctx.Strings.Get("it.biggerCard"); }

        /// <summary>The card when a client has walked away (Preview 87): what this season will bring, and what it means for the firm's cash; null once it no longer stands.</summary>
        public static SheetVm Card(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(id);
            if (b?.It == null || b.Status != BusinessStatus.Open || !b.It.Left) return null;
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            ItFirmRules.Ahead a = ItFirmRules.ThisSeason(sim, b);
            b = sim.State.Businesses.Find(id);
            var vm = new SheetVm { Icon = Picture(t, b.Crewed.Size), Title = s.Get("it.cardTitle"), Subtitle = Title(ctx, t, b.Crewed.Size) };
            vm.Lines.Add(new LineVm(s.Get("it.cardLine", "desks", s.Plural("it.onProjects", ItFirmRules.OnProjects(b, b.It.Projects))), null) { Banner = true, NoteTone = Tone.Warn });
            LineVm pays = Row(ctx, "it.cardPays", ctx.Fmt.Coins(In(a) * Money.Coin), Why, id, Pays, "coin");
            pays.Note = s.Get("it.cardPaysNote", "pays", ctx.Fmt.Coins(In(ItFirmRules.ThisSeason(sim, b, true)) * Money.Coin));
            vm.Lines.Add(pays);
            vm.Lines.Add(Row(ctx, "mall.figCosts", ctx.Fmt.Coins(Out(a) * Money.Coin), Why, id, Costs, "population"));
            LineVm left = Row(ctx, "it.left", ctx.Fmt.Coins((In(a) - Out(a)) * Money.Coin), Why, id, Left, "coin");
            vm.Lines.Add(left);
            LineVm cash = Row(ctx, "it.cash", Coins(ctx, b.Ledger.Cash), Why, id, Cash, "coin");
            long after = AfterNextPay(sim, b, a);
            cash.Note = after >= 0 ? s.Get("it.cashEnough", "left", Coins(ctx, after)) : s.Get(-after <= BusinessBooks.OverdraftLimit(sim, b) ? "it.cashShort" : "it.cashGone", "short", Coins(ctx, -after));
            if (after < 0) cash.NoteTone = Tone.Warn;
            vm.Lines.Add(cash);
            vm.Actions.Add(new ActionVm(AlmanacSheet.CloseId, s.Get("action.close"), null, ActionKind.Secondary, true, null, null));
            vm.Actions.Add(ActionVm.Open("itFirm", s.Get("it.open"), new SheetRequest("Business", id)));
            return vm;
        }

        // The firm's cash once this season's clients have paid, its costs, its loan's payment and its overdraft are met and the next season's pay is out.
        private static long AfterNextPay(Simulation sim, Business b, ItFirmRules.Ahead a)
        {
            ItFirmRules.Ahead next = ItFirmRules.Next(sim, b, b.It.NextProjects, false);
            Loan loan = BusinessBooks.LoanOf(sim, b);
            return b.Ledger.Cash - BusinessBooks.Overdrawn(b) + a.Pays - a.Power - a.Plot - a.Repairs - next.Own - next.Others - next.Head - (loan == null ? 0 : Repay.NextPayment(sim, loan));
        }

        // ---- the bell and the away card ----

        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Business b = ItFirmRules.Of(ctx.Sim);
            if (b == null) return;
            var s = ctx.Strings;
            if (b.It.Idle && !ItFirmRules.Powered(ctx.Sim)) list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = s.Get("it.alertIdle"), Action = ActionVm.Open("it:" + b.Id, s.Get("action.open"), new SheetRequest("Business", b.Id)) });
            if (b.It.Left) list.Add(new AlertVm { Level = AlertLevel.Info, Text = s.Get("it.alertLeft"), Action = ActionVm.Open("itClient:" + b.Id, s.Get("action.see"), new SheetRequest(CardKind, b.Id)) });
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            Business b = sim.State.Businesses?.Find(id / 100);
            if (b?.It == null) return WhyView.Words(ctx, "business.it_firm", null, "why.it.gone");
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            if (row <= Left)
            {
                ItFirmRules.Ahead a = ItFirmRules.ThisSeason(sim, b);
                var now = new WhyVm { Title = s.Get("why.it.title." + row), Value = ctx.Fmt.Coins((row == Pays ? In(a) : row == Costs ? Out(a) : In(a) - Out(a)) * Money.Coin) };
                if (row != Costs) Work(ctx, now, b, t, a, ItFirmRules.People(b) - ItFirmRules.OnProjects(b, b.It.Projects), ItFirmRules.OnProjects(b, b.It.Projects), b.It.Left);
                if (row != Pays)
                {
                    Part(ctx, now, "why.it.payOut", -a.Own, s.Get("why.it.payOutNote"));
                    Rest(ctx, now, t, a);
                }
                now.Footnote = s.Get("why.it.lesson");
                return now;
            }
            if (row == Usual || row == Lost)
            {
                ItFirmRules.Ahead a = ItFirmRules.Next(sim, b, b.It.NextProjects, row == Lost);
                var vm = new WhyVm { Title = s.Get("why.it.title." + row), Value = SignedCoins(ctx, In(a) - Out(a)) };
                long own = a.Own / ItFirmRules.OwnWage(sim, t), others = a.Others / ItFirmRules.OutsiderWage(sim, t);
                int people = (int)(own + others), on = System.Math.Min(b.It.NextProjects, people);
                Work(ctx, vm, b, t, a, people - on, on, row == Lost);
                Part(ctx, vm, "why.it.people", -(a.Own + a.Others), s.Get("why.it.peopleNote", "own", Int(ctx, own), "ownWage", Coins(ctx, ItFirmRules.OwnWage(sim, t)), "others", Int(ctx, others), "othersWage", Coins(ctx, ItFirmRules.OutsiderWage(sim, t))));
                if (a.Head > 0) Part(ctx, vm, "why.it.head", -a.Head, null);
                Rest(ctx, vm, t, a);
                vm.Footnote = s.Get("why.it.lesson");
                return vm;
            }
            string value = row == Own ? Int(ctx, b.Crewed.Members.Count) : row == Others ? Int(ctx, b.It.Outsiders) : row == Desks ? Int(ctx, b.It.NextProjects) : row == Cash ? Coins(ctx, b.Ledger.Cash) : null;
            return WhyView.Words(ctx, "why.it.title." + row, value, "why.it." + row, Args(ctx, t));
        }

        private static string SignedCoins(ViewContext ctx, long coins) { return (coins > 0 ? "+" : "") + ctx.Fmt.Coins(coins * Money.Coin); }

        private static void Part(ViewContext ctx, WhyVm vm, string key, long amount, string note)
        {
            long coins = W(amount);
            vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key), (coins > 0 ? "+" : "") + Int(ctx, coins), note));
        }

        private static void Work(ViewContext ctx, WhyVm vm, Business b, BusinessTypeDef t, ItFirmRules.Ahead a, int steady, int projects, bool lost)
        {
            var s = ctx.Strings;
            if (steady > 0 || a.Steady > 0) vm.Rows.Add(new WhyRowVm(s.Plural("why.it.steady", steady), "+" + Int(ctx, W(a.Steady)), s.Get("why.it.steadyNote", "pay", Coins(ctx, MarketRules.Indexed(ctx.Sim, t.It.SteadyPay)))));
            if (projects > 0) vm.Rows.Add(new WhyRowVm(s.Plural("why.it.projects", projects), (a.Projects > 0 ? "+" : "") + Int(ctx, W(a.Projects)), s.Get(lost ? "why.it.projectsLost" : "why.it.projectsNote", "pay", Coins(ctx, MarketRules.Indexed(ctx.Sim, t.It.ProjectPay)))));
            Fixed output = ItFirmRules.Output(ctx.Sim, b);
            if (output != Fixed.One) vm.Rows.Add(new WhyRowVm(s.Get(output > Fixed.One ? "why.it.headMore" : "why.it.headLess"), ctx.Fmt.Percent(output), s.Get("why.it.headNote")));
        }

        private static void Rest(ViewContext ctx, WhyVm vm, BusinessTypeDef t, ItFirmRules.Ahead a)
        {
            var s = ctx.Strings;
            Part(ctx, vm, "why.it.power", -a.Power, s.Get(SolarRules.Working(ctx.Sim) ? "why.it.powerSolar" : "why.it.powerNote", "each", Coins(ctx, MarketRules.Indexed(ctx.Sim, t.It.PowerPerDesk)), "pct", ctx.Fmt.Percent(Fixed.One - SolarRules.Rate(ctx.Sim))));
            Part(ctx, vm, "why.it.plot", -a.Plot, s.Get("why.it.plotNote"));
            Part(ctx, vm, "why.it.repairs", -a.Repairs, null);
            Part(ctx, vm, "why.it.wear", -a.Wear, null);
            if (a.Interest > 0) Part(ctx, vm, "why.it.interest", -a.Interest, s.Get("why.it.interestNote"));
        }

        private static string[] Args(ViewContext ctx, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            ItFirmDef d = t.It;
            return new[]
            {
                "own", Coins(ctx, ItFirmRules.OwnWage(sim, t)), "others", Coins(ctx, ItFirmRules.OutsiderWage(sim, t)), "steady", Coins(ctx, MarketRules.Indexed(sim, d.SteadyPay)), "projects", Coins(ctx, MarketRules.Indexed(sim, d.ProjectPay)),
                "power", Coins(ctx, MarketRules.Indexed(sim, d.PowerPerDesk)), "rent", Coins(ctx, MarketRules.Indexed(sim, d.PlotRent)), "chance", Chance(ctx, t), "repairs", ctx.Fmt.Percent(t.RepairsShare), "open", Int(ctx, t.OpenHour) + ":00", "close", Int(ctx, t.CloseHour) + ":00",
                "building", Int(ctx, t.BuildingLifeSeasons), "equipment", Int(ctx, t.EquipmentLifeSeasons), "wage", Coins(ctx, BusinessRules.Wage(sim, t)),
            };
        }

        internal static WhyVm WhyPlan(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = Type(sim);
            int row = (int)(id % 100), plan = (int)(id / 100), size = plan / 4;
            bool self = (plan & 2) != 0, loan = (plan & 1) != 0;
            BusinessRules.Projection p = ItFirmRules.Projected(sim, t, self, BusinessWords.LoanFor(sim, t, loan), size);
            string value = row == Graduates ? Int(ctx, LookingNow(ctx, t)) : row == Outsiders ? Coins(ctx, ItFirmRules.OutsiderWage(sim, t)) : row == Head || row == HeadPay ? Coins(ctx, self ? 0 : BusinessRules.Wage(sim, t)) : row == Size || row == PlanLeft ? Signed(ctx, p.Profit)
                : row == Steady ? Coins(ctx, p.Sales) : row == OwnPay ? Coins(ctx, p.OwnGrams * ItFirmRules.OwnWage(sim, t)) : row == OthersPay ? Coins(ctx, p.AreaGrams * ItFirmRules.OutsiderWage(sim, t)) : row == Power ? Coins(ctx, p.Power) : row == Rent || row == Plot ? Coins(ctx, p.Rent)
                : row == Repairs ? Coins(ctx, p.Repairs) : row == Wear ? Coins(ctx, p.Depreciation) : row == Interest ? Coins(ctx, p.Interest) : row == Building ? Coins(ctx, p.Cost) : row == Ahead ? Coins(ctx, p.Wage) : row == Payback ? BusinessPlanSheet.Payback(ctx, p) : null;
            WhyVm vm = WhyView.Words(ctx, "why.it.title." + row, value, "why.it." + row, Args(ctx, t));
            if (row == PlanLeft || row == Size || row == Payback) vm.Footnote = ctx.Strings.Get("why.it.lesson");
            return vm;
        }
    }
}
