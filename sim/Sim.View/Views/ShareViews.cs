using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;

namespace Sim.View.Views
{
    /// <summary>The share market (spec 053 §7, US-357; Preview 91): the six companies, a company's page, buying, selling, a company in trouble, the bell and the <em>Why?</em>s.</summary>
    public static class ShareSheets
    {
        public const string Kind = "Shares", CompanyKind = "Company", BuyKind = "BuyShares", SellKind = "SellShares", Why = "share", Icon = "shares";

        /// <summary>A <em>Why?</em>'s id is the company × 100 + the row; <see cref="All"/> for the whole market.</summary>
        private const int All = 99, PriceRow = 0, SinceRow = 1, HoldRow = 2, UsualRow = 3, BadRow = 4, DividendRow = 5, NewsRow = 6, RoomRow = 7, FirstRow = 8, SellNowRow = 9, RecoverRow = 10, FailRow = 11, BuyRow = 20, SellRow = 30;
        private const int WorthRow = 0, GainRow = 1, DividendsRow = 2, SpareRow = 3;

        private static long Id(int company, int row) { return company * 100L + row; }

        private static CompanyState At(ViewContext ctx, int company) { return ShareRules.State(ctx.Sim).Companies.Find(c => c.Id == Def(ctx, company).Id); }

        private static CompanyDef Def(ViewContext ctx, int company) { return ShareRules.Def(ctx.Sim).Companies[company]; }

        public static string Name(ViewContext ctx, CompanyState c) { return ctx.Strings.Get("share.name." + ShareRules.NameOf(ctx.Sim, c)); }

        private static string Name(ViewContext ctx, string id, int name) { return ctx.Strings.Get("share.name." + ShareRules.NameOf(ctx.Sim, id, name)); }

        private static string Sign(ViewContext ctx, CompanyState c) { return "company_" + ShareRules.NameOf(ctx.Sim, c); }

        private static string Price(ViewContext ctx, long hundredths) { return ctx.Fmt.Paise(hundredths); }

        private static string PriceCoins(ViewContext ctx, long hundredths) { return ctx.Fmt.PaiseCoins(hundredths); }

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        private static string Shares(ViewContext ctx, long n) { return ctx.Strings.Plural("share.shares", n, "count", ctx.Fmt.Integer(n)); }

        private static string Whole(ViewContext ctx, long money) { return ctx.Fmt.Amount(money); }

        private static string Signed(ViewContext ctx, long money) { return (Text.Formatter.WholeCoins(money) > 0 ? "+" : "") + ctx.Fmt.Amount(money); }

        private static long Yesterday(CompanyState c) { return c.Past.Count > 1 ? c.Past[c.Past.Count - 2] : c.Past[c.Past.Count - 1]; }

        private static Fixed Change(CompanyState c) { long was = Yesterday(c); return Fixed.FromRatio(ShareRules.Price(c) - was, was); }

        private static string Percent(ViewContext ctx, Fixed f) { return ctx.Fmt.Percent(f < Fixed.Zero ? Fixed.Zero - f : f); }

        // "up 0.4% today", "down 8.4% today", "as yesterday".
        private static string Move(ViewContext ctx, CompanyState c)
        {
            long by = ShareRules.Price(c) - Yesterday(c);
            return ctx.Strings.Get(by == 0 ? "share.same" : by > 0 ? "share.up" : "share.down", "pct", Percent(ctx, Change(c)));
        }

        private static bool NewsToday(Simulation sim, CompanyState c) { return c.News != null && c.NewsDay == ShareRules.State(sim).Day; }

        private static long NextClose(Simulation sim) { long s = sim.Clock.SecondsPerSeason; return (sim.State.Clock.SimTime / s + 1) * s - sim.State.Clock.SimTime; }

        private static string Ends(ViewContext ctx) { return ctx.Fmt.Duration(NextClose(ctx.Sim)); }

        private static FigureVm Figure(ViewContext ctx, string label, string value, Tone tone, long why) { return new FigureVm { Label = label, Value = value, Tone = tone, WhyKey = Why, WhyId = why }; }

        // ---- where it starts ----

        /// <summary>The picture button on Your wealth, from the City; null before.</summary>
        internal static ActionVm Button(ViewContext ctx)
        {
            if (!ShareRules.On(ctx.Sim)) return null;
            long worth = ShareRules.Worth(ctx.Sim);
            ActionVm a = ActionVm.Open("shares", ctx.Strings.Get("share.title"), new SheetRequest(Kind, 0), worth > 0 ? ctx.Strings.Get("share.buttonWorth", "amount", ctx.Fmt.Coins(worth)) : ctx.Strings.Get("share.buttonNone"));
            a.Icon = Icon;
            return a;
        }

