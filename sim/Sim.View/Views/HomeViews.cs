using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.Core.Market;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The founder's home (spec 034 §3.3, §7, US-290; Preview 46): <i>Your home</i> on <i>You and your family</i>, its <i>Why?</i>, and the map's picture.
    /// The first row is the home lived in; the second the next step with its price, time and what it gives, and <b>Build</b> or why not.
    /// </summary>
    public static class HomeView
    {
        /// <summary>The map's picture of a step: <c>hut</c>, else <c>home_{id}</c>.</summary>
        public static string StepPicture(HomeStepDef step) { return step.Id == "hut" ? "hut" : "home_" + step.Id; }

        /// <summary>What the map draws for the home now: the step lived in, or the next step's site (the old home in scaffolding) while it is built.</summary>
        public static string Picture(Simulation sim)
        {
            if (!HomeRules.On(sim)) return "hut";
            HomeStepDef next = HomeRules.Next(sim);
            return HomeRules.Building(sim) && next != null ? StepPicture(next) + "_building" : StepPicture(HomeRules.Step(sim));
        }

        /// <summary>"Store 2,000 kg · rest 80% · 2 garden beds".</summary>
        public static string Numbers(ViewContext ctx, HomeStepDef step)
        {
            return ctx.Strings.Get("home.numbers", "kg", ctx.Fmt.Kg(step.StoreCapacityKg * 1000), "rest", ctx.Fmt.Percent(step.RestRecovery),
                "beds", ctx.Strings.Plural("home.beds", step.GardenBeds));
        }

        private static string Join(ViewContext ctx, string a, string b) { return a == null ? b : b == null ? a : ctx.Strings.Get("home.join", "a", a, "b", b); }

        /// <summary>A project step's price before its era (its materials and masons at today's prices, the full gang-free rate): "about".</summary>
        private static long ProjectEstimate(Simulation sim, HomeStepDef step)
        {
            ConstructionDef d = ConstructionRules.Def(sim);
            BuildKindDef k = d?.Kind(step.Project);
            if (k == null) return 0;
            return MarketRules.Indexed(sim, ConstructionRules.Value(d, 0, k.Bricks) + ConstructionRules.Value(d, 1, k.Cement) + ConstructionRules.Value(d, 2, k.Timber) + ConstructionRules.Value(d, 3, k.Steel) + k.MasonDays * d.MasonDay + k.Fittings);
        }

        private static int ProjectHours(Simulation sim, HomeStepDef step) { return ConstructionRules.Def(sim)?.Kind(step.Project)?.Hours ?? 0; }

        /// <summary>
        /// " It earns nothing…": what the same money would let for as pucca buildings of four flats on the home's acre, to the nearest thousand coins
        /// (spec 037 §3.7, at today's prices, ADR 0291). Empty before there are flats.
        /// </summary>
        internal static string EarnsNothing(ViewContext ctx, string key, long cost)
        {
            Simulation sim = ctx.Sim;
            Sim.Core.Land.Building hut = HomeRules.Hut(sim);
            if (hut == null || FlatRules.Def(sim) == null || ConstructionRules.Def(sim)?.Kind(UpgradeDef.New) == null) return "";
            long one = ConstructionRules.Quote(sim, UpgradeDef.New, BuildProject.Yours, 1, firm: false).Total;
            long flats = 2 * (FlatRules.Rent(sim, hut.TileId, 1) + FlatRules.Rent(sim, hut.TileId, 3));
            long thousand = 1000 * Money.Coin, rent = (Money.MulRate(flats, Fixed.FromInt((int)(cost / thousand)) / Fixed.FromInt((int)(one / thousand))) + thousand / 2) / thousand * thousand;
            return " " + ctx.Strings.Get(key, "rent", ctx.Fmt.Coins(rent));
        }

        internal static void Lines(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!HomeRules.On(sim)) return;
            var s = ctx.Strings;
            int i = HomeRules.StepIndex(sim);
            HomeStepDef cur = HomeRules.Step(sim), next = HomeRules.Next(sim);
            bool building = HomeRules.Building(sim);
            vm.Lines.Add(LineVm.Header(s.Get("home.title")));

            string note = cur.Livability > 0 ? s.Get("home.livability", "n", ctx.Fmt.Integer(cur.Livability)) : null;
            if (building) note = Join(ctx, note, s.Get("home.livingHere", "home", s.Get("home.short." + (i + 1))));
            if (next == null) note = Join(ctx, note, s.Get("home.complete"));
            vm.Lines.Add(new LineVm(s.Get("home.step." + i), Numbers(ctx, cur), "home", i) { Icon = building ? Picture(sim) : StepPicture(cur), Note = note });
            if (next == null) return;

            HomeWhy why = HomeRules.Check(sim, out HomeQuote q);
            bool projectOpen = !next.IsProject || ConstructionRules.On(sim);
            if (q == null && !building && projectOpen) q = HomeRules.Quote(sim, next);
            long cost = q != null ? q.Cost : next.IsProject ? ProjectEstimate(sim, next) : MarketRules.Indexed(sim, next.Cost);
            int hours = q != null ? q.Hours : next.IsProject ? ProjectHours(sim, next) : next.BuildHours;
            string value;
            if (building)
            {
                BuildProject p = HomeRules.Project(sim);
                value = p == null ? s.Get("home.paid") : p.Working ? s.Get("home.masons") : s.Get("home.waiting");
            }
            else value = next.IsProject && ConstructionRules.Def(sim)?.Kind(next.Project)?.Direct != true ? s.Get("home.projectValue", "cost", ctx.Fmt.Coins(cost), "hours", ctx.Fmt.Integer(hours))
                : s.Get("home.costValue", "cost", ctx.Fmt.Coins(cost), "hours", ctx.Fmt.Integer(hours));

            string nextNote = Numbers(ctx, next);
            if (next.IsProject)
            {
                BuildKindDef k = ConstructionRules.Def(sim)?.Kind(next.Project);
                if (k != null) nextNote = Join(ctx, s.Get("home.materials", "bricks", ctx.Fmt.Integer(k.Bricks), "cement", ctx.Fmt.Integer(k.Cement),
                    "timber", ctx.Fmt.Integer(k.Timber), "days", ctx.Fmt.Integer(k.MasonDays)) + (k.Steel > 0 ? " · " + s.Get("home.steel", "steel", BuildingSheet.Amount(ctx, 3, k.Steel)) : ""), nextNote);
            }
            else if (next.Bricks > 0)
                nextNote = Join(ctx, q != null && q.KilnBricks > 0
                    ? s.Get("home.kilnBricks", "n", ctx.Fmt.Integer(q.KilnBricks), "saves", ctx.Fmt.Coins(q.TraderPrice - q.KilnCost))
                    : s.Get("home.bricksIn", "n", ctx.Fmt.Integer(next.Bricks)), nextNote);
            if (next.Livability > 0) nextNote = Join(ctx, nextNote, s.Get("home.livability", "n", ctx.Fmt.Integer(next.Livability)));

            ActionVm action;
            string label = s.Get(next.IsProject ? "home.startBuilding" : "home.build");
            switch (why)
            {
                case HomeWhy.Offered:
                    action = ActionVm.Checked(ctx, "home", label, ctx.Fmt.Amount(cost), ActionKind.Primary, at => new UpgradeHome(at));
                    break;
                case HomeWhy.Building:
                    action = new ActionVm("home", s.Get("home.building"), null, ActionKind.Primary, false, ReadyWords(ctx), null);
                    break;
                case HomeWhy.NotOpenYet:
                    action = new ActionVm("home", label, ctx.Fmt.Amount(cost), ActionKind.Primary, false, s.Get("home.opens." + sim.Config.Game.Onboarding.Eras[next.Era].Id), null);
                    break;
                default:
                    action = new ActionVm("home", label, ctx.Fmt.Amount(cost), ActionKind.Primary, false, s.Get("naming.need", "cost", ctx.Fmt.Coins(cost)), null);
                    break;
            }
            vm.Lines.Add(new LineVm(s.Get("home.step." + (i + 1)), value, "home", i + 1) { Icon = StepPicture(next), Note = nextNote, Action = action });
        }

        /// <summary>"Ready at 14:00" for a paid step; a project's estimate from its materials ("Ready tomorrow 09:00", "Ready in 3 days").</summary>
        public static string ReadyWords(ViewContext ctx)
        {
            long left = HomeRules.ReadyIn(ctx.Sim);
            return SowSheet.ReadyText(ctx, ctx.Now, left);
        }
    }

    public static partial class WhyView
    {
        /// <summary>A home step (id = its index): what it gives, what it costs, and for the next one what its price is made of.</summary>
        private static WhyVm Home(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HomeDefs d = HomeRules.Def(sim);
            HomeStepDef step = d.Steps[(int)id];
            // The headline is one short figure (a long one ran over the title): the book value of the home lived in, the price of the next step.
            WhyVm vm = New(ctx, "home.why.title", null, "home", s.Get("home.step." + id));
            Row(vm, ctx, "home.why.store", ctx.Fmt.Kg(step.StoreCapacityKg * 1000));
            Row(vm, ctx, "home.why.rest", ctx.Fmt.Percent(step.RestRecovery));
            Row(vm, ctx, "home.why.beds", ctx.Fmt.Integer(step.GardenBeds));
            if (step.Livability > 0) Row(vm, ctx, "home.why.livability", "+" + ctx.Fmt.Integer(step.Livability));
            if (id == HomeRules.StepIndex(sim))
            {
                Sim.Core.Land.Building hut = HomeRules.Hut(sim);
                if (hut != null) { Row(vm, ctx, "home.why.book", ctx.Fmt.Coins(hut.BookValue)); vm.Value = ctx.Fmt.Coins(hut.BookValue); }
                Text(vm, ctx, "home.why.now");
            }
            else if (id == HomeRules.StepIndex(sim) + 1 && !HomeRules.Building(sim) && (!step.IsProject || ConstructionRules.On(sim)))
            {
                HomeQuote q = HomeRules.Quote(sim, step);
                if (step.IsProject)
                {
                    Row(vm, ctx, "home.why.materials", ctx.Fmt.Coins(q.Build.Materials));
                    Row(vm, ctx, "home.why.masons", ctx.Fmt.Coins(q.Build.MasonPay));
                    if (q.Build.Fittings > 0) Row(vm, ctx, "build.cardFittings", ctx.Fmt.Coins(q.Build.Fittings));
                }
                else
                {
                    Row(vm, ctx, "home.why.price", ctx.Fmt.Coins(MarketRules.Indexed(sim, step.Cost)));
                    if (q.KilnBricks > 0) Row(vm, ctx, "home.why.kiln", "−" + ctx.Fmt.Coins(q.TraderPrice - q.KilnCost), "n", ctx.Fmt.Integer(q.KilnBricks));
                }
                Row(vm, ctx, "home.why.cost", ctx.Fmt.Coins(q.Cost));
                vm.Value = ctx.Fmt.Coins(q.Cost);
                Row(vm, ctx, "home.why.hours", ctx.Fmt.Integer(q.Hours));
                if (step.IsProject && q.Build.Kind.Direct)
                {
                    Text(vm, ctx, "home.why.direct", "home", s.Get("home.short." + HomeRules.StepIndex(sim)));
                    vm.Rows.Add(new WhyRowVm(HomeView.EarnsNothing(ctx, "home.earnsNothing", q.Cost).TrimStart(), null));
                }
                else Text(vm, ctx, step.IsProject ? "home.why.project" : "home.why.paidStep");
            }
            vm.Footnote = s.Get("home.why.lesson");
            return vm;
        }
    }
}
