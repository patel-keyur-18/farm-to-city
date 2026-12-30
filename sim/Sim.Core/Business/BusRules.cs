using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// Your bus company (spec 039 §3.6, US-307): one to four buses, each with a driver from the crew rule and no head. You tick the roads it serves; the fleet's trips are split equally among
    /// them and each needs at least four a day (G13), slowed by the road's own condition. Riders are highway travellers at the stand, your households near a served road, the old village along
    /// its lane (G14) and estate workers who live far, riding there and back (G15, G16). A home near a served road reaches the school, clinic, square and shops as if 100 m away.
    /// </summary>
    public static class BusRules
    {
        public static BusCompanyDef Def(Simulation sim)
        {
            BusinessDefs d = BusinessRules.Defs(sim);
            if (d == null) return null;
            foreach (BusinessTypeDef t in d.Types) if (t.IsBus) return t.Bus;
            return null;
        }

        /// <summary>Your bus company, open or building, or null (one only).</summary>
        public static Business Of(Simulation sim)
        {
            if (sim.State.Businesses == null) return null;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status != BusinessStatus.Closed && b.Bus != null) return b;
            return null;
        }

        /// <summary>The company is open and its drivers paid for the season: its buses run.</summary>
        public static bool Working(Simulation sim, Business b) { return b != null && b.Bus != null && b.Status == BusinessStatus.Open && CrewRules.Paid(sim, b); }

        public static int Buses(Simulation sim, Business b) { return (int)CrewRules.SizeOf(sim, b).Capacity; }

        public static int Ticked(int roads)
        {
            int n = 0;
            for (int m = roads; m != 0; m >>= 1) n += m & 1;
            return n;
        }

        /// <summary>The most roads a fleet of this size may tick: each needs its share of trips (G13).</summary>
        public static int MaxRoads(Simulation sim, int buses)
        {
            BusCompanyDef d = Def(sim);
            return System.Math.Min(RoadWayRules.Count(sim), buses * d.TripsPerBus / d.MinTripsPerRoad);
        }

        public static bool Has(int roads, int road) { return (roads >> road & 1) != 0; }

        public static int Road(Simulation sim, string id)
        {
            var roads = RoadWayRules.Def(sim).Roads;
            for (int i = 0; i < roads.Count; i++) if (roads[i].Id == id) return i;
            return -1;
        }

        /// <summary>Whether this road has buses on it now.</summary>
        public static bool Served(Simulation sim, int road)
        {
            Business b = Of(sim);
            return Working(sim, b) && Has(b.Bus.Roads, road);
        }

        /// <summary>Whether an acre is near one of the ticked roads.</summary>
        private static bool NearAny(Simulation sim, int tile, int roads)
        {
            if (tile < 0) return false;
            var defs = RoadWayRules.Def(sim).Roads;
            int reach = Def(sim).ReachMetres;
            for (int i = 0; i < defs.Count; i++)
                if (Has(roads, i))
                    foreach (int t in defs[i].Tiles)
                        if (CoverageRules.Metres(sim, t, tile) <= reach) return true;
            return false;
        }

        /// <summary>A road the bus can run on: every section of its lane built (spec 039 §5).</summary>
        public static bool Laid(Simulation sim, int road) { return RoadWayRules.UnbuiltSections(sim, road).Count == 0; }

        /// <summary>Whether an acre is near a road your buses serve now: its homes and shoppers count the school, clinic, square and shops as next door.</summary>
        public static bool Near(Simulation sim, int tile)
        {
            Business b = Of(sim);
            return Working(sim, b) && NearAny(sim, tile, b.Bus.Roads);
        }

        // ---- trips and riders ----

        /// <summary>The trips a day that run: the fleet's split equally among the ticked roads, each slowed by its road (§3.3).</summary>
        public static long Trips(Simulation sim, int buses, int roads)
        {
            int ticked = Ticked(roads);
            if (ticked == 0) return 0;
            Fixed factors = Fixed.Zero;
            for (int i = 0; i < RoadWayRules.Count(sim); i++)
                if (Has(roads, i)) factors += RoadWayRules.BusFactor(sim, i) * TrafficRules.Bus(sim, i);
            return (factors * Fixed.FromInt(buses * Def(sim).TripsPerBus) / Fixed.FromInt(ticked)).FloorToLong(); // summed first: three roads lose no trip
        }

        private static int HomeTile(Simulation sim, Household x)
        {
            Land.Building home = x == null || x.Away ? null : sim.State.Land.FindBuilding(x.HomeId);
            return home == null ? -1 : home.TileId;
        }

        /// <summary>Whether this citizen is an estate worker who rides there and back on these roads: far from work, near a served road, and the estate road served.</summary>
        private static bool Commutes(Simulation sim, Citizen c, int roads)
        {
            if (!c.Living || c.Job != CitizenJob.Business) return false;
            Business work = sim.State.Businesses.Find(c.Employer);
            if (work == null || work.Status == BusinessStatus.Closed || work.TileId < 0 || !LandUseRules.On(sim)) return false;
            if (sim.Config.Game.Map.Parcels[sim.State.Land.Tiles[work.TileId].ParcelId].Estate == false) return false;
            int estate = Road(sim, Def(sim).EstateRoad);
            if (estate < 0 || !Has(roads, estate)) return false;
            int home = HomeTile(sim, sim.State.Citizens.Household(c.HouseholdId));
            return home >= 0 && CoverageRules.Metres(sim, home, work.TileId) > Def(sim).FarMetres && NearAny(sim, home, roads);
        }

        /// <summary>What a household's far estate workers add to its happiness when the bus carries them (G15).</summary>
        public static int Happiness(Simulation sim, Household x)
        {
            Business b = Of(sim);
            if (!Working(sim, b) || sim.State.Citizens == null) return 0;
            foreach (long id in x.Members)
                if (sim.State.Citizens.Citizen(id) is Citizen c && Commutes(sim, c, b.Bus.Roads)) return Def(sim).CommuterHappiness;
            return 0;
        }

        /// <summary>Who would ride a day on these roads at the usual fare.</summary>
        public struct Riders
        {
            public long Highway, Yours, OldVillage, Workers;
            public long Total { get { return Highway + Yours + OldVillage + Workers; } }
        }

        public static Riders Demand(Simulation sim, int roads)
        {
            var r = new Riders();
            if (Ticked(roads) == 0) return r;
            BusCompanyDef d = Def(sim);
            r.Highway = d.HighwayRiders;
            int village = Road(sim, d.OldVillageRoad);
            if (village >= 0 && Has(roads, village)) r.OldVillage = CohortRules.People(sim);
            if (sim.State.Citizens == null) return r;
            foreach (Household x in sim.State.Citizens.Households)
                if (NearAny(sim, HomeTile(sim, x), roads)) r.Yours += x.Members.Count;
            foreach (Citizen c in sim.State.Citizens.Citizens)
                if (Commutes(sim, c, roads)) r.Workers++; // their second ride: the way home
            return r;
        }

        /// <summary>A day on these roads at a fare preset: who comes, and how many get a seat.</summary>
        public static void Day(Simulation sim, int buses, int roads, int fare, out long wanting, out long riding, out long trips)
        {
            BusCompanyDef d = Def(sim);
            trips = Trips(sim, buses, roads);
            wanting = (Fixed.FromRatio(Demand(sim, roads).Total, 1) * d.RiderShare[fare]).RoundToLong();
            riding = System.Math.Min(wanting, trips * d.Seats);
        }

        /// <summary>The roads a new fleet starts on: the old village's lane, then whichever road seats most more riders, until none adds any.</summary>
        public static int DefaultRoads(Simulation sim, int buses)
        {
            BusCompanyDef d = Def(sim);
            int village = System.Math.Max(0, Road(sim, d.OldVillageRoad)), roads = 1 << village, max = MaxRoads(sim, buses);
            Day(sim, buses, roads, d.DefaultFare, out _, out long best, out _);
            while (Ticked(roads) < max)
            {
                int pick = -1;
                for (int i = 0; i < RoadWayRules.Count(sim); i++)
                {
                    if (Has(roads, i) || !Laid(sim, i)) continue;
                    Day(sim, buses, roads | 1 << i, d.DefaultFare, out _, out long riding, out _);
                    if (riding > best) { best = riding; pick = i; }
                }
                if (pick < 0) break;
                roads |= 1 << pick;
            }
            return roads;
        }

        // ---- the day's end ----

        /// <summary>At the company's close each day: the riders' fares come in and the trips' diesel is paid.</summary>
        internal static void Hourly(Simulation sim)
        {
            Business b = Of(sim);
            if (b == null || MarketRules.HourOfDay(sim) != BusinessRules.TypeOf(sim, b).CloseHour || !Working(sim, b)) return;
            BusCompanyDef d = Def(sim);
            BusState s = b.Bus;
            Day(sim, Buses(sim, b), s.Roads, s.Fare, out long wanting, out long riding, out long trips);
            long now = sim.State.Clock.SimTime, fares = riding * MarketRules.Indexed(sim, d.Fares[s.Fare]);
            string reference = "business:" + b.Id;
            if (fares > 0) b.Ledger.Post(now, sim.Period, "ledger.busFares", reference, new Posting(Account.Cash, fares), new Posting(Account.ServiceIncome, -fares));
            long cost = trips * MarketRules.Indexed(sim, d.DieselPerTrip);
            BusinessBooks.Draw(sim, b, cost);
            long paid = System.Math.Min(cost, b.Ledger.Cash);
            if (paid > 0) b.Ledger.Post(now, sim.Period, "ledger.busDiesel", reference, new Posting(Account.TransportAndSelling, paid), new Posting(Account.Cash, -paid));
            s.Riders += riding; s.Waiting += wanting - riding; s.Earned += fares; s.Cost += paid;
            BusinessBooks.Sweep(sim, b);
        }

        // ---- the plan ----

        /// <summary>The season ahead as planned: the usual fare on the roads a new fleet would start on, against its drivers, diesel, repairs and wear and tear.</summary>
        internal static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, long loan, int size)
        {
            BusCompanyDef d = t.Bus;
            CrewSize s = t.Crew.Sizes[size];
            int buses = (int)s.Capacity, days = sim.Clock.DaysPerSeason;
            Day(sim, buses, DefaultRoads(sim, buses), d.DefaultFare, out _, out long riding, out long trips);
            long sales = riding * MarketRules.Indexed(sim, d.Fares[d.DefaultFare]) * days, diesel = trips * MarketRules.Indexed(sim, d.DieselPerTrip) * days;
            long cost = BusinessRules.Cost(sim, t, -1, size);
            long repairs = Money.MulRate(cost, t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = CrewRules.SeasonWage(sim, t, size);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = diesel + repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                OwnGrams = riding, Sales = sales, Power = diesel, Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan,
                Revenue = sales, Costs = costs, Profit = sales - costs, Cost = cost, CashNeeded = cost + wage,
            };
        }
    }
}