        // ---- the six companies ----

        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = Icon, Title = s.Get("share.title"), Subtitle = s.Get("share.subtitle") };
            if (!ShareRules.On(sim)) { vm.Lines.Add(new LineVm(s.Get("share.fromCity"), null) { Banner = true, Dim = true }); return vm; }
            List<CompanyState> all = ShareRules.State(sim).Companies;
            Totals(ctx, out long worth, out long paid, out long dividends);
            if (worth > 0)
            {
                long gain = Text.Formatter.WholeCoins(worth) - Text.Formatter.WholeCoins(paid);
                vm.Lines.Add(new LineVm(null, null)
                {
                    Figures = new List<FigureVm>
                    {
                        Figure(ctx, s.Get("share.figWorth"), Whole(ctx, worth), Tone.Plain, Id(All, WorthRow)),
                        Figure(ctx, s.Get(gain < 0 ? "share.figLoss" : "share.figGain"), (gain > 0 ? "+" : "") + Int(ctx, gain), gain < 0 ? Tone.Warn : Tone.Good, Id(All, GainRow)),
                        Figure(ctx, s.Get("share.figDividends"), Whole(ctx, dividends), dividends > 0 ? Tone.Good : Tone.Plain, Id(All, DividendsRow)),
                    },
                });
            }
            foreach (CompanyState c in all) if (c.Status == CompanyStatus.Trouble) vm.Lines.Add(new LineVm(s.Get("share.troubleLine", "company", Name(ctx, c)), null) { Banner = true, NoteTone = Tone.Warn });
            vm.Lines.Add(Spare(ctx));
            for (int risk = 0; risk < 3; risk++)
            {
                bool first = true;
                for (int i = 0; i < all.Count; i++)
                {
                    if ((int)Def(ctx, i).Risk != risk) continue;
                    if (first) vm.Lines.Add(LineVm.Header(s.Get("share.risk." + risk)));
                    first = false;
                    vm.Lines.Add(Row(ctx, i));
                }
            }
            vm.Lines.Add(new LineVm(s.Get("share.when", "fee", Percent(ctx, ShareRules.Def(sim).Fee)), null) { Dim = true });
            return vm;
        }

        private static void Totals(ViewContext ctx, out long worth, out long paid, out long dividends)
        {
            worth = paid = dividends = 0;
            foreach (CompanyState c in ShareRules.State(ctx.Sim).Companies) { worth += ShareRules.Worth(c); paid += c.Paid; dividends += ShareRules.Dividend(ctx.Sim, c); }
        }

        // "Your 8,12,000 coins, less the 1,12,000 you owe"; owing more than you have, the way to your loans.
        private static LineVm Spare(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long owed = ShareRules.Owed(sim), cash = sim.State.Ledger.Cash, limits = ShareRules.Limits(sim);
            var row = new LineVm(s.Get("share.room"), ctx.Fmt.Coins(System.Math.Min(ShareRules.Spare(sim), limits)), Why, Id(All, SpareRow)) { Icon = "coin", Note = limits < ShareRules.Spare(sim) ? s.Get("share.roomLimits", "limit", Whole(ctx, ShareRules.Limit(sim))) : owed == 0 ? s.Get("share.roomAll", "limit", Whole(ctx, ShareRules.Limit(sim))) : s.Get("share.roomOwing", "cash", Whole(ctx, cash), "owed", Whole(ctx, owed)) };
            if (owed > 0 && owed >= cash) Owing(ctx, row, cash, owed);
            return row;
        }

        private static void Owing(ViewContext ctx, LineVm row, long cash, long owed)
        {
            row.Note = ctx.Strings.Get("share.owing", "cash", ctx.Fmt.Coins(cash), "owed", Whole(ctx, owed));
            row.NoteTone = Tone.Warn;
            row.Action = ActionVm.Open("loans", ctx.Strings.Get("share.loans"), new SheetRequest("Money", 0, MoneySheet.Wealth));
        }

        private static LineVm Row(ViewContext ctx, int company)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            CompanyState c = At(ctx, company);
            string value = c.Status == CompanyStatus.Gone ? s.Get("share.failed") : s.Get("share.aShare", "price", Price(ctx, ShareRules.Price(c)), "move", c.Status == CompanyStatus.Trouble ? s.Get("share.inTrouble") : Move(ctx, c));
            string news = NewsToday(sim, c) && c.Status == CompanyStatus.Trading ? s.Get("share.news." + c.News) : null, hold = c.Shares > 0 ? s.Get("share.youHold", "shares", Shares(ctx, c.Shares), "worth", ctx.Fmt.Coins(ShareRules.Worth(c))) : null;
            return new LineVm(Name(ctx, c), value, Why, Id(company, PriceRow))
            {
                Icon = Sign(ctx, c), Note = c.Status == CompanyStatus.Gone ? s.Get("share.anotherSoon", "when", Ends(ctx)) : hold != null && news != null ? news + " \u00b7 " + hold : hold ?? news ?? s.Get("share.about." + c.Id),
                NoteTone = c.Status == CompanyStatus.Trouble ? Tone.Warn : Tone.Plain, Action = ActionVm.Open("company:" + c.Id, s.Get("action.see"), new SheetRequest(CompanyKind, company)),
            };
        }

        // ---- a company's page ----

        public static SheetVm Company(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int company = (int)id;
            CompanyDef d = Def(ctx, company);
            CompanyState c = At(ctx, company);
            var vm = new SheetVm { Icon = Sign(ctx, c), Title = Name(ctx, c), Subtitle = s.Get("share.kind." + (int)d.Risk, "about", Lower(s.Get("share.about." + c.Id))) };
            bool trouble = c.Status == CompanyStatus.Trouble, gone = c.Status == CompanyStatus.Gone;
            if (gone)
            {
                vm.Lines.Add(new LineVm(s.Get("share.goneBanner", "company", Name(ctx, c), "when", Ends(ctx)), null) { Banner = true, NoteTone = Tone.Warn });
                if (c.LostShares > 0) vm.Lines.Add(new LineVm(s.Get("share.youGot"), ctx.Fmt.Coins(c.LostPaid), Why, Id(company, FailRow)) { Icon = "coin", Note = s.Get("share.youGotNote", "shares", Shares(ctx, c.LostShares), "pays", Part(ctx, ShareRules.Def(sim).Pays)) });
                Chart(ctx, vm, c);
                return vm;
            }
            if (trouble) vm.Lines.Add(new LineVm(s.Get("share.troubleBanner", "when", Ends(ctx)), null) { Banner = true, NoteTone = Tone.Warn });
            long by = ShareRules.Price(c) - Yesterday(c);
            vm.Lines.Add(new LineVm(null, null)
            {
                Figures = new List<FigureVm>
                {
                    Figure(ctx, s.Get("share.figPrice"), Price(ctx, ShareRules.Price(c)), Tone.Plain, Id(company, PriceRow)),
                    Figure(ctx, s.Get("share.figSince"), (by > 0 ? "+" : "") + ctx.Fmt.Percent(Change(c)), by < 0 ? Tone.Warn : by > 0 ? Tone.Good : Tone.Plain, Id(company, SinceRow)),
                    Figure(ctx, s.Get("share.figHold"), Whole(ctx, ShareRules.Worth(c)), Tone.Plain, Id(company, HoldRow)),
                },
            });
            if (trouble && c.Shares > 0) Ways(ctx, vm, company, c);
            Chart(ctx, vm, c);
            if (!trouble) AYear(ctx, vm, company, d);
            vm.Lines.Add(LineVm.Header(s.Get("share.whatMoves")));
            LineVm pays = new LineVm(s.Get("share.dividend"), d.Dividend == Fixed.Zero ? s.Get("share.noDividend") : s.Get("share.dividendValue", "pct", Percent(ctx, d.Dividend)), Why, Id(company, DividendRow)) { Icon = "coin" };
            long next = ShareRules.Dividend(sim, c);
            pays.Note = d.Dividend == Fixed.Zero ? s.Get("share.noDividendNote") : next > 0 ? s.Get("share.dividendNext", "amount", ctx.Fmt.Coins(next), "when", Ends(ctx)) : s.Get("share.dividendHeld");
            vm.Lines.Add(pays);
            vm.Lines.Add(new LineVm(s.Get("share.newsRow"), NewsOf(ctx, d), Why, Id(company, NewsRow)) { Icon = "letter", Note = s.Get("share.moves." + c.Id) });
            if (c.Shares > 0)
            {
                long gain = Text.Formatter.WholeCoins(ShareRules.Worth(c)) - Text.Formatter.WholeCoins(c.Paid);
                vm.Lines.Add(LineVm.Header(s.Get("share.yours")));
                vm.Lines.Add(new LineVm(Shares(ctx, c.Shares), s.Get("share.worthToday", "worth", ctx.Fmt.Coins(ShareRules.Worth(c))), Why, Id(company, HoldRow)) { Icon = Icon, Note = PaidFor(ctx, c.Paid, gain), NoteTone = gain < 0 ? Tone.Warn : Tone.Good });
            }
            vm.Actions.Add(new ActionVm("sell", s.Get("share.sell"), null, ActionKind.Secondary, c.Shares > 0, c.Shares > 0 ? null : s.Get("share.holdNone"), null, new SheetRequest(SellKind, company)));
            vm.Actions.Add(new ActionVm("buy", s.Get("share.buy"), null, ActionKind.Primary, true, null, null, new SheetRequest(BuyKind, company)));
            return vm;
        }

        private static string Lower(string t) { return t.Length == 0 ? t : char.ToLowerInvariant(t[0]) + t.Substring(1); }

        private static string PaidFor(ViewContext ctx, long paid, long gain) { return ctx.Strings.Get(gain == 0 ? "share.paidSame" : gain > 0 ? "share.paidUp" : "share.paidDown", "paid", Whole(ctx, paid), "by", Int(ctx, System.Math.Abs(gain))); }

        private static void Chart(ViewContext ctx, SheetVm vm, CompanyState c)
        {
            if (c.Past.Count < 2) return;
            var t = new TrendVm { FirstCaption = ctx.Strings.Plural("share.daysAgo", c.Past.Count - 1, "price", Price(ctx, c.Past[0])), LastCaption = ctx.Strings.Get("share.today", "price", Price(ctx, c.Past[c.Past.Count - 1])) };
            t.Values.AddRange(c.Past);
            vm.Lines.Add(new LineVm(null, null) { Trend = t });
        }

        // What a year usually makes of 1,00,000 coins in it, and in the bad and the good year of ten.
        private static void AYear(ViewContext ctx, SheetVm vm, int company, CompanyDef d)
        {
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("share.aYear", "amount", Int(ctx, 100_000))));
            vm.Lines.Add(new LineVm(s.Get("share.usually"), s.Get("share.usuallyValue", "amount", ctx.Fmt.Coins(d.Year[1])), Why, Id(company, UsualRow)) { Icon = "coin", Note = s.Get(d.Dividend == Fixed.Zero ? "share.usuallyNoteNone" : "share.usuallyNote", "savings", Whole(ctx, Savings(ctx.Sim))) });
            vm.Lines.Add(new LineVm(s.Get("share.badYear"), s.Get("share.badValue", "amount", Whole(ctx, d.Year[0])), Why, Id(company, BadRow)) { Icon = "coin", Note = s.Get("share.goodYear", "amount", Whole(ctx, d.Year[2])) });
        }

        /// <summary>What the savings deposit makes of 1,00,000 coins in a year.</summary>
        private static long Savings(Simulation sim)
        {
            long sum = 100_000 * Money.Coin;
            for (int i = 0; i < ClockDef.SeasonsPerYear; i++) sum += Money.MulRate(sum, sim.Config.Game.Ledger.SavingsInterest);
            return sum / (1000 * Money.Coin) * (1000 * Money.Coin);
        }

        private static string NewsOf(ViewContext ctx, CompanyDef d)
        {
            if (d.News.Count == 0) return ctx.Strings.Get("share.newsNone");
            var parts = new List<string>();
            foreach (ShareNews n in d.News) parts.Add(ctx.Strings.Get(n.Change < Fixed.Zero ? "share.newsDown" : "share.newsUp", "event", ctx.Strings.Get("share.event." + n.EventId), "pct", Percent(ctx, n.Change)));
            for (int i = 1; i < parts.Count; i++) parts[i] = Lower(parts[i]);
            return string.Join(" \u00b7 ", parts);
        }

        private static string Part(ViewContext ctx, Fixed f) { return ctx.Fmt.Percent(f); }

        // A company in trouble: what your shares leave you now, and either way at the season's end.
        private static void Ways(ViewContext ctx, SheetVm vm, int company, CompanyState c)
        {
            var s = ctx.Strings;
            ShareDefs d = ShareRules.Def(ctx.Sim);
            vm.Lines.Add(LineVm.Header(s.Get("share.mayBe", "shares", Shares(ctx, c.Shares))));
            vm.Lines.Add(new LineVm(s.Get("share.sellNow"), ctx.Fmt.Coins(ShareRules.Proceeds(ctx.Sim, c, c.Shares)), Why, Id(company, SellNowRow)) { Icon = "coin", Note = s.Get("share.sellNowNote", "part", Part(ctx, d.Halves), "fee", Percent(ctx, d.Fee)) });
            vm.Lines.Add(new LineVm(s.Get("share.ifRecovers"), ctx.Fmt.Coins(c.Shares * ShareRules.After(c, d.Recovers)), Why, Id(company, RecoverRow)) { Icon = "coin", Note = s.Get("share.ofWhatTheyWere", "part", Part(ctx, d.Recovers)) });
            vm.Lines.Add(new LineVm(s.Get("share.ifFails"), ctx.Fmt.Coins(ShareRules.IfFails(ctx.Sim, c)), Why, Id(company, FailRow)) { Icon = "coin", Note = s.Get("share.ifFailsNote", "part", Part(ctx, d.Pays)), NoteTone = Tone.Warn });
        }

        // ---- buying ----

        public static SheetVm Buy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int company = (int)id;
            CompanyState c = At(ctx, company);
            if (c.Status == CompanyStatus.Gone) return Company(ctx, id);
            CompanyDef d = Def(ctx, company);
            long room = ShareRules.Room(sim, c), spare = ShareRules.Spare(sim), limit = ShareRules.Limit(sim), owed = ShareRules.Owed(sim), cash = sim.State.Ledger.Cash;
            var vm = new SheetVm { Icon = Sign(ctx, c), Title = s.Get("share.buyTitle"), Subtitle = s.Get("share.tradeSub", "company", Name(ctx, c), "price", Price(ctx, ShareRules.Price(c))) };
            var may = new LineVm(s.Get("share.mayBuy"), ctx.Fmt.Coins(room), Why, Id(company, RoomRow)) { Icon = "coin" };
            if (owed > 0 && owed >= cash) Owing(ctx, may, cash, owed);
            else if (room > 0 && ShareRules.For(sim, c, room) == 0) may.Note = s.Get("share.lessThanOne", "cost", PriceCoins(ctx, ShareRules.Cost(sim, c, 1)));
            else if (limit - c.Paid <= spare) may.Note = s.Get(c.Paid == 0 ? "share.limitNote" : "share.limitPaid", "limit", Whole(ctx, limit), "paid", Whole(ctx, c.Paid));
            else may.Note = owed == 0 ? s.Get("share.yourCash") : s.Get("share.roomOwing", "cash", Whole(ctx, cash), "owed", Whole(ctx, owed));
            vm.Lines.Add(may);
            if (c.Status == CompanyStatus.Trouble) vm.Lines.Add(new LineVm(s.Get("share.troubleBanner", "when", Ends(ctx)), null) { Banner = true, NoteTone = Tone.Warn });
            if (d.Dividend > Fixed.Zero) vm.Lines.Add(new LineVm(s.Get("share.firstDividend"), s.Get("share.firstValue", "when", ctx.Fmt.Duration(NextClose(sim) + sim.Clock.SecondsPerSeason)), Why, Id(company, FirstRow)) { Icon = Icon, Note = s.Get("share.firstNote") });
            vm.Lines.Add(LineVm.Header(s.Get("share.howMuch")));
            var counts = new List<long>();
            long most = ShareRules.For(sim, c, room);
            foreach (long step in ShareRules.Steps(sim))
            {
                long n = ShareRules.For(sim, c, step);
                if (n > 0 && !counts.Contains(n) && (most == 0 || ShareRules.Cost(sim, c, n) <= room)) counts.Add(n); // no room for even one: the amounts, greyed with their reason
            }
            for (int i = 0; i < counts.Count; i++) if (counts[i] != most) vm.Lines.Add(BuyLine(ctx, company, c, counts[i], i, false));
            if (most > 0) vm.Lines.Add(BuyLine(ctx, company, c, most, 9, true));
            return vm;
        }

        private static LineVm BuyLine(ViewContext ctx, int company, CompanyState c, long n, int row, bool all)
        {
            var s = ctx.Strings;
            string shares = Shares(ctx, n);
            return new LineVm(all ? s.Get("share.allYouMay", "shares", shares) : shares, s.Get("share.costValue", "cost", ctx.Fmt.Coins(ShareRules.Cost(ctx.Sim, c, n)), "fee", Whole(ctx, ShareRules.Fee(ctx.Sim, c, n))), Why, Id(company, BuyRow + row))
                { Icon = Icon, Action = ActionVm.Checked(ctx, "buy:" + n, s.Get("share.buy"), null, ActionKind.Primary, at => new BuyShares(at, c.Id, n)) };
        }

        // ---- selling ----

        public static SheetVm Sell(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int company = (int)id;
            CompanyState c = At(ctx, company);
            if (c.Shares == 0) return Company(ctx, id);
            long gain = Text.Formatter.WholeCoins(ShareRules.Worth(c)) - Text.Formatter.WholeCoins(c.Paid), next = ShareRules.Dividend(sim, c);
            var vm = new SheetVm { Icon = Sign(ctx, c), Title = s.Get("share.sellTitle"), Subtitle = s.Get("share.tradeSub", "company", Name(ctx, c), "price", Price(ctx, ShareRules.Price(c))) };
            vm.Lines.Add(new LineVm(s.Get("share.figHold"), s.Get("share.holdValue", "shares", Shares(ctx, c.Shares), "worth", ctx.Fmt.Coins(ShareRules.Worth(c))), Why, Id(company, HoldRow)) { Icon = Icon, Note = PaidFor(ctx, c.Paid, gain), NoteTone = gain < 0 ? Tone.Warn : Tone.Good });
            if (next > 0) vm.Lines.Add(new LineVm(s.Get("share.nextDividend"), s.Get("share.nextValue", "amount", ctx.Fmt.Coins(next), "when", Ends(ctx)), Why, Id(company, DividendRow)) { Icon = "coin", Note = s.Get("share.nextNote") });
            vm.Lines.Add(LineVm.Header(s.Get("share.howMuch")));
            var counts = new List<long>();
            foreach (long step in ShareRules.Steps(sim)) { long n = step / ShareRules.Price(c); if (n > 0 && n < c.Shares && !counts.Contains(n)) counts.Add(n); }
            for (int i = 0; i < counts.Count; i++) vm.Lines.Add(SellLine(ctx, company, c, counts[i], i, false));
            vm.Lines.Add(SellLine(ctx, company, c, c.Shares, 9, true));
            return vm;
        }

        private static LineVm SellLine(ViewContext ctx, int company, CompanyState c, long n, int row, bool all)
        {
            var s = ctx.Strings;
            string shares = Shares(ctx, n);
            return new LineVm(all ? s.Get("share.allShares", "shares", shares) : shares, s.Get("share.getValue", "gets", ctx.Fmt.Coins(ShareRules.Proceeds(ctx.Sim, c, n)), "fee", Whole(ctx, ShareRules.Fee(ctx.Sim, c, n))), Why, Id(company, SellRow + row))
                { Icon = "coin", Action = ActionVm.Checked(ctx, "sell:" + n, s.Get("share.sell"), null, ActionKind.Secondary, at => new SellShares(at, c.Id, n)) };
        }

        // ---- the cards ----

        internal static void BuyCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, BuyShares c)
        {
            var s = ctx.Strings;
            CompanyState x = ShareRules.Of(ctx.Sim, c.Company);
            vm.Tight = true;
            vm.Title = s.Get("share.buyQ", "shares", Shares(ctx, c.Shares));
            vm.Subtitle = Name(ctx, x);
            vm.Rows.Add(new ConfirmRowVm(s.Get("share.atPrice", "shares", Shares(ctx, c.Shares), "price", PriceCoins(ctx, ShareRules.Price(x))), "\u2212 " + ctx.Fmt.Coins(c.Shares * ShareRules.Price(x))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("share.feeRow", "fee", Percent(ctx, ShareRules.Def(ctx.Sim).Fee)), "\u2212 " + ctx.Fmt.Coins(ShareRules.Fee(ctx.Sim, x, c.Shares))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>With no share of any company yet, the lesson in one line; in trouble, what may come.</summary>
        internal static string BuyNote(ViewContext ctx, BuyShares c)
        {
            if (ShareRules.Of(ctx.Sim, c.Company).Status == CompanyStatus.Trouble) return ctx.Strings.Get("share.buyTrouble", "pays", Part(ctx, ShareRules.Def(ctx.Sim).Pays));
            return ShareRules.State(ctx.Sim).Companies.Exists(x => x.Shares > 0) ? null : ctx.Strings.Get("share.lesson");
        }

        internal static void SellCard(ViewContext ctx, ConfirmCardVm vm, SellShares c)
        {
            var s = ctx.Strings;
            CompanyState x = ShareRules.Of(ctx.Sim, c.Company);
            vm.Tight = true;
            vm.Title = s.Get("share.sellQ", "shares", c.Shares == x.Shares ? s.Get("share.allLower", "shares", Shares(ctx, c.Shares)) : Shares(ctx, c.Shares));
            vm.Subtitle = Name(ctx, x);
            vm.Rows.Add(new ConfirmRowVm(s.Get("share.atPrice", "shares", Shares(ctx, c.Shares), "price", PriceCoins(ctx, ShareRules.Price(x))), ctx.Fmt.Coins(c.Shares * ShareRules.Price(x))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("share.feeRow", "fee", Percent(ctx, ShareRules.Def(ctx.Sim).Fee)), "\u2212 " + ctx.Fmt.Coins(ShareRules.Fee(ctx.Sim, x, c.Shares))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("share.youGet"), ctx.Fmt.Coins(ShareRules.Proceeds(ctx.Sim, x, c.Shares)), total: true));
        }

        /// <summary>What you gain or lose on what you paid, and the dividend you give up.</summary>
        internal static string SellNote(ViewContext ctx, SellShares c)
        {
            var s = ctx.Strings;
            CompanyState x = ShareRules.Of(ctx.Sim, c.Company);
            long gain = Text.Formatter.WholeCoins(ShareRules.Proceeds(ctx.Sim, x, c.Shares)) - Text.Formatter.WholeCoins(c.Shares == x.Shares ? x.Paid : ShareRules.PaidFor(x, c.Shares));
            string note = s.Get(gain == 0 ? "share.noteSame" : gain > 0 ? "share.noteMore" : "share.noteLess", "by", Int(ctx, System.Math.Abs(gain)));
            long now = ShareRules.Dividend(ctx.Sim, x), then = ShareRules.DividendOn(ctx.Sim, x, System.Math.Min(x.Held, x.Shares - c.Shares));
            return now - then < Money.Coin ? note : note + " " + s.Get("share.noteGiveUp", "amount", ctx.Fmt.Coins(now - then), "when", Ends(ctx));
        }

        // ---- the bell, the news and the phone note ----

        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (!ShareRules.On(sim) || sim.State.Finance.Shares == null) return;
            var s = ctx.Strings;
            for (int i = 0; i < ShareRules.Def(sim).Companies.Count; i++)
            {
                CompanyState c = At(ctx, i);
                bool today = c.NewsDay >= ShareRules.State(sim).Day - 1; // it lands at a season's end or when you open the game: a day at the least, whatever the hour
                string text = c.Status == CompanyStatus.Trouble && c.Shares > 0 ? s.Get("share.alertTrouble", "company", Name(ctx, c))
                    : c.Status == CompanyStatus.Gone && c.LostShares > 0 ? s.Get("share.alertFailed", "company", Name(ctx, c), "amount", ctx.Fmt.Coins(c.LostPaid), "shares", Shares(ctx, c.LostShares))
                    : today && c.News == ShareRules.Mended && c.Shares > 0 ? s.Get("share.alertRecovered", "company", Name(ctx, c), "price", Price(ctx, ShareRules.Price(c)))
                    : today && c.News == ShareRules.New ? s.Get("share.alertCame", "company", Name(ctx, c), "price", ctx.Fmt.Coins(ShareRules.Def(sim).Start)) : null;
                if (text != null) list.Add(new AlertVm { Level = c.Status == CompanyStatus.Trouble ? AlertLevel.Decision : AlertLevel.Info, Text = text, Action = ActionVm.Open("company:" + c.Id, s.Get("action.see"), new SheetRequest(CompanyKind, i)) });
            }
        }

        /// <summary>One line of the away card or a toast for what touches you, or null.</summary>
        public static string News(ViewContext ctx, SimEvent e)
        {
            var s = ctx.Strings;
            switch (e)
            {
                case CompanyInTrouble t when t.Shares > 0: return s.Get("share.newsTrouble", "company", Name(ctx, t.Company, t.Name));
                case CompanyFailed f when f.Shares > 0: return s.Get("share.newsFailed", "company", Name(ctx, f.Company, f.Name), "amount", ctx.Fmt.Coins(f.Paid));
                case CompanyRecovered r when r.Shares > 0: return s.Get("share.newsRecovered", "company", Name(ctx, r.Company, r.Name), "price", Price(ctx, r.Price));
                case SharePriceNews p: return Moves(ctx, p);
                case DividendPaid d: return s.Get("share.newsDividend", "amount", ctx.Fmt.Coins(d.Amount));
                default: return null;
            }
        }

        // One line for one piece of news, however many of your companies it moved: told with the first of them.
        private static string Moves(ViewContext ctx, SharePriceNews p)
        {
            var moves = new List<string>();
            foreach (CompanyDef d in ShareRules.Def(ctx.Sim).Companies)
                foreach (ShareNews n in d.News)
                {
                    CompanyState c = ShareRules.Of(ctx.Sim, d.Id);
                    if (n.EventId != p.EventId || c.Shares == 0 || c.Status != CompanyStatus.Trading) continue;
                    if (moves.Count == 0 && d.Id != p.Company) return null;
                    moves.Add(ctx.Strings.Get(n.Change < Fixed.Zero ? "share.moveFell" : "share.moveRose", "company", Name(ctx, c), "pct", Percent(ctx, n.Change)));
                }
            return moves.Count == 0 ? null : ctx.Strings.Get("share.newsMoved", "news", ctx.Strings.Get("share.news." + p.EventId), "moves", ProgressSheet.And(ctx, moves));
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int company = (int)(id / 100), row = (int)(id % 100);
            ShareDefs all = ShareRules.Def(sim);
            if (company == All) return WhyAll(ctx, row);
            CompanyDef d = Def(ctx, company);
            CompanyState c = At(ctx, company);
            string name = Name(ctx, c);
            var vm = new WhyVm { Footnote = s.Get("why.share.lesson") };
            void Add(string label, string value, string note = null) { vm.Rows.Add(new WhyRowVm(label, value, note)); }
            string Plus(long hundredths) { return (hundredths > 0 ? "+" : "") + PriceCoins(ctx, hundredths); }
            if (row == PriceRow || row == SinceRow)
            {
                long now = ShareRules.Price(c), was = Yesterday(c), news = NewsToday(sim, c) ? c.NewsMove : 0;
                vm.Title = s.Get("why.share.price", "company", name);
                vm.Value = row == PriceRow ? PriceCoins(ctx, now) : (now > was ? "+" : "") + ctx.Fmt.Percent(Change(c));
                Add(s.Get("why.share.yesterday"), PriceCoins(ctx, was));
                if (news != 0) Add(s.Get("share.news." + c.News), Plus(news), s.Get("why.share.newsNote"));
                if (c.Status == CompanyStatus.Trading || now - was - news != 0) Add(s.Get("why.share.ordinary"), Plus(now - was - news), s.Get("why.share.ordinaryNote", "most", Percent(ctx, d.Most)));
                Add(s.Get("why.share.now"), PriceCoins(ctx, now));
                vm.Footnote = s.Get("why.share.newsLesson");
                return vm;
            }
            if (row == RoomRow)
            {
                WhyVm room = WhyAll(ctx, SpareRow);
                room.Title = s.Get("share.mayBuy");
                room.Value = ctx.Fmt.Coins(ShareRules.Room(sim, c));
                room.Rows.RemoveAll(r => r.Label == s.Get("why.share.limits")); // the list's, not this company's
                room.Rows.Add(new WhyRowVm(s.Get("why.share.limit"), Whole(ctx, ShareRules.Limit(sim)), s.Get("why.share.limitNote")));
                if (c.Paid > 0) room.Rows.Add(new WhyRowVm(s.Get("why.share.paid"), "\u2212" + Whole(ctx, c.Paid), s.Get("why.share.paidNote")));
                room.Rows.Add(new WhyRowVm(s.Get("why.share.less"), ctx.Fmt.Coins(ShareRules.Room(sim, c))));
                return room;
            }
            if (row == HoldRow)
            {
                vm.Title = s.Get("why.share.hold", "company", name);
                vm.Value = ctx.Fmt.Coins(ShareRules.Worth(c));
                Add(Shares(ctx, c.Shares), s.Get("why.share.times", "price", PriceCoins(ctx, ShareRules.Price(c))));
                if (c.Shares > 0) Add(s.Get("why.share.paid"), Whole(ctx, c.Paid), s.Get("why.share.paidNote"));
                return vm;
            }
            if (row >= BuyRow)
            {
                bool buying = row < SellRow;
                int step = row % 10;
                long n = step == 9 ? buying ? ShareRules.For(sim, c, ShareRules.Room(sim, c)) : c.Shares : buying ? ShareRules.For(sim, c, ShareRules.Steps(sim)[step]) : ShareRules.Steps(sim)[step] / ShareRules.Price(c);
                vm.Title = s.Get(buying ? "why.share.costs" : "why.share.gets", "shares", Shares(ctx, n));
                vm.Value = ctx.Fmt.Coins(buying ? ShareRules.Cost(sim, c, n) : ShareRules.Proceeds(sim, c, n));
                Add(s.Get("share.atPrice", "shares", Shares(ctx, n), "price", PriceCoins(ctx, ShareRules.Price(c))), Whole(ctx, n * ShareRules.Price(c)));
                Add(s.Get("share.feeRow", "fee", Percent(ctx, all.Fee)), (buying ? "+" : "\u2212") + Whole(ctx, ShareRules.Fee(sim, c, n)), s.Get("why.share.feeNote"));
                return vm;
            }
            if (row >= SellNowRow)
            {
                long before = Hundred(c.Before), shares = c.Status == CompanyStatus.Gone ? c.LostShares : c.Shares;
                Fixed part = row == SellNowRow ? all.Halves : row == RecoverRow ? all.Recovers : all.Pays;
                vm.Title = s.Get(row == SellNowRow ? "share.sellNow" : row == RecoverRow ? "share.ifRecovers" : c.Status == CompanyStatus.Gone ? "share.youGot" : "share.ifFails");
                vm.Value = ctx.Fmt.Coins(row == SellNowRow ? ShareRules.Proceeds(sim, c, shares) : row == RecoverRow ? shares * ShareRules.After(c, part) : c.Status == CompanyStatus.Gone ? c.LostPaid : ShareRules.IfFails(sim, c));
                Add(s.Get("why.share.before"), Whole(ctx, shares * before), s.Get("why.share.times", "price", PriceCoins(ctx, before)));
                Add(s.Get("why.share.part"), Part(ctx, part));
                if (row == SellNowRow) Add(s.Get("share.feeRow", "fee", Percent(ctx, all.Fee)), "\u2212" + Whole(ctx, ShareRules.Fee(sim, c, shares)));
                vm.Footnote = s.Get("why.share.troubleLesson", "fails", Part(ctx, all.Fails));
                return vm;
            }
            string value = row == UsualRow ? ctx.Fmt.Coins(d.Year[1]) : row == BadRow ? Whole(ctx, d.Year[0]) : row == DividendRow ? ctx.Fmt.Coins(ShareRules.Dividend(sim, c)) : null;
            string kind = row == DividendRow && d.Dividend == Fixed.Zero ? "none" : row.ToString(System.Globalization.CultureInfo.InvariantCulture);
            WhyVm words = WhyView.Words(ctx, "why.share.title." + row, value, "why.share." + kind, "company", name, "pct", Percent(ctx, d.Dividend), "held", Shares(ctx, c.Held), "price", PriceCoins(ctx, ShareRules.Price(c)), "good", Whole(ctx, d.Year[2]), "bad", Whole(ctx, d.Year[0]),
                "most", Percent(ctx, d.Most), "news", Lower(NewsOf(ctx, d)));
            words.Footnote = s.Get("why.share.lesson");
            return words;
        }

        private static long Hundred(Fixed price) { return (price * Fixed.FromInt(Money.Coin)).RoundToLong(); }

        private static WhyVm WhyAll(ViewContext ctx, int row)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new WhyVm { Footnote = s.Get("why.share.lesson") };
            if (row == SpareRow)
            {
                long owed = ShareRules.Owed(sim);
                vm.Title = s.Get("share.room");
                vm.Value = ctx.Fmt.Coins(System.Math.Min(ShareRules.Spare(sim), ShareRules.Limits(sim)));
                vm.Rows.Add(new WhyRowVm(s.Get("why.share.cash"), Whole(ctx, sim.State.Ledger.Cash)));
                vm.Rows.Add(new WhyRowVm(s.Get("why.share.owe"), owed == 0 ? "0" : "\u2212" + Whole(ctx, owed), s.Get("why.share.oweNote")));
                if (ShareRules.Limits(sim) < ShareRules.Spare(sim)) vm.Rows.Add(new WhyRowVm(s.Get("why.share.limits"), Whole(ctx, ShareRules.Limits(sim)), s.Get("why.share.limitsNote", "limit", Whole(ctx, ShareRules.Limit(sim)))));
                vm.Footnote = s.Get("why.share.borrowLesson");
                return vm;
            }
            Totals(ctx, out long worth, out long paid, out long dividends);
            long gain = Text.Formatter.WholeCoins(worth) - Text.Formatter.WholeCoins(paid);
            vm.Title = s.Get(row == WorthRow ? "share.figWorth" : row == GainRow ? gain < 0 ? "share.figLoss" : "share.figGain" : "why.share.dividends", "when", Ends(ctx));
            vm.Value = row == WorthRow ? ctx.Fmt.Coins(worth) : row == GainRow ? (gain > 0 ? "+" : "") + ctx.Fmt.Coins(gain * Money.Coin) : ctx.Fmt.Coins(dividends);
            foreach (CompanyState c in ShareRules.State(sim).Companies)
            {
                long v = row == WorthRow ? ShareRules.Worth(c) : row == GainRow ? ShareRules.Worth(c) - c.Paid : ShareRules.Dividend(sim, c);
                if (c.Shares == 0 || row == DividendsRow && v == 0) continue;
                vm.Rows.Add(new WhyRowVm(Name(ctx, c), row == GainRow ? Signed(ctx, v) : Whole(ctx, v), row == WorthRow ? s.Get("why.share.sharesAt", "shares", Shares(ctx, c.Shares), "price", PriceCoins(ctx, ShareRules.Price(c))) : row == GainRow ? s.Get("why.share.paidWas", "paid", Whole(ctx, c.Paid)) : s.Get("why.share.heldAt", "shares", Shares(ctx, c.Held), "pct", Percent(ctx, Def(ctx, ShareRules.Def(sim).IndexOf(c.Id)).Dividend))));
            }
            if (row == DividendsRow) vm.Footnote = s.Get("share.firstNote");
            return vm;
        }
    }
}
