using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Market;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The food processing plant's screens (spec 042 §3.1, §3.2, §7, Preview 37, US-162): its plan, its day at 19:00, its four lines and a line's settings.
    /// A row's <em>Why?</em> is the <see cref="Why"/> source; its id is the business (or type) × 100 plus the row, the line in the tens above.
    /// </summary>
    public static class PlantSheets
    {
        public const string Why = "plant", LineKind = "PlantLine";

        // A business's rows (id = business × 100 + row; a line's: (business × 10 + line) × 100 + row) and the plan sheet's, by type, from 20.
        public const int Crew = 1, Used = 2, Made = 3, Sold = 4, Margin = 5, Kept = 6, LineRow = 7, Size = 8, Idle = 9, Own = 10, Switch = 11, Loss = 12, ValleyLine = 13, MarginLine = 14,
            MarginsType = 20, ValleyType = 21, Plot = 22, Grid = 23, SizeRow = 24;

        /// <summary>Your own input a day, grams: none, 500 kg, 2 t, all you have (milk the same in millilitres).</summary>
        public static readonly long[] OwnSteps = { 0, 500_000, 2_000_000, 1_000_000_000 };

        private static string LineName(ViewContext ctx, PlantLine l)
        {
            var s = ctx.Strings;
            return s.Get("plant.line", "output", s.Get(ctx.Sim.Config.Game.Market.Goods[l.Output].NameKey), "input", InputsName(ctx, l));
        }

        private static string InputsName(ViewContext ctx, PlantLine l)
        {
            var s = ctx.Strings;
            if (l.Inputs.Count > 1 && !l.Neighbours) return s.Get("plant.fruit");
            if (l.Neighbours) return s.Get("plant.milk");
            return s.Get(ctx.Sim.Config.Game.Market.Goods[l.Inputs[0]].NameKey).ToLowerInvariant();
        }

        private static string Amount(ViewContext ctx, PlantLine l, long grams) { return l.Neighbours ? ctx.Fmt.Litres(grams) : ctx.Fmt.Kg(grams); }

        private static string OwnText(ViewContext ctx, PlantLine l, long grams)
        {
            return grams <= 0 ? ctx.Strings.Get("mill.ownNone") : grams >= OwnSteps[OwnSteps.Length - 1] ? ctx.Strings.Get("mill.ownAll") : Amount(ctx, l, grams);
        }

        /// <summary>"+7.0 coins a kg", or the range over a fruit line's inputs.</summary>
        private static string MarginText(ViewContext ctx, BusinessTypeDef t, int line, long businessId)
        {
            Simulation sim = ctx.Sim;
            PlantLine l = t.Plant.Lines[line];
            Fixed lo = Fixed.FromInt(1_000_000), hi = Fixed.FromInt(-1_000_000);
            foreach (int g in l.Inputs)
            {
                if (l.Neighbours && g != BusinessRules.NeighbourMilkGood(sim) || !PlantRules.InSeason(sim, g)) continue;
                Fixed m = PlantRules.MarginPerKg(sim, t, line, g, businessId);
                if (m < lo) lo = m;
                if (m > hi) hi = m;
            }
            if (lo > hi) return ctx.Strings.Get("plant.noneInSeason");
            return lo == hi ? Signed(ctx, lo, l.Neighbours) : Signed(ctx, lo) + " … " + Signed(ctx, hi);
        }

        private static string Signed(ViewContext ctx, Fixed v, bool litre = false) { return (v >= Fixed.Zero ? "+" : "−") + ctx.Fmt.Decimal1(v >= Fixed.Zero ? v : Fixed.Zero - v) + " " + ctx.Strings.Get(litre ? "plant.coinsALitre" : "mill.coinsAKg"); }

        // ---- before you spend ----

        /// <summary>The plan sheet (Preview 37, screen 2): the plot it needs and whether the grid is built, what a kilo of each input leaves, the valley's limits, then a row for each size.</summary>
        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            PlantDef m = t.Plant;
            bool grid = PlantRules.Powered(sim);
            vm.Lines.Add(new LineVm(s.Get("mill.needsPlot"), s.Get("plant.needsPlotValue"), Why, type * 100L + Plot) { Icon = "field" });
            var power = new LineVm(s.Get("plant.power"), s.Get(grid ? "plant.gridBuilt" : "plant.gridMissing"), Why, type * 100L + Grid)
                { Icon = "gear", NoteTone = grid ? Tone.Good : Tone.Warn };
            if (!grid)
            {
                power.Note = s.Get("plant.gridNote", "cost", ctx.Fmt.Coins(UtilityRules.Cost(sim, UtilityDef.Grid)));
                power.Action = ActionVm.Open("grid", s.Get("plant.openGrid"), new SheetRequest("Tile", UtilityRules.Def(sim, UtilityDef.Grid).Tile));
            }
            vm.Lines.Add(power);
            vm.Lines.Add(LineVm.Header(s.Get("plant.leaves")));
            for (int i = 0; i < m.Lines.Count; i++)
                vm.Lines.Add(new LineVm(LineName(ctx, m.Lines[i]), MarginText(ctx, t, i, 0), Why, (type * 10L + i) * 100 + MarginsType) { Icon = sim.Config.Game.Market.Goods[m.Lines[i].Output].Id });
            vm.Lines.Add(new LineVm(s.Get("plant.valley"), ValleyText(ctx, t), Why, type * 100L + ValleyType) { Icon = "wheat", Note = s.Get("plant.valleyBySize") });
            vm.Lines.Add(LineVm.Header(s.Get("mill.chooseSize")));
            for (int z = 0; z < t.Crew.Sizes.Count; z++)
            {
                int size = z;
                BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, t.OwnPerDay, t.Fee, 0, null, -1, -1, size);
                var row = new LineVm(s.Get("mill.sizeTitle", "size", MillSheets.SizeName(ctx, size), "posts", ctx.Fmt.Integer(t.Crew.Sizes[size].Posts)),
                    s.Get("mill.sizeDetail", "tonnes", ctx.Fmt.Integer(t.Crew.Sizes[size].Capacity / 1_000_000), "cost", ctx.Fmt.Coins(p.Cost), "profit", ctx.Fmt.Coins(p.Profit)), Why, (type * 10L + size) * 100 + SizeRow);
                row.Action = grid
                    ? ActionVm.Open("plan:" + size, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(false, false, size)))
                    : new ActionVm("plan:" + size, s.Get("mill.planIt"), null, ActionKind.Open, false, s.Get("plant.needGrid"), null);
                vm.Lines.Add(row);
            }
            return vm;
        }

        /// <summary>"Potato 3 t, maize 2 t, fruit 0.8 t, milk 500 L".</summary>
        private static string ValleyText(ViewContext ctx, BusinessTypeDef t)
        {
            var parts = new List<string>();
            foreach (PlantLine l in t.Plant.Lines) parts.Add(InputsName(ctx, l) + " " + Amount(ctx, l, l.ValleyGrams));
            return string.Join(" · ", parts);
        }

        // ---- the day ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            PlantDef m = t.Plant;
            PlantState p = b.Plant;
            long id = b.Id * 100;
            if (b.Status == BusinessStatus.Open && p.Idle && !PlantRules.Powered(sim))
                vm.Lines.Add(new LineVm(s.Get("plant.idle"), null, Why, id + Idle) { Banner = true, Note = s.Get("plant.idleNote"), NoteTone = Tone.Warn,
                    Action = ActionVm.Open("budget", s.Get("action.open"), new SheetRequest(TreasurySheet.Kind, 0, TreasurySheet.BudgetTab)) });
            int town = b.Crewed.Members.Count, posts = CrewRules.Posts(sim, b);
            bool crew = CrewRules.Paid(sim, b), building = b.Status == BusinessStatus.Building;
            vm.Lines.Add(new LineVm(s.Get("mill.workers"), building ? s.Get("mill.workersOpens") : crew ? (p.Idle && !PlantRules.Powered(sim) ? s.Get("plant.workersIdle", "posts", ctx.Fmt.Integer(posts)) : BusinessWords.Crew(ctx, b)) : s.Get("mill.workersNone"), Why, id + Crew)
                { Icon = "population", Note = crew || building ? null : s.Get("mill.workersUnpaid"), NoteTone = crew || building ? Tone.Plain : Tone.Warn });
            PlantDay d = p.Last;
            bool any = d.OwnTotal + d.BoughtTotal > 0;
            vm.Lines.Add(LineVm.Header(s.Get(any ? "plant.yesterday" : ctx.Now - b.ReadyAt > 2 * 86_400 ? "mill.idleDay" : "plant.noDay")));
            if (any)
            {
                long used = d.OwnTotal + d.BoughtTotal;
                vm.Lines.Add(new LineVm(s.Get("plant.used", "cap", ctx.Fmt.Kg(CrewRules.SizeOf(sim, b).Capacity)), ctx.Fmt.Kg(used), Why, id + Used) { Icon = "sack", Note = s.Get("plant.usedValue", "own", ctx.Fmt.Kg(d.OwnTotal), "bought", ctx.Fmt.Kg(d.BoughtTotal)) });
                var made = new List<string>();
                for (int i = 0; i < m.Lines.Count; i++) if (d.Made[i] > 0) made.Add(sim.Config.Game.Market.Goods[m.Lines[i].Output].Id == "packed_milk" ? ctx.Fmt.Litres(d.Made[i]) + " " + s.Get(sim.Config.Game.Market.Goods[m.Lines[i].Output].NameKey).ToLowerInvariant() : ctx.Fmt.Kg(d.Made[i]) + " " + s.Get(sim.Config.Game.Market.Goods[m.Lines[i].Output].NameKey).ToLowerInvariant());
                vm.Lines.Add(new LineVm(s.Get("plant.made"), string.Join(" · ", made), Why, id + Made) { Icon = sim.Config.Game.Market.Goods[m.Lines[0].Output].Id });
                vm.Lines.Add(new LineVm(s.Get("mill.sold"), s.Get("mill.coins", "amount", ctx.Fmt.Coins(d.Sales)), Why, id + Sold) { Icon = "coin" });
                long left = d.Sales - d.Grain - d.Power;
                vm.Lines.Add(new LineVm(s.Get("mill.margin"), s.Get(left >= 0 ? "mill.plus" : "mill.minus", "amount", ctx.Fmt.Coins(System.Math.Abs(left))), Why, id + Margin) { Icon = "coin", NoteTone = left >= 0 ? Tone.Good : Tone.Warn });
                var kept = new List<string>();
                for (int i = 0; i < m.Lines.Count; i++) if (b.Stock[m.Lines[i].Output] > 0) kept.Add(Amount(ctx, m.Lines[i], b.Stock[m.Lines[i].Output]) + " " + s.Get(sim.Config.Game.Market.Goods[m.Lines[i].Output].NameKey).ToLowerInvariant());
                if (kept.Count > 0) vm.Lines.Add(new LineVm(s.Get("plant.kept"), null, Why, id + Kept) { Icon = sim.Config.Game.Market.Goods[m.Lines[1].Output].Id, Note = string.Join(" · ", kept) });
            }
            vm.Lines.Add(LineVm.Header(s.Get("plant.lines")));
            for (int i = 0; i < m.Lines.Count; i++)
            {
                int line = i;
                PlantLine l = m.Lines[i];
                bool on = p.NextOn[i];
                var row = new LineVm(LineName(ctx, l), s.Get(on ? "plant.on" : "plant.off"), Why, (b.Id * 10L + i) * 100 + LineRow) { Icon = sim.Config.Game.Market.Goods[l.Output].Id };
                row.Note = s.Get("plant.lineNote", "own", OwnText(ctx, l, p.NextOwn[i]).ToLowerInvariant(), "valley", Amount(ctx, l, PlantRules.Valley(l, b.Crewed == null ? 0 : b.Crewed.Size)), "margin", MarginText(ctx, t, i, b.Id));
                if (on && p.NextOwn[i] > 0 && PlantRules.BestMargin(sim, t, i, b.Id) < Fixed.Zero) { row.NoteTone = Tone.Warn; row.Note += " " + s.Get("plant.losing"); } // your own crop still goes in as you set it (ADR 0262 §3)
                if (b.Status == BusinessStatus.Open) row.Action = ActionVm.Open("line:" + i, s.Get("plant.set"), new SheetRequest(LineKind, b.Id, i.ToString()));
                vm.Lines.Add(row);
            }
        }

        // ---- a line's own sheet (Preview 37, screen 5) ----

        public static SheetVm Line(ViewContext ctx, long businessId, string arg)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Plant == null || !int.TryParse(arg, out int line)) return new SheetVm { Icon = "business", Title = s.Get("reject.UnknownBusiness") };
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            PlantLine l = t.Plant.Lines[line];
            PlantState p = b.Plant;
            long id = b.Id;
            var vm = new SheetVm { Icon = sim.Config.Game.Market.Goods[l.Output].Id, Title = LineName(ctx, l), Subtitle = BusinessWords.Name(ctx, t) };
            bool on = p.NextOn[line];
            var sw = new LineVm(s.Get("plant.switch"), s.Get(on ? "plant.switchOn" : "plant.switchOff"), Why, (id * 10L + line) * 100 + Switch);
            sw.Action = ActionVm.Checked(ctx, "switch", s.Get(on ? "mill.turnOff" : "mill.turnOn"), null, ActionKind.Secondary, at => new SetPlantLine(at, id, line, !on));
            vm.Lines.Add(sw);
            vm.Lines.Add(LineVm.Header(s.Get("plant.ownHeader", "input", InputsName(ctx, l))));
            foreach (long step in OwnSteps)
            {
                long grams = step;
                bool chosen = p.NextOwn[line] == step;
                var row = new LineVm(OwnText(ctx, l, step), chosen ? s.Get("plant.chosen") : null, Why, (id * 10L + line) * 100 + Own);
                if (!chosen) row.Action = ActionVm.Checked(ctx, "own:" + step, s.Get("plant.choose"), null, ActionKind.Secondary, at => new SetPlantOwn(at, id, line, grams));
                vm.Lines.Add(row);
            }
            vm.Lines.Add(LineVm.Header(s.Get("plant.boughtHeader")));
            vm.Lines.Add(new LineVm(s.Get("plant.valleyToday", "input", InputsName(ctx, l)), s.Get("plant.valleyValue", "limit", Amount(ctx, l, PlantRules.Valley(l, b.Crewed == null ? 0 : b.Crewed.Size))), Why, (id * 10L + line) * 100 + ValleyLine));
            foreach (int g in PlantRules.Order(sim, t, line))
            {
                if (l.Neighbours && g != BusinessRules.NeighbourMilkGood(sim)) continue;
                if (!PlantRules.InSeason(sim, g))
                {
                    vm.Lines.Add(new LineVm(s.Get("plant.outOfSeason", "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey).ToLowerInvariant()), s.Get("plant.outOfSeasonValue"),
                        Why, (id * 10L + line) * 100 + Loss) { Icon = sim.Config.Game.Market.Goods[g].Id, Dim = true });
                    continue;
                }
                Fixed margin = PlantRules.MarginPerKg(sim, b, line, g);
                if (margin > Fixed.Zero) continue;
                vm.Lines.Add(new LineVm(s.Get("mill.losing", "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey).ToLowerInvariant()), s.Get("mill.losingValue", "loss", ctx.Fmt.Decimal1(Fixed.Zero - margin)),
                    Why, (id * 10L + line) * 100 + Loss) { Icon = sim.Config.Game.Market.Goods[g].Id, Note = s.Get("plant.losingNote"), NoteTone = Tone.Warn, Banner = true });
            }
            if (p.On[line] != p.NextOn[line] || p.Own[line] != p.NextOwn[line]) vm.Lines.Add(new LineVm(s.Get("plant.tomorrow"), null) { Dim = true });
            return vm;
        }

        // ---- settings ----

        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            CrewState c = b.Crewed;
            long id = b.Id;
            var size = new LineVm(s.Get("mill.size"), MillSheets.SizeText(ctx, t, c.Size), Why, b.Id * 100 + Size);
            if (c.NextSize >= 0) size.Note = s.Get("mill.building", "size", MillSheets.SizeName(ctx, c.NextSize).ToLowerInvariant());
            if (c.Size + 1 < t.Crew.Sizes.Count)
            {
                int next = c.Size + 1;
                size.Action = ActionVm.Checked(ctx, "enlarge", s.Get("mill.makeLarger"), null, ActionKind.Primary, at => new EnlargeBusiness(at, id, next));
            }
            vm.Lines.Add(size);
        }

        /// <summary>The bell: a plant idle for want of the grid, once for each (spec 042 §3.2).</summary>
        internal static void Alerts(ViewContext ctx, List<AlertVm> list)
        {
            Simulation sim = ctx.Sim;
            if (sim.State.Businesses == null) return;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Plant != null && b.Status == BusinessStatus.Open && b.Plant.Idle && !PlantRules.Powered(sim))
                    list.Add(new AlertVm { Level = AlertLevel.Urgent, Text = ctx.Strings.Get("plant.alert"), Action = ActionVm.Open("plant:" + b.Id, ctx.Strings.Get("action.open"), new SheetRequest("Business", b.Id)) });
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            long param = id / 100;
            int line = -1;
            Business b = null;
            BusinessTypeDef t = null;
            if (row >= 20) // the plan sheet's rows: the type (and a line or size in the tens)
            {
                int type = row == MarginsType || row == SizeRow ? (int)(param / 10) : (int)param;
                if (row == MarginsType) line = (int)(param % 10);
                t = row == Plot || row == Grid || row == ValleyType ? System.Linq.Enumerable.First(BusinessRules.Defs(sim).Types, x => x.IsPlant) : BusinessRules.Defs(sim).Types[type];
            }
            else
            {
                long owner = param;
                if (row == LineRow || row == Switch || row == Own || row == Loss || row == ValleyLine || row == MarginLine) { line = (int)(param % 10); owner = param / 10; }
                b = sim.State.Businesses?.Find(owner);
                t = b != null ? BusinessRules.TypeOf(sim, b) : System.Linq.Enumerable.First(BusinessRules.Defs(sim).Types, x => x.IsPlant);
            }
            PlantDef m = t.Plant;
            PlantDay d = b?.Plant?.Last;
            WhyVm vm;
            switch (row)
            {
                case Crew:
                    vm = New(ctx, "why.plant.crew.title", b == null ? "" : ctx.Fmt.Integer(CrewRules.Posts(sim, b)));
                    Text(vm, ctx, "why.plant.crew.text", "wage", ctx.Fmt.Coins(CrewRules.PostWage(sim, t)));
                    return vm;
                case Used:
                    vm = New(ctx, "why.plant.used.title", d == null ? "" : ctx.Fmt.Kg(d.OwnTotal + d.BoughtTotal));
                    Text(vm, ctx, "why.plant.used.text", "commission", ctx.Fmt.Percent(m.Commission));
                    return vm;
                case Made:
                    vm = New(ctx, "why.plant.made.title", "");
                    for (int i = 0; i < m.Lines.Count; i++)
                        Row(vm, ctx, "why.plant.made.row", d == null ? "" : ctx.Fmt.Quantity(sim.Config.Game.Market.Goods[m.Lines[i].Output], d.Made[i]), "line", LineName(ctx, m.Lines[i]), "yield", ctx.Fmt.Decimal1(m.Lines[i].Yield * Fixed.FromInt(100)));
                    Text(vm, ctx, "why.plant.made.text");
                    return vm;
                case Sold:
                    vm = New(ctx, "why.plant.sold.title", d == null ? "" : ctx.Fmt.Coins(d.Sales));
                    Text(vm, ctx, "why.plant.sold.text", "share", ctx.Fmt.Percent(m.WholesaleShare));
                    return vm;
                case Margin:
                    vm = New(ctx, "why.plant.margin.title", d == null ? "" : ctx.Fmt.Coins(d.Sales - d.Grain - d.Power));
                    if (d != null)
                    {
                        Row(vm, ctx, "why.plant.margin.sold", ctx.Fmt.Coins(d.Sales));
                        Row(vm, ctx, "why.plant.margin.input", "−" + ctx.Fmt.Coins(d.Grain));
                        Row(vm, ctx, "why.plant.margin.power", "−" + ctx.Fmt.Coins(d.Power));
                    }
                    Text(vm, ctx, "why.plant.margin.text");
                    return vm;
                case Kept:
                    vm = New(ctx, "why.plant.kept.title", "");
                    Text(vm, ctx, "why.plant.kept.text");
                    return vm;
                case Idle:
                    vm = New(ctx, "why.plant.idle.title", "");
                    Text(vm, ctx, "why.plant.idle.text");
                    return vm;
                case Size:
                    vm = New(ctx, "why.plant.size.title", b == null ? "" : MillSheets.SizeName(ctx, b.Crewed.Size));
                    Text(vm, ctx, "why.plant.size.text");
                    return vm;
                case Plot:
                    vm = New(ctx, "why.plant.plot.title", "");
                    Text(vm, ctx, "why.plant.plot.text");
                    return vm;
                case Grid:
                    vm = New(ctx, "why.plant.grid.title", s.Get(PlantRules.Powered(sim) ? "plant.gridBuilt" : "plant.gridMissing"));
                    Text(vm, ctx, "why.plant.grid.text", "cost", ctx.Fmt.Coins(UtilityRules.Cost(sim, UtilityDef.Grid)));
                    return vm;
                case ValleyType:
                case ValleyLine:
                    vm = New(ctx, "why.plant.valley.title", "");
                    Text(vm, ctx, "why.plant.valley.text", "potato", Amount(ctx, m.Lines[0], m.Lines[0].ValleyGrams), "maize", Amount(ctx, m.Lines[1], m.Lines[1].ValleyGrams), "fruit", Amount(ctx, m.Lines[2], m.Lines[2].ValleyGrams), "milk", Amount(ctx, m.Lines[3], m.Lines[3].ValleyGrams));
                    if (line >= 0) Row(vm, ctx, "why.plant.valley.limit", Amount(ctx, m.Lines[line], PlantRules.Valley(m.Lines[line], b?.Crewed == null ? 0 : b.Crewed.Size)));
                    return vm;
                case LineRow:
                    vm = New(ctx, "why.plant.line.title", b?.Plant == null ? "" : s.Get(b.Plant.NextOn[line] ? "plant.on" : "plant.off"));
                    Text(vm, ctx, "why.plant.line.text");
                    return vm;
                case Switch:
                    vm = New(ctx, "why.plant.switch.title", "");
                    Text(vm, ctx, "why.plant.switch.text");
                    return vm;
                case Own:
                    vm = New(ctx, "why.plant.own.title", "");
                    Text(vm, ctx, "why.plant.own.text");
                    return vm;
                case Loss:
                    vm = New(ctx, "why.plant.loss.title", "");
                    Text(vm, ctx, "why.plant.loss.text");
                    return vm;
                default: // SizeRow: the size is in the id's tens
                {
                    int size = (int)(param % 10);
                    CrewSize z = t.Crew.Sizes[size];
                    vm = New(ctx, "why.plant.sizeRow.title", MillSheets.SizeName(ctx, size), "size", MillSheets.SizeName(ctx, size));
                    Text(vm, ctx, "why.plant.sizeRow.text", "posts", ctx.Fmt.Integer(z.Posts), "tonnes", ctx.Fmt.Integer(z.Capacity / 1_000_000), "wage", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, size)));
                    return vm;
                }
                case MarginsType:
                {
                    PlantLine l = m.Lines[line];
                    vm = New(ctx, "why.plant.leaves.title", MarginText(ctx, t, line, b?.Id ?? 0), "line", LineName(ctx, l));
                    Fixed index = sim.State.Market.PriceIndex;
                    Row(vm, ctx, "why.plant.leaves.sold", PerKg(ctx, l.Yield * MarketRules.RegionalPrice(sim, l.Output) * m.WholesaleShare));
                    foreach (int g in l.Inputs)
                    {
                        if (l.Neighbours && g != BusinessRules.NeighbourMilkGood(sim)) continue;
                        Row(vm, ctx, "why.plant.leaves.bought", "−" + PerKg(ctx, PlantRules.BuyPrice(sim, t, line, g, b?.Id ?? 0)), "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey).ToLowerInvariant());
                    }
                    Row(vm, ctx, "why.plant.leaves.power", "−" + PerKg(ctx, l.PowerPerKg * index * SolarRules.Rate(sim)));
                    Text(vm, ctx, "why.plant.leaves.text", "share", ctx.Fmt.Percent(m.WholesaleShare), "commission", ctx.Fmt.Percent(m.Commission));
                    return vm;
                }
            }
        }

        private static string PerKg(ViewContext ctx, Fixed v) { return ctx.Fmt.Decimal1(v) + " " + ctx.Strings.Get("mill.coinsAKg"); }

        private static WhyVm New(ViewContext ctx, string titleKey, string value, params string[] args) { return new WhyVm { Title = ctx.Strings.Get(titleKey, args), Value = value }; }

        private static void Row(WhyVm vm, ViewContext ctx, string key, string value, params string[] args) { vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key, args), value)); }

        private static void Text(WhyVm vm, ViewContext ctx, string key, params string[] args) { vm.Rows.Add(new WhyRowVm(ctx.Strings.Get(key, args), null)); }
    }
}
