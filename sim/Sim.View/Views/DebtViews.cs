using System;
using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The town's borrowing on screen (spec 040 §3.1 to §3.4, §7, Preview 28, US-166): how to pay on a work's sheet, the borrow card, the treasury's Debt tab and the rating's *Why?*. A row's
    /// *Why?* is the <see cref="Why"/> source: the debt's id × 100 plus the row, or just the row.
    /// </summary>
    public static class DebtSheet
    {
        public const string Why = "townDebt";
        public const int Rating = 1, Room = 2, Owed = 3, Saved = 4, Advance = 5, Pay = 6, Waiting = 7;

        private static readonly int[] LoanTerms = { 16, 8, 4 };
        private static readonly int[] BondTerms = { 24, 16, 8 };

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(amount); }

        internal static string Work(ViewContext ctx, string workId)
        {
            int u = UtilityRules.OfWork(ctx.Sim, workId);
            return u >= 0 ? UtilitySheet.Name(ctx, u) : ctx.Strings.Get("build.kind." + workId);
        }

        /// <summary>A work's name after "the": "The highway junction" and "Water tower" read "the highway junction" and "the water tower".</summary>
        private static string InSentence(string name)
        {
            if (name.StartsWith("The ", StringComparison.Ordinal)) name = name.Substring(4);
            return name.Length == 0 ? name : char.ToLowerInvariant(name[0]) + name.Substring(1);
        }

        private static string Grade(ViewContext ctx, int grade) { return ctx.Strings.Get("debt.grade." + TownDebtRules.Def(ctx.Sim).Grades[grade].Id); }

        /// <summary>Whether this work can be paid for by borrowing: from the Town, and big enough for a loan.</summary>
        public static bool Offers(Simulation sim, long cost) { return TownDebtRules.On(sim) && cost >= MarketRules.Indexed(sim, TownDebtRules.Def(sim).LoanMinWork); }

        // ---- how to pay, on a work's sheet ----

        /// <summary>The rows of ways to pay for a work: the town's cash, a gift in its place when short, a loan over each term and a bond.</summary>
        public static void AddPayRows(ViewContext ctx, SheetVm vm, string workId, long cost, long gift, Func<string, SheetRequest> lotsAt = null)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (ElectionRules.InOpposition(sim)) { RivalSheet.PayRows(ctx, vm, workId, cost); return; } // the chair's powers are the rival's (spec 041 §3.6)
            BorrowingDef d = TownDebtRules.Def(sim);
            long cash = sim.State.Treasury.Cash, grant = ElectionRules.GrantFor(sim, cost), need = cost - grant; // the regional grant pays first (spec 041 §3.4)
            vm.Lines.Add(LineVm.Header(s.Get("debt.howToPay")));
            if (grant > 0) vm.Lines.Add(new LineVm(s.Get("debt.grant"), Coins(ctx, grant), ElectionSheet.GrantWhy) { Icon = "coin", Note = s.Get("debt.grantNote") });
            var town = new LineVm(s.Get("debt.townMoney"), null) { Icon = "coin", Note = cash >= need ? s.Get("debt.townHas", "cash", Coins(ctx, cash)) : s.Get("debt.townShort", "short", Coins(ctx, need - cash)) };
            town.Action = cash >= need
                ? ActionVm.Checked(ctx, "commission", s.Get("debt.build"), null, ActionKind.Primary, at => new CommissionWorks(at, workId))
                : new ActionVm("commission", s.Get("debt.build"), null, ActionKind.Primary, false, null, null, null); // the note says by how much
            vm.Lines.Add(town);
            if (cash < need && gift > 0)
            {
                var row = new LineVm(s.Get("debt.yourGift"), null) { Icon = "coin", Note = s.Get("utility.giveAndBuild", "gift", Coins(ctx, gift)) };
                row.Action = ActionVm.Checked(ctx, "give", s.Get("debt.build"), null, ActionKind.Secondary, at => new CommissionWorks(at, workId, gift));
                vm.Lines.Add(row);
            }
            foreach (int term in LoanTerms) vm.Lines.Add(Offer(ctx, workId, cost, false, term));
            AddPartRow(ctx, vm, workId, cost, cash);
            if (cost < MarketRules.Indexed(sim, d.BondMinWork))
                vm.Lines.Add(new LineVm(s.Get("debt.bond"), null, Why, Pay) { Icon = "scroll", Note = s.Get("debt.bondTooSmall", "min", Coins(ctx, MarketRules.Indexed(sim, d.BondMinWork))), Dim = true });
            else
            {
                var chooser = new SheetVm(); // drawn under the bond rows (Preview 32), but the rows need what it chose
                int lots = lotsAt == null ? 0 : YourBondSheet.IssueChoice(ctx, chooser, need, lotsAt);
                foreach (int term in BondTerms) vm.Lines.Add(Offer(ctx, workId, cost, true, term, lots));
                vm.Lines.AddRange(chooser.Lines);
            }
        }

        /// <summary>When the whole cost is over the limit even over the longest term: borrow what the limit allows, and the town adds the rest (Preview 30).</summary>
        private static void AddPartRow(ViewContext ctx, SheetVm vm, string workId, long cost, long cash)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            const int seasons = 16;
            long need = cost - ElectionRules.GrantFor(sim, cost); // what the regional grant leaves (spec 041 §3.4)
            if (TownDebtRules.Check(sim, cost, false, need, seasons) != RejectReason.OverDebtLimit) return;
            long part = TownDebtRules.MaxBorrow(sim, need, seasons);
            if (part <= 0 || TownDebtRules.Check(sim, cost, false, part, seasons) != RejectReason.None) return;
            long rest = need - part;
            var line = new LineVm(s.Get("debt.partRow"), null, Why, Pay) { Icon = "coin" };
            string label = s.Get("debt.borrow");
            if (cash >= rest)
            {
                line.Note = s.Get("debt.partNote", "amount", Coins(ctx, part), "rest", Coins(ctx, rest), "cost", Coins(ctx, TownDebtRules.NewCost(sim, false, part, seasons)));
                line.Action = ActionVm.Checked(ctx, "loan:part", label, null, ActionKind.Primary, at => new CommissionWorks(at, workId, 0, part, false, seasons));
            }
            else
            {
                line.Note = s.Get("debt.partShort", "rest", Coins(ctx, rest));
                line.NoteTone = Tone.Warn;
                line.Action = new ActionVm("loan:part", label, null, ActionKind.Primary, false, null, null, null);
            }
            vm.Lines.Add(line);
        }

        private static LineVm Offer(ViewContext ctx, string workId, long cost, bool bond, int term, int lots = 0)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long amount = cost - ElectionRules.GrantFor(sim, cost); // the regional grant pays first, and the rest is borrowed (spec 041 §3.4)
            RejectReason why = TownDebtRules.Check(sim, cost, bond, amount, term);
            long first = TownDebtRules.NewCost(sim, bond, amount, term);
            var line = new LineVm(s.Get(bond ? "debt.bondTerm" : "debt.loanTerm", "n", ctx.Fmt.Integer(term)), null, Why, Pay) { Icon = bond ? "scroll" : "coin" };
            line.Note = why == RejectReason.OverDebtLimit ? s.Get("debt.overLimit", "cost", Coins(ctx, first), "limit", Coins(ctx, TownDebtRules.Limit(sim)))
                : why == RejectReason.None ? s.Get(bond ? "debt.bondCost" : "debt.loanCost", "cost", Coins(ctx, first)) : ctx.Reject(why);
            if (why != RejectReason.None) line.NoteTone = Tone.Warn;
            string label = s.Get(bond ? "debt.issue" : "debt.borrow");
            line.Action = why == RejectReason.None
                ? ActionVm.Checked(ctx, (bond ? "bond:" : "loan:") + term, label, null, ActionKind.Primary, at => new CommissionWorks(at, workId, 0, amount, bond, term, bond ? lots : 0))
                : new ActionVm((bond ? "bond:" : "loan:") + term, label, null, ActionKind.Primary, false, null, null, null); // the note says why
            return line;
        }

        // ---- the borrow card ----

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, CommissionWorks c)
        {
            var s = ctx.Strings;
            Fixed rate = TownDebtRules.Rate(sim, c.Bond);
            long first = c.Borrow / c.Seasons + Sim.Core.Finance.Money.MulRate(c.Borrow, rate);
            Fixed part = TownDebtRules.PartLeft(sim); // the first close charges only this much of a season
            long season = Sim.Core.Finance.Money.MulRate(c.Borrow, rate);
            long interest = c.Bond ? season * c.Seasons + Sim.Core.Finance.Money.MulRate(season, part < Fixed.One ? part : Fixed.Zero) : Sim.Core.Finance.Money.MulRate(c.Borrow / c.Seasons, rate) * (c.Seasons * (c.Seasons + 1) / 2);
            vm.Title = s.Get("debt.cardTitle", "work", InSentence(Work(ctx, c.WorkId)));
            vm.Subtitle = s.Get(c.Bond ? "debt.cardBondFrom" : "debt.cardLoanFrom");
            vm.Rows.Add(new ConfirmRowVm(s.Get("debt.cardBorrows"), Coins(ctx, c.Borrow)));
            long adds = sim.State.Treasury.Cash - after.State.Treasury.Cash; // the work's cost less what is borrowed: from the town's own money
            if (adds > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("debt.cardAdds"), Coins(ctx, adds)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("debt.cardTerm"), s.Get("debt.cardTermValue", "n", ctx.Fmt.Integer(c.Seasons), "rate", ctx.Fmt.Percent(rate), "grade", Grade(ctx, TownDebtRules.Grade(sim)))));
            if (part < Fixed.One) vm.Rows.Add(new ConfirmRowVm(s.Get("debt.cardNow"), Coins(ctx, Sim.Core.Finance.Money.MulRate(first, part))));
            vm.Rows.Add(new ConfirmRowVm(s.Get(c.Bond ? "debt.cardEach" : "debt.cardFirst"), Coins(ctx, first)));
            if (c.Lots > 0) YourBondSheet.IssueCardRows(ctx, vm, after, c, rate, part); // your lots, in the same tap (G16)
            else vm.Rows.Add(new ConfirmRowVm(s.Get("debt.cardBack"), s.Get("debt.cardBackValue", "total", Coins(ctx, c.Borrow + interest), "interest", Coins(ctx, interest)), total: true));
        }

        /// <summary>The card's warning: debts come first and there is no paying early.</summary>
        internal static string Warning(ViewContext ctx, bool lots = false) { return lots ? ctx.Strings.Get("debt.cardWarnLots", "percent", ctx.Fmt.Percent(YourBondRules.Def(ctx.Sim).LotSale)) : ctx.Strings.Get("debt.cardWarn"); }

        // ---- the treasury's Debt tab ----

        internal static void Tab(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TreasuryState st = sim.State.Treasury;
            long limit = TownDebtRules.Limit(sim), used = TownDebtRules.DebtCost(sim);
            vm.Lines.Add(new LineVm(s.Get("debt.rating"), Grade(ctx, TownDebtRules.Grade(sim)), Why, Rating) { Icon = "happiness", Note = s.Get("debt.ratingNote") });
            vm.Lines.Add(new LineVm(s.Get("debt.room"), s.Get("debt.roomValue", "left", Coins(ctx, System.Math.Max(0, limit - used)), "limit", Coins(ctx, limit)), Why, Room) { Icon = "coin", Note = s.Get("debt.roomNote") });
            long advance = TownDebtRules.Advance(sim);
            if (advance > 0) vm.Lines.Add(new LineVm(s.Get("debt.advance"), Coins(ctx, advance), Why, Advance) { Icon = "coin", Note = s.Get("debt.advanceNote"), NoteTone = Tone.Warn });
            vm.Lines.Add(LineVm.Header(s.Get("debt.owes")));
            if (st.Debts.Count == 0) vm.Lines.Add(new LineVm(s.Get("debt.nothing"), null) { Dim = true });
            foreach (TownDebt debt in st.Debts)
            {
                vm.Lines.Add(new LineVm(s.Get(debt.Bond ? "debt.rowBond" : "debt.rowLoan", "work", Work(ctx, debt.WorkId)), s.Get("debt.thisSeason", "amount", Coins(ctx, debt.Closes == 0 ? Sim.Core.Finance.Money.MulRate(TownDebtRules.SeasonCost(debt), debt.FirstShare) : TownDebtRules.SeasonCost(debt))), Why, debt.Id * 100 + Owed)
                {
                    Icon = debt.Bond ? "scroll" : "coin",
                    Note = s.Get("debt.rowNote", "owed", Coins(ctx, debt.Owed), "n", ctx.Fmt.Integer(System.Math.Max(1, debt.Seasons - debt.Closes)), "rate", ctx.Fmt.Percent(debt.Rate)),
                });
                if (debt.Bond) YourBondSheet.DebtRow(ctx, vm, debt); // your lots in it, or lots to buy in its first season (spec 040 §3.7)
            }
            long bonds = 0;
            foreach (TownDebt debt in st.Debts) if (debt.Bond) bonds += debt.Borrowed;
            if (bonds > 0) vm.Lines.Add(new LineVm(s.Get("debt.saved"), s.Get("debt.savedValue", "amount", Coins(ctx, TownDebtRules.Reserve(sim)), "of", Coins(ctx, bonds)), Why, Saved) { Icon = "coin", Note = s.Get("debt.savedNote") });
        }

        /// <summary>The This-season row when the district will hold its grant back (G10).</summary>
        internal static void AddWaiting(ViewContext ctx, SheetVm vm)
        {
            if (!TownDebtRules.GrantsWait(ctx.Sim)) return;
            var s = ctx.Strings;
            TreasuryRules.GrantsNow(ctx.Sim, out long untied, out long tied, out _);
            vm.Lines.Add(new LineVm(s.Get("debt.waiting"), s.Get("debt.held", "amount", Coins(ctx, untied + tied)), Why, Waiting)
            {
                Icon = "coin", Note = s.Get("debt.waitingNote", "income", Coins(ctx, TownDebtRules.RegularIncome(ctx.Sim) * TownDebtRules.Def(ctx.Sim).GrantWaitSeasons)), NoteTone = Tone.Warn,
            });
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            BorrowingDef d = TownDebtRules.Def(sim);
            string[] keys = { "", "rating", "room", "owed", "saved", "advance", "pay", "waiting" };
            var vm = new WhyVm { Title = s.Get("why.debt." + keys[row] + ".title"), Value = row == Rating ? Grade(ctx, TownDebtRules.Grade(sim)) : "" };
            if (row == Rating)
            {
                TownDebtRules.Parts p = TownDebtRules.Read(sim);
                vm.Rows.Add(new WhyRowVm(s.Get("why.debt.own"), s.Get("why.debt.points", "value", ctx.Fmt.Percent(p.OwnShare), "n", ctx.Fmt.Integer(p.OwnPoints))));
                vm.Rows.Add(new WhyRowVm(s.Get("why.debt.surplus"), s.Get("why.debt.points", "value", s.Get("why.debt.of4", "n", ctx.Fmt.Integer(p.Surplus)), "n", ctx.Fmt.Integer(p.SurplusPoints))));
                vm.Rows.Add(new WhyRowVm(s.Get("why.debt.cash"), s.Get("why.debt.points", "value", s.Get("why.debt.seasons", "n", ctx.Fmt.Decimal1(p.CashSeasons > Fixed.FromInt(99) ? Fixed.FromInt(99) : p.CashSeasons)), "n", ctx.Fmt.Integer(p.CashPoints))));
                vm.Rows.Add(new WhyRowVm(s.Get("why.debt.burden"), s.Get("why.debt.points", "value", ctx.Fmt.Percent(p.Burden), "n", ctx.Fmt.Integer(p.BurdenPoints))));
                CreditGradeDef g = d.Grades[TownDebtRules.Grade(sim)];
                vm.Footnote = s.Get(TownDebtRules.Advance(sim) > 0 || sim.State.Treasury.LowCloses > 0 ? "why.debt.lowFoot" : "why.debt.foot", "n", ctx.Fmt.Integer(TownDebtRules.Points(sim)),
                    "loan", ctx.Fmt.Percent(g.LoanRate), "bond", g.BondRate < Fixed.Zero ? s.Get("why.debt.noBond") : ctx.Fmt.Percent(g.BondRate));
                return vm;
            }
            TreasuryRules.GrantsNow(sim, out long untied, out long tied, out _);
            TownDebt debt = null;
            foreach (TownDebt x in sim.State.Treasury.Debts) if (x.Id == id / 100) debt = x;
            vm.Rows.Add(new WhyRowVm(s.Get("why.debt." + keys[row] + ".text",
                "income", Coins(ctx, TownDebtRules.RegularIncome(sim)), "limit", Coins(ctx, TownDebtRules.Limit(sim)), "pct", ctx.Fmt.Percent(d.BurdenLimit), "used", Coins(ctx, TownDebtRules.DebtCost(sim)),
                "years", Coins(ctx, TownDebtRules.RegularIncome(sim) * d.GrantWaitSeasons), "held", Coins(ctx, untied + tied), "borrowed", Coins(ctx, debt?.Borrowed ?? 0), "owed", Coins(ctx, debt?.Owed ?? 0),
                "rate", ctx.Fmt.Percent(debt?.Rate ?? Fixed.Zero), "closes", ctx.Fmt.Integer(d.AdvanceCloses)), null));
            return vm;
        }
    }
}
