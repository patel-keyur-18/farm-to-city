using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;

namespace Sim.View.Views
{
    /// <summary>Words for businesses (spec 016 §7): a type's name, its worker, its hours.</summary>
    public static class BusinessWords
    {
        public static string Name(ViewContext ctx, BusinessTypeDef t) { return ctx.Strings.Get(t.NameKey); }

        /// <summary>The name inside a sentence: "Start a flour mill".</summary>
        public static string InSentence(ViewContext ctx, BusinessTypeDef t)
        {
            string name = Name(ctx, t);
            return name.Length > 1 && char.IsUpper(name[1]) ? name : name.ToLowerInvariant(); // "IT firm" keeps its capitals
        }

        public static string Hours(ViewContext ctx, int open, int close) { return ctx.Strings.Get("business.hoursValue", "open", open + ":00", "close", close + ":00"); }

        /// <summary>"Manoj (miller)", "You", "Nobody yet".</summary>
        public static string Worker(ViewContext ctx, Business b)
        {
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            if (b.Worker == WorkerKind.Founder) return s.Get("business.workerYou");
            Worker w = ctx.Sim.State.People?.StaffAt(b.Id);
            if (w != null && w.IsManager) return s.Get("business.workerManager", "name", TownWords.Name(ctx, w.CitizenId, w.Name));
            if (w != null) return s.Get("business.workerCitizen", "name", TownWords.Name(ctx, w.CitizenId, w.Name), "role", s.Get("business.role." + t.Worker));
            return s.Get(t.IsMall ? "mall.runsItself" : t.Headless ? "truck.onDrivers" : "business.workerNone");
        }

        /// <summary>A type's own wording where it has one ("business.cash.bakery"), else the shops' ("….shop", spec 017), else the shared one.</summary>
        public static string Key(ViewContext ctx, string key, BusinessTypeDef t)
        {
            string own = key + "." + t.Id;
            if (ctx.Strings.Has(own)) return own;
            return t.IsShop && ctx.Strings.Has(key + ".shop") ? key + ".shop" : key;
        }

        /// <summary>A crew that is paid: working, or with no head hired only waiting for one (Sprint 51, D4).</summary>
        public static string Crew(ViewContext ctx, Business b)
        {
            string posts = ctx.Fmt.Integer(CrewRules.Posts(ctx.Sim, b));
            return b.Worker == WorkerKind.None ? ctx.Strings.Get("mill.workersWaiting", "posts", posts, "role", ctx.Strings.Get("business.role." + BusinessRules.TypeOf(ctx.Sim, b).Worker))
                : ctx.Strings.Get("mill.workersValue", "posts", posts, "town", ctx.Fmt.Integer(b.Crewed.Members.Count));
        }

        /// <summary>Nobody runs it: hire someone (or, when you <paramref name="could"/>, run it yourself). One with a crew has people at work, but no head.</summary>
        public static string Needs(ViewContext ctx, Business b, bool could)
        {
            BusinessTypeDef t = BusinessRules.TypeOf(ctx.Sim, b);
            string key = (t.Crew == null ? "business.needsWorker" : "business.needsHead") + (could ? "" : "Hire");
            return ctx.Strings.Get(key, "role", ctx.Strings.Get("business.role." + t.Worker));
        }

        /// <summary>The good's name in a sentence: "atta".</summary>
        public static string Good(ViewContext ctx, int good) { return ctx.Strings.Get(ctx.Sim.Config.Game.Market.Goods[good].NameKey).ToLowerInvariant(); }

        /// <summary>A recipe line's *Why?* id: the business or type, and the good.</summary>
        public static long GoodId(long owner, int good) { return owner * 1000 + good; }

        /// <summary>The plan's id for a *Why?*: the type, whether you run it, whether it borrows.</summary>
        public static long PlanId(int type, bool self, bool loan = false, int size = 0, int animal = -1, long house = 0) { return ((house * 10 + animal + 1) * 1_000_000L + size * 1000L + type) * 4 + (self ? 1 : 0) + (loan ? 2 : 0); }

        /// <summary>A plan's sheet argument: "hire" or "self", then ":s1" for a crewed business's size, then ":loan" when it takes a business loan.</summary>
        public static string PlanArg(bool self, bool loan, int size = 0, int animal = -1, long house = 0) { return (self ? "self" : "hire") + (size > 0 ? ":s" + size : "") + (animal >= 0 ? ":a" + animal : "") + (house > 0 ? ":h" + house.ToString(System.Globalization.CultureInfo.InvariantCulture) : "") + (loan ? ":loan" : ""); }

        /// <summary>A plan for a chosen acre of yours rather than a shop-house (ADR 0387): this much and the acre's tile, where a shop-house has its building's id.</summary>
        public const long AcreSite = 5_000_000;

        /// <summary>The tile a plan's place stands on, or −1; and the pitch its building is priced as.</summary>
        internal static int SiteTile(Simulation sim, long house, out int pitch)
        {
            pitch = house > 0 && house < AcreSite ? ShopRules.ShopHousePitch : -1;
            return house >= AcreSite ? (int)(house - AcreSite) : house > 0 ? sim.State.Land.FindBuilding(house)?.TileId ?? -1 : -1;
        }

        /// <summary>"move:12" on the map's placing: the shop that moves (ADR 0387), or null.</summary>
        public static string MoveArg(Business b) { return "move:" + b.Id.ToString(System.Globalization.CultureInfo.InvariantCulture); }
        public static Business Moving(Simulation sim, string arg)
        {
            return arg != null && arg.StartsWith("move:", System.StringComparison.Ordinal) ? sim.State.Businesses.Find(long.Parse(arg.Substring(5), System.Globalization.CultureInfo.InvariantCulture)) : null;
        }

        /// <summary>The shop-house a plan's argument names (spec 037 §3.5), or 0.</summary>
        public static long House(string arg)
        {
            int at = arg == null ? -1 : arg.IndexOf(":h", System.StringComparison.Ordinal);
            if (at < 0 || arg.IndexOf(":hire", System.StringComparison.Ordinal) == at) return 0;
            int end = at + 2;
            while (end < arg.Length && char.IsDigit(arg[end])) end++;
            return end == at + 2 ? 0 : long.Parse(arg.Substring(at + 2, end - at - 2), System.Globalization.CultureInfo.InvariantCulture);
        }

        /// <summary>The dairy farm's animal a plan's argument names, or −1.</summary>
        public static int Animal(string arg)
        {
            int at = arg == null ? -1 : arg.IndexOf(":a", System.StringComparison.Ordinal);
            return at >= 0 && at + 2 < arg.Length && char.IsDigit(arg[at + 2]) ? arg[at + 2] - '0' : -1;
        }

        /// <summary>The size a plan's argument names (0 when none).</summary>
        public static int Size(string arg)
        {
            int at = arg == null ? -1 : arg.IndexOf(":s", System.StringComparison.Ordinal);
            return at >= 0 && at + 2 < arg.Length && char.IsDigit(arg[at + 2]) ? arg[at + 2] - '0' : 0;
        }

        public static bool Self(string arg) { return arg != null && arg.StartsWith("self", System.StringComparison.Ordinal); }

        public static bool Loan(string arg) { return arg != null && arg.EndsWith(":loan", System.StringComparison.Ordinal); }

        /// <summary>The business loan a plan takes: the most it can be (§3.8), or 0.</summary>
        public static long LoanFor(Simulation sim, BusinessTypeDef t, bool loan) { return loan ? BusinessBooks.MaxLoan(sim, t) : 0; }
    }

    /// <summary>Menu → Businesses (spec 016 §7): yours, one row each, and a picture button to start each type the era allows.</summary>
    public static class BusinessesSheet
    {
        public static SheetVm Build(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            var vm = new SheetVm { Icon = "business", Title = s.Get("businesses.title"), Subtitle = s.Get("businesses.subtitle") };
            BusinessDefs d = BusinessRules.Defs(sim);
            if (d == null || sim.State.Businesses == null) return vm;
            BusinessWhere.AddList(ctx, vm);
            vm.Lines.Add(LineVm.Header(s.Get("businesses.yours")));
            int n = 0;
            foreach (Business b in sim.State.Businesses.Businesses)
            {
                if (b.Status == BusinessStatus.Closed) continue;
                n++;
                BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
                var line = new LineVm(BusinessWords.Name(ctx, t), BusinessSheet.StatusText(ctx, b), "businessHours", b.Id) { Icon = t.Id, Note = s.Get("businesses.rowNote", "profit", ctx.Fmt.Coins(BusinessHub.Profit(sim, b)), "cash", ctx.Fmt.Coins(b.Ledger.Cash)) };
                line.Action = ActionVm.Open("business:" + b.Id, s.Get("action.see"), new SheetRequest("Business", b.Id));
                vm.Lines.Add(line);
            }
            if (n == 0) vm.Lines.Add(new LineVm(s.Get(sim.State.Businesses.Businesses.Count > 0 ? "businesses.noneOpen" : "businesses.none"), s.Get("businesses.noneNote")));
            return vm;
        }
    }

