using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>
    /// The private clinic (spec 043 §3.2, US-317, ADR 0282): each person visits a doctor about once a season (more in poor health); about half
    /// of those visits come to you at the usual fee, shifted by the fee and your stars, and those the public clinic cannot fit; a family pays
    /// from its health money after the chemist's share. Each day's patients pay at closing. No state of its own: the fee is the business's.
    /// </summary>
    public static class PrivateClinicRules
    {
        /// <summary>Your clinic, open with a doctor in post and not shut today, or null.</summary>
        public static Business Working(Simulation sim)
        {
            Business b = Find(sim);
            return b != null && BusinessRules.Staffed(sim, b) && !EventRules.Shut(sim, b) ? b : null;
        }

        private static Business Find(Simulation sim)
        {
            return sim.State.Businesses?.Businesses.Find(x => x.Status == BusinessStatus.Open && BusinessRules.TypeOf(sim, x).IsClinic);
        }

        public static ClinicBusinessDef Def(Simulation sim, Business b) { return BusinessRules.TypeOf(sim, b).Clinic; }

        /// <summary>The people of capacity it adds to the public clinic's (0 without one working).</summary>
        public static int Capacity(Simulation sim) { Business b = Working(sim); return b == null ? 0 : Def(sim, b).Capacity; }

        /// <summary>A home within its own reach, while it works.</summary>
        public static bool Near(Simulation sim, int tile) { Business b = Working(sim); return b != null && CoverageRules.Within(sim, tile, b.TileId, Def(sim, b).Reach); }

        public static long Fee(Simulation sim, ClinicBusinessDef d, int preset) { return MarketRules.Indexed(sim, d.Fees[preset]); }

        public static int Preset(Business b) { return (int)b.Fee.RoundToLong(); }

        public static long FeeNow(Simulation sim, Business b) { return Fee(sim, Def(sim, b), Preset(b)); }

        private static Fixed Clamp(Fixed v, Fixed lo, Fixed hi) { return v < lo ? lo : v > hi ? hi : v; }

        /// <summary>The share of visits that come private at a fee and stars, the public clinic's overflow among the rest included.</summary>
        public static Fixed Share(Simulation sim, ClinicBusinessDef d, int preset, Fixed stars, bool asWithHospital = false)
        {
            Fixed share = Clamp(d.Share + d.FeeShift[preset] + d.StarShift * (stars - Fixed.FromInt(3)) + Town.ScholarshipRules.DoctorShare(sim, Working(sim)), Fixed.Zero, Fixed.One); // the town trusts its own doctor
            int served = ClinicRules.On(sim) ? ClinicRules.Served(sim) : 0;
            bool ahead = asWithHospital && HospitalRules.On(sim) && !HospitalRules.Working(sim); // what it would be: the plan says so before the hospital opens (spec 049 §3.3)
            int own = ClinicRules.On(sim) ? ClinicRules.PublicCapacity(sim) + (ahead ? HospitalRules.Def(sim).Places : 0) : 0; // the public side: the clinic with its nurses, the hospital
            Fixed overflow = !ClinicRules.Cares(sim) && !ahead ? Fixed.One : served <= own ? Fixed.Zero : Fixed.FromRatio(served - own, served);
            return share + (Fixed.One - share) * overflow;
        }

        private static Fixed Least(Fixed a, long b) { Fixed f = Fixed.FromInt((int)System.Math.Min(b, 1_000_000)); return a < f ? a : f; }

        // The visits a family pays for out of its health money, after the chemist's share.
        private static long Affordable(Simulation sim, long healthMoney, long fee)
        {
            return fee <= 0 ? 0 : Money.MulRate(healthMoney, Fixed.One - sim.Config.Game.Population.Chemist) / fee;
        }

        /// <summary>A season's private visits at a fee and stars: your families one by one, then the old village's households.</summary>
        public static long Visits(Simulation sim, ClinicBusinessDef d, int preset, Fixed stars, bool asWithHospital = false)
        {
            if (sim.State.Citizens == null) return 0;
            long fee = Fee(sim, d, preset);
            Fixed share = Share(sim, d, preset, stars, asWithHospital), two = Fixed.FromInt(2), visits = Fixed.Zero; // summed as parts, rounded once
            foreach (Household x in sim.State.Citizens.Households)
            {
                Fixed want = Fixed.Zero;
                foreach (long id in x.Members) want += Clamp(two - sim.State.Citizens.Citizen(id).Health, Fixed.One, two); // about one a season, up to two in poor health
                visits += Least(want * share, Affordable(sim, x.HealthCare, fee));
            }
            if (CohortRules.Joined(sim))
                visits += Fixed.FromInt(CohortRules.Households(sim)) * Least(Fixed.FromInt(CohortRules.Def(sim).PeoplePerHousehold) * share, Affordable(sim, CohortRules.BudgetOf(sim).Health, fee));
            return System.Math.Min(visits.RoundToLong(), 2L * d.Capacity);
        }

        public static long SeasonVisits(Simulation sim, Business b) { return Visits(sim, Def(sim, b), Preset(b), b.Stars); }

        /// <summary>A day's visits: the season's over its days.</summary>
        public static long DayVisits(Simulation sim, Business b) { return SeasonVisits(sim, b) / sim.Clock.DaysPerSeason; }

        /// <summary>Closing time: the day's patients have paid.</summary>
        internal static void Day(Simulation sim, Business b, bool open)
        {
            if (open && Working(sim) == b)
            {
                long takings = SeasonVisits(sim, b) * FeeNow(sim, b) / sim.Clock.DaysPerSeason;
                if (takings > 0) b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.patientFees", "business:" + b.Id, new Posting(Account.Cash, takings), new Posting(Account.Sales, -takings));
                BusinessBooks.Sweep(sim, b);
            }
            if (Working(sim) == b) b.Stars += (Target(sim, b) - b.Stars).MulRatio(1, 10); // on the fee today's patients paid
            if (b.NextFee == 0) return;
            b.Fee = Fixed.FromInt(b.NextFee - 1); // a new fee applies from tomorrow (ADR 0282)
            b.NextFee = 0;
        }

        /// <summary>The fee level chosen: tomorrow's when one is waiting.</summary>
        public static int ChosenPreset(Business b) { return b.NextFee > 0 ? b.NextFee - 1 : Preset(b); }

        /// <summary>The stars it is heading for: from the doctor's skill, the fee, and a full waiting room.</summary>
        public static Fixed Target(Simulation sim, Business b)
        {
            ClinicBusinessDef d = Def(sim, b);
            People.Worker w = BusinessRules.HiredWorker(sim, b);
            Fixed skill = w == null ? Fixed.Zero : w.Skill;
            Fixed full = SeasonVisits(sim, b) >= 2L * d.Capacity ? Fixed.One : Fixed.Zero;
            return Clamp(Fixed.One + skill * Fixed.FromRatio(4, 100) + d.FeeStars[Preset(b)] - full, Fixed.Zero, Fixed.FromInt(5));
        }

        /// <summary>A season as planned: the visits at the usual fee and a new clinic's stars, against the doctor, repairs, wear and interest.</summary>
        public static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, long loan)
        {
            ClinicBusinessDef d = t.Clinic;
            long visits = Visits(sim, d, d.Usual, sim.Config.Game.Shops?.StartStars ?? Fixed.FromRatio(5, 2));
            long sales = visits * Fee(sim, d, d.Usual), cost = BusinessRules.Cost(sim, t);
            long repairs = Money.MulRate(MarketRules.Indexed(sim, t.EquipmentValue), t.RepairsShare); // as the books: on the equipment
            long depreciation = MarketRules.Indexed(sim, t.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, t.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = BusinessRules.Wage(sim, t);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                OwnGrams = visits, Sales = sales, Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan, Revenue = sales, Costs = costs,
                Profit = sales - costs, Cost = cost, CashNeeded = cost + wage,
            };
        }
    }
}
