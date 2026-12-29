using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The truck company's screens and the Haulage rows (spec 039 §3.4, §3.5, §7, Preview 26, US-161): its research card, today's legs and its season, the town rate and another truck, and what
    /// your mill, kiln or firm pays to have its goods carried. A row's *Why?* is the <see cref="Why"/> source (the company or type × 100 plus the row) or <see cref="Haul"/> (the business).
    /// </summary>
    public static class TruckSheets
    {
        public const string Why = "fleet", Haul = "haul";

        public const int Price = 1, Driver = 2, Outside = 3, Town = 4, LegCost = 5, Plot = 6, Takes = 7, Costs = 8, Profit = 9, PutIn = 10,
            Trucks = 11, Drivers = 12, OwnLoads = 13, TownToday = 14, OutsideToday = 15, DieselToday = 16, Earned = 17, Saved = 18, Mandi = 19,
            Rate = 20, Buy = 21, First = 22, Diesel = 23, LastEarned = 24;

        public const int HaulSeason = 1, HaulRoute = 2, HaulLast = 3;

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(amount); }

        // ---- before you spend ----

        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TruckCompanyDef d = t.Truck;
            long id = type * 100L, usual = MarketRules.Indexed(sim, d.Rates[d.DefaultRate]);
            vm.Lines.Add(new LineVm(s.Get("truck.price"), Coins(ctx, MarketRules.Indexed(sim, t.EquipmentValue)), Why, id + Price) { Icon = "truck", Note = s.Get("truck.priceNote", "kg", ctx.Fmt.Kg(d.LoadGrams), "from", ctx.Fmt.Integer(t.OpenHour), "to", ctx.Fmt.Integer(t.CloseHour)) });
            vm.Lines.Add(new LineVm(s.Get("truck.driver"), s.Get("truck.season", "coins", Coins(ctx, CrewRules.PostWage(sim, t))), Why, id + Driver) { Icon = "person_hand_m", Note = s.Get("truck.driverNote") });
            vm.Lines.Add(new LineVm(s.Get("truck.outside"), s.Get("truck.aLeg", "coins", Coins(ctx, MarketRules.Indexed(sim, d.OutsideRate))), Why, id + Outside) { Icon = "coin", Note = s.Get("truck.outsideNote") });
            vm.Lines.Add(new LineVm(s.Get("truck.town"), s.Get("truck.upTo", "n", ctx.Fmt.Integer(d.TownLegs[0])), Why, id + Town) { Icon = "population", Note = s.Get("truck.townNote", "n", ctx.Fmt.Integer(d.TownLegs[d.DefaultRate]), "rate", Coins(ctx, usual)) });
            vm.Lines.Add(new LineVm(s.Get("truck.legCost"), Coins(ctx, MarketRules.Indexed(sim, d.LegCost)), Why, id + LegCost) { Icon = "coin", Note = s.Get("truck.legCostNote") });
            vm.Lines.Add(new LineVm(s.Get("truck.plot"), s.Get("truck.plotValue"), Why, id + Plot) { Icon = "field", Note = s.Get("truck.plotNote") });
            BusinessRules.Projection p = BusinessRules.Projected(sim, t, false, t.OwnPerDay, t.Fee, 0, null, -1, -1, 0);
            vm.Lines.Add(LineVm.Header(s.Get("truck.ahead")));
            vm.Lines.Add(new LineVm(s.Get("truck.takes"), Coins(ctx, p.Sales), Why, id + Takes) { Icon = "coin", Note = s.Get("truck.takesNote") });
            vm.Lines.Add(new LineVm(s.Get("truck.costs"), "−" + Coins(ctx, p.Costs), Why, id + Costs) { Icon = "coin", Note = s.Get(p.Rent > 0 ? "truck.costsNoteRent" : "truck.costsNote", "rent", Coins(ctx, p.Rent), "wage", Coins(ctx, p.Wage), "diesel", Coins(ctx, p.Power), "repairs", Coins(ctx, p.Repairs), "wear", Coins(ctx, p.Depreciation)) });
            vm.Lines.Add(new LineVm(s.Get("truck.profit"), Coins(ctx, p.Profit), Why, id + Profit) { Icon = "coin", Note = p.Profit > 0 ? s.Get("truck.profitNote", "seasons", ctx.Fmt.Integer((p.Cost + p.Profit - 1) / p.Profit)) : s.Get("truck.lossNote"), NoteTone = p.Profit > 0 ? Tone.Good : Tone.Warn });
            vm.Lines.Add(new LineVm(s.Get("truck.putIn"), Coins(ctx, p.CashNeeded), Why, id + PutIn) { Icon = "coin", Note = s.Get("truck.putInNote", "depot", Coins(ctx, MarketRules.Indexed(sim, t.BuildingValue)), "truck", Coins(ctx, MarketRules.Indexed(sim, t.EquipmentValue)), "wage", Coins(ctx, p.Wage)) });
            vm.Actions.Add(ActionVm.Open("plan", s.Get("research.plan"), new SheetRequest("BusinessPlan", type, "hire")));
            return vm;
        }

        // ---- the sheet ----

        /// <summary>The day's legs as they stand: your loads' so far, and what the town's and outside hauls will take of the rest at its close.</summary>
        private static void Day(Simulation sim, Business b, out int own, out int town, out int outside, out bool done)
        {
            int capacity = TruckRules.LegsADay(sim, b);
            long today = sim.State.Clock.SimTime / 86_400;
            own = b.Trucks.Day == today ? b.Trucks.LegsToday : 0;
            done = MarketRules.HourOfDay(sim) >= BusinessRules.TypeOf(sim, b).CloseHour;
            town = System.Math.Min(capacity - own, TruckRules.TownLegs(sim, b));
            outside = capacity - own - town;
        }

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TruckState k = b.Trucks;
            long id = b.Id * 100;
            int trucks = TruckRules.Trucks(sim, b);
            bool open = b.Status == BusinessStatus.Open, paid = CrewRules.Paid(sim, b), building = b.Status == BusinessStatus.Building;
            vm.Lines.Add(new LineVm(s.Get("truck.trucks"), building ? s.Get("mill.workersOpens") : s.Get("truck.working", "n", ctx.Fmt.Integer(paid ? trucks : 0), "of", ctx.Fmt.Integer(trucks)), Why, id + Trucks)
                { Icon = "truck", Note = paid || building ? s.Get("truck.onDrivers") : s.Get("truck.unpaid"), NoteTone = paid || building ? Tone.Plain : Tone.Warn });
            int town = b.Crewed.Members.Count;
            vm.Lines.Add(new LineVm(s.Get("truck.drivers"), s.Get("truck.of", "n", ctx.Fmt.Integer(paid ? trucks : 0), "of", ctx.Fmt.Integer(trucks)), Why, id + Drivers)
                { Icon = "population", Note = paid ? s.Get("truck.driversNote", "town", ctx.Fmt.Integer(town), "out", ctx.Fmt.Integer(trucks - town)) : null });
            if (!open) return;
            Day(sim, b, out int own, out int townLegs, out int outside, out bool done);
            long townPay = townLegs * TruckRules.TownRate(sim, b), outsidePay = outside * MarketRules.Indexed(sim, t.Truck.OutsideRate), diesel = TruckRules.LegsADay(sim, b) * TruckRules.LegCost(sim, b);
            vm.Lines.Add(LineVm.Header(s.Get(done ? "truck.todayDone" : "truck.today", "n", ctx.Fmt.Integer(TruckRules.LegsADay(sim, b)), "hour", ctx.Fmt.Integer(t.CloseHour))));
            vm.Lines.Add(new LineVm(s.Get("truck.own"), s.Get("truck.legs", "n", ctx.Fmt.Integer(own)), Why, id + OwnLoads) { Icon = "sack", Note = s.Get("truck.ownNote") });
            vm.Lines.Add(new LineVm(s.Get("truck.town"), s.Get("truck.legsCoins", "n", ctx.Fmt.Integer(townLegs), "coins", Coins(ctx, townPay)), Why, id + TownToday) { Icon = "population", Note = s.Get("truck.townAt", "rate", Coins(ctx, TruckRules.TownRate(sim, b))) });
            vm.Lines.Add(new LineVm(s.Get("truck.outside"), s.Get("truck.legsCoins", "n", ctx.Fmt.Integer(outside), "coins", Coins(ctx, outsidePay)), Why, id + OutsideToday) { Icon = "coin" });
            vm.Lines.Add(new LineVm(s.Get("truck.diesel"), "−" + Coins(ctx, diesel), Why, id + DieselToday) { Icon = "coin", Note = s.Get("truck.dieselNote", "legs", ctx.Fmt.Integer(TruckRules.LegsADay(sim, b)), "coins", Coins(ctx, TruckRules.LegCost(sim, b))) });
            vm.Lines.Add(LineVm.Header(s.Get("truck.thisSeason")));
            long earned = k.Earned[TruckState.Own] + k.Earned[TruckState.Town] + k.Earned[TruckState.Outside];
            vm.Lines.Add(new LineVm(s.Get("truck.earned"), Coins(ctx, earned), Why, id + Earned) { Icon = "coin", Note = s.Get("truck.earnedNote", "own", Coins(ctx, k.Earned[TruckState.Own]), "town", Coins(ctx, k.Earned[TruckState.Town]), "outside", Coins(ctx, k.Earned[TruckState.Outside])) });
            vm.Lines.Add(new LineVm(s.Get("truck.paidDiesel"), "−" + Coins(ctx, k.Cost), Why, id + Diesel) { Icon = "coin" });
            long saved = 0;
            foreach (Business other in sim.State.Businesses.Businesses) if (other.Haul != null) saved += other.Haul.Saved;
            vm.Lines.Add(new LineVm(s.Get("truck.saved"), Coins(ctx, saved), Why, id + Saved) { Icon = "coin", Note = s.Get("truck.savedNote") });
            vm.Lines.Add(new LineVm(s.Get("truck.mandi"), s.Get("truck.mandiValue", "coins", Coins(ctx, k.MandiSaved)), Why, id + Mandi) { Icon = "cart", Note = s.Get("truck.mandiNote", "n", ctx.Fmt.Integer(k.MandiLoads)) });
            vm.Lines.Add(LineVm.Header(s.Get("truck.lastSeason")));
            vm.Lines.Add(new LineVm(s.Get("truck.earned"), Coins(ctx, k.LastEarned[TruckState.Own] + k.LastEarned[TruckState.Town] + k.LastEarned[TruckState.Outside]), Why, id + LastEarned) { Icon = "coin", Note = s.Get("truck.lastDiesel", "coins", Coins(ctx, k.LastCost)) });
        }

        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            TruckCompanyDef d = t.Truck;
            long id = b.Id * 100;
            int rate = b.Trucks.Rate;
            vm.Lines.Add(LineVm.Header(s.Get("truck.rateHeader")));
            vm.Lines.Add(new LineVm(s.Get("truck.rate"), Coins(ctx, TruckRules.TownRate(sim, b)), Why, id + Rate)
                { Icon = "coin", Note = s.Get("truck.rateNote", "n", ctx.Fmt.Integer(TruckRules.TownLegs(sim, b)), "extra", Coins(ctx, TruckRules.TownLegs(sim, b) * (TruckRules.TownRate(sim, b) - MarketRules.Indexed(sim, d.OutsideRate)))) });
            var buttons = new List<ActionVm>();
            for (int i = 0; i < d.Rates.Count; i++)
            {
                int preset = i;
                var a = ActionVm.Checked(ctx, "rate:" + i, Coins(ctx, MarketRules.Indexed(sim, d.Rates[i])), s.Get("truck.rateLegs", "n", ctx.Fmt.Integer(d.TownLegs[i])), ActionKind.Secondary, at => new SetTruckRate(at, preset));
                a.Chosen = i == rate;
                buttons.Add(a);
            }
            vm.Lines.Add(new LineVm(null, null) { Buttons = buttons });
            vm.Lines.Add(LineVm.Header(s.Get("truck.fleet")));
            var count = new LineVm(s.Get("truck.trucks"), s.Get("truck.of", "n", ctx.Fmt.Integer(TruckRules.Trucks(sim, b)), "of", ctx.Fmt.Integer(t.Crew.Sizes.Count)), Why, id + Trucks) { Icon = "truck", Note = s.Get("truck.fleetNote", "hours", ctx.Fmt.Integer(t.BuildHours)) };
            if (b.Crewed.NextSize >= 0) count.Note = s.Get("truck.coming");
            vm.Lines.Add(count);
            int next = b.Crewed.Size + 1;
            if (next < t.Crew.Sizes.Count && b.Crewed.NextSize < 0)
            {
                long bid = b.Id;
                var buy = new LineVm(s.Get("truck.buy"), null, Why, id + Buy)
                    { Icon = "truck", Note = s.Get("truck.buyNote", "price", Coins(ctx, MarketRules.Indexed(sim, t.EquipmentValue)), "wage", Coins(ctx, CrewRules.PostWage(sim, t))) };
                buy.Action = ActionVm.Checked(ctx, "buyTruck", s.Get("truck.buyIt"), null, ActionKind.Primary, at => new EnlargeBusiness(at, bid, next));
                vm.Lines.Add(buy);
            }
            vm.Lines.Add(LineVm.Header(s.Get("truck.yourLoads")));
            vm.Lines.Add(new LineVm(s.Get("truck.first"), s.Get("truck.firstValue", "pct", ctx.Fmt.Percent(HaulageRules.Def(sim).OwnShare)), Why, id + First) { Icon = "sack", Note = s.Get("truck.firstNote", "rate", ctx.Fmt.Decimal2(HaulageRules.Def(sim).RatePerKg * HaulageRules.Def(sim).OwnShare)) });
        }

        /// <summary>The one row a buy-a-truck card shows: what it costs and the wage it adds (ConfirmCards).</summary>
        internal static void BuyCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, EnlargeBusiness c)
        {
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(c.BusinessId);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            vm.Title = s.Get("truck.buyTitle");
            vm.Subtitle = BusinessWords.Name(ctx, t);
            vm.Rows.Add(new ConfirmRowVm(s.Get("truck.buy"), ctx.Fmt.Coins(sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mill.crewWage"), s.Get("mill.crewWageChange", "from", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, b.Crewed.Size)), "to", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, c.Size)))));
        }

        // ---- the Haulage rows of a business that moves bulk ----

        /// <summary>What the road adds to a trip over a paved one: "+100%", or "nothing".</summary>
        internal static string Extra(ViewContext ctx, Fixed factor) { return factor > Fixed.One ? "+" + ctx.Fmt.Percent(factor - Fixed.One) : ctx.Strings.Get("haul.routeNone"); }

        internal static void AddHaulage(ViewContext ctx, SheetVm vm, Business b)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            if (!HaulageRules.On(sim) || b.Status != BusinessStatus.Open) return;
            HaulState h = b.Haul;
            long id = b.Id * 100;
            vm.Lines.Add(LineVm.Header(s.Get("haul.header")));
            vm.Lines.Add(new LineVm(s.Get("haul.season"), h == null || h.Paid == 0 ? Coins(ctx, 0) : "−" + Coins(ctx, h.Paid), Haul, id + HaulSeason)
                { Icon = "truck", Note = h == null || h.Grams == 0 ? s.Get("haul.none") : s.Get(h.Saved > 0 ? "haul.noteSaved" : "haul.note", "kg", ctx.Fmt.Kg(h.Grams), "saved", Coins(ctx, h.Saved)) });
            vm.Lines.Add(new LineVm(s.Get("haul.route"), Extra(ctx, HaulageRules.RouteFactor(sim, b.TileId)), Haul, id + HaulRoute) { Icon = "road", Note = RouteNames(ctx, b) });
            if (h != null && h.LastGrams > 0) vm.Lines.Add(new LineVm(s.Get("haul.last"), "−" + Coins(ctx, h.LastPaid), Haul, id + HaulLast) { Icon = "truck" });
        }

        private static string RouteNames(ViewContext ctx, Business b)
        {
            Simulation sim = ctx.Sim;
            var names = new List<string>();
            foreach (int tile in HaulageRules.Route(sim, b.TileId))
            {
                int road = RoadWayRules.OfTile(sim, tile);
                if (road < 0) continue;
                string name = ctx.Strings.Get(RoadWayRules.Def(sim).Roads[road].NameKey);
                if (TrafficRules.Step(sim, road) == TrafficRules.Jammed) name = ctx.Strings.Get("haul.jammed", "road", name); // spec 053 §3.5
                if (!names.Contains(name)) names.Add(name);
            }
            return names.Count == 0 ? ctx.Strings.Get("haul.highway") : string.Join(", ", names);
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            long param = id / 100;
            Business b = row >= Trucks ? sim.State.Businesses?.Find(param) : null;
            BusinessTypeDef t = b != null ? BusinessRules.TypeOf(sim, b) : null;
            if (t == null) foreach (BusinessTypeDef x in BusinessRules.Defs(sim).Types) if (x.IsTruck) { t = x; break; }
            TruckCompanyDef d = t.Truck;
            string key;
            switch (row)
            {
                case Price: key = "price"; break;
                case Driver: case Drivers: key = "driver"; break;
                case Outside: case OutsideToday: key = "outside"; break;
                case Town: case TownToday: case Rate: key = "town"; break;
                case LegCost: case DieselToday: case Diesel: key = "legCost"; break;
                case Plot: key = "plot"; break;
                case Takes: key = "takes"; break;
                case Costs: key = "costs"; break;
                case Profit: key = "profit"; break;
                case PutIn: key = "putIn"; break;
                case Trucks: case Buy: key = "fleet"; break;
                case OwnLoads: case First: key = "own"; break;
                case Earned: case LastEarned: key = "earned"; break;
                case Saved: key = "saved"; break;
                default: key = "mandi"; break;
            }
            var vm = new WhyVm { Title = s.Get("why.truck." + key + ".title"), Value = "" };
            vm.Rows.Add(new WhyRowVm(s.Get("why.truck." + key + ".text",
                "load", ctx.Fmt.Kg(d.LoadGrams), "from", ctx.Fmt.Integer(t.OpenHour), "to", ctx.Fmt.Integer(t.CloseHour), "legs", ctx.Fmt.Integer(d.LegsPerTruckDay),
                "price", Coins(ctx, MarketRules.Indexed(sim, t.EquipmentValue)), "wage", Coins(ctx, CrewRules.PostWage(sim, t)), "outside", Coins(ctx, MarketRules.Indexed(sim, d.OutsideRate)),
                "leg", Coins(ctx, MarketRules.Indexed(sim, d.LegCost)), "r0", Coins(ctx, MarketRules.Indexed(sim, d.Rates[0])), "r1", Coins(ctx, MarketRules.Indexed(sim, d.Rates[1])),
                "r2", Coins(ctx, MarketRules.Indexed(sim, d.Rates[2])), "r3", Coins(ctx, MarketRules.Indexed(sim, d.Rates[3])),
                "l0", ctx.Fmt.Integer(d.TownLegs[0]), "l1", ctx.Fmt.Integer(d.TownLegs[1]), "l2", ctx.Fmt.Integer(d.TownLegs[2]), "l3", ctx.Fmt.Integer(d.TownLegs[3]),
                "own", ctx.Fmt.Decimal2(HaulageRules.Def(sim).RatePerKg * HaulageRules.Def(sim).OwnShare), "hired", ctx.Fmt.Decimal2(HaulageRules.Def(sim).RatePerKg),
                "mandiLoad", ctx.Fmt.Kg(d.MandiLoadGrams), "hire", Coins(ctx, MarketRules.Indexed(sim, sim.Config.Game.Market.Mandi.CartHirePerTrip))), null));
            return vm;
        }

        internal static WhyVm WhyHaul(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            Business b = sim.State.Businesses?.Find(id / 100);
            HaulageDef d = HaulageRules.Def(sim);
            Fixed factor = b == null ? Fixed.One : HaulageRules.RouteFactor(sim, b.TileId);
            var vm = new WhyVm { Title = s.Get(row == HaulRoute ? "why.haul.route.title" : "why.haul.title"), Value = row == HaulRoute ? TruckSheets.Extra(ctx, factor) : Coins(ctx, b?.Haul == null ? 0 : row == HaulLast ? b.Haul.LastPaid : b.Haul.Paid) };
            vm.Rows.Add(new WhyRowVm(s.Get(row == HaulRoute ? "why.haul.route.text" : "why.haul.text", "hired", ctx.Fmt.Decimal2(d.RatePerKg), "own", ctx.Fmt.Decimal2(d.RatePerKg * d.OwnShare), "factor", ctx.Fmt.Percent(factor),
                "brick", ctx.Fmt.Kg(d.BrickGrams), "mason", Coins(ctx, MarketRules.Indexed(sim, d.PerMasonDay))), null));
            return vm;
        }
    }
}
