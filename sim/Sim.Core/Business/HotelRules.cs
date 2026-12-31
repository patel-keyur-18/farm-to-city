using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The hotel (spec 043 §3.4, US-319, ADR 0284): 8, 16 or 24 rooms, each sold up to 22.5 nights a game day. Each size fills about the same share of
    /// its rooms, about 45% at the usual rate and three stars; a cheaper rate or more stars fill more, tourism and a good road bring more. A night sold
    /// uses linen, water and power. Stars move a tenth a day from the head's skill, the rate and a full house.
    /// </summary>
    public static class HotelRules
    {
        public static HotelDef Def(Simulation sim, Business b) { return BusinessRules.TypeOf(sim, b).Hotel; }

        public static int Rooms(Simulation sim, Business b) { return (int)CrewRules.SizeOf(sim, b).Capacity; }

        public static int Preset(Business b) { return (int)b.Fee.RoundToLong(); }

        public static long Rate(Simulation sim, HotelDef d, int preset) { return MarketRules.Indexed(sim, d.Rates[preset]); }

        public static long RateNow(Simulation sim, Business b) { return Rate(sim, Def(sim, b), Preset(b)); }

        public static long Supplies(Simulation sim, HotelDef d) { return MarketRules.Indexed(sim, d.SuppliesPerNight); }

        private static Fixed Clamp(Fixed v, Fixed hi) { return v < Fixed.Zero ? Fixed.Zero : v > hi ? hi : v; }

        /// <summary>The share of its rooms sold at a rate and stars with the travellers who stop today.</summary>
        public static Fixed OccupancyAt(Simulation sim, HotelDef d, int preset, Fixed stars)
        {
            long usual = TravellerRules.Usual(sim);
            if (usual <= 0) return Fixed.Zero;
            Fixed share = d.Occupancy + d.RateShift[preset] + d.StarShift * (stars - Fixed.FromInt(3));
            share = Clamp(share, Fixed.One);
            return Clamp(TitleRules.Guests(sim, share * Fixed.FromRatio(TravellerRules.PerGameDay(sim), usual)), d.FullOccupancy); // a Green City's hotel has a few more (spec 053 §3.4)
        }

        public static Fixed Occupancy(Simulation sim, Business b) { return OccupancyAt(sim, Def(sim, b), Preset(b), b.Stars); }

        /// <summary>Nights sold in a game day: the rooms' nights × the share, never more than the travellers who stop.</summary>
        public static long Nights(Simulation sim, HotelDef d, int rooms, int preset, Fixed stars)
        {
            Fixed open = Fixed.FromInt(rooms) * Fixed.FromRatio(d.NightsPerRoom, sim.Clock.DaysPerSeason);
            return System.Math.Min((open * OccupancyAt(sim, d, preset, stars)).RoundToLong(), TravellerRules.PerGameDay(sim));
        }

        public static long NightsPerDay(Simulation sim, Business b) { return Nights(sim, Def(sim, b), Rooms(sim, b), Preset(b), b.Stars); }

        internal static bool Working(Simulation sim, Business b) { return BusinessRules.Staffed(sim, b) && CrewRules.Paid(sim, b) && !EventRules.Shut(sim, b); }

        /// <summary>Checkout: last night's rooms are paid and their linen, water and power bought; then the stars move, on the rate those rooms paid.</summary>
        internal static void Day(Simulation sim, Business b, bool open)
        {
            HotelState s = b.Hotel;
            if (s.Period != sim.Period) { s.Period = sim.Period; s.NightsSeason = 0; }
            s.NightsYesterday = s.TakingsYesterday = 0;
            if (open && Working(sim, b)) Sell(sim, b);
            if (BusinessRules.Staffed(sim, b)) b.Stars += (Target(sim, b) - b.Stars).MulRatio(1, 10);
        }

        private static void Sell(Simulation sim, Business b)
        {
            HotelState s = b.Hotel;
            long nights = NightsPerDay(sim, b), now = sim.State.Clock.SimTime;
            if (nights <= 0) return;
            string reference = "business:" + b.Id;
            long takings = nights * RateNow(sim, b);
            b.Ledger.Post(now, sim.Period, "ledger.roomNights", reference, new Posting(Account.Cash, takings), new Posting(Account.Sales, -takings));
            long supplies = System.Math.Min(nights * Supplies(sim, Def(sim, b)), System.Math.Max(0, BusinessBooks.CanSpend(sim, b)));
            if (supplies > 0)
            {
                BusinessBooks.Draw(sim, b, supplies);
                b.Ledger.Post(now, sim.Period, "ledger.roomSupplies", reference, new Posting(Account.Power, supplies), new Posting(Account.Cash, -supplies));
            }
            s.NightsSeason += nights;
            s.NightsYesterday = nights;
            s.TakingsYesterday = takings;
        }

        /// <summary>The stars it is heading for: from the head's skill (yours as a middling head's), the rate and a full house.</summary>
        public static Fixed Target(Simulation sim, Business b) { return Target(sim, b, Preset(b)); }

        /// <summary>The same at another rate; a full house is told by its stars today.</summary>
        internal static Fixed Target(Simulation sim, Business b, int preset)
        {
            HotelDef d = Def(sim, b);
            Worker w = BusinessRules.HiredWorker(sim, b);
            Fixed skill = w == null ? Fixed.FromInt(50) : w.Skill;
            Fixed full = OccupancyAt(sim, d, preset, b.Stars) >= d.FullOccupancy ? Fixed.One : Fixed.Zero;
            return Clamp(Fixed.One + skill * Fixed.FromRatio(4, 100) + d.RateStars[preset] - full, Fixed.FromInt(5));
        }

        /// <summary>A season as planned: the nights at the usual rate and a new hotel's stars with today's travellers, against wages, linen, repairs, wear and interest.</summary>
        public static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int size)
        {
            HotelDef d = t.Hotel;
            CrewSize s = t.Crew.Sizes[size];
            long nights = Nights(sim, d, (int)s.Capacity, d.Usual, sim.Config.Game.Shops?.StartStars ?? Fixed.FromRatio(5, 2)) * sim.Clock.DaysPerSeason;
            long sales = nights * Rate(sim, d, d.Usual), supplies = nights * Supplies(sim, d), cost = BusinessRules.Cost(sim, t, -1, size);
            long repairs = Money.MulRate(cost, t.RepairsShare); // as a crewed business's books
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = (runYourself ? 0 : BusinessRules.Wage(sim, t)) + CrewRules.SeasonWage(sim, t, size);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = supplies + repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                OwnGrams = nights, Sales = sales, Power = supplies, Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan,
                Revenue = sales, Costs = costs, Profit = sales - costs, Cost = cost, CashNeeded = cost + wage,
            };
        }
    }
}
