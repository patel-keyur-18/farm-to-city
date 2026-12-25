using System;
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
    /// Your lots in the town's bonds on screen (spec 040 §3.7, US-163, Preview 32): the *Your lots* choice on a bond's issue row, the issue card's lots, a bond's row on the Debt tab, the lots
    /// sheet where you buy more (the bond's first season) and sell, *Town bonds you hold* on Your wealth, the buy and sell cards, and the *Why?* behind every figure.
    /// </summary>
    public static class YourBondSheet
    {
        public const string Kind = "BondLots", Why = "yourBond";
        public const int Held = 1, Most = 2, Coupon = 3, BuyRow = 4, SellRow = 5;

        private const string Max = "max", All = "all";

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(amount); }

        public static string LotsText(ViewContext ctx, long n) { return ctx.Strings.Plural("bond.lots", n); }

        private static BorrowingDef Def(ViewContext ctx) { return YourBondRules.Def(ctx.Sim); }

        private static string Work(ViewContext ctx, TownDebt d)
        {
            int u = UtilityRules.OfWork(ctx.Sim, d.WorkId);
            string name = u >= 0 ? UtilitySheet.Name(ctx, u) : ctx.Strings.Get("build.kind." + d.WorkId);
            return name.StartsWith("The ", StringComparison.Ordinal) ? char.ToUpperInvariant(name[4]) + name.Substring(5) : name; // "Highway junction bond", not "The highway junction bond"
        }

        private static string Icon(ViewContext ctx, TownDebt d) { return HighwayRules.IsWork(ctx.Sim, d.WorkId) ? "highway_gantry" : "scroll"; }

        /// <summary>What a bond pays one lot's face a season: the rate fixed on the day it was issued.</summary>
        private static long CouponOf(ViewContext ctx, TownDebt d, long lots) { return Money.MulRate(lots * Def(ctx).Lot, d.Rate); }

        // ---- the choice on the issue row ----

        /// <summary>The lots a sheet's <c>lots:N</c> argument asks for: 0 for none, <c>int.MaxValue</c> for the most.</summary>
        public static int LotsIn(string arg)
        {
            if (arg == null || !arg.StartsWith("lots:", StringComparison.Ordinal)) return 0;
            string v = arg.Substring(5);
            return v == Max ? int.MaxValue : int.TryParse(v, out int n) && n > 0 ? n : 0;
        }

        /// <summary>
        /// The <em>Your lots</em> choice under a bond's issue rows (G16): None, 2 lots, 4 lots, Most. Returns the lots chosen now (never more than the cap or your cash allow). The chips reopen
        /// the sheet in place with <c>lots:N</c>, which the presentation hands back in <see cref="ViewContext.PayLots"/>.
        /// </summary>
        internal static int IssueChoice(ViewContext ctx, SheetVm vm, long borrowed, Func<string, SheetRequest> at)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (TownDebtRules.Rate(sim, true) < Fixed.Zero) return 0; // a rating that takes no bond
            int cap = YourBondRules.MaxLots(sim, borrowed), most = YourBondRules.CanBuyMost(sim, borrowed, 0);
            vm.Lines.Add(new LineVm(s.Get("bond.lotsHeader", "lot", Coins(ctx, Def(ctx).Lot), "max", LotsText(ctx, cap), "face", Coins(ctx, cap * Def(ctx).Lot)), null));
            if (most == 0)
            {
                vm.Lines.Add(new LineVm(s.Get(cap == 0 ? "bond.lotsTooSmall" : "bond.lotsNoCash", "lot", Coins(ctx, Def(ctx).Lot), "cash", Coins(ctx, sim.State.Ledger.Cash)), null) { Dim = true });
                return 0;
            }
            int chosen = ctx.PayLots == int.MaxValue ? most : Math.Min(ctx.PayLots, most);
            var ids = new List<int> { 0 };
            foreach (int n in new[] { 2, 4 }) if (n < most) ids.Add(n);
            ids.Add(most);
            var tabs = new List<ActionVm>();
            foreach (int n in ids)
            {
                string label = n == 0 ? s.Get("bond.lotsNone") : n == most ? s.Get("bond.lotsMost", "n", ctx.Fmt.Integer(n)) : LotsText(ctx, n);
                tabs.Add(ActionVm.Open("replace:lots:" + (n == most ? Max : n.ToString()), label, at("lots:" + (n == most ? Max : n.ToString()))));
            }
            vm.Lines.Add(new LineVm(null, null) { Tabs = tabs, TabOn = "replace:lots:" + (chosen == 0 ? "0" : chosen == most ? Max : chosen.ToString()) });
            Fixed rate = TownDebtRules.Rate(sim, true);
            vm.Lines.Add(new LineVm(chosen == 0 ? s.Get("bond.lotsNoneNote")
                : s.Get("bond.lotsBuys", "lots", LotsText(ctx, chosen), "face", Coins(ctx, chosen * Def(ctx).Lot), "coupon", Coins(ctx, Money.MulRate(chosen * Def(ctx).Lot, rate)), "cash", Coins(ctx, sim.State.Ledger.Cash)), null));
            return chosen;
        }

        /// <summary>The issue card's lots (G16): what you buy, your coupon, your cash after.</summary>
        internal static void IssueCardRows(ViewContext ctx, ConfirmCardVm vm, Simulation after, CommissionWorks c, Fixed rate, Fixed part)
        {
            var s = ctx.Strings;
            long face = c.Lots * Def(ctx).Lot, season = Money.MulRate(face, rate);
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardBuy"), s.Get("bond.cardBuyValue", "lots", LotsText(ctx, c.Lots), "face", Coins(ctx, face))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardCoupon"), part < Fixed.One ? s.Get("bond.cardCouponPart", "season", Coins(ctx, season), "now", Coins(ctx, Money.MulRate(season, part))) : s.Get("bond.cardCouponFull", "season", Coins(ctx, season))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardCash"), Coins(ctx, after.State.Ledger.Cash)));
        }

        // ---- a bond's row on the treasury's Debt tab ----

        /// <summary>The line under a bond you may buy lots of (its first season) or hold lots of.</summary>
        internal static void DebtRow(ViewContext ctx, SheetVm vm, TownDebt d)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int held = YourBondRules.Held(sim, d.Id);
            bool open = YourBondRules.IsOpen(d);
            if (held == 0 && !open) return;
            long length = sim.Clock.SecondsPerSeason, left = length - sim.State.Clock.SimTime % length;
            int cap = YourBondRules.MaxLots(sim, d.Borrowed);
            var line = new LineVm(held > 0 ? s.Get("bond.youHold", "lots", LotsText(ctx, held), "face", Coins(ctx, held * Def(ctx).Lot)) : s.Get("bond.youHoldNone"), null, Why, d.Id * 10 + Held)
            {
                Note = open ? s.Get("bond.openFor", "time", ctx.Fmt.Duration(left), "max", LotsText(ctx, cap), "face", Coins(ctx, cap * Def(ctx).Lot))
                    : s.Get("bond.couponNote", "coupon", Coins(ctx, CouponOf(ctx, d, held)), "n", ctx.Fmt.Integer(Math.Max(1, d.Seasons - d.Closes))),
                Action = ActionVm.Open("lots:" + d.Id, s.Get(open ? "bond.lotsOpen" : "bond.lotsButton"), new SheetRequest(Kind, d.Id)),
            };
            vm.Lines.Add(line);
        }

        // ---- Your wealth ----

        /// <summary><em>Town bonds you hold</em> on Your wealth: a row for each bond.</summary>
        internal static void AddWealthRows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            PoliticsState p = sim.State.Township?.Politics;
            if (p == null || p.Lots.Count == 0) return;
            var s = ctx.Strings;
            vm.Lines.Add(LineVm.Header(s.Get("bond.wealthHdr")));
            foreach (TownDebt d in TreasuryRules.State(sim).Debts)
            {
                int held = YourBondRules.Held(sim, d.Id);
                if (held == 0) continue;
                vm.Lines.Add(new LineVm(s.Get("bond.rowYours", "work", Work(ctx, d), "lots", LotsText(ctx, held)), Coins(ctx, held * Def(ctx).Lot), Why, d.Id * 10 + Coupon)
                {
                    Icon = "scroll",
                    Note = s.Get("bond.couponNote", "coupon", Coins(ctx, CouponOf(ctx, d, held)), "n", ctx.Fmt.Integer(Math.Max(1, d.Seasons - d.Closes))),
                    Action = ActionVm.Open("lots:" + d.Id, s.Get("bond.lotsButton"), new SheetRequest(Kind, d.Id)),
                });
            }
        }

        // ---- the lots sheet ----

        private static string Pick(int buy, int sell) { return buy + ":" + sell; }

        /// <summary>The two chip rows' choices from the sheet's argument: "buy:sell", each a number or the most/all.</summary>
        private static void Parse(string arg, out string buy, out string sell)
        {
            buy = Max; sell = All;
            if (arg == null) return;
            string[] parts = arg.Split(':');
            if (parts.Length == 2) { buy = parts[0]; sell = parts[1]; }
        }

        private static int Value(string token, int most) { return token == Max || token == All ? most : int.TryParse(token, out int n) ? Math.Max(1, Math.Min(n, most)) : most; }

        private static LineVm Chips(ViewContext ctx, long debtId, string group, int total, bool all, string current, Func<string, string> argFor)
        {
            var s = ctx.Strings;
            var ids = new List<int>();
            foreach (int n in new[] { 1, 2 }) if (n < total) ids.Add(n);
            ids.Add(total);
            int on = Value(current, total);
            var tabs = new List<ActionVm>();
            foreach (int n in ids)
            {
                string token = n == total ? (all ? All : Max) : n.ToString();
                string label = n == total && total > 2 ? s.Get(all ? "bond.lotsAll" : "bond.lotsMost", "n", ctx.Fmt.Integer(n)) : LotsText(ctx, n);
                tabs.Add(ActionVm.Open("replace:" + group + token, label, new SheetRequest(Kind, debtId, argFor(token))));
            }
            return new LineVm(null, null) { Tabs = tabs, TabOn = "replace:" + group + (on == total ? (all ? All : Max) : on.ToString()) };
        }

        public static SheetVm Build(ViewContext ctx, long debtId, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TownDebt d = YourBondRules.Find(sim, debtId);
            var vm = new SheetVm { Icon = d == null ? "scroll" : Icon(ctx, d), Title = d == null ? s.Get("bond.title", "work", "") : s.Get("bond.title", "work", Work(ctx, d)), Subtitle = s.Get("bond.sub") };
            if (d == null) return vm;
            if (YourBondRules.Held(sim, debtId) == 0) vm.Subtitle = s.Get("bond.subNone");
            int held = YourBondRules.Held(sim, debtId), cap = YourBondRules.MaxLots(sim, d.Borrowed);
            bool open = YourBondRules.IsOpen(d);
            Parse(arg, out string buyTok, out string sellTok);
            vm.Lines.Add(new LineVm(s.Get("bond.held"), held == 0 ? s.Get("bond.heldNone") : s.Get("bond.heldValue", "lots", LotsText(ctx, held), "face", Coins(ctx, held * Def(ctx).Lot)), Why, debtId * 10 + Held));
            vm.Lines.Add(new LineVm(s.Get("bond.most"), s.Get("bond.mostValue", "lots", LotsText(ctx, cap), "face", Coins(ctx, cap * Def(ctx).Lot), "pct", ctx.Fmt.Percent(Def(ctx).LotMaxShare)), Why, debtId * 10 + Most));
            if (open)
            {
                long length = sim.Clock.SecondsPerSeason;
                vm.Lines.Add(LineVm.Header(s.Get("bond.buyHdr", "time", ctx.Fmt.Duration(length - sim.State.Clock.SimTime % length))));
                int most = YourBondRules.CanBuyMost(sim, d.Borrowed, held);
                if (most == 0)
                    vm.Lines.Add(new LineVm(s.Get(held >= cap ? "bond.buyCapped" : "bond.lotsNoCash", "lot", Coins(ctx, Def(ctx).Lot), "cash", Coins(ctx, sim.State.Ledger.Cash)), null) { Dim = true });
                else
                {
                    int n = Value(buyTok, most);
                    if (most > 1) vm.Lines.Add(Chips(ctx, debtId, "lots:b", most, false, buyTok, t => t + ":" + sellTok));
                    vm.Lines.Add(new LineVm(s.Get("bond.buyRow", "lots", LotsText(ctx, n)), null, Why, debtId * 10 + BuyRow)
                    {
                        Icon = "coin", Note = s.Get("bond.buyNote", "face", Coins(ctx, n * Def(ctx).Lot), "cash", Coins(ctx, sim.State.Ledger.Cash)),
                        Action = ActionVm.Checked(ctx, "buy", s.Get("bond.buy"), null, ActionKind.Primary, at => new BuyTownBond(at, debtId, n)),
                    });
                }
            }
            if (held > 0)
            {
                vm.Lines.Add(LineVm.Header(s.Get("bond.sellHdr")));
                int n = Value(sellTok, held);
                if (held > 1) vm.Lines.Add(Chips(ctx, debtId, "lots:s", held, true, sellTok, t => buyTok + ":" + t));
                long price = YourBondRules.SalePrice(sim, d, n, out long accrued);
                long sale = price - accrued;
                vm.Lines.Add(new LineVm(s.Get("bond.sellRow", "lots", LotsText(ctx, n)), null, Why, debtId * 10 + SellRow)
                {
                    Icon = "coin", Note = s.Get("bond.sellNote", "percent", ctx.Fmt.Percent(Def(ctx).LotSale), "face", Coins(ctx, n * Def(ctx).Lot), "sale", Coins(ctx, sale), "earned", Coins(ctx, accrued)),
                    Action = ActionVm.Checked(ctx, "sell", s.Get("bond.sell"), null, ActionKind.Secondary, at => new SellTownBond(at, debtId, n)),
                });
            }
            return vm;
        }

        // ---- the cards ----

        internal static string Subject(ViewContext ctx, long debtId)
        {
            TownDebt d = YourBondRules.Find(ctx.Sim, debtId);
            return d == null ? null : ctx.Strings.Get("bond.cardSubject", "work", Work(ctx, d));
        }

        internal static void BuyCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, BuyTownBond c)
        {
            var s = ctx.Strings;
            TownDebt d = YourBondRules.Find(sim, c.DebtId);
            long face = c.Lots * Def(ctx).Lot;
            int now = YourBondRules.Held(after, c.DebtId);
            vm.Title = s.Get("bond.buyTitle", "lots", LotsText(ctx, c.Lots));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardPay"), Coins(ctx, face)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardCash"), Coins(ctx, after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardHold"), s.Get("bond.cardHoldValue", "lots", LotsText(ctx, now), "face", Coins(ctx, now * Def(ctx).Lot), "max", Coins(ctx, YourBondRules.MaxLots(sim, d.Borrowed) * Def(ctx).Lot))));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardCoupon"), s.Get("bond.cardCouponValue", "rate", ctx.Fmt.Percent(d.Rate), "season", Coins(ctx, CouponOf(ctx, d, now)))));
            Fixed part = TownDebtRules.PartLeft(sim);
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardNext"), s.Get("bond.cardNextValue", "now", Coins(ctx, Money.MulRate(Money.MulRate(face, d.Rate), part)))));
        }

        internal static void SellCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, SellTownBond c)
        {
            var s = ctx.Strings;
            TownDebt d = YourBondRules.Find(sim, c.DebtId);
            long face = c.Lots * Def(ctx).Lot, price = YourBondRules.SalePrice(sim, d, c.Lots, out long accrued), sale = price - accrued;
            vm.Title = s.Get("bond.sellTitle", "lots", LotsText(ctx, c.Lots));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardFace"), Coins(ctx, face)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardSale", "percent", ctx.Fmt.Percent(Def(ctx).LotSale)), Coins(ctx, sale)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardEarned"), Coins(ctx, accrued)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardGet"), Coins(ctx, price), total: true));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardLose"), Coins(ctx, face - sale)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("bond.cardStops"), s.Get("bond.cardStopsValue", "season", Coins(ctx, CouponOf(ctx, d, c.Lots)))));
        }
    }

    public static partial class WhyView
    {
        internal static WhyVm YourBondWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long debtId = id / 10;
            int part = (int)(id % 10);
            TownDebt d = YourBondRules.Find(sim, debtId);
            BorrowingDef def = YourBondRules.Def(sim);
            int held = YourBondRules.Held(sim, debtId);
            WhyVm vm;
            if (d == null) return Gone(ctx);
            switch (part)
            {
                case YourBondSheet.Held:
                    vm = New(ctx, "why.bond.held.title", YourBondSheet.LotsText(ctx, held));
                    Row(vm, ctx, "why.bond.lot", ctx.Fmt.Coins(def.Lot));
                    Row(vm, ctx, "why.bond.face", ctx.Fmt.Coins(held * def.Lot));
                    Text(vm, ctx, "why.bond.held.text");
                    return vm;
                case YourBondSheet.Most:
                    vm = New(ctx, "why.bond.most.title", YourBondSheet.LotsText(ctx, YourBondRules.MaxLots(sim, d.Borrowed)));
                    Row(vm, ctx, "why.bond.issue", ctx.Fmt.Coins(d.Borrowed));
                    Row(vm, ctx, "why.bond.share", ctx.Fmt.Percent(def.LotMaxShare));
                    Text(vm, ctx, "why.bond.most.text");
                    return vm;
                case YourBondSheet.Coupon:
                    vm = New(ctx, "why.bond.coupon.title", s.Get("bond.couponValue", "amount", ctx.Fmt.Coins(Sim.Core.Finance.Money.MulRate(held * def.Lot, d.Rate))));
                    Row(vm, ctx, "why.bond.face", ctx.Fmt.Coins(held * def.Lot));
                    Row(vm, ctx, "why.bond.rate", ctx.Fmt.Percent(d.Rate));
                    Row(vm, ctx, "why.bond.left", ctx.Fmt.Integer(Math.Max(1, d.Seasons - d.Closes)));
                    Text(vm, ctx, "why.bond.coupon.text");
                    return vm;
                case YourBondSheet.BuyRow:
                    vm = New(ctx, "why.bond.buy.title", ctx.Fmt.Coins(def.Lot));
                    Row(vm, ctx, "why.bond.cash", ctx.Fmt.Coins(sim.State.Ledger.Cash));
                    Row(vm, ctx, "why.bond.room", YourBondSheet.LotsText(ctx, Math.Max(0, YourBondRules.MaxLots(sim, d.Borrowed) - held)));
                    Text(vm, ctx, "why.bond.buy.text", "rate", ctx.Fmt.Percent(d.Rate));
                    return vm;
                default:
                    vm = New(ctx, "why.bond.sell.title", ctx.Fmt.Percent(def.LotSale));
                    Row(vm, ctx, "why.bond.face", ctx.Fmt.Coins(held * def.Lot));
                    Row(vm, ctx, "why.bond.salePrice", ctx.Fmt.Percent(def.LotSale));
                    Text(vm, ctx, "why.bond.sell.text");
                    return vm;
            }
        }

        private static WhyVm Gone(ViewContext ctx) { return New(ctx, "why.bond.gone.title", null); }
    }
}
