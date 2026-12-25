using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Livestock;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Time;

namespace Sim.View.Views
{
    /// <summary>
    /// The dairy farm's screens (spec 043 §3.5, Preview 47, US-320, ADR 0280): research with a row for each herd, the plan's season lines, the farm's day,
    /// the shed to add and its cards. A row's <em>Why?</em> is the <see cref="Why"/> source: its id is the business (or type) × 100 plus the row.
    /// </summary>
    public static class DairyFarmSheets
    {
        public const string Why = "dairyFarm", AddKind = "AddShed";

        public const int Needs = 1, Milk = 2, Dung = 3, Herd = 4, Shed = 5, Add = 6, Went = 7, MilkSold = 8, DungSold = 9, Feed = 10, Workers = 11, Nobody = 12, Option = 13, Cash = 14, Size = 20;

        private static string Animal(ViewContext ctx, int kind) { return ctx.Strings.Get(ctx.Sim.Config.Game.Livestock.Animals[kind].NameKey).ToLowerInvariant(); }

        /// <summary>"8 cows", "16 buffaloes".</summary>
        public static string Count(ViewContext ctx, long n, int kind) { return ctx.Strings.Plural("dairyFarm." + ctx.Sim.Config.Game.Livestock.Animals[kind].Id, n); }

        private static string Icon(ViewContext ctx, int kind) { return "animal_" + ctx.Sim.Config.Game.Livestock.Animals[kind].Id; }

