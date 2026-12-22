using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The river on the town hall's <em>Town life</em> tab (spec 042 §3.6, US-315, Preview 43): its quality, what goes in, where it is heading and what it costs.
    /// Every row has a *Why?* (the <c>river</c> source).
    /// </summary>
    public static class RiverSheet
    {
        public const string Why = "river";
        public const int Quality = 0, Sewage = 1, Factories = 2, Heading = 3, Costs = 4;

        private static readonly string[] States = { "river.state.0", "river.state.1", "river.state.2" };

        internal static string State(ViewContext ctx, int state) { return ctx.Strings.Get(States[state]); }

        internal static string QualityText(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            return ctx.Strings.Get("river.qualityValue", "state", State(ctx, RiverRules.StateNow(sim)), "n", ctx.Fmt.Integer(RiverRules.State(sim).Quality));
        }

        private static string SewageText(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            int n = RiverRules.Sewage(sim);
            string how = UtilityRules.Working(sim, UtilityDef.Sewage) ? "river.sewage.plant"
                : UtilityRules.Working(sim, UtilityDef.Drains) ? "river.sewage.drains" : "river.sewage.none";
            return ctx.Strings.Get(how, "n", ctx.Fmt.Integer(n));
        }

        private static string FactoriesText(ViewContext ctx)
        {
            int n = RiverRules.Effluents(ctx.Sim);
            return n == 0 ? ctx.Strings.Get("river.factories.none") : ctx.Strings.Get("river.factories.some", "n", ctx.Fmt.Integer(n));
        }

        private static string CostText(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            int state = RiverRules.StateNow(sim);
            if (state == RiverRules.Clean) return ctx.Strings.Get("river.costs.none");
            RiverDef d = RiverRules.Def(sim);
            return ctx.Strings.Get(state == RiverRules.Foul ? "river.costs.foul" : "river.costs.murky",
                "env", ctx.Fmt.Integer(d.Environment[state]), "land", ctx.Fmt.Percent(d.BankLandValue[state]), "yield", ctx.Fmt.Percent(d.CanalYield));
        }

        internal static void Rows(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            if (!RiverRules.Known(sim)) return;
            var s = ctx.Strings;
            int heading = RiverRules.Target(RiverRules.Sewage(sim), RiverRules.Effluents(sim)); // what goes in today; the quality moves at each close
            vm.Lines.Add(LineVm.Header(s.Get("river.header")));
            vm.Lines.Add(new LineVm(s.Get("river.quality"), QualityText(ctx), Why, Quality));
            vm.Lines.Add(new LineVm(s.Get("river.sewage"), SewageText(ctx), Why, Sewage));
            vm.Lines.Add(new LineVm(s.Get("river.factories"), FactoriesText(ctx), Why, Factories));
            vm.Lines.Add(new LineVm(s.Get("river.heading"), s.Get("river.headingValue", "n", ctx.Fmt.Integer(heading), "step", ctx.Fmt.Integer(RiverRules.Def(sim).Step)), Why, Heading));
            vm.Lines.Add(new LineVm(s.Get("river.costs"), CostText(ctx), Why, Costs));
        }
    }

    public static partial class WhyView
    {
        private static WhyVm RiverWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            RiverDef d = RiverRules.Def(sim);
            int sewage = RiverRules.Sewage(sim), effluent = RiverRules.Effluents(sim);
            WhyVm vm = New(ctx, "why.river.title", RiverRules.Known(sim) ? RiverSheet.QualityText(ctx) : null);
            Row(vm, ctx, "why.river.sewage", ctx.Fmt.Integer(sewage));
            Row(vm, ctx, "why.river.factories", ctx.Fmt.Integer(effluent));
            if (sim.State.Businesses != null)
                foreach (Sim.Core.Business.Business b in sim.State.Businesses.Businesses)
                {
                    Fixed load = RiverRules.Effluent(sim, b);
                    if (load > Fixed.Zero) Row(vm, ctx, "why.river.from", ctx.Fmt.Integer(load.RoundToLong()), "name", BusinessWords.Name(ctx, BusinessRules.TypeOf(sim, b)));
                }
            Row(vm, ctx, "why.river.target", ctx.Fmt.Integer(RiverRules.Target(sewage, effluent)));
            Text(vm, ctx, "why.river.text", "step", ctx.Fmt.Integer(d.Step), "full", ctx.Fmt.Integer(d.SewageLoad),
                "drains", ctx.Fmt.Integer((Fixed.FromInt(d.SewageLoad) * d.DrainsShare).RoundToLong()), "murky", ctx.Fmt.Integer(d.MurkyBelow), "foul", ctx.Fmt.Integer(d.FoulBelow), "yield", ctx.Fmt.Percent(d.CanalYield));
            return vm;
        }
    }
}
