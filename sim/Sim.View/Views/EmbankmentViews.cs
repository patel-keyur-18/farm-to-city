using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The embankment's sheet on its river-bank plot and its commission card (spec 043 §3.3, US-318, Preview 46, ADR 0278): the district builds it, your town pays its share; open, it
    /// keeps three quarters of each flood's loss away. Every number has a *Why?* (source <c>embankment</c>).
    /// </summary>
    public static class EmbankmentSheet
    {
        public const string Why = "embankment";
        public const int Whole = 1, Share = 2, Upkeep = 3, Ready = 4, Plain = 5, Takes = 6, Plants = 7, Cash = 8, Status = 9, Paid = 10;

        /// <summary>The flood's and the embankment's figures the words name, from the content.</summary>
        internal static string[] Figures(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            FloodDef f = sim.Config.Game.Events.FloodDef;
            EmbankmentDef d = FloodRules.Embankment(sim);
            Fixed left = f.EmbankmentFactor;
            return new[]
            {
                "odds", ctx.Fmt.Integer((Fixed.One / f.Chance).RoundToLong()), "reach", ctx.Fmt.Integer(f.Reach),
                "savings", InWords(ctx, f.SavingsShare), "stock", InWords(ctx, f.StockShare), "crop", InWords(ctx, f.CropShare),
                "left", InWords(ctx, left), "kept", InWords(ctx, Fixed.One - left), "both", InWords(ctx, left * f.PrepareFactor),
                "share", d == null ? "" : InWords(ctx, d.Share), "days", d == null ? "" : ctx.Fmt.Integer((d.BuildHours + 23) / 24),
                "warn", ctx.Fmt.Integer(sim.Config.Game.Events.Engine.WarningHours / 24),
            };
        }

        private static readonly int[][] Named = { new[] { 1, 2 }, new[] { 1, 4 }, new[] { 3, 4 }, new[] { 1, 8 }, new[] { 1, 5 }, new[] { 2, 5 }, new[] { 1, 10 } };

        /// <summary>A share in plain words ("a quarter"), or as a percentage when it has no short name.</summary>
        private static string InWords(ViewContext ctx, Fixed share)
        {
            foreach (int[] f in Named)
                if (share == Fixed.FromRatio(f[0], f[1])) return ctx.Strings.Get("share." + f[0] + "of" + f[1]);
            return ctx.Fmt.Percent(share);
        }

        public static bool IsWork(Simulation sim, string workId) { return FloodRules.On(sim) && workId == FloodRules.Embankment(sim).Work; }

        private static LineVm Row(ViewContext ctx, string key, string value, int row) { return new LineVm(ctx.Strings.Get(key), value, Why, row); }

        /// <summary>"6 families · 2 businesses · 9 sown acres", what a flood could reach today.</summary>
        internal static string AtRisk(ViewContext ctx)
        {
            FloodRules.AtRisk(ctx.Sim, out int families, out int businesses, out int acres);
            var s = ctx.Strings;
            return s.Get("flood.atRisk", "families", s.Plural("flood.families", families), "businesses", s.Plural("flood.businesses", businesses), "acres", s.Plural("land.acres", acres));
        }

        internal static void Fill(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!FloodRules.On(sim) || !TownshipRules.TownReached(sim)) return; // before the Town it is a kept plot
            var s = ctx.Strings;
            EmbankmentDef d = FloodRules.Embankment(sim);
            DistrictBuildStatus status = FloodRules.State(sim).Status;
            vm.Title = s.Get(status == DistrictBuildStatus.None ? "embankment.plotTitle" : "embankment.title");
            vm.Subtitle = s.Get(status == DistrictBuildStatus.None ? "embankment.plotLine" : status == DistrictBuildStatus.Building ? "embankment.buildingLine" : FloodRules.Protects(sim) ? "embankment.openLine" : "embankment.unpaidLine", Figures(ctx));
            vm.Icon = status == DistrictBuildStatus.None ? "place_embankment_plot" : status == DistrictBuildStatus.Building ? "village_embankment_building_e" : "village_embankment_e";
            if (status == DistrictBuildStatus.Building)
            {
                vm.Lines.Add(Row(ctx, "station.readyIn", ctx.Fmt.Duration(FloodRules.State(sim).ReadyAt - ctx.Now), Ready));
                vm.Lines.Add(Row(ctx, "station.paidBy", s.Get("station.paidByTown", "amount", ctx.Fmt.Coins(FloodRules.State(sim).Share)), Paid));
                vm.Lines.Add(Row(ctx, "station.upkeepOnce", s.Get("station.upkeepValue", "amount", ctx.Fmt.Coins(FloodRules.Upkeep(sim))), Upkeep));
                return;
            }
            long share = TreasuryRules.WorkCost(sim, d.Work);
            if (status == DistrictBuildStatus.None)
            {
                vm.Lines.Add(LineVm.Header(s.Get("station.hdrPlan")));
                vm.Lines.Add(Row(ctx, "embankment.whole", s.Get("station.buildsValue", "cost", ctx.Fmt.Coins(FloodRules.Cost(sim))), Whole));
                vm.Lines.Add(Row(ctx, "station.share", s.Get("station.shareValue", "pct", SecondarySheet.Whole(ctx, d.Share), "amount", ctx.Fmt.Coins(share)), Share));
                vm.Lines.Add(Row(ctx, "station.upkeep", s.Get("embankment.upkeepValue", "amount", ctx.Fmt.Coins(FloodRules.Upkeep(sim))), Upkeep));
            }
            else
            {
                vm.Lines.Add(Row(ctx, "embankment.status", s.Get(FloodRules.Protects(sim) ? "embankment.holding" : "embankment.weak"), Status));
                vm.Lines.Add(Row(ctx, "station.upkeep", s.Get("embankment.upkeepValue", "amount", ctx.Fmt.Coins(FloodRules.Upkeep(sim))), Upkeep));
            }
            vm.Lines.Add(LineVm.Header(s.Get("embankment.hdrProtects")));
            vm.Lines.Add(Row(ctx, "embankment.plain", AtRisk(ctx), Plain));
            vm.Lines.Add(Row(ctx, "embankment.takes", s.Get("embankment.takesValue", Figures(ctx)), Takes));
            vm.Lines.Add(Row(ctx, "embankment.plants", s.Get("embankment.plantsValue"), Plants));
            if (status == DistrictBuildStatus.Open)
            {
                vm.Actions.Add(ActionVm.Open("budget", s.Get("civic.openBudget"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)));
                return;
            }
            long cash = TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0, net = ElectionSheet.Net(sim, share);
            bool poor = cash < net;
            string work = d.Work;
            ElectionSheet.Conduct(ctx, vm);
            LineVm town = Row(ctx, "civic.cash", ctx.Fmt.Coins(cash), Cash);
            if (poor) town.NoteTone = Tone.Warn;
            vm.Lines.Add(town);
            if (DebtSheet.Offers(sim, share)) { DebtSheet.AddPayRows(ctx, vm, work, share, poor ? UtilityRules.TopUp(sim, net) : 0); return; }
            if (poor)
            {
                vm.Lines.Add(new LineVm(s.Get("civic.poorNote"), null));
                vm.Actions.Add(new ActionVm("commission", s.Get("embankment.commission"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(share)), ActionKind.Primary, false,
                    s.Get("civic.poorReason", "cash", ctx.Fmt.Coins(cash), "cost", ctx.Fmt.Coins(share)), at => new CommissionWorks(at, work)));
            }
            else vm.Actions.Add(ActionVm.Checked(ctx, "commission", s.Get("embankment.commission"), s.Get("civic.fromTown", "amount", ctx.Fmt.Coins(share)), ActionKind.Primary, at => new CommissionWorks(at, work)));
        }

        internal static void Card(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after)
        {
            var s = ctx.Strings;
            vm.Title = s.Get("embankment.cardTitle");
            vm.Subtitle = s.Get("civic.cardSub");
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardNow"), ctx.Fmt.Coins(sim.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("station.cardRow"), "− " + ctx.Fmt.Coins(sim.State.Treasury.Cash - after.State.Treasury.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("civic.cardAfter"), ctx.Fmt.Coins(after.State.Treasury.Cash), total: true));
            vm.Note = s.Get("embankment.cardNote", "days", ctx.Fmt.Integer((FloodRules.Embankment(sim).BuildHours + 23) / 24));
        }

        internal static void Guard(ViewContext ctx, ConfirmCardVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long added = FloodRules.Upkeep(sim), needs = 0;
            for (int k = 0; k < TreasuryState.Departments; k++) needs += TreasuryRules.Needs(sim, k);
            long shortBy = System.Math.Max(0, needs + added - TreasuryRules.ExpectedIncome(sim));
            vm.Warning = s.Get("utility.guardAdds", "amount", ctx.Fmt.Coins(added)) + " " + (shortBy > 0 ? s.Get("civic.guardShort", "amount", ctx.Fmt.Coins(shortBy)) : s.Get("civic.guardFine"));
            vm.Reassure = shortBy == 0;
        }
    }

    public static partial class WhyView
    {
        private static WhyVm EmbankmentWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            EmbankmentDef d = FloodRules.Embankment(sim);
            string key = "why.embankment." + id;
            string value;
            switch ((int)id)
            {
                case EmbankmentSheet.Whole: value = Money(ctx, FloodRules.Cost(sim)); break;
                case EmbankmentSheet.Share: value = Money(ctx, TreasuryRules.WorkCost(sim, d.Work)); break;
                case EmbankmentSheet.Upkeep: value = Money(ctx, FloodRules.Upkeep(sim)); break;
                case EmbankmentSheet.Ready: value = ctx.Fmt.Duration(FloodRules.State(sim).ReadyAt - ctx.Now); break;
                case EmbankmentSheet.Paid: value = Money(ctx, FloodRules.State(sim).Share); break;
                case EmbankmentSheet.Cash: value = Money(ctx, TreasuryRules.IsOpen(sim) ? sim.State.Treasury.Cash : 0); break;
                case EmbankmentSheet.Plain: value = EmbankmentSheet.AtRisk(ctx); break;
                case EmbankmentSheet.Takes: value = s.Get("embankment.takesValue", EmbankmentSheet.Figures(ctx)); break;
                case EmbankmentSheet.Plants: value = s.Get("embankment.plantsValue"); break;
                default: value = s.Get(FloodRules.Protects(sim) ? "embankment.holding" : "embankment.weak"); break;
            }
            WhyVm vm = New(ctx, "why.embankment.title", value);
            Text(vm, ctx, key, EmbankmentSheet.Figures(ctx));
            return vm;
        }
    }
}
