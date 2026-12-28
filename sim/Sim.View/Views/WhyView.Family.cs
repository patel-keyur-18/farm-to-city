using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Maths;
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

        /// <summary>A family member's hours on your fields (spec 035 §3.3, §3.6): their hours a day × your food plan's nutrition (× health, grown).</summary>
        private static WhyVm FamilyFields(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Citizen c = sim.State.Citizens.Citizen(id);
            FamilyDefs d = FamilyRules.Defs(sim);
            if (c == null || d == null) return New(ctx, "why.child.title", "");
            Fixed baseHours = c.Ageless ? (FamilyRules.Nursing(sim, c) ? d.NursingHours : d.WifeHours) : d.GrownHours, food = Sim.Core.Farm.FounderRules.Nutrition(sim);
            Fixed hours = baseHours * food * (c.Ageless ? Fixed.One : c.Health);
            WhyVm vm = New(ctx, "why.familyFields.title", ctx.Strings.Get("unit.h", "n", ctx.Fmt.Decimal1(hours)), "name", TownWords.First(ctx, c));
            Row(vm, ctx, "why.familyFields.base", ctx.Strings.Get("unit.h", "n", FamilyView.Hours(ctx, baseHours)));
            Row(vm, ctx, "why.familyFields.food", Effect(ctx, food));
            if (!c.Ageless) Row(vm, ctx, "why.familyFields.health", Effect(ctx, c.Health));
            Text(vm, ctx, "why.familyFields.how");
            return vm;
        }

        /// <summary>A grown member's day of outside work (spec 035 §3.6): the day-labour day × the share of days with work (literate +10%).</summary>
        private static WhyVm FamilyOutside(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            Citizen c = sim.State.Citizens.Citizen(id);
            if (c == null) return New(ctx, "why.child.title", "");
            long rate = Sim.Core.Market.MarketRules.Indexed(sim, sim.Config.Game.Farm.Founder.DayLabourWagePerHour);
            WhyVm vm = New(ctx, "why.familyOutside.title", Money(ctx, FamilyCard.OutsidePay(ctx, c)), "name", TownWords.First(ctx, c));
            Row(vm, ctx, "why.familyOutside.day", Money(ctx, rate * 8), "rate", ctx.Fmt.Amount(rate));
            Row(vm, ctx, "why.familyOutside.share", Pct(ctx, sim.Config.Game.Population.OutsideDaysShare));
            if (c.Literate && SchoolRules.Def(sim) != null) Row(vm, ctx, "why.familyOutside.literate", "+" + Pct(ctx, SchoolRules.Def(sim).LiteratePremium));
            Sim.Core.Definitions.TownDefs town = sim.Config.Game.Town;
            if (c.Education == Sim.Core.Town.SecondarySchoolRules.Level && town != null) Row(vm, ctx, "why.familyOutside.secondary", "+" + Pct(ctx, town.Secondary.OutsideBoost));
            if (Sim.Core.Town.CollegeRules.IsGraduate(c) && town != null) Row(vm, ctx, "why.familyOutside.graduate", "+" + Pct(ctx, town.College.OutsideBoost));
            Text(vm, ctx, "why.familyOutside.how");
            return vm;
        }
    }
}
