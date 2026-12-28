using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>The families' water and electricity on the pages that exist (US-341, spec 045 §7, Preview 69): the family's own, the treasury's money in and the utilities'.</summary>
    public static class BillViews
    {
        public const string PowerWhy = "billPower", WaterWhy = "billWater", TownPowerWhy = "billsPower", TownWaterWhy = "billsWater";

        /// <summary>The two rows under a family's rent; none before the town runs a service, nor for a hut.</summary>
        internal static void Family(ViewContext ctx, Household x, List<LineVm> lines)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!BillRules.On(sim) || x.Away || HouseholdRules.InHut(sim, x)) return;
            BillRules.Due(sim, x, out long power, out long water);
            bool dry = !UtilityRules.Working(sim, UtilityDef.Treatment) && NearWell(sim, x);
            if (power > 0 || x.PowerBill > 0) lines.Add(Row(ctx, x, "bill.power", power, x.PowerBill, PowerWhy, "bill.toTown"));
            if (dry && (power > 0 || UtilityRules.Working(sim, UtilityDef.Tower))) lines.Add(new LineVm(s.Get("bill.water"), s.Get("bill.free"), WaterWhy, x.Id) { ValueRight = true, Note = s.Get("bill.freeNote") });
            else if (water > 0 || x.WaterBill > 0) lines.Add(Row(ctx, x, "bill.water", water, x.WaterBill, WaterWhy, UtilityRules.Working(sim, UtilityDef.Treatment) ? "bill.toTownPlant" : "bill.toTownTower"));
        }

        internal static bool NearWell(Simulation sim, Household x)
        {
            Building b = sim.State.Land.FindBuilding(x.HomeId);
            return b != null && b.TileId >= 0 && LandValueRules.PondOrWell(sim, b.TileId);
        }

        private static LineVm Row(ViewContext ctx, Household x, string label, long due, long aside, string why, string note)
        {
            var s = ctx.Strings;
            if (BillRules.FromNext(x, aside)) return new LineVm(s.Get(label), s.Get("bill.season", "amount", ctx.Fmt.Coins(due)), why, x.Id) { ValueRight = true, Note = s.Get("bill.fromNext") }; // the service came after this season's budget
            if (aside < due) return new LineVm(s.Get(label), s.Get("bill.part", "paid", ctx.Fmt.Amount(aside), "due", ctx.Fmt.Coins(due)), why, x.Id) { ValueRight = true, Note = s.Get(aside > 0 ? "bill.letOffRest" : "bill.letOff") };
            return new LineVm(s.Get(label), s.Get("bill.season", "amount", ctx.Fmt.Coins(System.Math.Min(aside, due))), why, x.Id) { ValueRight = true, Note = s.Get(note) };
        }

        /// <summary>The treasury's two rows of <em>Money in</em>, each while its service brings anything.</summary>
        internal static void Treasury(ViewContext ctx, List<LineVm> lines, BillRules.Bills b, long light)
        {
            var s = ctx.Strings;
            if (b.Power + light > 0)
                lines.Add(new LineVm(s.Get("bill.townPower"), ctx.Fmt.Coins(b.Power + light), TownPowerWhy, 1)
                    { ValueRight = true, Note = Who(ctx, b.PowerPaid, b.PowerLetOff) + (light > 0 ? " · " + s.Get("light.treasury", "amount", ctx.Fmt.Amount(light)) : "") });
            if (b.Water > 0) lines.Add(new LineVm(s.Get("bill.townWater"), ctx.Fmt.Coins(b.Water), TownWaterWhy, 0) { ValueRight = true, Note = Who(ctx, b.WaterPaid, b.WaterLetOff) });
        }

        /// <summary>"102 families pay, 3 are let off".</summary>
        internal static string Who(ViewContext ctx, int paid, int letOff)
        {
            string pay = ctx.Strings.Plural("bill.pay", paid);
            return letOff == 0 ? pay : ctx.Strings.Plural("bill.andLetOff", letOff, "pay", pay);
        }

        /// <summary>"Families pay a season" under what the town pays, on the grid's, generator's, tower's and treatment plant's pages.</summary>
        internal static void Utility(ViewContext ctx, List<LineVm> lines, int u)
        {
            bool power = u == UtilityDef.Grid || u == UtilityDef.Generator, water = u == UtilityDef.Tower || u == UtilityDef.Treatment;
            if (!(power || water) || !BillRules.On(ctx.Sim) || !UtilityRules.Working(ctx.Sim, u)) return;
            var s = ctx.Strings;
            BillRules.Bills b = BillRules.Expected(ctx.Sim);
            long all = power ? b.Power : b.Water, each = Sim.Core.Finance.Money.MulRate(power ? BillRules.PowerPrice(ctx.Sim) : BillRules.WaterPrice(ctx.Sim), UtilityRules.ProtectionTown(ctx.Sim, u));
            lines.Add(new LineVm(s.Get("bill.familiesPay"), ctx.Fmt.Coins(all), power ? TownPowerWhy : TownWaterWhy, 0)
                { ValueRight = true, Note = all > 0 ? s.Get("bill.each", "amount", ctx.Fmt.Coins(each)) : s.Get(u == UtilityDef.Tower && UtilityRules.TowerOnly(ctx.Sim) == 0 ? "bill.nobodyDry" : "bill.fromNext") });
        }
    }

    public static partial class WhyView
    {
        private static WhyVm HouseholdPower(ViewContext ctx, long id) { return HouseholdBill(ctx, id, false); }

        private static WhyVm HouseholdWater(ViewContext ctx, long id) { return HouseholdBill(ctx, id, true); }

        private static WhyVm HouseholdBill(ViewContext ctx, long id, bool water)
        {
            Simulation sim = ctx.Sim;
            Household x = HouseholdOf(ctx, id);
            BillRules.Due(sim, x, out long power, out long wet);
            long due = water ? wet : power, aside = water ? x.WaterBill : x.PowerBill;
            WhyVm vm = New(ctx, water ? "why.bill.water.title" : "why.bill.power.title", Money(ctx, System.Math.Min(due, aside)));
            if (water && due == 0 && BillViews.NearWell(sim, x)) { Text(vm, ctx, "why.bill.free"); return vm; }
            Row(vm, ctx, "why.bill.price", Money(ctx, water ? BillRules.WaterPrice(sim) : BillRules.PowerPrice(sim)));
            Building home = sim.State.Land.FindBuilding(x.HomeId);
            if (home != null && home.TileId >= 0) Row(vm, ctx, water ? "why.bill.strengthWater" : "why.bill.strengthPower", ctx.Fmt.Percent(water ? BillRules.WaterStrength(sim, home.TileId) : BillRules.PowerStrength(sim, home.TileId)));
            Row(vm, ctx, "why.bill.due", Money(ctx, due));
            if (aside < due) Row(vm, ctx, "why.bill.aside", Money(ctx, aside));
            Text(vm, ctx, "why.bill.text");
            return vm;
        }

        private static WhyVm TownPower(ViewContext ctx, long id) { return TownBills(ctx, false, id == 1 ? TreasuryRules.Income(ctx.Sim).Light : 0); }

        private static WhyVm TownWater(ViewContext ctx, long id) { return TownBills(ctx, true); }

        private static WhyVm TownBills(ViewContext ctx, bool water, long light = 0)
        {
            BillRules.Bills b = BillRules.Expected(ctx.Sim);
            WhyVm vm = New(ctx, water ? "why.bill.townWater.title" : "why.bill.townPower.title", Money(ctx, water ? b.Water : b.Power + light));
            Row(vm, ctx, "why.bill.price", Money(ctx, water ? BillRules.WaterPrice(ctx.Sim) : BillRules.PowerPrice(ctx.Sim)));
            Row(vm, ctx, "why.bill.paying", ctx.Fmt.Integer(water ? b.WaterPaid : b.PowerPaid));
            Row(vm, ctx, "why.bill.letOff", ctx.Fmt.Integer(water ? b.WaterLetOff : b.PowerLetOff));
            if (light > 0) Row(vm, ctx, "why.bill.light", Money(ctx, light));
            Text(vm, ctx, water ? "why.bill.townWater.text" : "why.bill.townPower.text");
            return vm;
        }
    }
}
