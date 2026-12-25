using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.View.Views
{
    /// <summary>
    /// The rice and oil mill's screens (spec 038 §7, Preview 9, US-304): its market and sizes, its day at 18:00 and its settings.
    /// A row's *Why?* is the <see cref="Why"/> source, its id the business (or type) × 100 plus the row.
    /// </summary>
    public static class MillSheets
    {
        public const string Why = "mill";

        public const int Crew = 1, Area = 2, Own = 3, Bought = 4, Sold = 5, Margin = 6, Kept = 7, Split = 8, BuyIf = 9, OwnPaddy = 10, OwnMustard = 11, Fee = 12, Size = 13, Loss = 14,
            MarginPaddy = 20, MarginMustard = 21, ResearchArea = 22, SizeRow = 23, Plot = 24;

        public static readonly long[] OwnSteps = { 0, 500_000, 2_000_000, 1_000_000_000 };
        public static readonly int[] Splits = { 100, 75, 50, 25, 0 };
        public static readonly Fixed[] Fees = { Fixed.One, Fixed.FromRatio(3, 4), Fixed.FromRatio(5, 4), Fixed.FromRatio(3, 2) };

        /// <summary>The picture's name suffix for a size: the small mill's is the plain name (rice_oil_mill_s), then _1 and _2.</summary>
        public static string PictureSuffix(int size) { return size <= 0 ? "" : "_" + size; }

        public static string SizeName(ViewContext ctx, int size) { return ctx.Strings.Get("mill.size" + size); }

        /// <summary>"Small: 6 workers, 20 tonnes a day".</summary>
        public static string SizeText(ViewContext ctx, BusinessTypeDef t, int size)
        {
            CrewSize z = t.Crew.Sizes[size];
            return ctx.Strings.Get("mill.sizeText", "size", SizeName(ctx, size), "posts", ctx.Fmt.Integer(z.Posts), "tonnes", ctx.Fmt.Integer(z.Capacity / 1_000_000));
        }

        // ---- before you spend ----

        /// <summary>The market sheet (Preview 9, screen 1): what a kilo leaves, what villagers bring, the plot it needs, then a row for each size.</summary>
        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            MillTradeDef m = t.MillTrade;
            Fixed index = sim.State.Market.PriceIndex;
            for (int i = 0; i < m.Lines.Count; i++)
            {
                GoodDef g = sim.Config.Game.Market.Goods[m.Lines[i].Input];
                vm.Lines.Add(new LineVm(s.Get("mill.leaves", "good", s.Get(g.NameKey).ToLowerInvariant()), PerKg(ctx, MillTradeRules.MarginPerKg(sim, t, i, 0)), Why,
                    type * 100L + (i == 0 ? MarginPaddy : MarginMustard)) { Icon = g.Id });
            }
            long kg = 0;
            foreach (MillLine l in m.Lines) kg += (l.AreaKgPerPersonPerDay * Fixed.FromInt(1000)).RoundToLong() * BusinessRules.AreaPeople(sim);
            vm.Lines.Add(new LineVm(s.Get("mill.villagersBring"), s.Get("mill.villagersValue", "kg", ctx.Fmt.Kg(kg), "paddy", ctx.Fmt.PricePerKg(m.Lines[0].Fee * index), "mustard", ctx.Fmt.PricePerKg(m.Lines[1].Fee * index)),
                Why, type * 100L + ResearchArea) { Icon = sim.Config.Game.Market.Goods[m.Lines[0].Input].Id });
            vm.Lines.Add(new LineVm(s.Get("mill.needsPlot"), s.Get("mill.needsPlotValue"), Why, type * 100L + Plot) { Icon = "field" });
            vm.Lines.Add(LineVm.Header(s.Get("mill.chooseSize")));
            for (int z = 0; z < t.Crew.Sizes.Count; z++)
            {
                int size = z;
                BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, t.OwnPerDay, t.Fee, 0, null, -1, -1, size);
                var row = new LineVm(s.Get("mill.sizeTitle", "size", SizeName(ctx, size), "posts", ctx.Fmt.Integer(t.Crew.Sizes[size].Posts)),
                    s.Get("mill.sizeDetail", "tonnes", ctx.Fmt.Integer(t.Crew.Sizes[size].Capacity / 1_000_000), "cost", ctx.Fmt.Coins(p.Cost), "profit", ctx.Fmt.Coins(p.Profit)), Why, (type * 10L + size) * 100 + SizeRow);
                row.Action = ActionVm.Open("plan:" + size, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(false, false, size)));
                vm.Lines.Add(row);
            }
            return vm;
        }

        // ---- the day ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            MillTradeDef m = t.MillTrade;
            CrewState c = b.Crewed;
            long id = b.Id * 100;
            for (int i = 0; i < m.Lines.Count; i++)
            {
                if (b.Status != BusinessStatus.Open || MillTradeRules.Buys(sim, b, i)) continue;
                GoodDef g = sim.Config.Game.Market.Goods[m.Lines[i].Input];
                vm.Lines.Add(new LineVm(s.Get("mill.losing", "good", s.Get(g.NameKey).ToLowerInvariant()), s.Get("mill.losingValue", "loss", ctx.Fmt.Decimal1(Fixed.Zero - MillTradeRules.MarginPerKg(sim, b, i))),
                    Why, id + Loss) { Icon = g.Id, Note = s.Get("mill.losingNote"), NoteTone = Tone.Warn, Banner = true });
            }
            int town = c.Members.Count, posts = CrewRules.Posts(sim, b);
            bool crew = CrewRules.Paid(sim, b), building = b.Status == BusinessStatus.Building; // wages start when it opens: nothing is unpaid yet
            vm.Lines.Add(new LineVm(s.Get("mill.workers"), building ? s.Get("mill.workersOpens") : crew ? s.Get("mill.workersValue", "posts", ctx.Fmt.Integer(posts), "town", ctx.Fmt.Integer(town)) : s.Get("mill.workersNone"), Why, id + Crew)
                { Icon = "population", Note = crew || building ? null : s.Get("mill.workersUnpaid"), NoteTone = crew || building ? Tone.Plain : Tone.Warn });
            MillDay d = c.Last;
            bool any = d.AreaGrams + d.OwnGrams + d.BoughtGrams > 0;
            vm.Lines.Add(LineVm.Header(s.Get(any ? "mill.yesterday" : ctx.Now - b.ReadyAt > 2 * 86_400 ? "mill.idleDay" : "mill.noDay")));
            if (!any) return;
            string rice = sim.Config.Game.Market.Goods[m.Lines[0].Input].Id;
            long fees = Money.Value(c.Last.AreaPaddyGrams, m.Lines[0].Fee * b.Fee * sim.State.Market.PriceIndex, 1000)
                + Money.Value(d.AreaGrams - d.AreaPaddyGrams, m.Lines[1].Fee * b.Fee * sim.State.Market.PriceIndex, 1000);
            vm.Lines.Add(new LineVm(s.Get("mill.area"), s.Get("mill.areaValue", "kg", ctx.Fmt.Kg(d.AreaGrams), "fees", ctx.Fmt.Coins(fees)), Why, id + Area) { Icon = rice });
            vm.Lines.Add(new LineVm(s.Get("mill.own"), ctx.Fmt.Kg(d.OwnGrams), Why, id + Own) { Icon = rice });
            vm.Lines.Add(new LineVm(s.Get("mill.bought"), ctx.Fmt.Kg(d.BoughtGrams), Why, id + Bought) { Icon = rice });
            vm.Lines.Add(new LineVm(s.Get("mill.sold"), s.Get("mill.coins", "amount", ctx.Fmt.Coins(d.Sales)), Why, id + Sold) { Icon = "coin" });
            long left = d.Sales + fees - d.Grain - d.Power;
            vm.Lines.Add(new LineVm(s.Get("mill.margin"), s.Get(left >= 0 ? "mill.plus" : "mill.minus", "amount", ctx.Fmt.Coins(System.Math.Abs(left))), Why, id + Margin)
                { Icon = "coin", NoteTone = left >= 0 ? Tone.Good : Tone.Warn });
            int milled = sim.Config.Game.Market.IndexOf("rice_milled");
            vm.Lines.Add(new LineVm(s.Get("mill.kept"), ctx.Fmt.Kg(b.Stock[milled]), Why, id + Kept) { Icon = sim.Config.Game.Market.Goods[milled].Id });
        }

        // ---- settings ----

        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            CrewState c = b.Crewed;
            long id = b.Id, key = b.Id * 100;
            int open = b.OpenHour, close = b.CloseHour;
            Fixed fee = b.Fee;
            long paddy = b.OwnPerDay, mustard = c.OwnSecondPerDay;
            bool market = b.BuyFromMarket;

            int si = System.Array.IndexOf(Splits, c.Share);
            int nextShare = Splits[(si + 1) % Splits.Length];
            var split = new LineVm(s.Get("mill.split"), s.Get("mill.splitValue", "paddy", ctx.Fmt.Integer(c.Share), "mustard", ctx.Fmt.Integer(100 - c.Share)), Why, key + Split);
            if (c.ShareToday != c.Share) { split.Note = s.Get("mill.splitTomorrow"); split.NoteTone = Tone.Plain; }
            split.Action = ActionVm.Checked(ctx, "split", s.Get("business.change"), s.Get("mill.splitValue", "paddy", ctx.Fmt.Integer(nextShare), "mustard", ctx.Fmt.Integer(100 - nextShare)), ActionKind.Secondary,
                at => new SetMillShare(at, id, nextShare));
            vm.Lines.Add(split);

            bool on = c.BuyOnlyIfPays;
            var pays = new LineVm(s.Get("mill.buyIf"), s.Get(on ? "mill.buyIfOn" : "mill.buyIfOff"), Why, key + BuyIf);
            pays.Action = ActionVm.Checked(ctx, "buyIf", s.Get(on ? "mill.turnOff" : "mill.turnOn"), null, ActionKind.Secondary, at => new SetBuyOnlyIfPays(at, id, !on));
            vm.Lines.Add(pays);

            int pi = System.Array.IndexOf(OwnSteps, paddy);
            long nextPaddy = OwnSteps[(pi + 1) % OwnSteps.Length];
            var ownPaddy = new LineVm(s.Get("mill.ownPaddy"), OwnText(ctx, paddy), Why, key + OwnPaddy);
            ownPaddy.Action = ActionVm.Checked(ctx, "ownPaddy", s.Get("business.change"), OwnText(ctx, nextPaddy), ActionKind.Secondary, at => new SetBusiness(at, id, open, close, fee, nextPaddy, market));
            vm.Lines.Add(ownPaddy);

            int mi = System.Array.IndexOf(OwnSteps, mustard);
            long nextMustard = OwnSteps[(mi + 1) % OwnSteps.Length];
            var ownMustard = new LineVm(s.Get("mill.ownMustard"), OwnText(ctx, mustard), Why, key + OwnMustard);
            ownMustard.Action = ActionVm.Checked(ctx, "ownMustard", s.Get("business.change"), OwnText(ctx, nextMustard), ActionKind.Secondary, at => new SetMustardGrain(at, id, nextMustard));
            vm.Lines.Add(ownMustard);

            int fi = System.Array.IndexOf(Fees, fee);
            Fixed nextFee = Fees[(fi + 1) % Fees.Length];
            var feeLine = new LineVm(s.Get("mill.fee"), FeeText(ctx, t, fee), Why, key + Fee);
            if (!MillTradeRules.VillagersCome(sim, b)) { feeLine.Note = s.Get("mill.feeTooHigh"); feeLine.NoteTone = Tone.Warn; }
            feeLine.Action = ActionVm.Checked(ctx, "fee", s.Get("business.change"), FeeText(ctx, t, nextFee), ActionKind.Secondary, at => new SetBusiness(at, id, open, close, nextFee, paddy, market));
            vm.Lines.Add(feeLine);

            var size = new LineVm(s.Get("mill.size"), SizeText(ctx, t, c.Size), Why, key + Size);
            if (c.NextSize >= 0) { size.Note = s.Get("mill.building", "size", SizeName(ctx, c.NextSize).ToLowerInvariant()); }
            if (c.Size + 1 < t.Crew.Sizes.Count)
            {
                int next = c.Size + 1;
                size.Action = ActionVm.Checked(ctx, "enlarge", s.Get("mill.makeLarger"), null, ActionKind.Primary, at => new EnlargeBusiness(at, id, next));
            }
            vm.Lines.Add(size);
        }

        private static string OwnText(ViewContext ctx, long grams)
        {
            return grams <= 0 ? ctx.Strings.Get("mill.ownNone") : grams >= OwnSteps[OwnSteps.Length - 1] ? ctx.Strings.Get("mill.ownAll") : ctx.Fmt.Kg(grams);
        }

        /// <summary>"Usual: 2 coins a kg of paddy, 4 of mustard".</summary>
        private static string FeeText(ViewContext ctx, BusinessTypeDef t, Fixed factor)
        {
            Fixed index = ctx.Sim.State.Market.PriceIndex;
            string name = factor == Fixed.One ? "mill.feeUsual" : factor < Fixed.One ? "mill.feeLower" : factor == Fixed.FromRatio(5, 4) ? "mill.feeHigher" : "mill.feeMuch";
            return ctx.Strings.Get(name, "paddy", ctx.Fmt.PricePerKg(t.MillTrade.Lines[0].Fee * factor * index), "mustard", ctx.Fmt.PricePerKg(t.MillTrade.Lines[1].Fee * factor * index));
        }

        // ---- the enlarge card (Preview 9, screen 6) ----

        internal static void EnlargeCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, EnlargeBusiness c)
        {
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(c.BusinessId);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            long cost = sim.State.Ledger.Cash - after.State.Ledger.Cash;
            vm.Subtitle = BusinessWords.Name(ctx, t);
            vm.Rows.Add(new ConfirmRowVm(t.IsFirm ? FirmSheets.SizeText(ctx, t, c.Size) : SizeText(ctx, t, c.Size), ctx.Fmt.Coins(cost)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mill.crewWage"), s.Get("mill.crewWageChange", "from", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, b.Crewed.Size)), "to", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, c.Size))), total: true));
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            long param = id / 100;
            Business b = row < MarginPaddy ? sim.State.Businesses?.Find(param) : null;
            BusinessTypeDef t = b != null ? BusinessRules.TypeOf(sim, b) : null;
            if (t == null) t = System.Linq.Enumerable.First(BusinessRules.Defs(sim).Types, x => x.IsMillTrade);
            MillTradeDef m = t.MillTrade;
            Fixed index = sim.State.Market.PriceIndex;
            string good0 = s.Get(sim.Config.Game.Market.Goods[m.Lines[0].Input].NameKey).ToLowerInvariant(), good1 = s.Get(sim.Config.Game.Market.Goods[m.Lines[1].Input].NameKey).ToLowerInvariant();
            WhyVm vm;
            switch (row)
            {
                case Crew:
                    vm = New(ctx, "why.mill.crew.title", b == null ? "" : ctx.Fmt.Integer(CrewRules.Posts(sim, b)));
                    Text(vm, ctx, "why.mill.crew.text", "wage", ctx.Fmt.Coins(CrewRules.PostWage(sim, t)));
                    if (b != null) Row(vm, ctx, "why.mill.crew.town", ctx.Fmt.Integer(b.Crewed.Members.Count));
                    if (b != null) Row(vm, ctx, "why.mill.crew.neighbours", ctx.Fmt.Integer(CrewRules.Posts(sim, b) - 1 - b.Crewed.Members.Count));
                    return vm;
                case Area:
                    vm = New(ctx, "why.mill.area.title", b == null ? "" : ctx.Fmt.Kg(b.Crewed.Last.AreaGrams));
                    Text(vm, ctx, "why.mill.area.text", "paddy", ctx.Fmt.Kg((m.Lines[0].AreaKgPerPersonPerDay * Fixed.FromInt(1000)).RoundToLong()), "mustard", ctx.Fmt.Kg((m.Lines[1].AreaKgPerPersonPerDay * Fixed.FromInt(1000)).RoundToLong()),
                        "people", ctx.Fmt.Integer(BusinessRules.AreaPeople(sim)));
                    Text(vm, ctx, "why.mill.area.fee");
                    return vm;
                case Own:
                    vm = New(ctx, "why.mill.own.title", b == null ? "" : ctx.Fmt.Kg(b.Crewed.Last.OwnGrams));
                    Text(vm, ctx, "why.mill.own.text");
                    return vm;
                case Bought:
                    vm = New(ctx, "why.mill.bought.title", b == null ? "" : ctx.Fmt.Kg(b.Crewed.Last.BoughtGrams));
                    Text(vm, ctx, "why.mill.bought.text", "commission", ctx.Fmt.Percent(m.Commission));
                    return vm;
                case Sold:
                    vm = New(ctx, "why.mill.sold.title", b == null ? "" : ctx.Fmt.Coins(b.Crewed.Last.Sales));
                    Text(vm, ctx, "why.mill.sold.text", "share", ctx.Fmt.Percent(m.WholesaleShare));
                    return vm;
                case Margin:
                    vm = New(ctx, "why.mill.margin.title", b == null ? "" : ctx.Fmt.Coins(b.Crewed.Last.Sales - b.Crewed.Last.Grain - b.Crewed.Last.Power));
                    if (b != null)
                    {
                        Row(vm, ctx, "why.mill.margin.sold", ctx.Fmt.Coins(b.Crewed.Last.Sales));
                        Row(vm, ctx, "why.mill.margin.grain", "−" + ctx.Fmt.Coins(b.Crewed.Last.Grain));
                        Row(vm, ctx, "why.mill.margin.power", "−" + ctx.Fmt.Coins(b.Crewed.Last.Power));
                    }
                    Text(vm, ctx, "why.mill.margin.text");
                    vm.Footnote = s.Get("why.mill.margin.lesson");
                    return vm;
                case Kept:
                    vm = New(ctx, "why.mill.kept.title", b == null ? "" : ctx.Fmt.Kg(b.Stock[sim.Config.Game.Market.IndexOf("rice_milled")]));
                    Text(vm, ctx, "why.mill.kept.text");
                    return vm;
                case Split:
                    vm = New(ctx, "why.mill.split.title", b == null ? "" : ctx.Fmt.Integer(b.Crewed.Share) + "%");
                    Text(vm, ctx, "why.mill.split.text");
                    return vm;
                case BuyIf:
                    vm = New(ctx, "why.mill.buyIf.title", "");
                    Text(vm, ctx, "why.mill.buyIf.text");
                    for (int i = 0; i < m.Lines.Count; i++)
                        Row(vm, ctx, "why.mill.buyIf.margin", PerKg(ctx, MillTradeRules.MarginPerKg(sim, t, i, b?.Id ?? 0)), "good", i == 0 ? good0 : good1);
                    return vm;
                case OwnPaddy:
                case OwnMustard:
                    vm = New(ctx, "why.mill.ownSetting.title", "", "good", row == OwnPaddy ? good0 : good1);
                    Text(vm, ctx, "why.mill.ownSetting.text", "good", row == OwnPaddy ? good0 : good1);
                    return vm;
                case Fee:
                    vm = New(ctx, "why.mill.fee.title", b == null ? "" : FeeText(ctx, t, b.Fee));
                    Text(vm, ctx, "why.mill.fee.text", "paddy", ctx.Fmt.PricePerKg(m.Lines[0].Fee * index), "mustard", ctx.Fmt.PricePerKg(m.Lines[1].Fee * index));
                    return vm;
                case Size:
                    vm = New(ctx, "why.mill.size.title", b == null ? "" : SizeName(ctx, b.Crewed.Size));
                    Text(vm, ctx, "why.mill.size.text");
                    return vm;
                case Loss:
                    vm = New(ctx, "why.mill.loss.title", "");
                    Text(vm, ctx, "why.mill.loss.text");
                    return vm;
                case MarginPaddy:
                case MarginMustard:
                {
                    int line = row == MarginPaddy ? 0 : 1;
                    vm = New(ctx, "why.mill.leaves.title", PerKg(ctx, MillTradeRules.MarginPerKg(sim, t, line, 0)), "good", line == 0 ? good0 : good1);
                    MillLine l = m.Lines[line];
                    Row(vm, ctx, "why.mill.leaves.sold", PerKg(ctx, SoldPerKg(sim, m, l)));
                    Row(vm, ctx, "why.mill.leaves.bought", "−" + PerKg(ctx, MarketRules.RegionalPrice(sim, l.Input) * (Fixed.One + m.Commission)));
                    Row(vm, ctx, "why.mill.leaves.power", "−" + PerKg(ctx, l.PowerPerKg * index));
                    Text(vm, ctx, "why.mill.leaves.text", "share", ctx.Fmt.Percent(m.WholesaleShare), "commission", ctx.Fmt.Percent(m.Commission));
                    vm.Footnote = s.Get("why.mill.leaves.lesson");
                    return vm;
                }
                case ResearchArea:
                    vm = New(ctx, "why.mill.researchArea.title", "");
                    Text(vm, ctx, "why.mill.area.text", "paddy", ctx.Fmt.Kg((m.Lines[0].AreaKgPerPersonPerDay * Fixed.FromInt(1000)).RoundToLong()), "mustard", ctx.Fmt.Kg((m.Lines[1].AreaKgPerPersonPerDay * Fixed.FromInt(1000)).RoundToLong()),
                        "people", ctx.Fmt.Integer(BusinessRules.AreaPeople(sim)));
                    Text(vm, ctx, "why.mill.area.fee");
                    return vm;
                case Plot:
                    vm = New(ctx, "why.mill.plot.title", "");
                    Text(vm, ctx, "why.mill.plot.text");
                    return vm;
                default: // SizeRow: the size is in the id's tens
                {
                    int size = (int)(param % 10);
                    CrewSize z = t.Crew.Sizes[size];
                    vm = New(ctx, "why.mill.sizeRow.title", SizeName(ctx, size), "size", SizeName(ctx, size));
                    Text(vm, ctx, "why.mill.sizeRow.text", "posts", ctx.Fmt.Integer(z.Posts), "tonnes", ctx.Fmt.Integer(z.Capacity / 1_000_000), "wage", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, size)));
                    return vm;
                }
            }
        }

        /// <summary>"3.4 coins a kg".</summary>
        private static string PerKg(ViewContext ctx, Fixed v) { return ctx.Fmt.Decimal1(v) + " " + ctx.Strings.Get("mill.coinsAKg"); }

        private static Fixed SoldPerKg(Simulation sim, MillTradeDef m, MillLine l)
        {
            Fixed sum = Fixed.Zero;
            foreach (BusinessOutput o in l.Outputs) sum += o.Yield * MarketRules.RegionalPrice(sim, o.Good) * m.WholesaleShare;
            return sum;
        }

        private static WhyVm New(ViewContext ctx, string titleKey, string value, params string[] args) { return new WhyVm { Title = ctx.Strings.Get(titleKey, args), Value = value }; }

        private static void Row(WhyVm vm, ViewContext ctx, string key, string value, params string[] args) { vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key, args), value)); }

        private static void Text(WhyVm vm, ViewContext ctx, string key, params string[] args) { vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key, args), null)); }
    }
}
