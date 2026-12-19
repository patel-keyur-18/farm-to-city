using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Market;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The construction firm's screens (spec 038 §7, Preview 11, US-305): its market and sizes, its pool of mason-days and where they went, its size, and the one line a build card
    /// says about it (G16). A row's *Why?* is the <see cref="Why"/> source, its id the business (or type) × 100 plus the row.
    /// </summary>
    public static class FirmSheets
    {
        public const string Why = "firm";

        public const int Pool = 1, Mine = 2, Theirs = 3, Outside = 4, LastMine = 5, LastTheirs = 6, LastOutside = 7, Crew = 8, Size = 9, Council = 10, LastCouncil = 11,
            RateOwn = 30, RateBuilders = 31, RateOutside = 32, Speed = 33, Plot = 34, SizeRow = 35;

        /// <summary>"Small: 6 workers, 240 mason-days a season".</summary>
        public static string SizeText(ViewContext ctx, BusinessTypeDef t, int size)
        {
            CrewSize z = t.Crew.Sizes[size];
            return ctx.Strings.Get("firm.sizeText", "size", MillSheets.SizeName(ctx, size), "posts", ctx.Fmt.Integer(z.Posts), "days", ctx.Fmt.Integer(z.Capacity));
        }

        // ---- before you spend ----

        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            FirmDef f = t.Firm;
            ConstructionDef d = ConstructionRules.Def(sim);
            vm.Lines.Add(new LineVm(s.Get("firm.rateOwn"), s.Get("firm.rateOwnValue", "own", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateOwn)), "hired", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.MasonDay))), Why, type * 100L + RateOwn) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.rateBuilders"), s.Get("firm.perDay", "rate", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateBuilders))), Why, type * 100L + RateBuilders) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.rateOutside"), s.Get("firm.perDay", "rate", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateOutside))), Why, type * 100L + RateOutside) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.speed"), s.Get("firm.speedValue", "n", ctx.Fmt.Integer(f.Speed)), Why, type * 100L + Speed));
            vm.Lines.Add(new LineVm(s.Get("mill.needsPlot"), s.Get("firm.needsPlotValue"), Why, type * 100L + Plot) { Icon = "field" });
            vm.Lines.Add(LineVm.Header(s.Get("mill.chooseSize")));
            for (int z = 0; z < t.Crew.Sizes.Count; z++)
            {
                int size = z;
                BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, t.OwnPerDay, t.Fee, 0, null, -1, -1, size);
                var row = new LineVm(s.Get("mill.sizeTitle", "size", MillSheets.SizeName(ctx, size), "posts", ctx.Fmt.Integer(t.Crew.Sizes[size].Posts)),
                    s.Get("firm.sizeDetail", "days", ctx.Fmt.Integer(t.Crew.Sizes[size].Capacity), "cost", ctx.Fmt.Coins(p.Cost), "profit", ctx.Fmt.Coins(p.Profit)), Why, (type * 10L + size) * 100 + SizeRow);
                row.Action = ActionVm.Open("plan:" + size, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(false, false, size)));
                vm.Lines.Add(row);
            }
            return vm;
        }

        // ---- the sheet ----

        private static string DaysCoins(ViewContext ctx, long days, long coins) { return ctx.Strings.Get("firm.daysValue", "days", ctx.Fmt.Integer(days), "coins", ctx.Fmt.Coins(coins)); }

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id * 100;
            CrewState c = b.Crewed;
            FirmState f = b.Firm;
            bool open = b.Status == BusinessStatus.Open, crew = CrewRules.Paid(sim, b), building = b.Status == BusinessStatus.Building;
            vm.Lines.Add(new LineVm(s.Get("mill.workers"), building ? s.Get("mill.workersOpens") : crew ? s.Get("mill.workersValue", "posts", ctx.Fmt.Integer(CrewRules.Posts(sim, b)), "town", ctx.Fmt.Integer(c.Members.Count)) : s.Get("mill.workersNone"), Why, id + Crew)
                { Icon = "population", Note = crew || building ? null : s.Get("mill.workersUnpaid"), NoteTone = crew || building ? Tone.Plain : Tone.Warn });
            if (!open) return;
            vm.Lines.Add(new LineVm(s.Get("firm.pool"), s.Get("firm.poolValue", "left", ctx.Fmt.Integer(f.PoolLeft), "all", ctx.Fmt.Integer(FirmRules.SeasonDays(sim, b))), Why, id + Pool));
            vm.Lines.Add(LineVm.Header(s.Get("firm.thisSeason")));
            vm.Lines.Add(new LineVm(s.Get("firm.own"), DaysCoins(ctx, f.Days[FirmState.Own], f.Earned[FirmState.Own]), Why, id + Mine) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.theirs"), DaysCoins(ctx, f.Days[FirmState.Builders], f.Earned[FirmState.Builders]), Why, id + Theirs) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.council"), DaysCoins(ctx, f.Days[FirmState.Council], f.Earned[FirmState.Council]), Why, id + Council) { Icon = "coin" }); // spec 041 §3.8: tenders you won
            long rest = FirmRules.Rate(sim, t.Firm, FirmState.Outside, f.PoolLeft);
            vm.Lines.Add(new LineVm(s.Get("firm.outside"), s.Get("firm.outsideNow", "days", ctx.Fmt.Integer(f.PoolLeft), "coins", ctx.Fmt.Coins(rest)), Why, id + Outside) { Icon = "coin" });
            vm.Lines.Add(LineVm.Header(s.Get("firm.lastSeason")));
            vm.Lines.Add(new LineVm(s.Get("firm.own"), DaysCoins(ctx, f.LastDays[FirmState.Own], f.LastEarned[FirmState.Own]), Why, id + LastMine) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.theirs"), DaysCoins(ctx, f.LastDays[FirmState.Builders], f.LastEarned[FirmState.Builders]), Why, id + LastTheirs) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.council"), DaysCoins(ctx, f.LastDays[FirmState.Council], f.LastEarned[FirmState.Council]), Why, id + LastCouncil) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("firm.outside"), DaysCoins(ctx, f.LastDays[FirmState.Outside], f.LastEarned[FirmState.Outside]), Why, id + LastOutside) { Icon = "coin" });
        }

        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            CrewState c = b.Crewed;
            long id = b.Id;
            var size = new LineVm(s.Get("mill.size"), SizeText(ctx, t, c.Size), Why, id * 100 + Size);
            if (c.NextSize >= 0) { size.Note = s.Get("firm.building", "size", MillSheets.SizeName(ctx, c.NextSize).ToLowerInvariant()); }
            if (c.Size + 1 < t.Crew.Sizes.Count)
            {
                int next = c.Size + 1;
                size.Action = ActionVm.Checked(ctx, "enlarge", s.Get("mill.makeLarger"), null, ActionKind.Primary, at => new Sim.Core.Commands.EnlargeBusiness(at, id, next));
            }
            vm.Lines.Add(size);
        }

        // ---- the one line a build card says about the firm (G16) ----

        /// <summary>The card's line (label and value) for a quote, or null when you have no firm (nothing to say).</summary>
        public static (string Label, string Value)? CardLine(ViewContext ctx, BuildQuote q)
        {
            var s = ctx.Strings;
            if (q.FirmWhy == FirmWhy.NoFirm || q.FirmWhy == FirmWhy.NotForCouncil) return null;
            string label = s.Get("firm.cardLabel");
            switch (q.FirmWhy)
            {
                case FirmWhy.Takes:
                    return (label, s.Get("firm.cardTakes", "rate", ctx.Fmt.Coins(q.MasonDays == 0 ? 0 : q.MasonPay / q.MasonDays), "left", ctx.Fmt.Integer(q.FirmLeft - q.MasonDays)));
                case FirmWhy.Short:
                    return (label, s.Get("firm.cardShort", "left", ctx.Fmt.Integer(q.FirmLeft), "need", ctx.Fmt.Integer(q.MasonDays)));
                case FirmWhy.NoForeman:
                    return (label, s.Get("firm.cardNoForeman"));
                default:
                    return (label, s.Get("firm.cardClosed"));
            }
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            long param = id / 100;
            Business b = row < RateOwn ? sim.State.Businesses?.Find(param) : null;
            BusinessTypeDef t = b != null ? BusinessRules.TypeOf(sim, b) : System.Linq.Enumerable.First(BusinessRules.Defs(sim).Types, x => x.IsFirm);
            FirmDef f = t.Firm;
            ConstructionDef d = ConstructionRules.Def(sim);
            WhyVm vm;
            switch (row)
            {
                case Crew:
                    vm = New(ctx, "why.firm.crew.title", b == null ? "" : ctx.Fmt.Integer(CrewRules.Posts(sim, b)));
                    Text(vm, ctx, "why.firm.crew.text", "wage", ctx.Fmt.Coins(CrewRules.PostWage(sim, t)), "perPost", ctx.Fmt.Integer(t.Crew.Sizes[0].Capacity / t.Crew.Sizes[0].Posts));
                    if (b != null) Row(vm, ctx, "why.mill.crew.town", ctx.Fmt.Integer(b.Crewed.Members.Count));
                    if (b != null) Row(vm, ctx, "why.mill.crew.neighbours", ctx.Fmt.Integer(CrewRules.Posts(sim, b) - 1 - b.Crewed.Members.Count));
                    return vm;
                case Pool:
                    vm = New(ctx, "why.firm.pool.title", b == null ? "" : ctx.Fmt.Integer(b.Firm.PoolLeft));
                    Text(vm, ctx, "why.firm.pool.text", "perPost", ctx.Fmt.Integer(b == null ? 40 : FirmRules.SeasonDays(sim, b) / System.Math.Max(1, b.Crewed.Size == 0 ? t.Crew.Sizes[0].Posts : t.Crew.Sizes[b.Crewed.Size].Posts)));
                    return vm;
                case Mine:
                case LastMine:
                    vm = New(ctx, "why.firm.own.title", b == null ? "" : ctx.Fmt.Coins(row == Mine ? b.Firm.Earned[FirmState.Own] : b.Firm.LastEarned[FirmState.Own]));
                    Text(vm, ctx, "why.firm.own.text", "rate", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateOwn)), "hired", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.MasonDay)));
                    return vm;
                case Theirs:
                case LastTheirs:
                    vm = New(ctx, "why.firm.builders.title", b == null ? "" : ctx.Fmt.Coins(row == Theirs ? b.Firm.Earned[FirmState.Builders] : b.Firm.LastEarned[FirmState.Builders]));
                    Text(vm, ctx, "why.firm.builders.text", "rate", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateBuilders)));
                    return vm;
                case Council:
                case LastCouncil:
                    vm = New(ctx, "why.firm.council.title", b == null ? "" : ctx.Fmt.Coins(row == Council ? b.Firm.Earned[FirmState.Council] : b.Firm.LastEarned[FirmState.Council]));
                    Text(vm, ctx, "why.firm.council.text");
                    return vm;
                case Outside:
                case LastOutside:
                    vm = New(ctx, "why.firm.outside.title", b == null ? "" : ctx.Fmt.Coins(row == Outside ? FirmRules.Rate(sim, f, FirmState.Outside, b.Firm.PoolLeft) : b.Firm.LastEarned[FirmState.Outside]));
                    Text(vm, ctx, "why.firm.outside.text", "rate", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateOutside)));
                    return vm;
                case Size:
                case SizeRow:
                    vm = New(ctx, "why.firm.size.title", "");
                    Text(vm, ctx, "why.firm.size.text");
                    return vm;
                case RateOwn:
                    vm = New(ctx, "why.firm.rateOwn.title", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateOwn)));
                    Text(vm, ctx, "why.firm.rateOwn.text", "hired", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.MasonDay)), "gang", ctx.Fmt.Coins(Sim.Core.Finance.Money.MulRate(MarketRules.Indexed(sim, d.MasonDay), d.GangPrice)));
                    return vm;
                case RateBuilders:
                    vm = New(ctx, "why.firm.builders.title", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateBuilders)));
                    Text(vm, ctx, "why.firm.builders.text", "rate", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateBuilders)));
                    return vm;
                case RateOutside:
                    vm = New(ctx, "why.firm.outside.title", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateOutside)));
                    Text(vm, ctx, "why.firm.outside.text", "rate", ctx.Fmt.Coins(MarketRules.Indexed(sim, f.RateOutside)));
                    return vm;
                case Speed:
                    vm = New(ctx, "why.firm.speed.title", ctx.Fmt.Integer(f.Speed));
                    Text(vm, ctx, "why.firm.speed.text", "n", ctx.Fmt.Integer(f.Speed));
                    return vm;
                default:
                    vm = New(ctx, "why.firm.plot.title", "");
                    Text(vm, ctx, "why.firm.plot.text");
                    return vm;
            }
        }

        private static WhyVm New(ViewContext ctx, string titleKey, string value, params string[] args) { return new WhyVm { Title = ctx.Strings.Get(titleKey, args), Value = value }; }

        private static void Row(WhyVm vm, ViewContext ctx, string key, string value, params string[] args) { vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key, args), value)); }

        private static void Text(WhyVm vm, ViewContext ctx, string key, params string[] args) { vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key, args), null)); }
    }
}
