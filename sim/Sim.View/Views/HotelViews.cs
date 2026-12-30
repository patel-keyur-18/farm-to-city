using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.View.Views
{
    /// <summary>
    /// The hotel's screens (spec 043 §3.4, Preview 49, US-319, ADR 0284): who passes through and a row for each size, the night's rooms, the three rates,
    /// bigger sizes, and what tourism promotion brings and costs. A row's <em>Why?</em> is the <see cref="Why"/> source: its id is the business (or type,
    /// or type and size) × 100 plus the row.
    /// </summary>
    public static class HotelSheets
    {
        public const string Why = "hotel";

        public const int Needs = 1, Travellers = 2, Size = 3, Nights = 4, Takings = 5, Stars = 6, Rate = 7, Bigger = 8, Nobody = 9, NoRoad = 10, Workers = 11, Brings = 12, Costs = 13;

        private static LineVm Row(ViewContext ctx, string key, string value, long id, int row) { return new LineVm(ctx.Strings.Get(key), value, Why, id * 100 + row); }

        private static string Int(ViewContext ctx, long n) { return ctx.Fmt.Integer(n); }

        /// <summary>A share as customers in a hundred: "42".</summary>
        private static string InHundred(ViewContext ctx, Fixed share) { return Int(ctx, share.MulRatio(100, 1).RoundToLong()); }

        private static Fixed StartStars(Simulation sim) { return sim.Config.Game.Shops?.StartStars ?? Fixed.FromRatio(5, 2); }

        /// <summary>The rooms of a size, as a number.</summary>
        public static string Rooms(ViewContext ctx, BusinessTypeDef t, int size) { return Int(ctx, t.Crew.Sizes[size].Capacity); }

        /// <summary>"Hotel · 8 rooms".</summary>
        public static string Title(ViewContext ctx, BusinessTypeDef t, int size) { return ctx.Strings.Get("hotel.title", "name", BusinessWords.Name(ctx, t), "rooms", Rooms(ctx, t, size)); }

        /// <summary>The amber line while no paved main road brings anyone.</summary>
        private static bool AddNoRoad(ViewContext ctx, SheetVm vm, long id)
        {
            if (TravellerRules.PerGameDay(ctx.Sim) > 0) return false;
            vm.Lines.Add(new LineVm(ctx.Strings.Get("hotel.noRoad"), null, Why, id * 100 + NoRoad) { Banner = true, NoteTone = Tone.Warn });
            return true;
        }

        // ---- before you spend ----

        internal static SheetVm Research(ViewContext ctx, SheetVm vm, BusinessTypeDef t, int type)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            bool noRoad = AddNoRoad(ctx, vm, type);
            var needs = Row(ctx, "hotel.needs", s.Get("hotel.needsValue"), type, Needs);
            needs.Icon = "field";
            vm.Lines.Add(needs);
            var travellers = Row(ctx, "hotel.travellers", noRoad ? s.Get("hotel.noneADay") : s.Get("hotel.aDay", "n", Int(ctx, TravellerRules.PerGameDay(sim))), type, Travellers);
            travellers.Icon = "population";
            if (!noRoad) travellers.Note = s.Get("hotel.travellersNote");
            vm.Lines.Add(travellers);
            vm.Lines.Add(new LineVm(s.Get("research.wage", "role", s.Get("business.role." + t.Worker)), s.Get("research.wageValue", "wage", ctx.Fmt.Coins(BusinessRules.Wage(sim, t))), "businessWage", type)
            {
                Icon = "person_hand_m",
                Note = s.Get("hotel.crewNote", "min", Int(ctx, CrewRules.Drivers(t, 0)), "max", Int(ctx, CrewRules.Drivers(t, t.Crew.Sizes.Count - 1)), "wage", ctx.Fmt.Coins(CrewRules.PostWage(sim, t))),
            });
            if (noRoad) return vm; // nothing to plan until travellers come
            vm.Lines.Add(LineVm.Header(s.Get("hotel.sizesHeader", "rate", ctx.Fmt.Coins(HotelRules.Rate(sim, t.Hotel, t.Hotel.Usual)))));
            for (int z = 0; z < t.Crew.Sizes.Count; z++)
            {
                BusinessRules.Projection p = HotelRules.Projected(sim, t, false, 0, z);
                var row = new LineVm(s.Get("hotel.size", "rooms", Rooms(ctx, t, z), "posts", Int(ctx, t.Crew.Sizes[z].Posts)),
                    s.Get("hotel.sizeValue", "cost", ctx.Fmt.Coins(p.Cost), "profit", ctx.Fmt.Coins(p.Profit)), Why, (type * 10L + z) * 100 + Size) { Icon = t.Id + MillSheets.PictureSuffix(z) };
                row.Action = ActionVm.Open("plan:" + z, s.Get("mill.planIt"), new SheetRequest("BusinessPlan", type, BusinessWords.PlanArg(false, false, z)));
                vm.Lines.Add(row);
            }
            return vm;
        }

        /// <summary>The plan's sales line: the nights at the usual rate and how full a new hotel is.</summary>
        internal static string PlanNote(ViewContext ctx, BusinessTypeDef t, BusinessRules.Projection p)
        {
            Simulation sim = ctx.Sim;
            return ctx.Strings.Get("hotel.planNote", "n", Int(ctx, p.OwnGrams), "rate", ctx.Fmt.Coins(HotelRules.Rate(sim, t.Hotel, t.Hotel.Usual)),
                "full", InHundred(ctx, HotelRules.OccupancyAt(sim, t.Hotel, t.Hotel.Usual, StartStars(sim))));
        }

        // ---- the day ----

        internal static void AddToday(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HotelState h = b.Hotel;
            long id = b.Id;
            bool building = b.Status == BusinessStatus.Building, paid = CrewRules.Paid(sim, b), staffed = BusinessRules.Staffed(sim, b);
            if (b.Status == BusinessStatus.Open && !staffed) // amber: a warn banner carries no note
                vm.Lines.Add(new LineVm(s.Get("hotel.nobody"), null, Why, id * 100 + Nobody) { Banner = true, NoteTone = Tone.Warn,
                    Action = ActionVm.Open("hireHead", s.Get("business.workerHire"), new SheetRequest("Word", b.Id)) });
            AddNoRoad(ctx, vm, id);
            string posts = Int(ctx, CrewRules.Posts(sim, b));
            var workers = Row(ctx, "mill.workers", building ? s.Get("mill.workersOpens") : paid && staffed ? s.Get("mill.workersValue", "posts", posts, "town", Int(ctx, b.Crewed.Members.Count)) : s.Get("hotel.workersNone", "posts", posts), id, Workers);
            workers.Icon = "population";
            if (!paid && !building) { workers.Note = s.Get("mill.workersUnpaid"); workers.NoteTone = Tone.Warn; }
            vm.Lines.Add(workers);
            if (building) return;
            vm.Lines.Add(LineVm.Header(s.Get("hotel.morning")));
            long stopping = TravellerRules.PerGameDay(sim);
            var travellers = Row(ctx, "hotel.travellers", stopping > 0 ? s.Get("hotel.about", "n", Int(ctx, stopping)) : Int(ctx, 0), id, Travellers);
            travellers.Icon = "population";
            vm.Lines.Add(travellers);
            if (h.NightsYesterday <= 0)
                vm.Lines.Add(new LineVm(s.Get("hotel.noCheckout"), null));
            else
            {
                var nights = Row(ctx, "hotel.nights", Int(ctx, h.NightsYesterday), id, Nights);
                nights.Icon = "family_house";
                nights.Note = s.Get("hotel.others");
                vm.Lines.Add(nights);
                var takings = Row(ctx, "hotel.takings", ctx.Fmt.Coins(h.TakingsYesterday), id, Takings);
                takings.Icon = "coin";
                takings.Note = s.Get("hotel.takingsNote", "n", Int(ctx, h.NightsYesterday), "rate", ctx.Fmt.Coins(h.TakingsYesterday / h.NightsYesterday));
                vm.Lines.Add(takings);
            }
            var stars = Row(ctx, "hotel.stars", ShopWords.Stars(ctx, b.Stars), id, Stars);
            stars.Icon = "star";
            stars.Note = s.Get("hotel.starsNote");
            vm.Lines.Add(stars);
        }

        /// <summary>Make it bigger, under the business's money.</summary>
        internal static void AddBigger(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            var s = ctx.Strings;
            int next = b.Crewed.Size + 1;
            if (b.Status != BusinessStatus.Open || b.Crewed.NextSize >= 0 || next >= t.Crew.Sizes.Count) return;
            long id = b.Id;
            var row = Row(ctx, "hotel.bigger", null, id, Bigger);
            row.Icon = t.Id + MillSheets.PictureSuffix(next);
            row.Note = s.Get("hotel.biggerNote", "rooms", Rooms(ctx, t, next), "n", Int(ctx, t.Crew.Sizes[next].Posts - t.Crew.Sizes[b.Crewed.Size].Posts));
            row.Action = ActionVm.Checked(ctx, "enlarge", s.Get("hotel.add"), null, ActionKind.Primary, at => new EnlargeBusiness(at, id, next));
            vm.Lines.Add(row);
        }

        // ---- the rate ----

        internal static void AddSettings(ViewContext ctx, SheetVm vm, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            HotelDef d = t.Hotel;
            long id = b.Id;
            int rooms = HotelRules.Rooms(sim, b);
            vm.Lines.Add(LineVm.Header(s.Get("hotel.rateHeader")));
            for (int k = 0; k < d.Rates.Count; k++)
            {
                int preset = k;
                long nights = HotelRules.Nights(sim, d, rooms, k, b.Stars) * sim.Clock.DaysPerSeason, rate = HotelRules.Rate(sim, d, k);
                var row = new LineVm(ctx.Fmt.Coins(rate), s.Get("hotel.seasonValue", "n", Int(ctx, nights), "amount", ctx.Fmt.Coins(nights * rate)), Why, id * 100 + Rate) { Icon = "coin" };
                Fixed stars = d.RateStars[k];
                if (HotelRules.Preset(b) == k) row.Note = s.Get("hotel.chosen");
                else
                {
                    if (stars != Fixed.Zero) row.Note = s.Get(stars > Fixed.Zero ? "hotel.addsStars" : "hotel.costsStars", "stars", ShopWords.StarStep(ctx, stars));
                    row.Action = ActionVm.Checked(ctx, "fee:" + k, s.Get("hotel.choose"), null, ActionKind.Secondary, at => new SetFeePreset(at, id, preset));
                }
                vm.Lines.Add(row);
            }
            if (SolarSheet.LightNote(ctx, b) != null) vm.Lines.Add(new LineVm(s.Get("light.hotel"), s.Get("solar.aSeason", "amount", ctx.Fmt.Coins(Sim.Core.Finance.Money.RoundToCoin(Sim.Core.Business.LightRules.Season(sim, b)))), "light", id));
            vm.Lines.Add(new LineVm(s.Get("hotel.tomorrow"), null));
        }

        // ---- the cards ----

        /// <summary>Founding's card: the building, the first season's wages, your cash after and the travellers.</summary>
        internal static void FoundCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, FoundBusiness c, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Subtitle = Title(ctx, t, c.Size);
            long building = BusinessRules.Cost(sim, t, -1, c.Size);
            vm.Rows.Add(new ConfirmRowVm(s.Get("hotel.cardBuilding"), ctx.Fmt.Coins(building)));
            if (c.Capital > building) vm.Rows.Add(new ConfirmRowVm(s.Get("hotel.cardWages"), ctx.Fmt.Coins(c.Capital - building)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash), total: true));
            vm.Rows.Add(new ConfirmRowVm(s.Get("hotel.cardTravellers"), s.Get("hotel.about", "n", Int(ctx, TravellerRules.PerGameDay(sim)))));
        }

        /// <summary>A bigger hotel's card: the new rooms, your cash after and the crew's wage.</summary>
        internal static void EnlargeCard(ViewContext ctx, ConfirmCardVm vm, Simulation after, EnlargeBusiness c, Business b, BusinessTypeDef t)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            vm.Title = s.Get("hotel.addTitle");
            vm.Subtitle = Title(ctx, t, b.Crewed.Size);
            vm.Rows.Add(new ConfirmRowVm(s.Get("hotel.addRow", "n", Int(ctx, t.Crew.Sizes[c.Size].Capacity - t.Crew.Sizes[b.Crewed.Size].Capacity)), ctx.Fmt.Coins(sim.State.Ledger.Cash - after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("confirm.cashAfter"), ctx.Fmt.Coins(after.State.Ledger.Cash)));
            vm.Rows.Add(new ConfirmRowVm(s.Get("mill.crewWage"), s.Get("mill.crewWageChange", "from", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, b.Crewed.Size)), "to", ctx.Fmt.Coins(CrewRules.SeasonWage(sim, t, c.Size))), total: true));
        }

        // ---- tourism ----

        /// <summary>Under the working tourism promotion: the travellers it adds and the crowds it brings (Preview 49, screen 10).</summary>
        internal static void TourismLines(ViewContext ctx, SheetVm vm)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            long from = TravellerRules.Stopping(sim, false), to = TravellerRules.Stopping(sim, true);
            BusinessTypeDef meals = MealsRules.Type(sim);
            var brings = new LineVm(s.Get("policy.tourism.brings"), s.Get("policy.tourism.more", "n", Int(ctx, to - from)), Why, Brings) { Icon = "population" };
            brings.Note = to <= 0 || meals == null ? s.Get("policy.tourism.noRoad")
                : s.Get("policy.tourism.bringsNote", "from", Int(ctx, from), "to", Int(ctx, to), "meal", ctx.Fmt.Coins(Sim.Core.Finance.Money.Value(1, MealsRules.Average(sim, meals.Meals), 1)),
                    "tea", ctx.Fmt.Coins(Sim.Core.Finance.Money.Value(1, ShopRules.Reference(sim, ShopKind.Chai, -1), 1)));
            vm.Lines.Add(brings);
            vm.Lines.Add(new LineVm(s.Get("policy.tourism.whatCosts"), s.Get("policy.cost", "amount", ctx.Fmt.Coins(PolicyRules.Cost(sim, PolicyId.Tourism))), Why, Costs)
                { Icon = "population", Note = CrowdNote(ctx) });
        }

        private static string CrowdNote(ViewContext ctx)
        {
            Simulation sim = ctx.Sim;
            return ctx.Strings.Get("policy.tourism.crowding", "m", Int(ctx, sim.Config.Game.Township.LandValue.SquareReach), "points", Int(ctx, PolicyRules.Def(sim).TourismCrowding));
        }

        // ---- the *Why?*s ----

        internal static WhyVm WhyOf(ViewContext ctx, long id)
        {
            Simulation sim = ctx.Sim;
            var s = ctx.Strings;
            int row = (int)(id % 100);
            long param = id / 100;
            int typeIndex = BusinessRules.Defs(sim).IndexOfType("hotel");
            BusinessTypeDef t = BusinessRules.Defs(sim).Types[typeIndex];
            HotelDef d = t.Hotel;
            Business b = sim.State.Businesses?.Find(param);
            if (b?.Hotel == null) b = null; // research rows carry the type (and size), the hotel's own rows the business
            int size = row == Size ? (int)(param % 10) : b?.Crewed.Size ?? 0;
            string value;
            switch (row)
            {
                case Needs: value = s.Get("hotel.needsValue"); break;
                case Travellers: value = Int(ctx, TravellerRules.PerGameDay(sim)); break;
                case Size: value = ctx.Fmt.Coins(HotelRules.Projected(sim, t, false, 0, size).Profit); break;
                case Nights: value = Int(ctx, b.Hotel.NightsYesterday); break;
                case Takings: value = ctx.Fmt.Coins(b.Hotel.TakingsYesterday); break;
                case Stars: value = ShopWords.Stars(ctx, b.Stars); break;
                case Rate: value = ctx.Fmt.Coins(HotelRules.RateNow(sim, b)); break;
                case Bigger: value = Rooms(ctx, t, b.Crewed.Size); break;
                case Workers: value = Int(ctx, CrewRules.Posts(sim, b)); break;
                case Nobody: value = s.Get("hotel.nobodyShort"); break;
                case Brings: value = Int(ctx, TravellerRules.Stopping(sim, true) - TravellerRules.Stopping(sim, false)); break;
                case Costs: value = ctx.Fmt.Coins(PolicyRules.Cost(sim, PolicyId.Tourism)); break;
                default: value = Int(ctx, TravellerRules.PerGameDay(sim)); break;
            }
            Fixed stars = b?.Stars ?? StartStars(sim);
            int rooms = (int)t.Crew.Sizes[size].Capacity;
            Fixed nightsEach = Fixed.FromRatio(d.NightsPerRoom, sim.Clock.DaysPerSeason);
            WhyVm vm = WhyView.Words(ctx, "why.hotel.title." + row, value, "why.hotel." + row,
                "night", Int(ctx, d.TravellersPerNight), "span", Int(ctx, sim.Config.Game.Population.RealDaysPerGameDay.RoundToLong()), "usual", Int(ctx, TravellerRules.Usual(sim)),
                "rooms", Int(ctx, rooms), "open", Int(ctx, (Fixed.FromInt(rooms) * nightsEach).RoundToLong()), "full", InHundred(ctx, HotelRules.OccupancyAt(sim, d, d.Usual, Fixed.FromInt(3))),
                "now", InHundred(ctx, HotelRules.OccupancyAt(sim, d, b == null ? d.Usual : HotelRules.Preset(b), stars)), "dear", InHundred(ctx, HotelRules.OccupancyAt(sim, d, d.Rates.Count - 1, Fixed.FromInt(3))),
                "crowd", CrowdNote(ctx), "cheapStars", ShopWords.StarStep(ctx, d.RateStars[0]), "dearStars", ShopWords.StarStep(ctx, d.RateStars[d.RateStars.Count - 1]),
                "worn", InHundred(ctx, RoadWayRules.ConditionDef(sim, RoadCondition.Worn).Bus), "holed", InHundred(ctx, RoadWayRules.ConditionDef(sim, RoadCondition.Potholed).Bus));
            if (row == Nights && TitleRules.Held(sim) is TitleDef named && named.Guests > Fixed.Zero) vm.Rows.Add(new WhyRowVm(TitleSheet.HeldName(ctx), "+" + ctx.Fmt.Percent(named.Guests))); // spec 053 §3.4
            return vm;
        }
    }
}
