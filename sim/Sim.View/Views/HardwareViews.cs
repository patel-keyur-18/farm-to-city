using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The hardware store's sheets (spec 038 §3.6, ADR 0276, Preview 45): its market research, its day's supply and custom, and its price. Every number has a *Why?*
    /// (the <c>hardware</c> source, id = business (or type) × 100 + the row below).
    /// </summary>
    public static class HardwareSheet
    {
        public const string Why = "hardware";
        public const int Villages = 1, Town = 2, Trader = 3, Brick = 4, Timber = 5, District = 6, Stock = 10 /* + good */, Leftover = 14, Sold = 15, Share = 16, Profit = 17, Earn = 18, Bill = 19;

        private static string Cost(ViewContext ctx, HardwareDef d) { return ctx.Fmt.Percent(d.CostShare); }

        internal static void AddResearch(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HardwareDef d = t.Hardware;
            long id = type * 100L;
            ConstructionDef c = ConstructionRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("research.hw.who")));
            vm.Lines.Add(new LineVm(s.Get("research.hw.villages"), s.Get("research.hw.villagesValue", "coins", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.VillageDaily))), Why, id + Villages));
            vm.Lines.Add(new LineVm(s.Get("research.hw.town"), s.Get("research.hw.townValue"), Why, id + Town));
            vm.Lines.Add(new LineVm(s.Get("research.hw.trader"), s.Get("research.hw.traderValue", "stars", ctx.Fmt.Integer(d.TraderStars.RoundToLong())), Why, id + Trader));
            vm.Lines.Add(LineVm.Header(s.Get("research.hw.sells")));
            vm.Lines.Add(new LineVm(s.Get("research.hw.brick"), s.Get("research.hw.brickValue", "brick", KilnSheet.Plain(ctx, MarketRules.Indexed(sim, c.BrickPrice)), "bag", ctx.Fmt.Coins(MarketRules.Indexed(sim, c.CementPrice))), Why, id + Brick) { Icon = "brick" });
            vm.Lines.Add(new LineVm(s.Get("research.hw.timber"), s.Get("research.hw.timberValue", "timber", ctx.Fmt.Coins(MarketRules.Indexed(sim, c.TimberPrice)), "steel", ctx.Fmt.Coins(MarketRules.Indexed(sim, c.SteelPrice))), Why, id + Timber));
            vm.Lines.Add(LineVm.Header(s.Get("research.hw.costs")));
            vm.Lines.Add(new LineVm(s.Get("research.hw.district"), s.Get("research.hw.districtValue", "share", Cost(ctx, d)), Why, id + District));
            vm.Lines.Add(new LineVm(s.Get("research.wage", "role", s.Get("business.role." + t.Worker)), s.Get("research.wageValue", "wage", ctx.Fmt.Coins(BusinessRules.Wage(sim, t))), "businessWage", type) { Icon = "person_hand_m" });
        }

        /// <summary>The store's day: what is left of each material, the kiln's leftovers, what it sold and who chooses it.</summary>
        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HardwareDef d = t.Hardware;
            long id = b.Id * 100;
            bool open = b.Status == BusinessStatus.Open && BusinessRules.Staffed(sim, b);
            vm.Lines.Add(LineVm.Header(s.Get("hardware.supply")));
            for (int g = 0; g < ConstructionRules.Goods; g++)
                vm.Lines.Add(new LineVm(BuildingSheet.GoodName(ctx, g), s.Get("build.left", "left", BuildingSheet.Plain(ctx, g, open ? HardwareRules.Left(sim, g) : 0), "limit", BuildingSheet.Amount(ctx, g, d.Daily[g])), Why, id + Stock + g));
            if (KilnRules.Open(sim).Count > 0)
                vm.Lines.Add(new LineVm(s.Get("hardware.leftover"), s.Get("hardware.leftoverValue", "n", ctx.Fmt.Integer(System.Math.Min(b.Hardware.KilnLeft, KilnRules.Yards(sim)))), Why, id + Leftover) { Icon = "brick_kiln" });
            vm.Lines.Add(LineVm.Header(s.Get("hardware.soldToday")));
            bool today = b.Day == (ctx.Now - 3600) / 86_400 || b.Day == ctx.Now / 86_400;
            vm.Lines.Add(new LineVm(s.Get("hardware.sold"), ctx.Fmt.Coins(today ? b.ServedToday : 0), Why, id + Sold) { Icon = "coin", Note = SoldTo(ctx, b, today) });
            vm.Lines.Add(new LineVm(s.Get("hardware.share"), ctx.Fmt.Percent(HardwareRules.Share(sim, b)), Why, id + Share));
            vm.Lines.Add(new LineVm(s.Get("hardware.profit"), ctx.Fmt.Coins(BusinessHub.Profit(sim, b)), Why, id + Profit) { Icon = "coin" });
        }

        /// <summary>Who bought today: the villages around come at closing time, so before it everything sold went to the town's builders; your own builds take stock at the store's cost, not counted here (Sprint 51, B6).</summary>
        private static string SoldTo(ViewContext ctx, Business b, bool today)
        {
            long sold = today ? b.ServedToday : 0;
            bool closed = ctx.Now % 86_400 / 3600 >= b.CloseHour || (today && b.Day != ctx.Now / 86_400); // just past midnight the day shown is yesterday's
            if (!closed) return ctx.Strings.Get("hardware.soldBefore", "builds", ctx.Fmt.Coins(sold), "close", b.CloseHour + ":00");
            long villages = System.Math.Min(sold, HardwareRules.VillageValue(ctx.Sim, b));
            return ctx.Strings.Get("hardware.soldTo", "villages", ctx.Fmt.Coins(villages), "builds", ctx.Fmt.Coins(sold - villages));
        }

        /// <summary>The price: the store's four levels, each with the share it would get now; what each earns; the district's bill.</summary>
        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HardwareDef d = t.Hardware;
            long id = b.Id;
            var levels = new System.Collections.Generic.List<Fixed>(d.Presets);
            levels.Sort();
            vm.Lines.Add(LineVm.Header(s.Get("hardware.price", "stars", ctx.Fmt.Decimal1(b.Stars))));
            var row = new System.Collections.Generic.List<ActionVm>();
            var earns = new System.Collections.Generic.List<string>();
            foreach (Fixed level in levels)
            {
                Fixed pf = level;
                ActionVm pick = ActionVm.Checked(ctx, "price" + ctx.Fmt.Decimal2(level), Level(ctx, level), ctx.Fmt.Percent(HardwareRules.Share(sim, level, b.Stars)), ActionKind.Secondary, at => new SetShop(at, id, pf));
                pick.Chosen = level == b.PriceFactor; // the level you have, gold among the row
                row.Add(pick);
                earns.Add(ctx.Fmt.Integer((level - d.CostShare).MulRatio(100, 1).RoundToLong()));
            }
            if (ManagerSheet.Sets(ctx, b)) vm.Lines.Add(new LineVm(s.Get("shop.price"), Level(ctx, b.PriceFactor), Why, id * 100 + Share) { Icon = "coin", Note = s.Get("manager.setBy", "name", ManagerDaySheet.Setter(ctx, b)) });
            else vm.Lines.Add(new LineVm(null, null) { Buttons = row });
            vm.Lines.Add(new LineVm(s.Get("hardware.earn"), s.Get("hardware.earnValue", "list", string.Join(" · ", earns)), Why, id * 100 + Earn) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("hardware.bill"), s.Get("hardware.billValue", "share", Cost(ctx, d)), Why, id * 100 + Bill) { Icon = "coin" });
        }

        /// <summary>"5% cheaper", "Market price", "10% dearer".</summary>
        internal static string Level(ViewContext ctx, Fixed level)
        {
            long off = (level - Fixed.One).MulRatio(100, 1).RoundToLong();
            return off == 0 ? ctx.Strings.Get("hardware.level.market") : ctx.Strings.Get(off < 0 ? "hardware.level.cheaper" : "hardware.level.dearer", "n", ctx.Fmt.Integer(System.Math.Abs(off)));
        }
    }

    public static partial class WhyView
    {
        private static WhyVm HardwareWhy(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            long owner = id / 100;
            Sim.Core.Business.Business b = row <= HardwareSheet.District ? null : sim.State.Businesses.Find(owner);
            HardwareDef d = HardwareRules.Def(sim);
            ConstructionDef c = ConstructionRules.Def(sim);
            string share = ctx.Fmt.Percent(d.CostShare);
            WhyVm vm;
            if (row >= HardwareSheet.Stock && row < HardwareSheet.Stock + ConstructionRules.Goods)
            {
                int g = row - HardwareSheet.Stock;
                vm = New(ctx, "why.hardware.stock.title", BuildingSheet.Amount(ctx, g, HardwareRules.Left(sim, g)), "good", BuildingSheet.Good(ctx, g));
                Row(vm, ctx, "why.hardware.stock.limit", BuildingSheet.Amount(ctx, g, d.Daily[g]));
                Text(vm, ctx, "why.hardware.stock.text", "hour", ctx.Fmt.Integer(c.RestockHour), "share", share);
                return vm;
            }
            switch (row)
            {
                case HardwareSheet.Villages:
                    vm = New(ctx, "why.hardware.villages.title", ctx.Fmt.Coins(MarketRules.Indexed(sim, d.VillageDaily)));
                    Text(vm, ctx, "why.hardware.villages.text");
                    return vm;
                case HardwareSheet.Town:
                    vm = New(ctx, "why.hardware.town.title", s.Get("research.hw.townValue"));
                    Text(vm, ctx, "why.hardware.town.text");
                    return vm;
                case HardwareSheet.Trader:
                    vm = New(ctx, "why.hardware.trader.title", ctx.Fmt.Integer(d.TraderStars.RoundToLong()));
                    Text(vm, ctx, "why.hardware.trader.text");
                    return vm;
                case HardwareSheet.Brick:
                case HardwareSheet.Timber:
                    vm = New(ctx, "why.hardware.prices.title", ctx.Fmt.Percent(sim.State.Market.PriceIndex));
                    Text(vm, ctx, "why.hardware.prices.text");
                    return vm;
                case HardwareSheet.District:
                case HardwareSheet.Bill:
                    vm = New(ctx, "why.hardware.bill.title", share);
                    Text(vm, ctx, "why.hardware.bill.text", "share", share);
                    return vm;
                case HardwareSheet.Leftover:
                    vm = New(ctx, "why.hardware.leftover.title", ctx.Fmt.Integer(b.Hardware.KilnLeft));
                    Text(vm, ctx, "why.hardware.leftover.text", "share", share);
                    return vm;
                case HardwareSheet.Sold:
                    vm = New(ctx, "why.hardware.sold.title", ctx.Fmt.Coins(b.ServedToday));
                    Text(vm, ctx, "why.hardware.sold.text");
                    return vm;
                case HardwareSheet.Profit:
                    vm = New(ctx, "why.hardware.profit.title", ctx.Fmt.Coins(BusinessHub.Profit(sim, b)));
                    Text(vm, ctx, "why.hardware.profit.text");
                    return vm;
                case HardwareSheet.Earn:
                    vm = New(ctx, "why.hardware.earn.title", HardwareSheet.Level(ctx, b.PriceFactor));
                    Text(vm, ctx, "why.hardware.earn.text", "share", share);
                    return vm;
                default:
                    vm = New(ctx, "why.hardware.share.title", ctx.Fmt.Percent(HardwareRules.Share(sim, b)));
                    Row(vm, ctx, "why.hardware.share.price", HardwareSheet.Level(ctx, b.PriceFactor));
                    Text(vm, ctx, "why.hardware.share.text", "weight", ctx.Fmt.Integer(d.PriceWeight.RoundToLong() * 2 / 3), "stars", ctx.Fmt.Integer(d.TraderStars.RoundToLong()));
                    return vm;
            }
        }
    }
}
