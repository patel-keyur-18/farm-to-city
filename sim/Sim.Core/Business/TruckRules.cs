using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.Core.Business
{
    /// <summary>
    /// Your truck company (spec 039 §3.5, US-161; ADR 0240): one to five trucks, each with a driver from the crew rule and no head. A truck makes a leg an hour, 7:00 to 19:00. In a day your
    /// own loads (the mill, kiln, firm and your farm's mandi trips) take legs as they come, at 0.8 of the hired rate; at 19:00 the legs left go to the town's hauls at your rate (the
    /// dearer, the fewer) and then to outside hauls. Each leg costs diesel and wear by the depot's route.
    /// </summary>
    public static class TruckRules
    {
        public static TruckCompanyDef Def(Simulation sim)
        {
            BusinessDefs d = BusinessRules.Defs(sim);
            if (d == null) return null;
            foreach (BusinessTypeDef t in d.Types) if (t.IsTruck) return t.Truck;
            return null;
        }

        /// <summary>Your truck company, open or building, or null (one only).</summary>
        public static Business Of(Simulation sim)
        {
            if (sim.State.Businesses == null) return null;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status != BusinessStatus.Closed && b.Trucks != null) return b;
            return null;
        }

        /// <summary>The company is open and its drivers paid for the season: its trucks can run.</summary>
        public static bool Working(Simulation sim, Business b)
        {
            return b != null && b.Trucks != null && b.Status == BusinessStatus.Open && CrewRules.Paid(sim, b);
        }

        /// <summary>The trucks it has: one to five.</summary>
        public static int Trucks(Simulation sim, Business b) { return (int)CrewRules.SizeOf(sim, b).Capacity; }

        /// <summary>The legs a day: a leg an hour for each truck while open.</summary>
        public static int LegsADay(Simulation sim, Business b) { return Trucks(sim, b) * Def(sim).LegsPerTruckDay; }

        /// <summary>The town's legs a day at the rate you set.</summary>
        public static int TownLegs(Simulation sim, Business b) { TruckCompanyDef d = Def(sim); return d.TownLegs[b.Trucks.Rate]; }

        public static long TownRate(Simulation sim, Business b) { TruckCompanyDef d = Def(sim); return MarketRules.Indexed(sim, d.Rates[b.Trucks.Rate]); }

        /// <summary>What a leg costs in diesel and wear: 400 × its depot's route factor (1/100 coin, priced).</summary>
        public static long LegCost(Simulation sim, Business b)
        {
            return Money.MulRate(MarketRules.Indexed(sim, Def(sim).LegCost), HaulageRules.RouteFactor(sim, b.TileId));
        }

        private static bool Today(Simulation sim, TruckState s) { return s.Day == sim.State.Clock.SimTime / 86_400; }

        private static void Roll(Simulation sim, TruckState s)
        {
            long day = sim.State.Clock.SimTime / 86_400;
            if (s.Day == day) return;
            s.Day = day;
            s.LegsToday = 0;
            s.GramsToday = 0;
        }

        // ---- your own loads ----

        /// <summary>
        /// How much of a load of <paramref name="grams"/> your truck can carry for a business of yours now, and the legs it takes: the room in the trip under way and the legs left today
        /// (ADR 0316: a hired lorry takes the rest). 0 when it cannot: no company, no drivers paid, the day's legs gone or the hour past its day. Nothing changes until <see cref="Take"/>.
        /// </summary>
        internal static long Fits(Simulation sim, Business hirer, long grams, out int legs)
        {
            legs = 0;
            Business t = Of(sim);
            if (!Working(sim, t) || t.Id == hirer.Id || grams <= 0) return 0;
            if (MarketRules.HourOfDay(sim) >= BusinessRules.TypeOf(sim, t).CloseHour) return 0;
            bool today = Today(sim, t.Trucks); // a price asked changes nothing: the counters roll over only when a load is taken
            long before = today ? t.Trucks.GramsToday : 0, load = Def(sim).LoadGrams;
            long begun = (before + load - 1) / load; // the day's loads share trips: a lorry half full takes the next small one
            long room = begun * load - before + System.Math.Max(0, LegsADay(sim, t) - (today ? t.Trucks.LegsToday : 0)) * load;
            long carried = System.Math.Min(grams, room);
            legs = (int)((before + carried + load - 1) / load - begun);
            return carried;
        }

        /// <summary>Your truck carries it: the legs are used and the company is paid what the hirer paid.</summary>
        internal static void Take(Simulation sim, int legs, long grams, long paid)
        {
            Business t = Of(sim);
            TruckState s = t.Trucks;
            Roll(sim, s);
            s.GramsToday += grams;
            s.LegsToday += legs;
            s.Legs[TruckState.Own] += legs;
            s.Earned[TruckState.Own] += paid;
            if (paid > 0) t.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.haulOwn", "business:" + t.Id, new Posting(Account.Cash, paid), new Posting(Account.ServiceIncome, -paid));
        }

        // ---- the farm's mandi loads (spec 039 G11) ----

        /// <summary>
        /// What your truck charges the farm for a mandi load of <paramref name="grams"/> now: one leg's diesel and wear on the main road (400 × its factor), or −1 when it cannot take it: no company or no
        /// drivers paid, over 4,000 kg, the hour past its day or no leg left today.
        /// </summary>
        public static long MandiPrice(Simulation sim, long grams)
        {
            Business t = Of(sim);
            if (!Working(sim, t) || grams <= 0 || grams > Def(sim).MandiLoadGrams) return -1;
            if (MarketRules.HourOfDay(sim) >= BusinessRules.TypeOf(sim, t).CloseHour) return -1;
            if ((Today(sim, t.Trucks) ? t.Trucks.LegsToday : 0) + 1 > LegsADay(sim, t)) return -1;
            return Money.MulRate(MarketRules.Indexed(sim, Def(sim).LegCost), Town.RoadWayRules.HaulageFactor(sim, 0));
        }

        /// <summary>The most your truck takes for a mandi load now, in grams; 0 when it cannot take one.</summary>
        public static long MandiCapacity(Simulation sim)
        {
            TruckCompanyDef d = Def(sim);
            return d != null && MandiPrice(sim, d.MandiLoadGrams) >= 0 ? d.MandiLoadGrams : 0;
        }

        /// <summary>The farm's load goes by your truck: the farm pays the leg, the company is paid it, and the cart hire it saved is kept for the sheet.</summary>
        internal static void TakeMandi(Simulation sim, long price)
        {
            Business t = Of(sim);
            TruckState s = t.Trucks;
            long now = sim.State.Clock.SimTime, trolley = MarketRules.Indexed(sim, sim.Config.Game.Market.Mandi.CartHirePerTrip);
            Roll(sim, s);
            s.LegsToday++;
            s.Legs[TruckState.Own]++;
            s.Earned[TruckState.Own] += price;
            s.MandiLoads++;
            s.MandiSaved += System.Math.Max(0, trolley - price);
            if (price <= 0) return;
            sim.State.Ledger.Post(now, sim.Period, "ledger.truckLoad", "mandi", new Posting(Account.TransportAndSelling, price), new Posting(Account.Cash, -price));
            t.Ledger.Post(now, sim.Period, "ledger.haulMandi", "business:" + t.Id, new Posting(Account.Cash, price), new Posting(Account.ServiceIncome, -price));
        }

        // ---- the day's end ----

        /// <summary>Each hour: at 19:00 the legs your own loads left go to the town's hauls at your rate, then to outside hauls, and the day's diesel and wear is paid.</summary>
        internal static void Hourly(Simulation sim)
        {
            Business b = Of(sim);
            if (b == null || MarketRules.HourOfDay(sim) != BusinessRules.TypeOf(sim, b).CloseHour) return;
            if (!Working(sim, b)) return;
            TruckState s = b.Trucks;
            Roll(sim, s);
            TruckCompanyDef d = Def(sim);
            int left = LegsADay(sim, b) - s.LegsToday;
            int town = System.Math.Min(left, TownLegs(sim, b)), outside = left - town;
            long now = sim.State.Clock.SimTime, townPay = town * TownRate(sim, b), outsidePay = outside * MarketRules.Indexed(sim, d.OutsideRate);
            string reference = "business:" + b.Id;
            if (townPay > 0) b.Ledger.Post(now, sim.Period, "ledger.haulTown", reference, new Posting(Account.Cash, townPay), new Posting(Account.ServiceIncome, -townPay));
            if (outsidePay > 0) b.Ledger.Post(now, sim.Period, "ledger.haulOutside", reference, new Posting(Account.Cash, outsidePay), new Posting(Account.ServiceIncome, -outsidePay));
            s.Legs[TruckState.Town] += town; s.Earned[TruckState.Town] += townPay;
            s.Legs[TruckState.Outside] += outside; s.Earned[TruckState.Outside] += outsidePay;
            long cost = LegsADay(sim, b) * LegCost(sim, b);
            BusinessBooks.Draw(sim, b, cost);
            long paid = System.Math.Min(cost, b.Ledger.Cash);
            if (paid > 0) b.Ledger.Post(now, sim.Period, "ledger.legCost", reference, new Posting(Account.TransportAndSelling, paid), new Posting(Account.Cash, -paid));
            s.Cost += paid;
            BusinessBooks.Sweep(sim, b);
        }

        // ---- the plan ----

        /// <summary>The season ahead as planned (spec 039 §3.5): the company's day at the usual rate, its trucks full (the town's legs, the rest outside), against its drivers, diesel and wear, repairs and wear and tear.</summary>
        internal static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int size, int tile)
        {
            TruckCompanyDef d = t.Truck;
            CrewSize s = t.Crew.Sizes[size];
            int legs = (int)s.Capacity * d.LegsPerTruckDay, town = System.Math.Min(legs, d.TownLegs[d.DefaultRate]), days = sim.Clock.DaysPerSeason;
            long perDay = town * MarketRules.Indexed(sim, d.Rates[d.DefaultRate]) + (legs - town) * MarketRules.Indexed(sim, d.OutsideRate);
            long sales = perDay * days;
            long legCost = legs * Money.MulRate(MarketRules.Indexed(sim, d.LegCost), tile < 0 ? Fixed.One : HaulageRules.RouteFactor(sim, tile)) * days;
            long cost = BusinessRules.Cost(sim, t, -1, size);
            long repairs = Money.MulRate(cost, t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = CrewRules.SeasonWage(sim, t, size);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = legCost + repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                Sales = sales, Power = legCost, Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan,
                Revenue = sales, Costs = costs, Profit = sales - costs, Cost = cost, CashNeeded = cost + wage,
            };
        }
    }
}
