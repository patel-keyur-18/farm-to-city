using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// <em>Town treasury</em> (spec 021 §7, ADR 0108; the first page ADR 0320): the town's second wallet. The line under the title says it is not yours; the tabs;
    /// what a season brings, costs and leaves; the next close in a sentence; then every source and department. A view: it reads the state and changes nothing.
    /// </summary>
    public static class TreasurySheet
    {
        public const string Kind = "Treasury";
        public const string GiveKind = "TreasuryGive";
        public const string BooksKind = "TreasuryBooks";
        public const string StatementKind = "TreasuryStatement";
        public const string BudgetKind = "TreasuryBudget";
        public const string BudgetTab = "budget", SeasonTab = "season", LifeTab = TownLifeSheet.Tab;

        /// <summary>The department's name ("Council's office").</summary>
        public static string Department(ViewContext ctx, int dept)
        {
            return ctx.Strings.Get("dept." + ctx.Sim.Config.Game.Treasury.Departments[dept].Id);
        }

        public static SheetVm Build(ViewContext ctx, string tab = null)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("treasury.title"), Subtitle = s.Get("treasury.subtitle", "season", ReportSheet.PeriodName(ctx, sim.Period)) };
            if (!TreasuryRules.IsOpen(sim)) return vm;
            TreasuryState st = TreasuryRules.State(sim);

            // The tabs under the title and one line of buttons under the rows, on every tab (Preview 62, the owner's choice A, ADR 0320).
            tab = tab ?? SeasonTab;
            bool unseen = st.Window != BudgetWindow.None && !st.WindowSeen;
            vm.Tab = "tab:" + tab;
            vm.Tabs = new List<ActionVm>
            {
                ActionVm.Open("tab:" + SeasonTab, s.Get("treasury.tabSeason"), new SheetRequest(Kind, 0, SeasonTab)),
                ActionVm.Open("tab:" + BudgetTab, s.Get(unseen ? "treasury.tabBudgetNew" : "treasury.tabBudget"), new SheetRequest(Kind, 0, BudgetTab)),
            };
            if (TownLifeRules.On(sim)) vm.Tabs.Add(ActionVm.Open("tab:" + LifeTab, s.Get("treasury.tabLife"), new SheetRequest(Kind, 0, LifeTab))); // spec 026 §7: from the Township
            if (TownDebtRules.On(sim)) vm.Tabs.Add(ActionVm.Open("tab:" + DebtTab, s.Get("treasury.tabDebt"), new SheetRequest(Kind, 0, DebtTab))); // spec 040 §7: from the Town
            vm.WideActions = true;
            vm.Actions.Add(ActionVm.Open("taxes", s.Get("treasury.taxes"), new SheetRequest(TaxSheet.Kind, 0)));
            vm.Actions.Add(Quiet("books", s.Get("treasury.books"), new SheetRequest(BooksKind, 0)));
            vm.Actions.Add(Quiet("give", s.Get("treasury.give"), new SheetRequest(GiveKind, 0)));

            ElectionSheet.Conduct(ctx, vm);
            if (tab == DebtTab) DebtSheet.Tab(ctx, vm);
            else if (tab == LifeTab) TownLifeSheet.Rows(ctx, vm);
            else if (tab == BudgetTab) BudgetRows(ctx, vm, st, TreasuryRules.Forecast(sim));
            else SeasonRows(ctx, vm, st);
            return vm;
        }

        private static ActionVm Quiet(string id, string label, SheetRequest opens) { return new ActionVm(id, label, null, ActionKind.Secondary, true, null, null, opens); }

        /// <summary>
        /// <em>This season</em> (Preview 62, ADR 0320): what a season brings, what it costs and what is left, a sentence on the next close, then a row for every source and
        /// every department, so the rows add up to the figures over them. What comes once (a gift, a work) stands apart and is in no season figure.
        /// </summary>
        private static void SeasonRows(ViewContext ctx, SheetVm vm, TreasuryState st)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            TreasuryRules.SeasonIncome income = TreasuryRules.Income(sim);
            long comes = Comes(income), goes = Goes(sim, f), left = comes - goes;
            vm.Lines.Add(new LineVm(null, null)
            {
                Figures = new List<FigureVm>
                {
                    new FigureVm { Label = s.Get("treasury.comesIn"), Value = ctx.Fmt.Amount(comes), WhyKey = "treasuryIn" },
                    new FigureVm { Label = s.Get("treasury.goesOut"), Value = ctx.Fmt.Amount(goes), WhyKey = "treasuryDue" },
                    new FigureVm { Label = s.Get(left < 0 ? "treasury.loses" : "treasury.leftOver"), Value = (left > 0 ? "+" : "") + ctx.Fmt.Amount(System.Math.Abs(left)), Tone = left < 0 ? Tone.Warn : Tone.Good, WhyKey = "treasuryLeft" },
                },
            });
            vm.Lines.Add(new LineVm(CloseSentence(ctx, f, income, out Tone tone), null) { Banner = true, NoteTone = tone });
            LineVm small = EnlargeSheet.TreasuryRow(ctx); // spec 047 §3.5, Preview 77
            if (small != null) vm.Lines.Add(small);
            AdvisorVm planner = (tone == Tone.Warn ? AdvisorWords.PlannerOnMoney(ctx, f, income) : null) ?? AdvisorWords.Planner(ctx); // in trouble she speaks of the trouble (B3), else of the last close
            if (planner != null) vm.Lines.Add(new LineVm(planner.Text, null) { Advisor = planner });

            vm.Lines.Add(LineVm.Header(s.Get("treasury.inHead"), ctx.Fmt.Coins(comes)));
            DebtSheet.AddWaiting(ctx, vm);
            TreasuryRules.GrantsNow(sim, out long untied, out long tied, out long withheld);
            bool back = income.Untied == 0 && untied > 0; // the town is rich, or an inquiry holds this close's grant
            int residents = TreasuryRules.Residents(sim);
            vm.Lines.Add(new LineVm(s.Get("treasury.untied"), back ? s.Get("debt.heldBack") : ctx.Fmt.Coins(untied), "treasuryUntied", 0)
                { Note = residents == 0 ? null : s.Get("treasury.untiedNote", "each", ctx.Fmt.Coins(untied / residents), "n", ctx.Fmt.Integer(residents)), Dim = back });
            if (tied == 0 && withheld > 0)
                vm.Lines.Add(new LineVm(s.Get("treasury.tied"), s.Get("treasury.tiedMore", "amount", ctx.Fmt.Coins(withheld)), "treasuryTied", 0) { Note = s.Get("treasury.tiedWithheld"), Dim = true });
            else vm.Lines.Add(new LineVm(s.Get("treasury.tied"), back ? s.Get("debt.heldBack") : ctx.Fmt.Coins(tied), "treasuryTied", 0) { Dim = back });
            ConflictSheet.HeldRow(ctx, vm); // spec 041 §3.9: the inquiry's held grant
            if (back && vm.Lines[vm.Lines.Count - 1].WhyKey == ConflictSheet.HeldWhy) vm.Lines[vm.Lines.Count - 1].Dim = true; // held at this close: not in the total
            if (income.AdvanceTaken > 0) vm.Lines.Add(new LineVm(s.Get("treasury.advanceTaken"), ctx.Fmt.Coins(-income.AdvanceTaken), DebtSheet.Why, DebtSheet.Advance));
            if (income.House > 0)
                vm.Lines.Add(new LineVm(s.Get("tax.house"), ctx.Fmt.Coins(income.House), "taxHouse", 0) { Note = s.Get(income.HouseBuilders > 0 ? "treasury.houseNoteBuilders" : "treasury.houseNote", "you", ctx.Fmt.Amount(income.HouseYou), "builders", ctx.Fmt.Amount(income.HouseBuilders), "village", ctx.Fmt.Amount(income.HouseVillage)) });
            if (income.Business > 0)
                vm.Lines.Add(new LineVm(s.Get("tax.business"), ctx.Fmt.Coins(income.Business), "taxBusiness", 0) { Note = s.Get("treasury.businessNote", "you", ctx.Fmt.Amount(income.BusinessYou), "shops", ctx.Fmt.Amount(income.BusinessShops)) });
            if (income.Market > 0)
                vm.Lines.Add(new LineVm(s.Get("tax.market"), ctx.Fmt.Coins(income.Market), "taxMarket", 0) { Note = s.Get("treasury.businessNote", "you", ctx.Fmt.Amount(income.MarketYou), "shops", ctx.Fmt.Amount(income.MarketShops)) });
            BillViews.Treasury(ctx, vm.Lines, income.Bills, income.Light); // spec 045 §7, with the evening light of your businesses (spec 049 §3.10)
            SolarSheet.Treasury(ctx, vm.Lines, income.Solar);
            if (income.Rents > 0) vm.Lines.Add(new LineVm(s.Get("treasury.rents"), ctx.Fmt.Coins(income.Rents), "treasuryRents", 0) { Note = s.Get("treasury.rentsNote") });
            if (income.Highway > 0) vm.Lines.Add(new LineVm(s.Get("treasury.highway"), ctx.Fmt.Coins(income.Highway), HighwaySheet.Why, HighwaySheet.Fee));
            if (income.Waste > 0) vm.Lines.Add(new LineVm(s.Get("treasury.waste"), ctx.Fmt.Coins(income.Waste), UtilitySheet.Why, UtilityDef.Recycling * 100 + UtilitySheet.Earns));

            vm.Lines.Add(LineVm.Header(s.Get("treasury.outHead"), ctx.Fmt.Coins(goes)));
            long debts = TownDebtRules.On(sim) ? TownDebtRules.DebtCost(sim) : 0;
            if (debts > 0) vm.Lines.Add(new LineVm(s.Get("treasury.debts"), ctx.Fmt.Coins(debts), DebtSheet.Why, DebtSheet.Room) { Note = s.Get("treasury.debtsNote") });
            var idle = new List<string>();
            for (int i = 0; i < TreasuryState.Departments; i++)
            {
                if (f.Needs[i] == 0) { idle.Add(Department(ctx, i)); continue; }
                int service = (int)(st.Condition[i] * Fixed.FromInt(100)).FloorToLong();
                bool capped = TreasuryRules.Def(sim).Departments[i].Id == "health" && service < 100 && UtilityRules.On(sim) && st.Condition[i] >= UtilityRules.HealthCap(sim);
                vm.Lines.Add(new LineVm(Department(ctx, i), ctx.Fmt.Coins(f.Needs[i]), "treasuryDept", i)
                    { Note = s.Get(capped ? "treasury.deptNoteDrains" : "treasury.deptNote", "what", Pays(ctx, i), "pct", ctx.Fmt.Integer(service)), NoteTone = service < 50 ? Tone.Warn : Tone.Plain });
            }
            if (idle.Count > 0) vm.Lines.Add(new LineVm(s.Get("treasury.nothingYet"), null) { Note = string.Join(", ", idle), Dim = true });

            foreach (LineVm l in vm.Lines) l.ValueRight = l.Action == null;
            RepairViews.Coming(ctx, vm); // spec 046 §7

            // Once only, and in none of the figures above.
            long gifts = -st.Ledger.Balance(Account.GiftsFromFounder);
            int at = vm.Lines.Count;
            if (gifts != 0) vm.Lines.Add(new LineVm(s.Get("treasury.gifts"), ctx.Fmt.Coins(gifts), "treasuryGifts", 0));
            foreach (Account a in new[] { Account.StartUpGrant, Account.RegionalGrants, Account.Fees, Account.LandUseFees })
                if (st.Ledger.Balance(a) != 0) vm.Lines.Add(new LineVm(s.Get("treasury.once." + a), ctx.Fmt.Coins(-st.Ledger.Balance(a)), "treasuryGifts", (long)a));
            TenderSheet.BooksRow(ctx, vm); // spec 041 §3.8: works your firm built by tender, disclosed
            if (vm.Lines.Count > at) vm.Lines.Insert(at, LineVm.Header(s.Get("treasury.onceHead")));
        }

        /// <summary>A season's money in and out as the page adds it up: each row in whole coins, so the rows, the totals and what is left agree to the coin.</summary>
        internal static long Comes(TreasuryRules.SeasonIncome r)
        {
            long sum = 0;
            foreach (long v in new[] { r.Untied, r.Tied, r.Held, -r.AdvanceTaken, r.House, r.Business, r.Market, r.Highway, r.Rents, r.Waste, r.Bills.Power + r.Light, r.Solar, r.Bills.Water }) sum += Money.RoundToCoin(v);
            return sum;
        }

        internal static long Goes(Simulation sim, TreasuryRules.CloseForecast f)
        {
            long sum = TownDebtRules.On(sim) ? Money.RoundToCoin(TownDebtRules.DebtCost(sim)) : 0;
            foreach (long v in f.Needs) sum += Money.RoundToCoin(v);
            return sum;
        }

        /// <summary>A line's name; the watchman's say how many they pay for when there are several, and that the posts are the police station's once it is open (ADR 0380).</summary>
        internal static string LineName(ViewContext ctx, LineDef l)
        {
            var s = ctx.Strings;
            if (l.Civic == CivicDef.Watchman)
            {
                bool posts = l.Requires == LineRequires.CivicBuilt;
                int n = posts ? WatchPostRules.Built(ctx.Sim) : WatchPostRules.Staffed(ctx.Sim);
                if (posts && StationRules.IsOpen(ctx.Sim, StationRules.Police)) return s.Plural("watch.lineOutposts", n);
                if (n > 1) return s.Get(posts ? "watch.linePosts" : "watch.lineWages", "n", ctx.Fmt.Integer(n));
            }
            if (l.Source == LineAmount.PerHome) return s.Plural("treasury.line.streetsHomes", TaxRules.Homes(ctx.Sim));
            return s.Get("treasury.line." + l.Id);
        }

        /// <summary>What a department pays for, in a few words: "The clerk's wage", or "The caretaker's wage and 2 more".</summary>
        private static string Pays(ViewContext ctx, int dept)
        {
            var names = new List<string>();
            foreach (LineDef l in TreasuryRules.Def(ctx.Sim).Lines)
                if (l.Department == dept && TreasuryRules.LineActive(ctx.Sim, l) && TreasuryRules.LineAmount(ctx.Sim, l) > 0)
                {
                    if (l.Source == LineAmount.PerHome) names.Insert(0, ctx.Strings.Get("treasury.line." + l.Id)); // the streets are most of what Roads pays for (Preview 103)
                    else names.Add(LineName(ctx, l));
                }
            return names.Count == 0 ? "" : names.Count == 1 ? names[0] : names.Count == 2 ? names[0] + " · " + names[1] : ctx.Strings.Get("treasury.linesMore", "one", names[0], "n", ctx.Fmt.Integer(names.Count - 1));
        }

        /// <summary>
        /// The next close in one sentence: paid with money to spare, paid from savings and for how long, or short, by how much and who goes without. A business's tax isn't
        /// certain, so a close only it covers says so.
        /// </summary>
        private static string CloseSentence(ViewContext ctx, TreasuryRules.CloseForecast f, TreasuryRules.SeasonIncome income, out Tone tone)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string season = FieldSheets.SeasonName(ctx, sim.Period), time = ctx.Fmt.Duration((sim.Period + 1) * sim.Clock.SecondsPerSeason - sim.State.Clock.SimTime);
            long left = income.Total - f.Due;
            tone = Tone.Warn;
            if (f.Short > 0)
            {
                if (f.Cash + income.Total - income.Rents >= f.Due) return s.Get("treasury.sayMaybe", "season", season, "time", time, "short", ctx.Fmt.Coins(f.Short)); // the rents are in the cash already
                var unpaid = new List<string>();
                for (int i = 0; i < f.Needs.Length; i++) if (f.Paid[i] < f.Needs[i]) unpaid.Add(Department(ctx, i));
                return s.Plural("treasury.sayShort", unpaid.Count, "season", season, "time", time, "short", ctx.Fmt.Coins(f.Short), "depts", AdvisorWords.And(ctx, unpaid));
            }
            if (left < 0) return s.Plural("treasury.saySavings", System.Math.Max(1, f.Cash / -left), "season", season, "time", time, "cash", ctx.Fmt.Coins(f.Cash));
            tone = Tone.Good;
            return s.Get("treasury.sayOk", "season", season, "time", time, "cash", ctx.Fmt.Coins(f.Cash));
        }

        // ---- the budget (spec 021 §3.6, US-139) ----

        /// <summary>The year the budget is for, as the player counts it ("Year 2").</summary>
        private static string YearName(ViewContext ctx, TreasuryState st) { return ctx.Fmt.Integer(st.YearBudgeted + 1); }

        /// <summary>The next window's season: Monsoon while a revision is still to come this year, else Spring.</summary>
        private static string NextWindow(ViewContext ctx, TreasuryState st)
        {
            int seasons = Sim.Core.Definitions.ClockDef.SeasonsPerYear;
            long period = ctx.Sim.Period;
            bool revisionAhead = !st.Revised && st.YearBudgeted == period / seasons && period % seasons < 2;
            return FieldSheets.SeasonName(ctx, revisionAhead ? period - period % seasons + 2 : (period / seasons + 1) * seasons);
        }

        /// <summary>The next window's season name, for a locked lever's reason.</summary>
        public static string NextWindowName(ViewContext ctx) { return NextWindow(ctx, TreasuryRules.State(ctx.Sim)); }

        private static void BudgetRows(ViewContext ctx, SheetVm vm, TreasuryState st, TreasuryRules.CloseForecast f)
        {
            var s = ctx.Strings;
            bool open = st.Window != BudgetWindow.None, revise = st.Window == BudgetWindow.Revise, looked = st.WindowSeen;
            string title = revise ? s.Get("budget.titleRevision") : s.Get("budget.titleYear", "n", YearName(ctx, st));
            string state = s.Get(!open ? "budget.stateLocked" : looked ? "budget.stateOpen" : revise ? "budget.stateOpen" : "budget.stateProposed");
            string text = !open ? s.Get("budget.winLocked", "next", NextWindow(ctx, st))
                : revise ? s.Get(looked ? "budget.winRevise" : "budget.winReviseNew")
                : s.Get(looked ? "budget.winOpen" : "budget.winProposed");
            LineVm strip;
            if (open && Sim.Core.Town.CouncilRules.NeedsVote(ctx.Sim)) strip = CouncilSheet.Strip(ctx, title + " · " + state); // a hostile council votes on the revision (spec 041 §3.10)
            else
            {
                strip = new LineVm(title + " · " + state, null, "treasuryWindow", 0) { Banner = true, Note = text, NoteTone = open ? Tone.Plain : Tone.Good, Dim = !open };
                if (open) strip.Action = ActionVm.Checked(ctx, "accept", s.Get("budget.accept"), null, ActionKind.Primary, at => new AcceptBudget(at));
            }
            vm.Lines.Add(strip);

            long total = 0;
            for (int i = 0; i < TreasuryState.Departments; i++) if (f.Needs[i] > 0) total += st.Budget[i];
            vm.Lines.Add(LineVm.Header(s.Get("budget.header"), ctx.Fmt.Coins(total)));
            TreasuryReport last = st.Reports.Count == 0 ? null : st.Reports[st.Reports.Count - 1];
            for (int i = 0; i < TreasuryState.Departments; i++)
            {
                if (f.Needs[i] == 0)
                {
                    vm.Lines.Add(new LineVm(Department(ctx, i), null) { Note = s.Get("treasury.nothingYet"), Dim = true });
                    continue;
                }
                var row = new LineVm(Department(ctx, i), s.Get("budget.rowValue", "budget", ctx.Fmt.Coins(st.Budget[i]), "needs", ctx.Fmt.Coins(f.Needs[i])), "treasuryDept", i);
                DepartmentRow r = last == null || i >= last.Rows.Count || last.Rows[i].Needs == 0 ? null : last.Rows[i];
                if (r != null) { row.Note = Variance(ctx, r, out Tone tone); row.NoteTone = tone; }
                if (CouncilSheet.RowNote(ctx, i) is string waits) { row.Note = waits; row.NoteTone = Tone.Warn; } // a change waiting for the council's vote
                if (open && f.Needs[i] > 0) row.Action = ActionVm.Open("budget:" + i, s.Get("budget.change"), new SheetRequest(BudgetKind, i));
                vm.Lines.Add(row);
            }
            vm.Lines.Add(new LineVm(s.Get(last == null ? "budget.firstHint" : "budget.lastHint"), null) { Dim = true });
        }

        /// <summary>The one sentence for a department's last close (spec 021 §3.6): what it was budgeted against what it needed and was paid.</summary>
        public static string Variance(ViewContext ctx, DepartmentRow r, out Tone tone)
        {
            var s = ctx.Strings;
            var f = ctx.Fmt;
            tone = Tone.Plain;
            switch ((VarianceSentence)r.Sentence)
            {
                case VarianceSentence.PricesRose: return s.Get(r.Needs > Money.MulRate(r.Budget, Fixed.One + ctx.Sim.Config.Game.Market.Economy.InflationMaxPerYear) ? "budget.var.costsGrew" : "budget.var.pricesRose", // more than a year of prices could add: something was added
                     "extra", f.Coins(r.Needs - r.Budget), "budget", f.Coins(r.Budget));
                case VarianceSentence.NewLine: return s.Get("budget.var.newLine");
                case VarianceSentence.CashRanOut: tone = Tone.Warn; return s.Get("budget.var.cashRanOut", "unpaid", f.Coins(r.Unpaid));
                case VarianceSentence.BudgetBelowNeeds: tone = Tone.Warn; return s.Get("budget.var.belowNeeds", "gap", f.Coins(r.Needs - r.Budget));
                case VarianceSentence.Unspent: return s.Get("budget.var.unspent", "left", f.Coins(r.Budget - r.Paid));
                default: tone = Tone.Good; return s.Get("budget.var.none");
            }
        }

        /// <summary>
        /// <em>Change a department's budget</em> (spec 021 §3.6): drag or type 0 to 120% of its needs now, with its needs marked on the slider.
        /// Under its needs it is paid after the other departments' budgets, which the note says.
        /// </summary>
        public static SheetVm BudgetSet(ViewContext ctx, int dept)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("budget.setTitle", "dept", Department(ctx, dept)), Subtitle = s.Get("budget.setSubtitle") };
            TreasuryState st = TreasuryRules.State(sim);
            if (!TreasuryRules.IsOpen(sim) || dept < 0 || dept >= TreasuryState.Departments) return vm;
            long needs = TreasuryRules.Needs(sim, dept), max = TreasuryRules.MaxBudget(sim, dept);
            if (st.Window == BudgetWindow.None || needs == 0)
            {
                vm.Lines.Add(new LineVm(s.Get("budget.setLocked", "next", NextWindow(ctx, st)), null) { Dim = true });
                return vm;
            }
            vm.Lines.Add(new LineVm(s.Get("budget.setNeeds", "needs", ctx.Fmt.Coins(needs)), null, "treasuryDept", dept));
            long step = Money.Coin; // a whole coin, so the slider can stand exactly on the department's needs
            var amount = new AmountVm("budget:" + dept, 0, max, step, Sim.Core.Town.CouncilRules.Shown(sim, dept), a => BudgetPick(ctx, dept, a, needs, max), ctx.Fmt.Coins)
            {
                Mark = needs, MarkCaption = s.Get("budget.setMark", "needs", ctx.Fmt.Amount(needs)),
                MinCaption = ctx.Fmt.Amount(0),
                MaxCaption = s.Get("budget.setMax", "max", ctx.Fmt.Amount(max)),
            };
            vm.Lines.Add(new LineVm(s.Get("budget.setRange", "max", ctx.Fmt.Amount(max)), null) { Amount = amount });
            return vm;
        }

        private static AmountPick BudgetPick(ViewContext ctx, int dept, long amount, long needs, long max)
        {
            var s = ctx.Strings;
            if (System.Math.Abs(amount - needs) < Money.Coin) amount = needs; // within a coin of its needs the slider stands on them: the whole-coin step can't land on a fraction of a coin
            if (amount < 0 || amount > max)
                return new AmountPick { Action = new ActionVm("budget", s.Get("budget.setButton"), null, ActionKind.Primary, false, null, null), Note = s.Get("budget.setTooMuch", "max", ctx.Fmt.Coins(max)), Tone = Tone.Warn };
            string note = amount < needs ? s.Get("budget.setUnder", "gap", ctx.Fmt.Coins(needs - amount), "dept", Department(ctx, dept))
                : amount > needs ? s.Get("budget.setOver", "extra", ctx.Fmt.Coins(amount - needs)) : s.Get("budget.setExact");
            return new AmountPick
            {
                Action = ActionVm.Checked(ctx, "budget", s.Get("budget.setAmount", "amount", ctx.Fmt.Amount(amount)), null, ActionKind.Primary, at => new SetBudget(at, dept, amount)),
                Note = CouncilSheet.PickNote(ctx, dept, amount) is string vote ? note + " " + vote : note, Tone = amount < needs ? Tone.Warn : Tone.Plain,
            };
        }

        /// <summary>
        /// The first window's card (spec 021 §3.6, ADR 0115): the proposal as it stands, <em>Accept</em> or <em>Change</em>. Later windows come by the bell.
        /// </summary>
        public static ConfirmCardVm WindowCard(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TreasuryState st = TreasuryRules.State(sim);
            if (st == null || st.Window != BudgetWindow.Set || st.WindowSeen) return null;
            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            var card = new ConfirmCardVm
            {
                Title = s.Get("budget.cardTitle"), Subtitle = s.Get("budget.cardSubtitle", "n", YearName(ctx, st)),
                SafeLabel = s.Get("budget.change"), GoLabel = s.Get("budget.accept"), Warning = s.Get("budget.cardNote"), Reassure = true,
            };
            for (int i = 0; i < TreasuryState.Departments; i++)
                if (f.Needs[i] > 0) card.Rows.Add(new ConfirmRowVm(Department(ctx, i), s.Get("budget.cardRow", "amount", ctx.Fmt.Coins(st.Budget[i]))));
            card.Rows.Add(new ConfirmRowVm(s.Get("budget.cardHolds", "cash", ctx.Fmt.Coins(st.Cash)), s.Get("budget.cardDue", "due", ctx.Fmt.Coins(Goes(ctx.Sim, f))), true));
            return card;
        }

        /// <summary>
        /// The "At the close" line (spec 021 §3.11, ADR 0116's preview): covered by the close's own income with something to spare; covered from the
        /// balance, which says for about how many seasons; or short by what neither covers.
        /// </summary>
        public static string CloseStatus(ViewContext ctx, long income, long due, long cash, out Tone tone)
        {
            var s = ctx.Strings;
            if (income >= due) { tone = Tone.Good; return s.Get("treasury.status.ok", "spare", ctx.Fmt.Coins(income - due)); }
            if (income + cash >= due)
            {
                tone = Tone.Warn;
                long seasons = System.Math.Max(1, cash / (due - income));
                return s.Plural("treasury.status.balance", seasons, "loss", ctx.Fmt.Coins(due - income));
            }
            tone = Tone.Warn;
            return s.Get("treasury.status.short", "short", ctx.Fmt.Coins(due - income - cash));
        }

        // ---- give to the town ----

        /// <summary>
        /// <em>Give to the town</em> (spec 021 §3.8): drag or type an amount, then a card shows what it does to your cash and the town's balance.
        /// It starts at what the next close lacks (or the minimum), never more than your cash.
        /// </summary>
        public static SheetVm Give(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TreasuryDef d = sim.Config.Game.Treasury;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("treasury.giveTitle"), Subtitle = s.Get("treasury.giveSubtitle") };
            if (!TreasuryRules.IsOpen(sim)) return vm;
            long cash = sim.State.Ledger.Cash, min = d.GiftMinimum;
            if (cash < min)
            {
                vm.Lines.Add(new LineVm(s.Get("treasury.giveNone", "min", ctx.Fmt.Coins(min)), null) { Dim = true });
                return vm;
            }
            long step = 500 * 100;
            TreasuryRules.CloseForecast f = TreasuryRules.Forecast(sim);
            long start = f.Short > 0 ? System.Math.Min(cash, (f.Short + step - 1) / step * step) : min;
            var amount = new AmountVm("give", min, cash, step, System.Math.Max(min, start), a => GivePick(ctx, a, cash, min), ctx.Fmt.Coins)
            {
                MinCaption = ctx.Fmt.Amount(min),
                MaxCaption = s.Get("treasury.giveMax", "amount", ctx.Fmt.Amount(cash)),
            };
            vm.Lines.Add(new LineVm(s.Get("treasury.giveRange", "min", ctx.Fmt.Amount(min), "max", ctx.Fmt.Amount(cash)), null) { Amount = amount });
            vm.Lines.Add(new LineVm(s.Get("treasury.giveNote"), null));
            if (f.Short > 0) vm.Lines.Add(new LineVm(s.Get("treasury.giveCovers", "short", ctx.Fmt.Coins(f.Short)), null, "treasuryDue", 0));
            return vm;
        }

        private static AmountPick GivePick(ViewContext ctx, long amount, long cash, long min)
        {
            var s = ctx.Strings;
            string bad = amount < min ? s.Get("treasury.giveTooLittle", "min", ctx.Fmt.Coins(min)) : amount > cash ? s.Get("treasury.giveTooMuch", "max", ctx.Fmt.Coins(cash)) : null;
            if (bad != null) return new AmountPick { Action = new ActionVm("give", s.Get("treasury.giveButton"), null, ActionKind.Primary, false, null, null), Note = bad, Tone = Tone.Warn };
            return new AmountPick
            {
                Action = ActionVm.Checked(ctx, "give", s.Get("treasury.giveAmount", "amount", ctx.Fmt.Amount(amount)), null, ActionKind.Primary, at => new GiveToTreasury(at, amount)),
                Note = s.Get("treasury.giveLeaves", "left", ctx.Fmt.Coins(cash - amount), "town", ctx.Fmt.Coins(TreasuryRules.State(ctx.Sim).Cash + amount)),
            };
        }

        // ---- the town's books ----

        /// <summary><em>The town's books</em> (spec 021 §3.2): the last 8 closed seasons, each opening its three statements.</summary>
        public static SheetVm Books(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "place_council_hall", Title = s.Get("treasury.booksTitle"), Subtitle = s.Get("treasury.booksSubtitle") };
            if (!TreasuryRules.IsOpen(sim)) return vm;
            List<TreasuryReport> reports = TreasuryRules.State(sim).Reports;
            if (reports.Count == 0) vm.Lines.Add(new LineVm(s.Get("treasury.booksNone"), null) { Dim = true });
            for (int i = reports.Count - 1; i >= 0; i--)
            {
                TreasuryReport r = reports[i];
                long surplus = Surplus(r);
                string result = surplus >= 0 ? s.Get("treasury.surplus", "amount", ctx.Fmt.Coins(surplus)) : s.Get("treasury.shortfall", "amount", ctx.Fmt.Coins(-surplus));
                vm.Lines.Add(new LineVm(ReportSheet.PeriodName(ctx, r.Period), result + " · " + s.Get("treasury.cashAt", "cash", ctx.Fmt.Coins(r.Closing)), "treasuryFund", r.Period)
                {
                    Icon = "place_council_hall", Note = s.Get("treasury.fundBalance", "amount", ctx.Fmt.Coins(FundBalance(r))),
                    Action = ActionVm.Open("open:" + r.Period, s.Get("action.open"), new SheetRequest(StatementKind, r.Period)),
                });
            }
            return vm;
        }

        /// <summary>The season's surplus or shortfall: money in less money out less depreciation (income and expenses of the report).</summary>
        public static long Surplus(TreasuryReport r)
        {
            long sum = 0;
            foreach (KeyValuePair<Account, long> kv in r.Balances)
            {
                AccountGroup g = Accounts.GroupOf(kv.Key);
                if (g == AccountGroup.Income || g == AccountGroup.Expenses) sum -= kv.Value;
            }
            return sum;
        }

        /// <summary>What the town has when the season ends: its assets, the fund balance (the town can't borrow).</summary>
        public static long FundBalance(TreasuryReport r)
        {
            long assets = 0;
            foreach (KeyValuePair<Account, long> kv in r.Balances) if (Accounts.GroupOf(kv.Key) == AccountGroup.Assets || Accounts.GroupOf(kv.Key) == AccountGroup.Liabilities) assets += kv.Value; // what it has less what it owes
            return assets;
        }

        public const string InOut = "inout", CashFlow = "cash", Has = "has";

        /// <summary>The treasury's Debt tab (spec 040 §7, from the Town).</summary>
        public const string DebtTab = "debt";

        /// <summary>One closed season: <em>Money in and out</em>, <em>Cash flow</em> and <em>What the town has</em> on tabs (spec 021 §3.2).</summary>
        public static SheetVm Statement(ViewContext ctx, long period, string tab = null)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            tab = tab ?? InOut;
            var vm = new SheetVm { Icon = "place_council_hall", Title = ReportSheet.PeriodName(ctx, period), Subtitle = s.Get("treasury.statementSubtitle"), Tab = "tab:" + tab };
            vm.Tabs = new List<ActionVm>
            {
                ActionVm.Open("tab:" + InOut, s.Get("treasury.tabInOut"), new SheetRequest(StatementKind, period, InOut)),
                ActionVm.Open("tab:" + CashFlow, s.Get("treasury.tabCash"), new SheetRequest(StatementKind, period, CashFlow)),
                ActionVm.Open("tab:" + Has, s.Get("treasury.tabHas"), new SheetRequest(StatementKind, period, Has)),
            };
            TreasuryReport r = Find(sim, period);
            if (r == null) return vm;
            long lastPeriod = period - Sim.Core.Definitions.ClockDef.SeasonsPerYear;
            TreasuryReport last = lastPeriod < 0 ? null : Find(sim, lastPeriod);
            string lastName = last == null ? null : ReportSheet.PeriodName(ctx, lastPeriod);
            if (tab == InOut) InOutRows(ctx, vm, r, last, lastName);
            else if (tab == CashFlow) CashRows(ctx, vm, r, last, lastName);
            else HasRows(ctx, vm, r, last, lastName);
            return vm;
        }

        public static TreasuryReport Find(Simulation sim, long period)
        {
            if (sim.State.Treasury == null) return null;
            foreach (TreasuryReport r in sim.State.Treasury.Reports) if (r.Period == period) return r;
            return null;
        }

        private static LineVm Row(ViewContext ctx, string label, long value, long? before, string lastName, string whyKey, long whyId)
        {
            string beside = before.HasValue ? ctx.Strings.Get("treasury.lastYear", "season", lastName, "amount", ctx.Fmt.Coins(before.Value)) : ctx.Strings.Get("treasury.firstYear");
            return new LineVm(label, ctx.Fmt.Coins(value), whyKey, whyId) { Note = before.HasValue || lastName == null ? beside : null }; // "First year" only in the first year: a row that keeps no last year says nothing
        }

        private static long Bal(TreasuryReport r, Account a, int sign) { return r == null ? 0 : sign * r.Balance(a); }

        private static void InOutRows(ViewContext ctx, SheetVm vm, TreasuryReport r, TreasuryReport last, string lastName)
        {
            var s = ctx.Strings;
            long inTotal = 0, outTotal = 0;
            foreach (KeyValuePair<Account, long> kv in r.Balances)
            {
                if (Accounts.GroupOf(kv.Key) == AccountGroup.Income) inTotal -= kv.Value;
                if ((kv.Key >= Account.DeptOffice && kv.Key <= Account.DeptPolicies) || kv.Key == Account.Festivals || kv.Key == Account.BigRepairs || kv.Key == Account.TownInterest) outTotal += kv.Value; // the festivals the town paid are spending too (spec 026 §3.1)
            }
            long depreciation = r.Balance(Account.Depreciation);
            vm.Lines.Add(LineVm.Header(s.Get("treasury.moneyIn", "total", ctx.Fmt.Coins(inTotal))));
            foreach (int code in Incomes(r, last))
            {
                var a = (Account)code;
                long v = -r.Balance(a);
                vm.Lines.Add(Row(ctx, s.Get("account." + a), v, last == null ? (long?)null : -last.Balance(a), lastName, "treasuryAccount", r.Period * 10000 + (int)a));
            }
            outTotal += depreciation; // wear is a cost too: what came in less this is what is left
            vm.Lines.Add(LineVm.Header(s.Get("treasury.moneyOutHead", "total", ctx.Fmt.Coins(outTotal))));
            for (int i = 0; i < TreasuryState.Departments; i++)
            {
                Account a = Sim.Core.Town.TreasuryRules.Def(ctx.Sim).Departments[i].Account;
                long v = r.Balance(a);
                if (v == 0 && Bal(last, a, 1) == 0) continue;
                vm.Lines.Add(Row(ctx, TreasurySheet.Department(ctx, i), v, last == null ? (long?)null : last.Balance(a), lastName, "treasuryAccount", r.Period * 10000 + (int)a));
            }
            long festivals = r.Balance(Account.Festivals);
            if (festivals != 0 || Bal(last, Account.Festivals, 1) != 0) vm.Lines.Add(Row(ctx, s.Get("account.Festivals"), festivals, last == null ? (long?)null : last.Balance(Account.Festivals), lastName, "treasuryAccount", r.Period * 10000 + (int)Account.Festivals));
            long repairs = r.Balance(Account.BigRepairs);
            if (repairs != 0 || Bal(last, Account.BigRepairs, 1) != 0) vm.Lines.Add(Row(ctx, s.Get("account.BigRepairs"), repairs, last == null ? (long?)null : last.Balance(Account.BigRepairs), lastName, "treasuryAccount", r.Period * 10000 + (int)Account.BigRepairs));
            long interest = r.Balance(Account.TownInterest);
            if (interest != 0 || Bal(last, Account.TownInterest, 1) != 0) vm.Lines.Add(Row(ctx, s.Get("account.TownInterest"), interest, last == null ? (long?)null : last.Balance(Account.TownInterest), lastName, "treasuryAccount", r.Period * 10000 + (int)Account.TownInterest));
            if (depreciation != 0) vm.Lines.Add(Row(ctx, s.Get("account.Depreciation"), depreciation, last == null ? (long?)null : last.Balance(Account.Depreciation), lastName, "treasuryAccount", r.Period * 10000 + (int)Account.Depreciation));
            vm.Lines.Add(LineVm.Header(s.Get("treasury.left", "total", ctx.Fmt.Coins(Surplus(r)))));
            vm.Lines.Add(Row(ctx, s.Get(Surplus(r) >= 0 ? "treasury.surplusLabel" : "treasury.shortfallLabel"), System.Math.Abs(Surplus(r)), last == null ? (long?)null : System.Math.Abs(Surplus(last)), lastName, "treasuryFund", r.Period));
        }

        /// <summary>Every income either season had, in account order: read from the books, so a new income can't be left out (Sprint 51, A13).</summary>
        private static SortedSet<int> Incomes(TreasuryReport r, TreasuryReport last)
        {
            var set = new SortedSet<int>();
            foreach (TreasuryReport x in new[] { r, last })
                if (x != null) foreach (KeyValuePair<Account, long> kv in x.Balances) if (kv.Value != 0 && Accounts.GroupOf(kv.Key) == AccountGroup.Income) set.Add((int)kv.Key);
            return set;
        }

        private static void CashRows(ViewContext ctx, SheetVm vm, TreasuryReport r, TreasuryReport last, string lastName)
        {
            var s = ctx.Strings;
            long gifts = -r.Balance(Account.GiftsFromFounder), works = 0;
            foreach (JournalEntry e in ctx.Sim.State.Treasury.Ledger.Entries) // the cash paid for works this season
                if (e.Period == r.Period) foreach (Posting p in e.Postings) if (p.Account == Account.Buildings && p.Amount > 0) works += p.Amount;
            // Borrowing and repaying (spec 040 §7): the cash each debt entry moved, by what it moved it to or from.
            var debtCash = new SortedDictionary<int, long>();
            long borrowing = 0;
            foreach (JournalEntry e in ctx.Sim.State.Treasury.Ledger.Entries)
                if (e.Period == r.Period)
                {
                    long cash = 0;
                    int debt = 0;
                    foreach (Posting p in e.Postings)
                        if (p.Account == Account.Cash) cash += p.Amount;
                        else if (p.Account == Account.TownLoans || p.Account == Account.TownBonds || p.Account == Account.DistrictAdvance || p.Account == Account.TownInterest || p.Account == Account.TownBondReserve) debt = (int)p.Account;
                    if (cash == 0 || debt == 0) continue;
                    debtCash.TryGetValue(debt, out long v);
                    debtCash[debt] = v + cash;
                    borrowing += cash;
                }
            long work = r.Inflows - r.Outflows + works - borrowing; // every income and every department's spending, the gifts inside it
            vm.Lines.Add(LineVm.Header(s.Get("treasury.cashWork", "total", ctx.Fmt.Coins(work))));
            vm.Lines.Add(Row(ctx, s.Get("treasury.cashInOut"), work, null, lastName, "treasuryFund", r.Period));
            vm.Lines.Add(Row(ctx, s.Get("treasury.cashGifts"), gifts, null, lastName, "treasuryAccount", r.Period * 10000 + (int)Account.GiftsFromFounder));
            vm.Lines.Add(LineVm.Header(s.Get("treasury.cashWorks", "total", (works > 0 ? "−" : "") + ctx.Fmt.Coins(works))));
            if (debtCash.Count > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("treasury.cashBorrowing")));
                foreach (KeyValuePair<int, long> kv in debtCash)
                    vm.Lines.Add(Row(ctx, s.Get("cash.row." + kv.Key + (kv.Value >= 0 ? ".in" : ".out")), kv.Value, null, lastName, "treasuryFund", r.Period));
            }
            vm.Lines.Add(LineVm.Header(s.Get("treasury.cashCash")));
            vm.Lines.Add(Row(ctx, s.Get("treasury.cashOpening"), r.Opening, last == null ? (long?)null : last.Opening, lastName, "treasuryFund", r.Period));
            vm.Lines.Add(Row(ctx, s.Get("treasury.cashClosing"), r.Closing, last == null ? (long?)null : last.Closing, lastName, "treasuryFund", r.Period));
        }

        private static void HasRows(ViewContext ctx, SheetVm vm, TreasuryReport r, TreasuryReport last, string lastName)
        {
            var s = ctx.Strings;
            long assets = FundBalance(r);
            vm.Lines.Add(LineVm.Header(s.Get("treasury.has", "total", ctx.Fmt.Coins(assets))));
            vm.Lines.Add(Row(ctx, s.Get("treasury.hasCash"), r.Balance(Account.Cash), last == null ? (long?)null : last.Balance(Account.Cash), lastName, "treasuryFund", r.Period));
            long buildings = r.Balance(Account.Buildings) + r.Balance(Account.AccumulatedDepreciation);
            vm.Lines.Add(Row(ctx, s.Get("treasury.hasWorks"), buildings, last == null ? (long?)null : last.Balance(Account.Buildings) + last.Balance(Account.AccumulatedDepreciation), lastName, "treasuryFund", r.Period));
            long reserve = r.Balance(Account.TownBondReserve);
            if (reserve != 0) vm.Lines.Add(Row(ctx, s.Get("account.TownBondReserve"), reserve, last == null ? (long?)null : last.Balance(Account.TownBondReserve), lastName, "treasuryFund", r.Period));
            bool owes = false;
            foreach (Account a in new[] { Account.TownLoans, Account.TownBonds, Account.DistrictAdvance })
                if (r.Balance(a) != 0) { owes = true; vm.Lines.Add(Row(ctx, s.Get("account." + a), r.Balance(a), last == null ? (long?)null : last.Balance(a), lastName, "treasuryFund", r.Period)); } // owed: shown negative
            vm.Lines.Add(Row(ctx, s.Get("treasury.fundBalanceLabel"), assets, last == null ? (long?)null : FundBalance(last), lastName, "treasuryFund", r.Period));
            if (!owes) vm.Lines.Add(new LineVm(s.Get("treasury.noDebt"), null) { Dim = true });
        }
    }
}
