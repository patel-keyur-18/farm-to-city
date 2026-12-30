using System.Collections.Generic;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Market;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The bus company's screens (spec 039 §3.6, §7, Preview 27, US-307): its market card, today's riders and its season, the roads it serves, the fare and another bus. A row's *Why?* is the
    /// <see cref="Why"/> source (the company or type × 100 plus the row).
    /// </summary>
    public static class BusSheets
    {
        public const string Why = "bus";

        public const int Price = 1, Driver = 2, Office = 3, Highway = 4, Homes = 5, Unpaved = 6, Trip = 7,
            Buses = 8, Drivers = 9, Riders = 10, Who = 11, Waiting = 12, Fares = 13, Diesel = 14, Near = 15, Workers = 16, Earned = 17, Paid = 18, LastEarned = 19,
            Fare = 20, Buy = 21, Road = 30;

        private static string Coins(ViewContext ctx, long amount) { return ctx.Fmt.Coins(amount); }

        private static int Count(long n) { return (int)n; }

        // ---- before you spend ----

        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusCompanyDef d = t.Bus;
            long id = type * 100L;
            vm.Lines.Add(new LineVm(s.Get("bus.price"), Coins(ctx, MarketRules.Indexed(sim, t.EquipmentValue)), Why, id + Price) { Icon = "bus", Note = s.Get("bus.priceNote", "seats", ctx.Fmt.Integer(d.Seats), "trips", ctx.Fmt.Integer(d.TripsPerBus)) });
            vm.Lines.Add(new LineVm(s.Get("bus.driver"), s.Get("truck.season", "coins", Coins(ctx, CrewRules.PostWage(sim, t))), Why, id + Driver) { Icon = "person_hand_m", Note = s.Get("truck.driverNote") });
            vm.Lines.Add(new LineVm(s.Get("bus.office"), Coins(ctx, MarketRules.Indexed(sim, t.BuildingValue)), Why, id + Office) { Icon = "bus_company", Note = s.Get("bus.officeNote") });
            vm.Lines.Add(new LineVm(s.Get("bus.highway"), s.Get("bus.aDay", "n", ctx.Fmt.Integer(d.HighwayRiders)), Why, id + Highway) { Icon = "road", Note = s.Get("bus.highwayNote") });
            BusRules.Riders r = BusRules.Demand(sim, BusRules.DefaultRoads(sim, 1));
            vm.Lines.Add(new LineVm(s.Get("bus.homes"), s.Get("bus.about", "n", ctx.Fmt.Integer(Count(r.Yours + r.OldVillage))), Why, id + Homes) { Icon = "population", Note = s.Get("bus.homesNote") });
            vm.Lines.Add(new LineVm(s.Get("bus.unpaved"), ctx.Fmt.Percent(RoadWayRules.ConditionDef(sim, RoadCondition.Gravel).Bus), Why, id + Unpaved) { Icon = "road", Note = s.Get("bus.unpavedNote"), NoteTone = Tone.Warn });
            vm.Lines.Add(new LineVm(s.Get("bus.trip"), Coins(ctx, MarketRules.Indexed(sim, d.DieselPerTrip)), Why, id + Trip) { Icon = "coin", Note = s.Get("bus.tripNote") });
            vm.Actions.Add(ActionVm.Open("plan", s.Get("research.plan"), new SheetRequest("BusinessPlan", type, "hire")));
            return vm;
        }

        // ---- the sheet ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusCompanyDef d = t.Bus;
            BusState k = b.Bus;
            long id = b.Id * 100;
            int buses = BusRules.Buses(sim, b);
            bool open = b.Status == BusinessStatus.Open, paid = CrewRules.Paid(sim, b), building = b.Status == BusinessStatus.Building;
            vm.Lines.Add(new LineVm(s.Get("bus.buses"), building ? s.Get("mill.workersOpens") : s.Get("truck.working", "n", ctx.Fmt.Integer(paid ? buses : 0), "of", ctx.Fmt.Integer(buses)), Why, id + Buses)
                { Icon = "bus", Note = paid || building ? s.Get("truck.onDrivers") : s.Get("bus.unpaid"), NoteTone = paid || building ? Tone.Plain : Tone.Warn });
            int town = b.Crewed.Members.Count;
            vm.Lines.Add(new LineVm(s.Get("truck.drivers"), s.Get("truck.of", "n", ctx.Fmt.Integer(paid ? buses : 0), "of", ctx.Fmt.Integer(buses)), Why, id + Drivers)
                { Icon = "population", Note = paid ? s.Get("truck.driversNote", "town", ctx.Fmt.Integer(town), "out", ctx.Fmt.Integer(buses - town)) : null });
            if (!open) return;
            BusRules.Day(sim, buses, k.Roads, k.Fare, out long wanting, out long riding, out long trips);
            BusRules.Riders r = BusRules.Demand(sim, k.Roads);
            long fare = MarketRules.Indexed(sim, d.Fares[k.Fare]);
            vm.Lines.Add(LineVm.Header(s.Get(MarketRules.HourOfDay(sim) >= t.CloseHour ? "bus.todayDone" : "bus.today", "hour", ctx.Fmt.Integer(t.CloseHour))));
            vm.Lines.Add(new LineVm(s.Get("bus.riders"), s.Get("bus.ofSeats", "n", ctx.Fmt.Integer(Count(riding)), "of", ctx.Fmt.Integer(Count(trips * d.Seats))), Why, id + Riders)
                { Icon = "population", Note = s.Get("bus.ridersNote", "trips", ctx.Fmt.Integer(Count(trips)), "seats", ctx.Fmt.Integer(d.Seats)) });
            vm.Lines.Add(new LineVm(s.Get("bus.who"), s.Get("bus.rides", "n", ctx.Fmt.Integer(Count(r.Total))), Why, id + Who)
                { Icon = "road", Note = s.Get("bus.whoNote", "highway", ctx.Fmt.Integer(Count(r.Highway)), "yours", ctx.Fmt.Integer(Count(r.Yours)), "old", ctx.Fmt.Integer(Count(r.OldVillage)), "workers", ctx.Fmt.Integer(Count(r.Workers))) });
            if (wanting > riding) vm.Lines.Add(new LineVm(s.Get("bus.waiting"), ctx.Fmt.Integer(Count(wanting - riding)), Why, id + Waiting) { Icon = "person_hand_m", Note = s.Get("bus.waitingNote"), NoteTone = Tone.Warn });
            vm.Lines.Add(new LineVm(s.Get("bus.fares"), Coins(ctx, riding * fare), Why, id + Fares) { Icon = "coin", Note = s.Get("bus.faresNote", "n", ctx.Fmt.Integer(Count(riding)), "fare", Coins(ctx, fare)) });
            vm.Lines.Add(new LineVm(s.Get("truck.diesel"), "−" + Coins(ctx, trips * MarketRules.Indexed(sim, d.DieselPerTrip)), Why, id + Diesel)
                { Icon = "coin", Note = s.Get("bus.dieselNote", "trips", ctx.Fmt.Integer(Count(trips)), "coins", Coins(ctx, MarketRules.Indexed(sim, d.DieselPerTrip))) });

            vm.Lines.Add(LineVm.Header(s.Get("bus.town")));
            int homes = 0, families = 0;
            if (sim.State.Citizens != null)
                foreach (Sim.Core.People.Household x in sim.State.Citizens.Households)
                {
                    Sim.Core.Land.Building home = x.Away ? null : sim.State.Land.FindBuilding(x.HomeId);
                    if (home != null && BusRules.Near(sim, home.TileId)) homes++;
                    if (BusRules.Happiness(sim, x) > 0) families++;
                }
            vm.Lines.Add(new LineVm(s.Get("bus.near"), s.Get("bus.homesCount", "n", ctx.Fmt.Integer(homes)), Why, id + Near) { Icon = "population", Note = s.Get("bus.nearNote", "value", ctx.Fmt.Percent(d.LandValue)) });
            vm.Lines.Add(new LineVm(s.Get("bus.workers"), s.Get("bus.families", "n", ctx.Fmt.Integer(families)), Why, id + Workers)
                { Icon = "happiness", Note = s.Get("bus.workersNote", "m", ctx.Fmt.Integer(d.FarMetres), "points", ctx.Fmt.Integer(d.CommuterHappiness)) });

            vm.Lines.Add(LineVm.Header(s.Get("truck.thisSeason")));
            vm.Lines.Add(new LineVm(s.Get("truck.earned"), Coins(ctx, k.Earned), Why, id + Earned) { Icon = "coin", Note = s.Get("bus.lastEarned", "coins", Coins(ctx, k.LastEarned)) });
            vm.Lines.Add(new LineVm(s.Get("truck.paidDiesel"), "−" + Coins(ctx, k.Cost), Why, id + Paid) { Icon = "coin" });
        }

        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            BusCompanyDef d = t.Bus;
            BusState k = b.Bus;
            long id = b.Id * 100, bid = b.Id;
            int buses = BusRules.Buses(sim, b), max = BusRules.MaxRoads(sim, buses), ticked = BusRules.Ticked(k.Roads);
            var roads = RoadWayRules.Def(sim);
            vm.Lines.Add(LineVm.Header(s.Get("bus.roadsHeader", "n", ctx.Fmt.Integer(max))));
            for (int i = 0; i < RoadWayRules.Count(sim); i++)
            {
                bool on = BusRules.Has(k.Roads, i);
                int next = on ? k.Roads & ~(1 << i) : k.Roads | 1 << i;
                bool paved = RoadWayRules.Paved(sim, i);
                string condition = s.Get(paved ? "bus.road." + RoadWayRules.Condition(sim, i).ToString().ToLowerInvariant() : "bus.road.gravel", "pct",
                    ctx.Fmt.Percent(RoadWayRules.BusFactor(sim, i) * TrafficRules.Bus(sim, i)));
                if (TrafficRules.Step(sim, i) == TrafficRules.Jammed) condition = s.Get("traffic.busJammed", "condition", condition);
                BusRules.Riders alone = BusRules.Demand(sim, k.Roads | 1 << i), without = BusRules.Demand(sim, k.Roads & ~(1 << i));
                long adds = System.Math.Max(0, alone.Total - without.Total - (ticked == (on ? 1 : 0) ? d.HighwayRiders : 0)); // the travellers come with any road
                var line = new LineVm(s.Get(roads.Roads[i].NameKey), on ? s.Get("bus.tripsValue", "n", ctx.Fmt.Integer(d.TripsPerBus * buses / ticked)) : null, Why, id + Road + i)
                {
                    Icon = "road",
                    Note = roads.Roads[i].Id == d.EstateRoad ? s.Get("bus.roadEstate", "condition", condition, "n", ctx.Fmt.Integer(Count(BusRules.Demand(sim, k.Roads | 1 << i).Workers)))
                        : s.Get(adds > 0 ? "bus.roadAdds" : "bus.roadNone", "condition", condition, "n", ctx.Fmt.Integer(Count(adds))),
                    NoteTone = paved ? Tone.Plain : Tone.Warn,
                };
                string label = s.Get(on ? "bus.stop" : "bus.serve");
                string blocked = !on && !BusRules.Laid(sim, i) ? ctx.Reject(Sim.Core.Commands.RejectReason.RoadNotBuilt) : !on && ticked >= max ? s.Get("bus.full", "n", ctx.Fmt.Integer(max)) : on && ticked == 1 ? s.Get("bus.lastRoad") : null;
                line.Action = blocked != null
                    ? new ActionVm("road:" + i, label, null, on ? ActionKind.Secondary : ActionKind.Primary, false, blocked, null, null)
                    : ActionVm.Checked(ctx, "road:" + i, label, null, on ? ActionKind.Secondary : ActionKind.Primary, at => new SetBusRoads(at, next));
                vm.Lines.Add(line);
            }

            vm.Lines.Add(LineVm.Header(s.Get("bus.fareHeader")));
            vm.Lines.Add(new LineVm(s.Get("bus.fare"), Coins(ctx, MarketRules.Indexed(sim, d.Fares[k.Fare])), Why, id + Fare) { Icon = "coin", Note = s.Get("bus.fareNote") });
            var buttons = new List<ActionVm>();
            for (int i = 0; i < d.Fares.Count; i++)
            {
                int preset = i;
                var a = ActionVm.Checked(ctx, "fare:" + i, Coins(ctx, MarketRules.Indexed(sim, d.Fares[i])), s.Get("bus.fareRiders", "pct", ctx.Fmt.Percent(d.RiderShare[i])), ActionKind.Secondary, at => new SetBusFare(at, preset));
                a.Chosen = i == k.Fare;
                buttons.Add(a);
            }
            vm.Lines.Add(new LineVm(null, null) { Buttons = buttons });

            vm.Lines.Add(LineVm.Header(s.Get("truck.fleet")));
            var count = new LineVm(s.Get("bus.buses"), s.Get("truck.of", "n", ctx.Fmt.Integer(buses), "of", ctx.Fmt.Integer(t.Crew.Sizes.Count)), Why, id + Buses) { Icon = "bus", Note = s.Get("bus.fleetNote", "hours", ctx.Fmt.Integer(t.BuildHours)) };
            if (b.Crewed.NextSize >= 0) count.Note = s.Get("bus.coming");
            vm.Lines.Add(count);
            int size = b.Crewed.Size + 1;
            if (size < t.Crew.Sizes.Count && b.Crewed.NextSize < 0)
            {
                var buy = new LineVm(s.Get("bus.buy"), null, Why, id + Buy)
                    { Icon = "bus", Note = s.Get("truck.buyNote", "price", Coins(ctx, MarketRules.Indexed(sim, t.EquipmentValue)), "wage", Coins(ctx, CrewRules.PostWage(sim, t))) };
                buy.Action = ActionVm.Checked(ctx, "buyBus", s.Get("truck.buyIt"), null, ActionKind.Primary, at => new EnlargeBusiness(at, bid, size));
                vm.Lines.Add(buy);
            }
        }

        /// <summary>The buy-a-bus card (ConfirmCards): what it costs and the wage it adds.</summary>
        internal static void BuyCard(ViewContext ctx, ConfirmCardVm vm, Simulation sim, Simulation after, EnlargeBusiness c)
        {
            var s = ctx.Strings;
            Business b = sim.State.Businesses.Find(c.BusinessId);
            BusinessTypeDef t = BusinessRules.TypeOf(sim, b);
            vm.Title = s.Get("bus.buyTitle");
            vm.Subtitle = BusinessWords.Name(ctx, t);
            vm.Rows.Add(new ConfirmRowVm(s.Get("bus.buy"), ctx.Fmt.Coins(sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mill.crewWage"), s.Get("mill.crewWageChange", "from", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, b.Crewed.Size)), "to", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, c.Size)))));
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            Business b = row >= Buses && row < Road ? sim.State.Businesses?.Find(id / 100) : row >= Road ? sim.State.Businesses?.Find(id / 100) : null;
            BusinessTypeDef t = b != null ? BusinessRules.TypeOf(sim, b) : null;
            if (t == null) foreach (BusinessTypeDef x in BusinessRules.Defs(sim).Types) if (x.IsBus) { t = x; break; }
            BusCompanyDef d = t.Bus;
            string key;
            switch (row)
            {
                case Price: key = "price"; break;
                case Driver: case Drivers: key = "driver"; break;
                case Office: key = "office"; break;
                case Highway: case Who: key = "riders"; break;
                case Homes: case Near: key = "reach"; break;
                case Unpaved: key = "unpaved"; break;
                case Trip: case Diesel: case Paid: key = "trip"; break;
                case Buses: case Buy: key = "fleet"; break;
                case Riders: case Waiting: key = "seats"; break;
                case Fares: case Fare: key = "fare"; break;
                case Workers: key = "workers"; break;
                case Earned: case LastEarned: key = "earned"; break;
                default: key = "road"; break;
            }
            long price = MarketRules.Indexed(sim, d.Fares[b?.Bus?.Fare ?? d.DefaultFare]);
            var vm = new WhyVm { Title = s.Get("why.bus." + key + ".title"), Value = "" };
            vm.Rows.Add(new WhyRowVm(s.Get("why.bus." + key + ".text",
                "seats", ctx.Fmt.Integer(d.Seats), "trips", ctx.Fmt.Integer(d.TripsPerBus), "min", ctx.Fmt.Integer(d.MinTripsPerRoad), "from", ctx.Fmt.Integer(t.OpenHour), "to", ctx.Fmt.Integer(t.CloseHour),
                "price", Coins(ctx, MarketRules.Indexed(sim, t.EquipmentValue)), "office", Coins(ctx, MarketRules.Indexed(sim, t.BuildingValue)), "wage", Coins(ctx, CrewRules.PostWage(sim, t)),
                "diesel", Coins(ctx, MarketRules.Indexed(sim, d.DieselPerTrip)), "highway", ctx.Fmt.Integer(d.HighwayRiders), "fare", Coins(ctx, price), "reach", ctx.Fmt.Integer(d.ReachMetres / 100),
                "m", ctx.Fmt.Integer(d.FarMetres), "points", ctx.Fmt.Integer(d.CommuterHappiness), "value", ctx.Fmt.Percent(d.LandValue),
                "gravel", ctx.Fmt.Percent(RoadWayRules.ConditionDef(sim, RoadCondition.Gravel).Bus)), null));
            return vm;
        }
    }
}