    /// <summary>Market research (spec 016 §3.3 step 2): what the area brings, what the next village charges, prices today, a wage; nothing paid.</summary>
    public static class BusinessResearchSheet
    {
        /// <summary>The kind's market page; with a line on top and its plans waiting for a year after you sold one (ADR 0373).</summary>
        public static SheetVm Build(ViewContext ctx, int type)
        {
            BusinessTypeDef t = BusinessRules.Defs(ctx.Sim).Types[type];
            SheetVm vm = Market(ctx, type);
            LineVm where = BusinessWhere.Row(ctx, t, type); // first the land it needs (ADR 0379)
            if (where != null) vm.Lines.Insert(0, where);
            return ExitSheet.Waiting(ctx, vm, t);
        }

        private static SheetVm Market(ViewContext ctx, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("research.title", "name", BusinessWords.InSentence(ctx, t)), Subtitle = s.Get("research.subtitle") };
            if (t.IsMall) return MallSheets.Plan(ctx, type, false); // one page before you build (Preview 86)
            if (t.IsTruck) return TruckSheets.Research(ctx, vm, t, type); // its research and a season ahead in rows (Preview 26)
            if (t.IsBus) return BusSheets.Research(ctx, vm, t, type); // spec 039 §3.6, Preview 27
            if (t.IsFirm) return FirmSheets.Research(ctx, vm, t, type); // the same shape: sizes are rows with their own buttons (Preview 11)
            if (t.IsMillTrade) return MillSheets.Research(ctx, vm, t, type); // its sizes are rows with their own buttons: no bottom button (Preview 9)
            if (t.IsPlant) return PlantSheets.Research(ctx, vm, t, type); // the food plant: the same shape (Preview 37)
            if (t.IsDairyFarm) return DairyFarmSheets.Research(ctx, vm, t, type); // a row for each herd (Preview 47)
            if (t.IsExport) return ExportSheets.Plan(ctx, type, false, false); // one page before you build (Preview 88)
            if (t.IsIt) return ItSheets.Research(ctx, vm, t, type); // your graduates, and a row for each size (Preview 87)
            if (t.IsHotel) return HotelSheets.Research(ctx, vm, t, type); // travellers and a row for each size (Preview 49)
            if (t.IsShop) ShopResearch.Add(ctx, vm, t, type); // spec 017: who buys, the rivals, your share
            else if (t.ByRecipe) AddRecipeResearch(ctx, vm, t, type);
            else if (t.IsKiln) KilnSheet.AddResearch(ctx, vm, t, type);
            else if (t.IsHardware) HardwareSheet.AddResearch(ctx, vm, t, type);
            else if (t.IsClinic) PrivateClinicSheets.AddResearch(ctx, vm, t, type);
            else if (t.IsTuition) TuitionSheet.AddResearch(ctx, vm, t, type);
            else AddMillResearch(ctx, vm, t, type);
            vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "research.cost", t)), ctx.Fmt.Coins(BusinessRules.Cost(sim, t, t.IsShop ? 0 : -1)), "planCost", BusinessWords.PlanId(type, false)) { Icon = t.Id });
            vm.Actions.Add(ActionVm.Open("plan", s.Get("research.plan"), new SheetRequest("BusinessPlan", type, "hire")));
            return vm;
        }

        private static void AddMillResearch(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Fixed index = sim.State.Market.PriceIndex;
            vm.Lines.Add(new LineVm(s.Get("research.area"), s.Get("research.areaValue", "kg", ctx.Fmt.Kg(BusinessRules.AreaGramsPerDay(sim))), "businessArea", 0) { Icon = "wheat" });
            vm.Lines.Add(new LineVm(s.Get("research.nextVillage"), ctx.Fmt.PricePerKg(BusinessRules.Defs(sim).NextVillageFee * index), "businessFee", type) { Icon = "coin" });
            foreach (BusinessOutput o in t.Outputs)
            {
                GoodDef g = sim.Config.Game.Market.Goods[o.Good];
                vm.Lines.Add(new LineVm(s.Get("research.trader", "good", s.Get(g.NameKey)), ctx.Fmt.PricePerKg(MarketRules.Floor(sim, o.Good)), "businessTrader", o.Good) { Icon = g.Id });
            }
            vm.Lines.Add(new LineVm(s.Get("research.wage", "role", s.Get("business.role." + t.Worker)), s.Get("research.wageValue", "wage", ctx.Fmt.Coins(BusinessRules.Wage(sim, t))), "businessWage", type)
                { Icon = "person_hand_m" });
            vm.Lines.Add(new LineVm(s.Get("research.yours", "good", s.Get(sim.Config.Game.Market.Goods[t.Input].NameKey).ToLowerInvariant()), ctx.Fmt.Kg(sim.State.Market.Stock[t.Input]), "store", 0) { Icon = "sack" });
        }

        /// <summary>The dairy's milk (§3.9b): your herd's a day by kind at the co-op's price, and neighbours' at the premium.</summary>
        private static void AddMilkResearch(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long[] herd = BusinessRules.HerdMilk(sim);
            var kinds = sim.Config.Game.Livestock.Animals;
            for (int k = 0; k < kinds.Count; k++)
                vm.Lines.Add(new LineVm(s.Get("research.herdMilk", "kind", s.Get(kinds[k].NameKey).ToLowerInvariant()), s.Get("research.milkValue", "milk", ctx.Fmt.Litres(herd[k]),
                    "price", ctx.Fmt.PricePerLitre(Sim.Core.Livestock.LivestockRules.MilkPrice(sim, k))), "dairyMilk", k) { Icon = "milk" });
            vm.Lines.Add(new LineVm(s.Get("research.neighbourMilk"), ctx.Fmt.PricePerLitre(BusinessRules.NeighbourMilkPrice(sim, t)), "dairyNeighbours", type) { Icon = "milk" });
        }

        /// <summary>
        /// A bakery's or dairy's research (spec 016 §3.9c): the people the village shops serve, what the shops would buy of each product
        /// a day and at what price, what the trader takes of what keeps, what its inputs cost, a worker's wage.
        /// </summary>
        private static void AddRecipeResearch(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int town = sim.State.Citizens?.Population ?? 0;
            vm.Lines.Add(new LineVm(s.Get("research.people"), s.Get("research.peopleValue", "n", ctx.Fmt.Integer(BusinessRules.AreaPeople(sim)), "town", ctx.Fmt.Integer(town)),
                "businessPeople", type) { Icon = "population" });
            foreach (int p in t.Products)
            {
                if (BusinessRules.ShopGramsPerDay(sim, t, p) <= 0) continue; // the shops don't buy it (ghee): only the trader
                GoodDef g = sim.Config.Game.Market.Goods[p];
                vm.Lines.Add(new LineVm(s.Get("research.shops", "good", BusinessWords.Good(ctx, p)), s.Get("research.shopsValue", "kg", ctx.Fmt.Kg(BusinessRules.ShopGramsPerDay(sim, t, p)),
                    "price", ctx.Fmt.PricePerKg(MarketRules.Floor(sim, p))), "recipeShops", BusinessWords.GoodId(type, p)) { Icon = g.Id });
            }
            foreach (int p in t.Products)
            {
                if (sim.Config.Game.Market.Region.TraderBuyPerDay(p) <= 0) continue;
                GoodDef g = sim.Config.Game.Market.Goods[p];
                vm.Lines.Add(new LineVm(s.Get("research.traderTakes", "good", BusinessWords.Good(ctx, p)), s.Get("research.shopsValue",
                    "kg", ctx.Fmt.Kg(sim.Config.Game.Market.Region.TraderBuyPerDay(p)), "price", ctx.Fmt.PricePerKg(MarketRules.Floor(sim, p))), "businessTrader", p) { Icon = g.Id });
            }
            if (t.TakesMilk) AddMilkResearch(ctx, vm, t, type);
            else
                foreach (int g in BusinessRules.BoughtInputs(t))
                    vm.Lines.Add(new LineVm(s.Get("research.input", "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey)), ctx.Fmt.PricePerKg(BusinessRules.InputPrice(sim, g)),
                        "recipeInput", g) { Icon = sim.Config.Game.Market.Goods[g].Id });
            vm.Lines.Add(new LineVm(s.Get("research.wage", "role", s.Get("business.role." + t.Worker)), s.Get("research.wageValue", "wage", ctx.Fmt.Coins(BusinessRules.Wage(sim, t))), "businessWage", type)
                { Icon = "person_hand_m" });
        }
    }

    /// <summary>
    /// The plan (spec 016 §3.3 step 3): who runs it, the season ahead line by line at today's prices (each with a *Why?*), the cash to
    /// put in and the payback; then choose the acre.
    /// </summary>
    public static class BusinessPlanSheet
    {
        public static SheetVm Build(ViewContext ctx, int type, bool self, bool loan = false, int size = 0, int animal = -1, long house = 0)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            string runBlocked = RunOne.Blocked(ctx, "runone.plan"); // you already run one: a hire here (spec 030 §3.1)
            if (runBlocked != null) self = false;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            if (t.IsMall) return MallSheets.Plan(ctx, type, loan); // on the town's own plot: nothing to place
            if (t.IsIt) return ItSheets.Plan(ctx, type, self, loan, size); // the same
            if (t.IsExport) return ExportSheets.Plan(ctx, type, self, loan); // the same
            if (t.IsClinic) self = false; // only a doctor runs a clinic
            long borrow = BusinessWords.LoanFor(sim, t, loan);
            int tile = BusinessWords.SiteTile(sim, house, out int pitch); // your shop-house: a third of the building, its own acre (spec 037 §3.5); or the acre beside another shop
            BusinessRules.Projection p = t.IsDairyFarm ? DairyFarmRules.Projected(sim, t, self, borrow, size, animal)
                : BusinessRules.Projected(sim, t, self, BusinessRules.DefaultOwnPerDay(sim, t, tile), t.Fee, borrow, null, pitch, tile, size);
            long id = BusinessWords.PlanId(type, self, loan, size, animal, house);
            var vm = new SheetVm { Icon = t.Id, Title = s.Get("plan.title", "name", t.Crew != null && !t.IsHotel ? MillSheets.SizeName(ctx, size).ToLowerInvariant() + " " + BusinessWords.InSentence(ctx, t) : BusinessWords.InSentence(ctx, t)), Subtitle = s.Get(BusinessWords.Key(ctx, "plan.subtitle", t)) };
            var who = new LineVm(s.Get("plan.who"), s.Get(self ? "plan.whoYou" : "plan.whoHire", "role", s.Get("business.role." + t.Worker)));
            who.Action = runBlocked != null
                ? new ActionVm("who", s.Get("plan.change"), null, ActionKind.Open, false, runBlocked, null, new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(true, loan, size, animal, house)))
                : ActionVm.Open("who", s.Get("plan.change"), new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(!self, loan, size, animal, house)));
            if (t.IsClinic) who.Action = null; // a doctor runs it (spec 043 §3.2)
            if (!t.Headless) vm.Lines.Add(who); // the truck company has no head and cannot be run by you (spec 039 G10)
            // How it's paid for (§3.8): your cash, or a co-op bank business loan for 60% of the building and equipment.
            var funding = new LineVm(s.Get("plan.funding"), loan ? s.Get("plan.fundingLoan", "amount", ctx.Fmt.Coins(borrow)) : s.Get("plan.fundingCash"), "planLoan", id);
            string refused = loan ? null : LoanRefused(ctx, t);
            funding.Action = new ActionVm("funding", s.Get("plan.change"), null, ActionKind.Open, refused == null, refused, null,
                new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(self, !loan, size, animal, house)));
            vm.Lines.Add(funding);
            vm.Lines.Add(LineVm.Header(s.Get(BusinessWords.Key(ctx, "plan.season", t))));
            if (!t.ByRecipe && !t.IsShop && !t.IsKiln && !t.IsTuition && !t.IsFirm && !t.IsPlant && !t.Headless && !t.IsHardware && !t.IsDairyFarm && !t.IsClinic && !t.IsHotel) vm.Lines.Add(new LineVm(s.Get("plan.fees"), ctx.Fmt.Coins(p.Fees), "planFees", id));
            if (t.IsFirm)
            {
                vm.Lines.Add(new LineVm(s.Get("plan.firmBuilders", "days", ctx.Fmt.Integer(p.OwnGrams)), ctx.Fmt.Coins(FirmRules.Rate(sim, t.Firm, FirmState.Builders, p.OwnGrams)), FirmSheets.Why, type * 100L + FirmSheets.RateBuilders));
                vm.Lines.Add(new LineVm(s.Get("plan.firmOutside", "days", ctx.Fmt.Integer(p.AreaGrams)), ctx.Fmt.Coins(FirmRules.Rate(sim, t.Firm, FirmState.Outside, p.AreaGrams)), FirmSheets.Why, type * 100L + FirmSheets.RateOutside));
            }
            else if (!t.IsDairyFarm) vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "plan.sales", t)), ctx.Fmt.Coins(p.Sales), "planSales", id)
                { Note = t.IsClinic ? s.Get("privateClinic.planNote", "n", ctx.Fmt.Integer(p.OwnGrams), "fee", ctx.Fmt.Coins(PrivateClinicRules.Fee(sim, t.Clinic, t.Clinic.Usual))) : t.IsHotel ? HotelSheets.PlanNote(ctx, t, p) : null });
            if (t.IsClinic && PrivateClinicSheets.WithHospital(ctx, t.Clinic, t.Clinic.Usual, sim.Config.Game.Shops.StartStars, type) is LineVm hospital) vm.Lines.Add(hospital); // spec 049 §3.3
            if (t.IsDairyFarm) DairyFarmSheets.AddPlanLines(ctx, vm, p, id);
            bool beyond = t.TakesMilk && !t.IsShop && BusinessRules.DefaultOwnPerDay(sim, t) > BusinessRules.UsualDay(t); // a large town's shops buy more than one worker can make (ADR 0376)
            if (!t.IsKiln && !t.IsTuition && !t.IsFirm && !t.Headless && !t.IsDairyFarm && !t.IsClinic && !t.IsHotel) vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "plan.wheat", t), "kg", t.TakesMilk ? ctx.Fmt.Litres(beyond ? BusinessRules.UsualDay(t) : BusinessRules.DefaultOwnPerDay(sim, t)) : ctx.Fmt.Kg(t.OwnPerDay)),
                "−" + ctx.Fmt.Coins(p.Wheat), "planWheat", id)
                { Note = beyond ? s.Get(self ? "plan.milkAllYou" : "plan.milkAll", "role", s.Get("business.role." + t.Worker)) : null });
            if (!t.IsFirm && !t.IsHardware && !t.IsDairyFarm && !t.IsClinic && (!t.IsShop || p.Power > 0)) vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "plan.power", t)), "−" + ctx.Fmt.Coins(p.Power), "planPower", id));
            if (p.Light > 0) vm.Lines.Add(new LineVm(s.Get("plan.light"), "−" + ctx.Fmt.Coins(p.Light), "planLight", id)); // spec 049 §3.10
            if (!t.IsShop || p.Repairs > 0) vm.Lines.Add(new LineVm(s.Get("plan.repairs"), "−" + ctx.Fmt.Coins(p.Repairs), "planRepairs", id)); // a handcart needs none
            vm.Lines.Add(new LineVm(s.Get("plan.depreciation"), "−" + ctx.Fmt.Coins(p.Depreciation), "planDepreciation", id));
            if (!self && !t.Headless) vm.Lines.Add(new LineVm(s.Get("plan.wage", "role", s.Get("business.role." + t.Worker)), "−" + ctx.Fmt.Coins(t.Crew != null ? BusinessRules.Wage(sim, t) : p.Wage), "planWage", id));
            if (t.Crew != null) vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "plan.crew", t), "n", ctx.Fmt.Integer(CrewRules.Drivers(t, size))), "−" + ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, size)), "planCrew", id));
            if (p.Rent > 0) vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "plan.rent", t)), "−" + ctx.Fmt.Coins(p.Rent), "planRent", id)); // a pitch in the square (spec 017 §3.4) or an industrial plot (spec 036 §3.4)
            if (p.Haulage > 0) vm.Lines.Add(new LineVm(s.Get("plan.haulage"), "−" + ctx.Fmt.Coins(p.Haulage), "planHaulage", id)); // by road (spec 039 §3.4)
            if (loan) vm.Lines.Add(new LineVm(s.Get("plan.interest"), "−" + ctx.Fmt.Coins(p.Interest), "planInterest", id));
            if (self)
            {
                // What your hours there are worth elsewhere: the farm work or day labour they replace (spec 016 §6, run it yourself).
                HoursOff(sim, t, out int hours, out long value);
                vm.Lines.Add(new LineVm(s.Get("plan.hours"), s.Get("plan.hoursValue", "hours", ctx.Fmt.Integer(hours), "value", ctx.Fmt.Coins(value)), "planHours", id));
            }
            vm.Lines.Add(new LineVm(s.Get("plan.profit"), ctx.Fmt.Coins(p.Profit), "planProfit", id) { NoteTone = p.Profit > 0 ? Tone.Good : Tone.Warn, Note = t.IsHotel ? s.Get("hotel.planStars", "stars", ShopWords.Stars(ctx, sim.Config.Game.Shops.StartStars)) : null });
            if (p.Off > 0) vm.Lines.Add(new LineVm(s.Get("plan.monsoon"), "−" + ctx.Fmt.Coins(p.Off), "planMonsoon", id)); // the kiln's season with nothing fired
            vm.Lines.Add(LineVm.Header(s.Get("plan.money")));
            if (loan) vm.Lines.Add(new LineVm(s.Get("plan.loan"), s.Get("plan.loanValue", "amount", ctx.Fmt.Coins(borrow), "seasons", ctx.Fmt.Integer(BusinessRules.Defs(sim).TermSeasons)), "planLoan", id));
            long cash = p.CashNeeded - borrow;
            vm.Lines.Add(new LineVm(s.Get("plan.cash"), ctx.Fmt.Coins(cash), "planCash", id));
            vm.Lines.Add(new LineVm(s.Get("plan.payback"), Payback(ctx, p), "planPayback", id));
            if (t.IsMillTrade || t.IsPlant) vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "plan.grainNote", t)), s.Get("plan.grainNoteValue")));
            bool can = sim.State.Ledger.CanAfford(cash);
            if (house >= BusinessWords.AcreSite) vm.Actions.Add(BusinessPlacement.Confirm(ctx, tile, type, self, loan)); // the acre is chosen: build there
            else if (house > 0)
            {
                // The shop-house is the place: open there.
                string tid = t.Id, lender = BusinessRules.Defs(sim).LenderId;
                int term = BusinessRules.Defs(sim).TermSeasons;
                long capital = cash;
                vm.Actions.Add(ActionVm.Checked(ctx, "place", s.Get("shophouse.openHere"), ctx.Fmt.Coins(capital), ActionKind.Primary,
                    at => new FoundBusiness(at, tid, 0, capital, self, loan ? new Financing(lender, borrow, term) : null, -1, 0, -1, house)));
            }
            else vm.Actions.Add(new ActionVm("place", s.Get(BusinessWords.Key(ctx, "plan.place", t)), s.Get("plan.placeDetail", "cash", ctx.Fmt.Coins(cash)), ActionKind.Open, can,
                can ? null : s.Get("plan.short", "cash", ctx.Fmt.Coins(cash)), null, new SheetRequest(t.IsShop ? ShopPlaceSheet.Kind : "BusinessPlacement", type, BusinessWords.PlanArg(self, loan, size, animal))));
            return vm;
        }

        /// <summary>The hours a day you'd work there (its day, up to yours) and what they'd earn a season as day labour.</summary>
        public static void HoursOff(Simulation sim, BusinessTypeDef t, out int hours, out long value)
        {
            hours = System.Math.Min(t.OpenSpan(t.OpenHour, t.CloseHour), (int)sim.State.Farm.Founder.TodayHours.RoundToLong());
            value = Sim.Core.Finance.Money.MulRate(MarketRules.Indexed(sim, sim.Config.Game.Farm.Founder.DayLabourWagePerHour), Fixed.FromInt(hours * sim.Clock.DaysPerSeason));
        }

        /// <summary>Why a business loan can't be had now, in words, or null.</summary>
        internal static string LoanRefused(ViewContext ctx, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            if (sim.State.Credit == null) return ctx.Reject(RejectReason.UnknownLender);
            BusinessDefs d = BusinessRules.Defs(sim);
            int lender = sim.Config.Game.Credit.IndexOfLender(d.LenderId);
            var f = new Financing(d.LenderId, BusinessBooks.MaxLoan(sim, t), d.TermSeasons);
            if (lender < 0 || sim.State.Credit.Score < sim.Config.Game.Credit.Lenders[lender].MinScore) return ctx.Reject(RejectReason.ScoreTooLow);
            return f.Amount < sim.Config.Game.Credit.Lenders[lender].MinAmount ? ctx.Reject(RejectReason.BelowMinimum) : null;
        }

        internal static string Payback(ViewContext ctx, BusinessRules.Projection p)
        {
            long profit = p.Off > 0 ? (3 * p.Profit - p.Off) / 4 : p.Profit; // a kiln's year: three seasons that fire and a Monsoon that costs
            if (profit <= 0) return ctx.Strings.Get("plan.never");
            return ctx.Strings.Plural("plan.seasons", (p.Cost + profit - 1) / profit);
        }
    }

    /// <summary>Where a business may stand (spec 016 §3.3 step 4): every owned farm acre (for industry from the Town, the estate's plots), lit where it may, the reason where not.</summary>
    public static class BusinessPlacement
    {
        /// <param name="moving">A shop of yours that would move (ADR 0387), or null for a new business.</param>
        public static List<HutPlaceVm> Places(ViewContext ctx, int type, Business moving = null)
        {
            var list = new List<HutPlaceVm>();
            Simulation sim = ctx.Sim;
            bool estate = Sim.Core.Town.LandUseRules.EstateOnly(sim) && BusinessWhere.Of(BusinessRules.Defs(sim).Types[type]) == BusinessWhere.Ground.Industry; // then only the estate's plots are asked
            foreach (Tile t in sim.State.Land.Tiles)
            {
                Parcel p = sim.State.Land.Parcels[t.ParcelId];
                bool plot = t.Terrain == Terrain.Estate && (estate || p.Owned || p.EstateLease != 0);
                if (!plot && (estate || t.Terrain != Terrain.Farm || !p.Owned)) continue;
                string reason = ReasonFor(ctx, t.Id, type, moving);
                list.Add(new HutPlaceVm { TileId = t.Id, Allowed = reason == null, Reason = reason });
            }
            return list;
        }

        /// <summary>The acres a business placed on <paramref name="tileId"/> would put smoke on (the kiln's), for the ghost's red footprint; none for any other.</summary>
        public static List<int> SmokeTiles(ViewContext ctx, int type, int tileId)
        {
            return KilnSheet.Footprint(ctx.Sim, BusinessRules.Defs(ctx.Sim).Types[type], tileId);
        }

        /// <summary>Why this kind can't stand on this acre, in words that say the next step, or null.</summary>
        public static string ReasonFor(ViewContext ctx, int tileId, int type, Business moving = null)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            if (moving != null && moving.Pitch < 0 && moving.House == 0 && moving.TileId == tileId) return ctx.Strings.Get("site.here");
            RejectReason r = BusinessRules.Place(sim, tileId, t);
            if (r == RejectReason.NoRoom && ShopAcreSheet.Is(sim, tileId)) return ctx.Strings.Get(ShopRules.Small(t) ? "site.full" : "site.alone", "name", BusinessWords.InSentence(ctx, t));
            if (r != RejectReason.None) return Reason(ctx, tileId, r);
            r = Sim.Core.Town.LandUseRules.CanFound(sim, t, tileId);
            if (r == RejectReason.None) return t.Acres == 2 && BusinessRules.Beside(sim, tileId) < 0 ? ctx.Strings.Get("place.twoAcres") : null;
            int parcel = sim.State.Land.Tiles[tileId].ParcelId;
            var s = ctx.Strings;
            if (r == RejectReason.EstateOnly) return ctx.Reject(r);
            if (r == RejectReason.PlotNotReady)
            {
                Sim.Core.Town.PlotNeed missing = Sim.Core.Town.LandUseRules.Missing(sim, parcel, (Sim.Core.Town.PlotNeed)t.Needs);
                return s.Get("plot." + ((missing & Sim.Core.Town.PlotNeed.Road) != 0 ? "road" : (missing & Sim.Core.Town.PlotNeed.Water) != 0 ? "water" : "power") + "No");
            }
            return sim.State.Land.Parcels[parcel].Protected ? s.Get("place.familyLand", "need", s.Get("use." + t.Use)) : s.Get("place.wrongUse", "need", s.Get("use." + t.Use));
        }

        /// <summary>"Something is growing here", "A family house stands here", "A business stands here".</summary>
        private static string Reason(ViewContext ctx, int tileId, RejectReason r)
        {
            Simulation sim = ctx.Sim;
            if (r == RejectReason.TileOccupied && HouseRules.HousesOn(sim, tileId) > 0) return ctx.Strings.Get("business.placeHouse");
            if (r == RejectReason.TileOccupied) return ctx.Strings.Get("house.growing");
            if (r == RejectReason.NoRoom) return ctx.Strings.Get("business.placeTaken");
            if (r == RejectReason.NotOwned && sim.Config.Game.Map.Parcels[sim.State.Land.Tiles[tileId].ParcelId].Estate) return ctx.Strings.Get("business.placeEstate");
            return ctx.Reject(r);
        }

        /// <summary>The map's line under "Place the …": for a shop or a tuition centre what this very acre would bring (ADR 0387), else what to tap.</summary>
        public static string Hint(ViewContext ctx, int tileId, int type, string arg)
        {
            BusinessTypeDef t = BusinessRules.Defs(ctx.Sim).Types[type];
            if (!t.IsShop && !t.IsTuition || ctx.Sim.Config.Game.Shops == null) return BusinessWhere.Hint(ctx, type);
            ShopSite site = ShopSite.At(ctx, type, -1, tileId, 0, BusinessWords.Moving(ctx.Sim, arg), BusinessWords.Self(arg), BusinessWords.LoanFor(ctx.Sim, t, BusinessWords.Loan(arg)));
            return site.Value(ctx) + ". " + site.Near(ctx);
        }

        /// <summary>Move here: the shop goes to this acre of yours (ADR 0387).</summary>
        public static ActionVm Move(ViewContext ctx, int tileId, Business b)
        {
            long id = b.Id;
            return ActionVm.Checked(ctx, "moveHere", ctx.Strings.Get("site.move"), null, ActionKind.Primary, at => new MoveShop(at, id, 0, -1, tileId));
        }

        /// <summary>Build here: founds the business with the plan's cash put in, and its business loan if the plan takes one.</summary>
        public static ActionVm Confirm(ViewContext ctx, int tileId, int type, bool self, bool loan = false, int size = 0, int animal = -1)
        {
            Simulation sim = ctx.Sim;
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[type];
            BusinessDefs d = BusinessRules.Defs(sim);
            long borrow = BusinessWords.LoanFor(sim, t, loan);
            long capital = (t.IsDairyFarm ? DairyFarmRules.Projected(sim, t, self, borrow, size, animal) : BusinessRules.Projected(sim, t, self, BusinessRules.DefaultOwnPerDay(sim, t, tileId), t.Fee, borrow, null, -1, tileId, size)).CashNeeded - borrow;
            string id = t.Id, lender = d.LenderId;
            int term = d.TermSeasons;
            return ActionVm.Checked(ctx, "buildHere", ctx.Strings.Get("action.buildHere"), ctx.Fmt.Coins(capital), ActionKind.Primary,
                at => new FoundBusiness(at, id, tileId, capital, self, loan ? new Financing(lender, borrow, term) : null, -1, size, animal));
        }
    }

    /// <summary>A business's card (spec 016 §7): Today (status, the area's grinding, your wheat, stock, the worker, cash) and Settings.</summary>
    public static class BusinessSheet
    {
        public const string Today = "today", Books = "books", Settings = "settings";

        public static string StatusText(ViewContext ctx, Business b)
        {
            var s = ctx.Strings;
            if (b.Status == BusinessStatus.Building) return s.Get("business.building", "time", ctx.Fmt.Duration(b.ReadyAt - ctx.Now));
            if (b.Status == BusinessStatus.Closed) return s.Get("business.closed");
            int hour = (int)(ctx.Now % 86_400 / 3600);
            if (BusinessRules.TypeOf(ctx.Sim, b).IsKiln && !KilnRules.Fires(ctx.Sim)) return s.Get("business.kilnMonsoon"); // wet clay can't be fired
            if (BusinessRules.TypeOf(ctx.Sim, b).IsHotel && BusinessRules.Staffed(ctx.Sim, b)) return s.Get("business.hotelOpen", "close", b.CloseHour + ":00"); // never shut for the night: its hours end at checkout
            MealsDef sittings = BusinessRules.TypeOf(ctx.Sim, b).Meals; // a restaurant shuts between lunch and dinner
            if (BusinessRules.OpenAt(ctx.Sim, b, hour)) return s.Get("business.openNow", "close", (sittings != null && hour < sittings.BreakFrom ? sittings.BreakFrom : b.CloseHour) + ":00");
            BusinessTypeDef type = BusinessRules.TypeOf(ctx.Sim, b);
            if (!BusinessRules.Staffed(ctx.Sim, b))
                return b.Worker != WorkerKind.None ? s.Get("business.shutAway") : type.Crew != null ? s.Get("business.shutNoHead", "role", s.Get("business.role." + type.Worker)) : s.Get("business.shutNoWorker");
            // Shut in its hours: say by what and until when, never "opens at 8:00" at noon (Sprint 51, B1).
            Sim.Core.Town.EventEffect by = Sim.Core.Town.EventRules.ShutBy(ctx.Sim, b);
            if (by != null) return s.Get("business.shutBy", "until", ForecastView.AtTime(ctx, by.Until), "why", s.Get("business.shutBy." + EventSheet.IdOf(ctx, by.Def)));
            bool festive = Sim.Core.Town.FestivalRules.ClosedForFestival(ctx.Sim, type, ctx.Now);
            if (!festive && Sim.Core.Town.FestivalRules.ClosedForFestival(ctx.Sim, type, ctx.Now - 3600) && hour >= b.OpenHour && hour < b.CloseHour) // the rules look at the hour just ended: the vote is over and this one is worked
                return s.Get("business.openNow", "close", b.CloseHour + ":00");
            if (festive)
                return Sim.Core.Town.FestivalRules.IsDay(ctx.Sim) ? s.Get("business.shutFestival", "name", FestivalSheet.TodayName(ctx)) : s.Get("business.shutVote", "open", Sim.Core.Town.ElectionRules.Def(ctx.Sim).VoteUntilHour + ":00");
            return s.Get("business.shutNow", "open", (sittings != null && hour >= sittings.BreakFrom && hour < sittings.BreakTo ? sittings.BreakTo : b.OpenHour) + ":00");
        }

        public static SheetVm Build(ViewContext ctx, long id, string tab = null)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Business b = sim.State.Businesses?.Find(id);
            if (b == null) return new SheetVm { Icon = "business", Title = s.Get("reject.UnknownBusiness") };
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            tab = tab ?? Today;
            var vm = new SheetVm { Icon = t.Id + (t.Crew != null && (!t.Headless || t.IsMall) && b.Crewed != null ? MillSheets.PictureSuffix(b.Crewed.Size) : "") + (b.Status == BusinessStatus.Building ? "_building" : ""), Title = t.IsMall ? BusinessWords.Name(ctx, t) : t.IsIt ? ItSheets.Title(ctx, t, b.Crewed.Size) : t.IsHotel ? HotelSheets.Title(ctx, t, b.Crewed.Size) : BusinessWords.Name(ctx, t) + (b.Crewed != null ? " · " + MillSheets.SizeName(ctx, b.Crewed.Size).ToLowerInvariant() : ""), Subtitle = StatusText(ctx, b), Tab = "tab:" + tab };
            if (Sim.Core.Town.LandUseRules.BeforePlan(sim, b)) vm.Subtitle += " · " + s.Get("business.beforePlan"); // spec 036 §3.2
            vm.Tabs = new List<ActionVm>
            {
                ActionVm.Open("tab:" + Today, s.Get("business.tabToday"), new SheetRequest("Business", id, Today)),
                ActionVm.Open("tab:" + Books, s.Get("business.tabBooks"), new SheetRequest("Business", id, Books)),
                ActionVm.Open("tab:" + Settings, s.Get("business.tabSettings"), new SheetRequest("Business", id, Settings)),
            };
            if (t.IsShop) vm.Tabs.Insert(1, ActionVm.Open("tab:" + ShopSheet.Customers, s.Get("shop.tabCustomers"), new SheetRequest("Business", id, ShopSheet.Customers)));
            if (InvoiceSheet.Applies(ctx, b)) vm.Tabs.Insert(t.IsShop ? 2 : 1, ActionVm.Open("tab:" + InvoiceSheet.Tab, s.Get("business.tabOrders"), new SheetRequest("Business", id, InvoiceSheet.Tab))); // spec 028 §3.1, from the Township
            if (SupplySheet.Applies(ctx, b)) vm.Tabs.Insert(vm.Tabs.FindIndex(x => x.Id == "tab:" + Settings), ActionVm.Open("tab:" + SupplySheet.Tab, s.Get("supply.tab"), new SheetRequest("Business", id, SupplySheet.Tab))); // spec 030 §3.5: what it took today and how much it may take from you
            if (tab == SupplySheet.Tab && SupplySheet.Applies(ctx, b)) SupplySheet.Add(ctx, vm, b, t);
            else if (tab == InvoiceSheet.Tab && InvoiceSheet.Applies(ctx, b)) InvoiceSheet.AddOrders(ctx, vm, b, t);
            else if (tab == ShopSheet.Customers && t.IsShop) ShopSheet.AddCustomers(ctx, vm, b, t);
            else if (tab == Settings) AddSettings(ctx, vm, b, t);
            else if (tab == Books) BusinessBooksSheet.AddBooks(ctx, vm, b);
            else AddToday(ctx, vm, b, t);
            if (tab != Settings) ManagerDaySheet.Mark(ctx, vm, b); // the Supply page's milk and buying, the IT firm's desks
            return vm;
        }

        private static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (t.IsMall) { MallSheets.AddToday(ctx, vm, b, t); AddMoney(ctx, vm, b, t); return; } // its rents come at the season's end (Preview 86)
            if (t.IsExport) // its contracts, or what would bring one (Preview 88)
            {
                ExportSheets.AddToday(ctx, vm, b, t);
                AddMoney(ctx, vm, b, t);
                ExportSheets.AddFreight(ctx, vm);
                return;
            }
            if (t.IsIt) // its clients pay at the season's end (Preview 87)
            {
                ItSheets.AddToday(ctx, vm, b, t);
                AddMoney(ctx, vm, b, t);
                ItSheets.AddBigger(ctx, vm, b, t);
                return;
            }
            BusinessEarnings.Add(ctx, vm, b, t); // Preview 64: what it earned, before what it made
            if (t.IsShop) ShopSheet.AddToday(ctx, vm, b, t); // spec 017: sold today, what's out
            if (t.ByRecipe) AddRecipeToday(ctx, vm, b, t);
            else if (t.IsKiln) KilnSheet.AddToday(ctx, vm, b, t);
            else if (t.IsHardware) HardwareSheet.AddToday(ctx, vm, b, t);
            else if (t.IsTuition) TuitionSheet.AddToday(ctx, vm, b, t);
            else if (t.IsMillTrade) MillSheets.AddToday(ctx, vm, b, t);
            else if (t.IsPlant) PlantSheets.AddToday(ctx, vm, b, t);
            else if (t.IsDairyFarm) DairyFarmSheets.AddToday(ctx, vm, b, t);
            else if (t.IsClinic) PrivateClinicSheets.AddToday(ctx, vm, b, t);
            else if (t.IsHotel) HotelSheets.AddToday(ctx, vm, b, t);
            else if (t.IsFirm) FirmSheets.AddToday(ctx, vm, b, t);
            else if (t.IsTruck) TruckSheets.AddToday(ctx, vm, b, t);
            else if (t.IsBus) BusSheets.AddToday(ctx, vm, b, t);
            else if (!t.IsShop) AddMillToday(ctx, vm, b, t);
            if (!t.IsShop && ShopRules.Rated(t) && !(t.IsPlant && t.Plant.Cleans) && ShopRules.Defs(sim) != null) vm.Lines.Add(ShopSheet.StarsLine(ctx, b)); // the mill earns stars too (ADR 0092)
            if (t.IsMillTrade || t.IsPlant || t.IsKiln || t.IsFirm) TruckSheets.AddHaulage(ctx, vm, b); // spec 039 §3.4: what moving its goods costs
            AddMoney(ctx, vm, b, t);
            if (t.IsHotel) HotelSheets.AddBigger(ctx, vm, b, t);
            InsuranceSheet.AddBusiness(ctx, vm, b); // spec 027 §7: its own policy, paid from its own cash
        }

        private static void AddMillToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            Fixed index = sim.State.Market.PriceIndex;
            bool today = b.Day == (ctx.Now - 3600) / 86_400 || b.Day == ctx.Now / 86_400;
            long area = today ? b.AreaToday : 0, own = today ? b.OwnToday : 0;
            vm.Lines.Add(new LineVm(s.Get("business.area"), s.Get("business.areaValue", "kg", ctx.Fmt.Kg(area), "fees", ctx.Fmt.Coins(Sim.Core.Finance.Money.Value(area, b.Fee * index, 1000))),
                "businessArea", b.Id) { Icon = "wheat" });
            vm.Lines.Add(new LineVm(s.Get("business.own", "good", s.Get(sim.Config.Game.Market.Goods[t.Input].NameKey).ToLowerInvariant()), s.Get("business.ownValue", "kg", ctx.Fmt.Kg(own), "of", ctx.Fmt.Kg(b.OwnPerDay)),
                "businessOwn", b.Id) { Icon = "sack" });
            foreach (BusinessOutput o in t.Outputs)
            {
                GoodDef g = sim.Config.Game.Market.Goods[o.Good];
                vm.Lines.Add(new LineVm(s.Get("business.stock", "good", s.Get(g.NameKey)), ctx.Fmt.Kg(b.Stock[o.Good]), "businessTrader", o.Good) { Icon = g.Id });
                if (BusinessRules.Defs(sim).VillageGoods.Contains(g.Id)) // US-264: what went to the village's stall today
                    vm.Lines.Add(new LineVm(s.Get("business.village", "good", s.Get(g.NameKey)), ctx.Fmt.Kg(today ? b.VillageToday : 0), "businessVillage", o.Good) { Icon = g.Id });
            }
        }

        /// <summary>A bakery's or dairy's day (§3.9c): each product made toward the day's mix, what's in stock for the 6:00 round, its inputs.</summary>
        private static void AddRecipeToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            foreach (int p in t.Products)
                vm.Lines.Add(new LineVm(s.Get("business.made", "good", s.Get(sim.Config.Game.Market.Goods[p].NameKey)), s.Get("business.madeValue", "kg", ctx.Fmt.Kg(b.MadeToday[p]),
                    "of", ctx.Fmt.Kg(b.Mix[p])), "recipeMade", BusinessWords.GoodId(b.Id, p)) { Icon = sim.Config.Game.Market.Goods[p].Id });
            foreach (int p in t.Products)
                vm.Lines.Add(new LineVm(s.Get("business.stock", "good", s.Get(sim.Config.Game.Market.Goods[p].NameKey)), ctx.Fmt.Kg(b.Stock[p]), "recipeStock", BusinessWords.GoodId(b.Id, p))
                    { Icon = sim.Config.Game.Market.Goods[p].Id });
            foreach (int g in BusinessRules.BoughtInputs(t))
                vm.Lines.Add(new LineVm(s.Get("business.stock", "good", s.Get(sim.Config.Game.Market.Goods[g].NameKey)), ctx.Fmt.Quantity(sim.Config.Game.Market.Goods[g], b.Stock[g]),
                    t.TakesMilk ? "dairyMilk" : "recipeInput", t.TakesMilk ? BusinessRules.MilkKind(sim, g) : g) { Icon = t.TakesMilk ? "milk" : sim.Config.Game.Market.Goods[g].Id });
        }

        /// <summary>Who works there, its cash, overdraft and business loan.</summary>
        private static void AddMoney(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HoldingSheet.AddToday(ctx, vm, b); // spec 043 §3.6: in your general manager's group
            if (!t.IsClinic) ManagerSheet.AddToday(ctx, vm, b); // spec 028 §3.2: who runs it, above who works here (a clinic needs its doctor)
            if (!t.Headless)
            {
            LineVm worker = WorkerLine(ctx, b);
            if (b.Worker == WorkerKind.Citizen && Sim.Core.History.StoriesRules.Notice(sim, b.WorkerCitizen) != null) { worker.Note = s.Get("people.leavingForStall"); worker.NoteTone = Tone.Warn; } // spec 029 §3.6
            vm.Lines.Add(worker);
            Worker hired = BusinessRules.HiredWorker(sim, b);
            if (t.IsExport && hired != null) worker.Note = s.Get("export.anyHead"); // the contracts set the work: skill changes nothing here
            else if (hired != null && b.Status == BusinessStatus.Open) vm.Lines.Add(StaffView.Output(ctx, b.Id, hired));
            }
            if (b.Worker == WorkerKind.None)
            {
                long id = b.Id;
                string runBlocked = RunOne.Blocked(ctx, "runone.card"); // you already run another business (spec 030 §3.1)
                var runRow = new LineVm(s.Get("business.runYourself"), s.Get("business.runYourselfWhy"), "businessWorker", b.Id) { Icon = "person_founder" };
                runRow.Action = runBlocked != null
                    ? new ActionVm("runYourself", s.Get("business.runIt"), null, ActionKind.Secondary, false, runBlocked, null)
                    : ActionVm.Checked(ctx, "runYourself", s.Get("business.runIt"), null, ActionKind.Secondary, at => new RunBusinessYourself(at, id));
                vm.Lines.Add(runRow);
            }
            var cash = new LineVm(s.Get(BusinessWords.Key(ctx, "business.cash", t)), ctx.Fmt.Coins(b.Ledger.Cash), "businessCash", b.Id) { Icon = "coin" };
            if (BusinessBooks.Short(sim, b) && b.Worker != WorkerKind.None) // with nobody working, the worker's row says so
            {
                cash.Note = s.Get(BusinessWords.Key(ctx, "business.shortCash", t));
                cash.NoteTone = Tone.Warn;
            }
            vm.Lines.Add(cash);
            if (b.Status != BusinessStatus.Open) return;
            vm.Lines.Add(new LineVm(s.Get("business.overdraft"), s.Get("business.overdraftValue", "used", ctx.Fmt.Coins(BusinessBooks.Overdrawn(b)),
                "limit", ctx.Fmt.Coins(BusinessBooks.OverdraftLimit(sim, b))), "businessOverdraft", b.Id) { Icon = "coin" });
            Sim.Core.Finance.Loan loan = BusinessBooks.LoanOf(sim, b);
            if (loan == null || !loan.IsOpen) return;
            string value = s.Get(loan.HasArrears ? "money.loanOverdue" : "money.loanValue", "owed", ctx.Fmt.Coins(Sim.Core.Finance.CreditRules.OwedNow(sim, loan)),
                "next", ctx.Fmt.Coins(Repay.NextPayment(sim, loan)));
            var row = new LineVm(s.Get("business.loan"), value, "loan", loan.Id) { Icon = "coin" };
            if (loan.HasArrears) row.Action = ActionVm.Open("repay:" + loan.Id, s.Get("money.repay"), new SheetRequest("Repay", loan.Id)); // pay it, or ask for more time
            vm.Lines.Add(row);
        }

        /// <summary>Who works here (spec 015 §7): a hire's name and skill with Let go; you, or nobody, with Hire on the board.</summary>
        private static LineVm WorkerLine(ViewContext ctx, Business b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            Worker w = sim.State.People?.StaffAt(b.Id);
            var line = new LineVm(s.Get("business.worker"), BusinessWords.Worker(ctx, b), "businessWorker", b.Id)
                { Icon = b.Worker == WorkerKind.Founder ? "person_founder" : w != null && PeopleWords.Female(ctx, w.Name) ? "person_hand_f" : "person_hand_m" };
            if (w != null && w.IsManager)
            {
                int stars = (int)w.Skill.RoundToLong();
                line.Stars = PeopleWords.Stars(ctx, stars, stars);
                line.Note = s.Get("business.managerWorks"); // he works it himself; he is let go from his own section
                return line;
            }
            if (w == null)
            {
                if (b.Worker == WorkerKind.None) { line.Note = BusinessWords.Needs(ctx, b, BusinessRules.RunByYouNow(sim) == null); line.NoteTone = Tone.Warn; }
                line.Action = ActionVm.Open("hireWorker", s.Get("business.workerHire"), new SheetRequest("Word", b.Id));
                return line;
            }
            int skill = (int)w.Skill.RoundToLong();
            line.Stars = PeopleWords.Stars(ctx, skill, skill);
            line.Note = PeopleWords.Band(ctx, skill) + " · " + PeopleWords.Trait(ctx, w.Trait1) + " · " + PeopleWords.Trait(ctx, w.Trait2);
            if (HrRules.Leaves(sim, w)) { line.Note = s.Get("staff.leaving"); line.NoteTone = Tone.Warn; }
            bool own = Sim.Core.Town.FamilyCollegeRules.IsFamily(sim, w); // your own child: no severance, the days not worked go back (spec 049 §3.5)
            long severance = w.SeasonsWorked > 0 && !own ? Sim.Core.Finance.Money.MulRate(w.Wage, sim.Config.Game.People.Hand.SeveranceShare) : 0;
            line.Action = ActionVm.Checked(ctx, "letGo", s.Get("action.letGo"),
                own ? s.Get("business.letGoOwn", "amount", ctx.Fmt.Coins(Sim.Core.Town.FamilyCollegeRules.DaysNotWorked(sim, w))) : severance > 0 ? s.Get("business.letGoSeverance", "amount", ctx.Fmt.Coins(severance)) : s.Get("business.letGoDetail"), ActionKind.Danger, at => new LetWorkerGo(at, id));
            line.Action.Confirm = new ConfirmVm(s.Get("business.letGoQ", "name", TownWords.First(ctx, w.CitizenId, w.Name)), s.Get("action.letGo"), s.Get("hand.keep"),
                at => new Command[] { new LetWorkerGo(at, id) }, noSends: false) { YesIsDanger = true };
            return line;
        }

        // The choices each setting cycles through (spec 016 §3.4, §3.5): the village's usual day, a morning, a long day; fees round the
        // next village's; your wheat a day.
        private static readonly int[][] HourPresets = { new[] { 8, 18 }, new[] { 8, 14 }, new[] { 7, 19 } };
        private static readonly int[] FeePresets = { 4, 3, 5 };
        private static readonly long[] OwnPresets = { 200_000, 400_000, 0, 100_000 };

        private static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            if (t.IsShop) { AddShopSettings(ctx, vm, b, t); return; }
            if (!t.Headless && !t.IsClinic) ManagerSheet.AddSettings(ctx, vm, b); // spec 028 §3.2: his section first
            ExitSheet.AddSettings(ctx, vm, b); // spec 028 §3.3: what it is worth, and selling it
            AddSettingsCore(ctx, vm, b, t);
            if (!t.Headless) BenefitSheet.AddSection(ctx, vm, b.Id); // spec 028 §3.8: what it gives its workers; a truck company has no head to give them to
            if (!t.IsMall) WorkplaceSheet.AddSection(ctx, vm, b.Id); // spec 028 §3.9: what each rule needs here
            BenefitSheet.AddNight(ctx, vm, b); // and a night shift when the day shift can't keep up
            // What a manager sets each morning is no longer yours to change: one section under his own, as a shop has (Preview 95).
            List<LineVm> set = ManagerDaySheet.Mark(ctx, vm, b, true);
            if (set.Count == 0 || t.IsHotel || t.IsHardware) return;
            vm.Lines.RemoveAll(set.Contains);
            int at = System.Math.Max(0, vm.Lines.FindIndex(l => l.IsHeader && l.Label == ctx.Strings.Get("exit.section"))); // no worth shown: the day leads
            vm.Lines.InsertRange(at, set);
            vm.Lines.Insert(at, LineVm.Header(ctx.Strings.Get("shop.dayHeader")));
        }

        /// <summary>A shop's (Preview 65 A, ADR 0324): the day's choices, marketing, the manager (first once he runs it) and benefits; its cash, worth, selling and closing last.</summary>
        private static void AddShopSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            bool managed = ManagerRules.Of(ctx.Sim, b.Id) != null;
            if (managed) { ManagerSheet.AddSettings(ctx, vm, b); vm.Lines.Add(LineVm.Header(s.Get("shop.dayHeader"))); }
            ShopSheet.AddSettings(ctx, vm, b, t);
            GrowthSheet.AddSettings(ctx, vm, b, t); // spec 028 §3.10: marketing and khata
            if (!managed) ManagerSheet.AddSettings(ctx, vm, b);
            BenefitSheet.AddSection(ctx, vm, b.Id);
            WorkplaceSheet.AddSection(ctx, vm, b.Id);
            BenefitSheet.AddNight(ctx, vm, b);
            vm.Lines.Add(LineVm.Header(s.Get("shop.cashHeader")));
            AddCash(ctx, vm, b, t);
            ExitSheet.AddSettings(ctx, vm, b);
            if (ShopMoveSheet.Moves(ctx.Sim, b))
                vm.Lines.Add(new LineVm(s.Get("shophouse.moveRow"), s.Get("shophouse.moveRowValue"))
                    { Action = ActionVm.Open("moveShop", s.Get("shophouse.move"), new SheetRequest(ShopMoveSheet.Kind, b.Id)) });
            AddClose(ctx, vm, b, t);
            ManagerDaySheet.Mark(ctx, vm, b, true);
        }

        private static void AddSettingsCore(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            long id = b.Id;
            if (t.IsHardware) { HardwareSheet.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its price level (spec 038 §3.6)
            if (t.IsTruck) { TruckSheets.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its rate and its fleet
            if (t.IsBus) { BusSheets.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its roads, fare and fleet
            if (t.IsFirm) { FirmSheets.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // no daily choices: its work comes by itself
            if (t.IsPlant) { PlantSheets.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its lines are on the Today tab; here only its size
            if (t.IsDairyFarm) { AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its sheds are added on the Today tab
            if (t.IsClinic) { PrivateClinicSheets.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its fee a visit
            if (t.IsMall || t.IsIt || t.IsExport) { AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its shops are on the Today tab
            if (t.IsHotel) { HotelSheets.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its rate a night
            if (t.IsMillTrade) { MillSheets.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its day is fixed (8 to 18): the choices are its split, grain, fee and size
            int hi = 0;
            for (int i = 0; i < HourPresets.Length; i++) if (HourPresets[i][0] == b.OpenHour && HourPresets[i][1] == b.CloseHour) hi = i;
            int[] nextHours = HourPresets[(hi + 1) % HourPresets.Length];
            Fixed fee = b.Fee;
            long ownNow = b.OwnPerDay;
            bool market = b.BuyFromMarket;
            int open = b.OpenHour, close = b.CloseHour;

            if (t.IsTuition) { TuitionSheet.AddSettings(ctx, vm, b, t); AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its evening is fixed; its fee is the choice
            var hours = new LineVm(s.Get("business.hours"), BusinessWords.Hours(ctx, open, close), "businessHours", id);
            hours.Action = ActionVm.Checked(ctx, "hours", s.Get("business.change"), BusinessWords.Hours(ctx, nextHours[0], nextHours[1]), ActionKind.Secondary,
                at => new SetBusiness(at, id, nextHours[0], nextHours[1], fee, ownNow, market));
            hours.Note = SolarSheet.LightNote(ctx, b); // a night shift's light (spec 049 §3.10)
            vm.Lines.Add(hours);
            if (t.IsKiln) { AddCash(ctx, vm, b, t); AddClose(ctx, vm, b, t); return; } // its hours and its cash: the rest is the hand's rate
            if (t.ByRecipe)
            {
                AddMix(ctx, vm, b, t); // its milk a day and buying at the market are on its Supply tab (spec 030 §3.5, US-268)
            }
            else AddMillSettings(ctx, vm, b, t);
            AddCash(ctx, vm, b, t);
            AddClose(ctx, vm, b, t);
        }

        private static void AddMillSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            int fi = System.Array.IndexOf(FeePresets, (int)b.Fee.RoundToLong());
            Fixed nextFee = Fixed.FromInt(FeePresets[(fi + 1) % FeePresets.Length]);
            Fixed fee = b.Fee;
            long ownNow = b.OwnPerDay;
            bool market = b.BuyFromMarket;
            int open = b.OpenHour, close = b.CloseHour;
            var feeLine = new LineVm(s.Get("business.fee"), ctx.Fmt.PricePerKg(fee * sim.State.Market.PriceIndex), "businessFee", 1000 + b.Id);
            feeLine.Action = ActionVm.Checked(ctx, "fee", s.Get("business.change"), ctx.Fmt.PricePerKg(nextFee * sim.State.Market.PriceIndex), ActionKind.Secondary,
                at => new SetBusiness(at, id, open, close, nextFee, ownNow, market));
            vm.Lines.Add(feeLine);
            // Its wheat a day and buying at the market are on its Supply tab (spec 030 §3.5, US-268).
        }

        /// <summary>The mill's own wheat a day, Change cycling the presets (on its Supply tab).</summary>
        internal static void AddOwnDay(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            int oi = System.Array.IndexOf(OwnPresets, b.OwnPerDay);
            long nextOwn = OwnPresets[(oi + 1) % OwnPresets.Length];
            Fixed fee = b.Fee;
            bool market = b.BuyFromMarket;
            int open = b.OpenHour, close = b.CloseHour;
            var own = new LineVm(s.Get("business.ownDay", "good", s.Get(sim.Config.Game.Market.Goods[t.Input].NameKey).ToLowerInvariant()), ctx.Fmt.Kg(b.OwnPerDay), "businessOwn", id);
            own.Action = ActionVm.Checked(ctx, "own", s.Get("business.change"), ctx.Fmt.Kg(nextOwn), ActionKind.Secondary,
                at => new SetBusiness(at, id, open, close, fee, nextOwn, market));
            vm.Lines.Add(own);
        }

        /// <summary>Buy inputs at the market (wheat for the mill, atta for the bakery), yes or no.</summary>
        internal static void AddMarket(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            long id = b.Id;
            Fixed fee = b.Fee;
            long ownNow = b.OwnPerDay;
            bool market = b.BuyFromMarket;
            int open = b.OpenHour, close = b.CloseHour;
            var buy = new LineVm(s.Get(BusinessWords.Key(ctx, "business.market", t)), s.Get(market ? "business.yes" : "business.no"), "businessMarket", id);
            buy.Action = ActionVm.Checked(ctx, "market", s.Get(market ? "business.stopMarket" : "business.startMarket"), null, ActionKind.Secondary,
                at => new SetBusiness(at, id, open, close, fee, ownNow, !market));
            vm.Lines.Add(buy);
        }

        /// <summary>
        /// The day's mix (§3.9c): each product's kg a day, Change cycling what the shops buy, that and what the trader takes (for what
        /// keeps), half, and none.
        /// </summary>
        private static void AddMix(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            // A dairy in a large town: its mix asks for more than its worker has time for (ADR 0376). A recipe earlier in the list is made first.
            long[] makes = t.TakesMilk && !ManagerSheet.Sets(ctx, b) && Milk(sim, b) > BusinessRules.DayWork(sim, b) ? BusinessRules.MakesADay(sim, b) : null;
            int first = -1;
            foreach (int p in t.Products)
            {
                List<long> presets = MixPresets(sim, t, p, b.TileId);
                int at0 = presets.IndexOf(b.Mix[p]);
                long next = presets[(at0 + 1) % presets.Count];
                string good = sim.Config.Game.Market.Goods[p].Id;
                string value = ctx.Fmt.Kg(b.Mix[p]);
                if (t.TakesMilk && b.Mix[p] > 0) value = s.Get("business.mixMilk", "kg", value, "milk", ctx.Fmt.Litres(BusinessRules.MilkFor(t, Only(b.Mix, p))));
                var line = new LineVm(s.Get("business.mixDay", "good", s.Get(sim.Config.Game.Market.Goods[p].NameKey)), value, "recipeMix", BusinessWords.GoodId(id, p))
                    { Icon = good };
                if (makes != null && makes[p] < b.Mix[p])
                    line.Note = (makes[p] > 0 ? s.Get(b.Worker == WorkerKind.Founder ? "business.mixTimeYou" : "business.mixTime", "role", s.Get("business.role." + t.Worker), "kg", ctx.Fmt.Kg(makes[p]))
                        : s.Get(b.Worker == WorkerKind.Founder ? "business.mixNoTimeYou" : "business.mixNoTime", "role", s.Get("business.role." + t.Worker)))
                        + (first < 0 ? "" : " " + s.Get("business.mixFirst", "good", s.Get(sim.Config.Game.Market.Goods[first].NameKey)));
                if (first < 0 && b.Mix[p] > 0) first = p;
                line.Action = ActionVm.Checked(ctx, "mix:" + good, s.Get("business.change"), ctx.Fmt.Kg(next), ActionKind.Secondary, at => new SetMix(at, id, good, next));
                vm.Lines.Add(line);
            }
        }

        /// <summary>The milk a dairy could have a day: what it is set to take, with neighbours' or only your herd's.</summary>
        private static long Milk(Simulation sim, Business b)
        {
            long herd = 0;
            foreach (long ml in BusinessRules.HerdMilk(sim)) herd += ml;
            return b.BuyFromMarket ? b.OwnPerDay : System.Math.Min(b.OwnPerDay, herd);
        }

        /// <summary>The longest hours Settings offers.</summary>
        internal static int LongestDay() { int most = 0; foreach (int[] h in HourPresets) most = System.Math.Max(most, h[1] - h[0]); return most; }

        /// <summary>The dairy's milk a day (§3.9b): what the mix needs, half, a quarter; your milk first, then neighbours' if allowed.</summary>
        internal static void AddMilkADay(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            long id = b.Id, need = BusinessRules.MilkFor(t, b.Mix), work = BusinessRules.DayWork(ctx.Sim, b), takes = BusinessRules.MilkADay(ctx.Sim, b);
            // What each choice would take: two that come to the same (a full day's work) are one choice.
            var presets = new List<long>();
            foreach (long v in new[] { need, need / 2, need / 4 }) if (v > 0 && !presets.Exists(x => System.Math.Min(x, work) == System.Math.Min(v, work))) presets.Add(v);
            if (presets.Count == 0) presets.Add(0);
            int at0 = presets.FindIndex(x => System.Math.Min(x, work) == takes);
            long next = presets[(at0 + 1) % presets.Count];
            Fixed fee = b.Fee;
            bool market = b.BuyFromMarket;
            int open = b.OpenHour, close = b.CloseHour;
            var line = new LineVm(s.Get("business.milkADay"), ctx.Fmt.Litres(takes), "dairyMilkADay", id) { Icon = "milk" };
            if (b.OwnPerDay > work) line.Note = s.Get(b.Worker == WorkerKind.Founder ? "business.milkAllYou" : "business.milkAll", "role", s.Get("business.role." + t.Worker), "need", ctx.Fmt.Litres(need));
            line.Action = ActionVm.Checked(ctx, "milkADay", s.Get("business.change"), ctx.Fmt.Litres(System.Math.Min(next, work)), ActionKind.Secondary,
                at => new SetBusiness(at, id, open, close, fee, next, market));
            vm.Lines.Add(line);
        }

        /// <summary>A product's mix choices: what the shops buy, plus what the trader takes if he takes it, half the shops', none (the sweet shop: what it would sell).</summary>
        public static List<long> MixPresets(Simulation sim, BusinessTypeDef t, int good, int tile = -1)
        {
            if (t.Kind == ShopKind.Sweets)
            {
                long sell = ShopRules.ExpectedPerDay(sim, ShopKind.Sweets, good, tile < 0 ? ShopRules.Defs(sim).SquareTile : tile);
                var sweets = new List<long>();
                foreach (long v in new[] { sell, sell * 3 / 2, sell / 2, 0L }) if (!sweets.Contains(v)) sweets.Add(v);
                return sweets;
            }
            long shops = BusinessRules.ShopGramsPerDay(sim, t, good), trader = sim.Config.Game.Market.Region.TraderBuyPerDay(good);
            var list = new List<long>();
            foreach (long v in new[] { shops, shops + trader, shops / 2, 0L }) if (!list.Contains(v)) list.Add(v);
            return list;
        }

        /// <summary>The mix with only <paramref name="good"/>'s amount: what one product's row needs.</summary>
        private static long[] Only(long[] mix, int good)
        {
            var one = new long[mix.Length];
            one[good] = mix[good];
            return one;
        }

        private static void AddCash(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long id = b.Id;
            // Cash in and out (§3.2): your cash into the business, or its cash out to you.
            vm.Lines.Add(new LineVm(s.Get("business.yourCash"), ctx.Fmt.Coins(sim.State.Ledger.Cash), "cash")
                { Action = ActionVm.Open("putCash", s.Get("business.putCash"), new SheetRequest("BusinessCash", id, BusinessCashSheet.Put)) });
            vm.Lines.Add(new LineVm(s.Get(BusinessWords.Key(ctx, "business.cash", t)), ctx.Fmt.Coins(b.Ledger.Cash), "businessCash", id)
                { Action = ActionVm.Open("takeCash", s.Get("business.takeCash"), new SheetRequest("BusinessCash", id, BusinessCashSheet.Take)) });
        }

        private static void AddClose(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            long id = b.Id;
            vm.Lines.Add(new LineVm(s.Get("business.closeRow", "name", BusinessWords.InSentence(ctx, t)), null)
                { Action = ActionVm.Open("closeBusiness", s.Get("business.closeButton"), new SheetRequest("BusinessClose", id)) });
        }
    }
}