        // ---- before you spend ----

        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = type * 100L;
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.needs"), s.Get("dairyFarm.needsValue"), Why, id + Needs) { Icon = "field" });
            var prices = new System.Collections.Generic.List<string>();
            for (int k = 0; k < sim.Config.Game.Livestock.Animals.Count; k++)
                if (DairyFarmRules.MilkAnimal(sim, k)) prices.Add(s.Get("dairyFarm.price", "kind", Animal(ctx, k), "price", ctx.Fmt.PricePerLitre(LivestockRules.MilkPrice(sim, k))));
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.milk"), string.Join(" · ", prices), Why, id + Milk) { Icon = "milk", Note = s.Get("dairyFarm.milkNote") });
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.dung"), ctx.Fmt.PricePerKg(MarketRules.RegionalPrice(sim, sim.Config.Game.Livestock.Compost)), Why, id + Dung) { Icon = "compost", Note = s.Get("dairyFarm.dungNote") });
            vm.Lines.Add(new LineVm(s.Get("research.wage", "role", s.Get("business.role." + t.Worker)), s.Get("research.wageValue", "wage", ctx.Fmt.Coins(BusinessRules.Wage(sim, t))), "businessWage", type)
                { Icon = "person_hand_m", Note = s.Get("dairyFarm.crewNote", "min", ctx.Fmt.Integer(CrewRules.Drivers(t, 0)), "max", ctx.Fmt.Integer(CrewRules.Drivers(t, t.Crew.Sizes.Count - 1)), "wage", ctx.Fmt.Coins(CrewRules.PostWage(sim, t))) });
            for (int k = 0; k < sim.Config.Game.Livestock.Animals.Count; k++)
            {
                if (!DairyFarmRules.MilkAnimal(sim, k)) continue;
                vm.Lines.Add(LineVm.Header(s.Get("dairyFarm.header." + sim.Config.Game.Livestock.Animals[k].Id, "n", ctx.Fmt.Integer(t.DairyFarm.AnimalsPerShed))));
                for (int z = 0; z < t.Crew.Sizes.Count; z++)
                {
                    BusinessRules.Projection p = DairyFarmRules.Projected(sim, t, false, 0, z, k);
                    long sheds = t.Crew.Sizes[z].Capacity;
                    var row = new LineVm(s.Plural("dairyFarm.size", sheds, "animals", Count(ctx, sheds * t.DairyFarm.AnimalsPerShed, k)),
                        s.Get("dairyFarm.sizeValue", "cost", ctx.Fmt.Coins(p.Cost), "profit", ctx.Fmt.Coins(p.Profit)), Why, (type * 100L + k * 10 + z) * 100 + Size) { Icon = Icon(ctx, k) };
                    row.Action = ActionVm.Open("plan:" + k + ":" + z, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(false, false, z, k)));
                    vm.Lines.Add(row);
                }
            }
            return vm;
        }

        /// <summary>The plan's milk, dung, feed and vet lines.</summary>
        internal static void AddPlanLines(ViewContext ctx, SheetVm vm, BusinessRules.Projection p, long id)
        {
            var s = ctx.Strings;
            vm.Lines.Add(new LineVm(s.Get("plan.sales.dairy_farm"), ctx.Fmt.Coins(p.Sales), "planSales", id));
            vm.Lines.Add(new LineVm(s.Get("plan.dung"), ctx.Fmt.Coins(p.Dung), "planDung", id));
            vm.Lines.Add(new LineVm(s.Get("plan.wheat.dairy_farm"), "−" + ctx.Fmt.Coins(p.Wheat), "planWheat", id));
            vm.Lines.Add(new LineVm(s.Get("plan.vet"), "−" + ctx.Fmt.Coins(p.Vet), "planVet", id));
        }

        // ---- the day ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            DairyFarmState f = b.Dairy;
            long id = b.Id * 100;
            bool building = b.Status == BusinessStatus.Building, paid = CrewRules.Paid(sim, b);
            bool staffed = BusinessRules.Staffed(sim, b);
            if (b.Status == BusinessStatus.Open && !staffed) // amber: a warn banner carries no note
                vm.Lines.Add(new LineVm(s.Get("dairyFarm.nobody"), null, Why, id + Nobody) { Banner = true, NoteTone = Tone.Warn,
                    Action = ActionVm.Open("hireHead", s.Get("business.workerHire"), new SheetRequest("Word", b.Id)) });
            int posts = CrewRules.Posts(sim, b);
            vm.Lines.Add(new LineVm(s.Get("mill.workers"), building ? s.Get("mill.workersOpens") : paid && staffed ? s.Get("mill.workersValue", "posts", ctx.Fmt.Integer(posts), "town", ctx.Fmt.Integer(b.Crewed.Members.Count)) : s.Get("mill.workersNone"), Why, id + Workers)
                { Icon = "population", Note = paid || building ? null : s.Get("mill.workersUnpaid"), NoteTone = paid || building ? Tone.Plain : Tone.Warn });
            vm.Lines.Add(LineVm.Header(s.Get("dairyFarm.herd")));
            Season season = Calendar.SeasonAt(ctx.Now, sim.Clock);
            for (int i = 0; i < f.Sheds.Count; i++)
            {
                int kind = f.Sheds[i];
                vm.Lines.Add(new LineVm(s.Get("dairyFarm.shed", "n", ctx.Fmt.Integer(i + 1)), s.Get("dairyFarm.shedValue", "animals", Count(ctx, t.DairyFarm.AnimalsPerShed, kind),
                    "milk", ctx.Fmt.Litres(t.DairyFarm.AnimalsPerShed * DairyFarmRules.MilkPerAnimal(sim, kind, season))), Why, id + Shed) { Icon = Icon(ctx, kind) });
            }
            if (b.Status == BusinessStatus.Open && b.Crewed.NextSize < 0 && b.Crewed.Size + 1 < t.Crew.Sizes.Count)
            {
                var add = new LineVm(s.Get("dairyFarm.addShed"), null, Why, id + Add) { Icon = "business", Note = s.Get("dairyFarm.addNote", "n", ctx.Fmt.Integer(t.DairyFarm.AnimalsPerShed)) };
                add.Action = ActionVm.Open("addShed", s.Get("dairyFarm.add"), new SheetRequest(AddKind, b.Id));
                vm.Lines.Add(add);
            }
            if (building) return;
            vm.Lines.Add(LineVm.Header(s.Get("dairyFarm.morning")));
            if (f.MilkMl <= 0)
            {
                vm.Lines.Add(new LineVm(s.Get("dairyFarm.noMorning"), null));
                return;
            }
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.milk"), ctx.Fmt.Litres(f.MilkMl), Why, id + Milk) { Icon = "milk" });
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.went"), s.Get("dairyFarm.wentValue", "yours", ctx.Fmt.Litres(f.YoursMl), "coop", ctx.Fmt.Litres(f.MilkMl - f.YoursMl)), Why, id + Went) { Icon = "milk" });
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.milkSold"), s.Get("mill.coins", "amount", ctx.Fmt.Coins(f.MilkAmount)), Why, id + MilkSold) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.dungSold"), s.Get("dairyFarm.dungValue", "kg", ctx.Fmt.Kg(f.DungGrams), "amount", ctx.Fmt.Coins(f.DungAmount)), Why, id + DungSold) { Icon = "compost" });
            var feed = new LineVm(s.Get("dairyFarm.feed"), s.Get("mill.coins", "amount", ctx.Fmt.Coins(f.FeedAmount)), Why, id + Feed) { Icon = "cattle_feed" };
            bool full = f.Fed >= Fixed.One;
            feed.Note = s.Get(full ? "dairyFarm.fedFull" : "dairyFarm.fedShort");
            feed.NoteTone = full ? Tone.Plain : Tone.Warn;
            vm.Lines.Add(feed);
        }

        // ---- a shed to add ----

        public static SheetVm AddShed(ViewContext ctx, long businessId)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(businessId);
            if (b?.Dairy == null) return new SheetVm { Icon = "business", Title = s.Get("reject.UnknownBusiness") };
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("dairyFarm.addShed"), Subtitle = s.Get("dairyFarm.addSubtitle", "n", ctx.Fmt.Integer(t.DairyFarm.AnimalsPerShed)) };
            int next = b.Crewed.Size + 1;
            if (b.Status != BusinessStatus.Open || b.Crewed.NextSize >= 0 || next >= t.Crew.Sizes.Count) return vm;
            long id = b.Id;
            Season season = Calendar.SeasonAt(ctx.Now, sim.Clock);
            for (int k = 0; k < sim.Config.Game.Livestock.Animals.Count; k++)
            {
                if (!DairyFarmRules.MilkAnimal(sim, k)) continue;
                int kind = k;
                CrewSize from = t.Crew.Sizes[b.Crewed.Size], to = t.Crew.Sizes[next];
                long cost = MarketRules.Indexed(sim, to.BuildingValue - from.BuildingValue) + MarketRules.Indexed(sim, to.EquipmentValue - from.EquipmentValue)
                    + (to.Capacity - from.Capacity) * DairyFarmRules.ShedAnimalsCost(sim, t, k);
                var row = new LineVm(Count(ctx, t.DairyFarm.AnimalsPerShed, k), s.Get("mill.coins", "amount", ctx.Fmt.Coins(cost)), Why, (id * 10 + k) * 100 + Option) { Icon = Icon(ctx, k) };
                row.Note = s.Get("dairyFarm.optionNote", "milk", ctx.Fmt.Litres(t.DairyFarm.AnimalsPerShed * DairyFarmRules.MilkPerAnimal(sim, k, season)), "wage", ctx.Fmt.Coins(CrewRules.PostWage(sim, t)));
                row.Action = ActionVm.Checked(ctx, "addShed:" + kind, s.Get("dairyFarm.add"), null, ActionKind.Primary, at => new EnlargeBusiness(at, id, next, kind));
                vm.Lines.Add(row);
            }
            vm.Lines.Add(new LineVm(s.Get("dairyFarm.cash"), ctx.Fmt.Coins(sim.State.Ledger.Cash), Why, id * 100 + Cash) { Icon = "coin" });
            return vm;
        }

        // ---- the cards ----

        /// <summary>Founding's card: the sheds, the animals, the working money and your cash after.</summary>
        internal static void FoundCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, FoundBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long sheds = t.Crew.Sizes[c.Size].Capacity, animals = sheds * DairyFarmRules.ShedAnimalsCost(sim, t, c.Animal), building = BusinessRules.Cost(sim, t, -1, c.Size);
            vm.Rows.Add(new ConfirmRowVm(s.Plural("dairyFarm.sheds", sheds), ctx.Fmt.Coins(building)));
            vm.Rows.Add(new ConfirmRowVm(Count(ctx, sheds * t.DairyFarm.AnimalsPerShed, c.Animal), ctx.Fmt.Coins(animals)));
            if (c.Capital - building - animals > 0) vm.Rows.Add(new ConfirmRowVm(s.Get("dairyFarm.working"), ctx.Fmt.Coins(c.Capital - building - animals)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
        }

        /// <summary>Adding a shed's card: what it costs, your cash after and the crew's wage.</summary>
        internal static void EnlargeCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, EnlargeBusiness c, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Title = s.Get("dairyFarm.addTitle");
            vm.Subtitle = BusinessWords.Name(ctx, t);
            vm.Rows.Add(new ConfirmRowVm(s.Get("dairyFarm.addRow", "animals", Count(ctx, t.DairyFarm.AnimalsPerShed, c.Animal)), ctx.Fmt.Coins(sim.State.Ledger.Cash - after.State.Ledger.Cash)));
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
            int kind = -1;
            Business b = null;
            BusinessTypeDef t;
            int size = 0;
            if (row == Size) { kind = (int)(param % 100 / 10); size = (int)(param % 10); t = BusinessRules.Defs(sim).Types[(int)(param / 100)]; }
            else if (row == Option) { kind = (int)(param % 10); b = sim.State.Businesses.Find(param / 10); t = BusinessRules.TypeOf(sim, b); }
            else
            {
                // Research rows carry the type, the farm's rows the business: the research rows show only before a farm is open.
                b = sim.State.Businesses?.Find(param);
                if (b?.Dairy == null) b = null;
                t = b != null ? BusinessRules.TypeOf(sim, b) : BusinessRules.Defs(sim).Types[(int)param];
            }
            var cow = 0;
            while (!DairyFarmRules.MilkAnimal(sim, cow)) cow++;
            int shown = kind >= 0 ? kind : b != null ? b.Dairy.Sheds[0] : cow;
            var feed = DairyFarmRules.FeedPerAnimal(sim, shown);
            Season season = Calendar.SeasonAt(ctx.Now, sim.Clock);
            string value;
            switch (row)
            {
                case Needs: value = s.Get("dairyFarm.needsValue"); break;
                case Milk: value = b != null ? ctx.Fmt.Litres(b.Dairy.MilkMl) : ctx.Fmt.PricePerLitre(LivestockRules.MilkPrice(sim, shown)); break;
                case Dung: value = ctx.Fmt.PricePerKg(MarketRules.RegionalPrice(sim, sim.Config.Game.Livestock.Compost)); break;
                case Shed: value = ctx.Fmt.Litres(t.DairyFarm.AnimalsPerShed * DairyFarmRules.MilkPerAnimal(sim, shown, season)); break;
                case Add: value = Count(ctx, t.DairyFarm.AnimalsPerShed, shown); break;
                case Went: value = ctx.Fmt.Litres(b.Dairy.YoursMl); break;
                case MilkSold: value = ctx.Fmt.Coins(b.Dairy.MilkAmount); break;
                case DungSold: value = ctx.Fmt.Coins(b.Dairy.DungAmount); break;
                case Feed: value = ctx.Fmt.Coins(b.Dairy.FeedAmount); break;
                case Workers: value = ctx.Fmt.Integer(CrewRules.Posts(sim, b)); break;
                case Nobody: value = s.Get("dairyFarm.nobody"); break;
                case Cash: value = ctx.Fmt.Coins(sim.State.Ledger.Cash); break;
                case Size: value = ctx.Fmt.Coins(DairyFarmRules.Projected(sim, t, false, 0, size, kind).Profit); break;
                default: value = Count(ctx, t.DairyFarm.AnimalsPerShed, shown); break;
            }
            long year = DairyFarmRules.YearMilkPerAnimal(sim, shown), hot = DairyFarmRules.MilkPerAnimal(sim, shown, Season.Summer), cool = DairyFarmRules.MilkPerAnimal(sim, shown, Season.Spring);
            WhyVm vm = WhyView.Words(ctx, "why.dairyFarm.title." + row, value, "why.dairyFarm." + row + (row == Size && hot < cool ? ".heat" : ""), "year", ctx.Fmt.Litres(year), "heat", ctx.Fmt.Percent(Fixed.One - Fixed.FromRatio(hot, cool)),
                "kind", Animal(ctx, shown), "litres", ctx.Fmt.Litres((sim.Config.Game.Livestock.Animals[shown].MilkPerDay * Fixed.FromInt(1000)).RoundToLong()),
                "each", ctx.Fmt.Litres(DairyFarmRules.MilkPerAnimal(sim, shown, season)), "dry", ctx.Fmt.Integer(sim.Config.Game.Livestock.Animals[shown].DryDays),
                "span", ctx.Fmt.Integer(sim.Config.Game.Livestock.Livestock.RealDaysPerGameDay.RoundToLong()),
                "cycle", ctx.Fmt.Integer(sim.Config.Game.Livestock.Animals[shown].MilkDays + sim.Config.Game.Livestock.Animals[shown].DryDays),
                "green", ctx.Fmt.Kg(feed.Green), "straw", ctx.Fmt.Kg(feed.Straw), "feed", ctx.Fmt.Kg(feed.Feed), "vet", ctx.Fmt.Coins(DairyFarmRules.VetPerAnimal(sim)));
            return vm;
        }
    }

    public static partial class WhyView
    {
        /// <summary>A titled value with one line of words: the newer businesses' <em>Why?</em>.</summary>
        internal static WhyVm Words(ViewContext ctx, string title, string value, string text, params string[] args)
        {
            WhyVm vm = New(ctx, title, value);
            Text(vm, ctx, text, args);
            return vm;
        }
    }
}
