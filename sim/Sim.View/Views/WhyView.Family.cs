using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.People;

namespace Sim.View.Views
{
    public static partial class WhyView
    {
        /// <summary>The wish for a child (spec 035 §3.5): this close's chance, and each of the conditions behind it.</summary>
        private static WhyVm FamilyChild(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            FamilyDefs d = FamilyRules.Defs(sim);
            WhyVm vm = New(ctx, "why.child.title", ctx.Fmt.Percent(FamilyRules.BirthChance(sim)));
            Row(vm, ctx, "why.child.wish", ctx.Strings.Get(sim.State.Farm.Founder.WantChild ? "settings.on" : "settings.off"));
            Row(vm, ctx, "why.child.room", ctx.Strings.Get("why.child.roomValue", "n", ctx.Fmt.Integer(FamilyRules.AtHome(sim)), "room", ctx.Fmt.Integer(FamilyRules.Room(sim))));
            Row(vm, ctx, "why.child.children", ctx.Strings.Get("why.child.childrenValue", "n", ctx.Fmt.Integer(FamilyRules.Children(sim)), "max", ctx.Fmt.Integer(d.MaxChildren)));
            long left = FamilyRules.SpacingLeft(sim);
            Row(vm, ctx, "why.child.spacing", left == 0 ? ctx.Strings.Get("why.child.spacingNone") : ctx.Strings.Plural("why.child.spacingLeft", left));
            Text(vm, ctx, "why.child.how", "chance", ctx.Fmt.Percent(d.BirthChance), "spacing", ctx.Fmt.Integer(d.BirthSpacingSeasons), "max", ctx.Fmt.Integer(d.MaxChildren));
            vm.Footnote = ctx.Strings.Get("why.child.lesson");
            return vm;
        }
    }
}
