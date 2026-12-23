using System.Collections.Generic;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.Business
{
    /// <summary>Whether your construction firm takes a build (spec 038 §3.4, G14, G16).</summary>
    public enum FirmWhy
    {
        /// <summary>It takes the build.</summary>
        Takes = 0,

        /// <summary>You have no firm (the card says nothing about it).</summary>
        NoFirm = 1,

        /// <summary>It is being built, closed for the season's wages, or shut.</summary>
        Closed = 2,

        /// <summary>Nobody runs it: no foreman hired and not run by you.</summary>
        NoForeman = 3,

        /// <summary>The pool has fewer mason-days left than the build needs: townspeople masons or the gang build it (G14).</summary>
        Short = 4,

        /// <summary>The council's works never come to your firm before tenders (AC-10).</summary>
        NotForCouncil = 5,
    }

    /// <summary>What the firm would do with a build: the card's line.</summary>
    public sealed class FirmOffer
    {
        public FirmWhy Why { get; internal set; }
        public Business Firm { get; internal set; }

        /// <summary>The build's mason-days, the pool left, and what the firm earns for them (1/100 coin, at today's prices).</summary>
        public long Days { get; internal set; }
        public long PoolLeft { get; internal set; }
        public long Pay { get; internal set; }

        /// <summary>How many times faster than a mason's hours the firm builds.</summary>
        public int Speed { get; internal set; }
    }

    /// <summary>
    /// Your construction firm (spec 038 §3.4, US-305): a pool of mason-days (<c>masonDays</c> of its size) that refills at each close. It serves, in the order they come, your own
    /// builds at 800 a day, the town's builders at 1,250, and at the close sells what is left to outside contracts at 850. A build it takes uses all its mason-days from the pool
    /// (G14) and goes at a third of the hours; it pays nothing back if it is cancelled (G15); the council's works never come to it before tenders (AC-10).
    /// </summary>
    public static class FirmRules
    {
        /// <summary>Your firm, open or not (one only), or null.</summary>
        public static Business Of(Simulation sim)
        {
            if (sim.State.Businesses == null) return null;
            foreach (Business b in sim.State.Businesses.Businesses)
                if (b.Status != BusinessStatus.Closed && b.Firm != null) return b;
            return null;
        }

        /// <summary>The firm is open, run by someone and its crew paid: it can take work.</summary>
        public static bool Working(Simulation sim, Business b)
        {
            return b != null && b.Firm != null && b.Status == BusinessStatus.Open && BusinessRules.Staffed(sim, b) && CrewRules.Paid(sim, b);
        }

        /// <summary>A season's mason-days for a firm of its size.</summary>
        public static long SeasonDays(Simulation sim, Business b) { return Town.ScholarshipRules.WithEngineer(sim, b, BusinessRules.TypeOf(sim, b).Crew.Sizes[b.Crewed.Size].Capacity); }

        /// <summary>What the firm earns for <paramref name="days"/> of one kind of work, at today's prices (1/100 coin).</summary>
        public static long Rate(Simulation sim, FirmDef f, int kind, long days)
        {
            long perDay = kind == FirmState.Own ? f.RateOwn : kind == FirmState.Builders ? f.RateBuilders : f.RateOutside;
            return MarketRules.Indexed(sim, perDay * days);
        }

        /// <summary>The firm's answer for a build of <paramref name="owner"/> needing <paramref name="days"/> mason-days.</summary>
        public static FirmOffer Offer(Simulation sim, int owner, long days, bool tender = false)
        {
            var o = new FirmOffer { Days = days };
            if (owner == BuildProject.Town && !tender) { o.Why = FirmWhy.NotForCouncil; return o; } // council work goes to the firm only by a tender (spec 041 §3.8)
            Business b = Of(sim);
            if (b == null) { o.Why = FirmWhy.NoFirm; return o; }
            o.Firm = b;
            o.PoolLeft = b.Status == BusinessStatus.Open ? b.Firm.PoolLeft : 0;
            FirmDef f = BusinessRules.TypeOf(sim, b).Firm;
            o.Pay = Rate(sim, f, owner == BuildProject.Yours ? FirmState.Own : FirmState.Builders, days);
            o.Speed = f.Speed;
            if (b.Status != BusinessStatus.Open) { o.Why = FirmWhy.Closed; return o; }
            if (!BusinessRules.Staffed(sim, b)) { o.Why = FirmWhy.NoForeman; return o; }
            // The households' close (the builders' purchases) runs before the new season's wages are paid: the crew paid for the season that ended counts then.
            if (!CrewRules.Paid(sim, b) && b.Crewed.PaidPeriod < sim.Period - 1) { o.Why = FirmWhy.Closed; return o; }
            o.Why = days > b.Firm.PoolLeft ? FirmWhy.Short : FirmWhy.Takes;
            return o;
        }

        /// <summary>The firm takes <paramref name="days"/> from its pool and is paid <paramref name="pay"/> for them, in its own books by the kind of work.</summary>
        private static void Pay(Simulation sim, Business b, int kind, long days, long pay, string reference)
        {
            long t = sim.State.Clock.SimTime;
            b.Firm.PoolLeft -= days;
            b.Firm.Days[kind] += days;
            b.Firm.Earned[kind] += pay;
            b.Ledger.Post(t, sim.Period, kind == FirmState.Council ? "ledger.firmCouncil" : "ledger.firmWork", reference, new Posting(Account.Cash, pay), new Posting(Account.ServiceIncome, -pay));
            HaulageRules.ChargeDays(sim, b, days); // its tools and gang carried to the site (spec 039 §3.4)
        }

        /// <summary>A won road tender: the firm's days and pay are taken when the road is commissioned, though the paving starts after the sanction (spec 041 §3.8, G29).</summary>
        internal static void PayCouncil(Simulation sim, long days, long pay, string reference)
        {
            Business b = Of(sim);
            if (b != null) Pay(sim, b, FirmState.Council, days, pay, reference);
        }

        /// <summary>The build starts with the firm: its mason-days leave the pool and the firm is paid (your own: from your cash, as capital in the firm).</summary>
        internal static void Serve(Simulation sim, BuildProject p, BuildQuote q)
        {
            Business b = Of(sim);
            if (b == null) return;
            long t = sim.State.Clock.SimTime;
            int kind = p.Owner == BuildProject.Yours ? FirmState.Own : p.Owner == BuildProject.Town ? FirmState.Council : FirmState.Builders;
            Pay(sim, b, kind, q.MasonDays, q.MasonPay, "build:" + p.Id);
            if (kind != FirmState.Own) return;
            // Your own build: the mason part of its cost is what you paid your firm, not an asset of the house (its labour is the firm's wages): it is moved out of Buildings into your investment in the firm.
            sim.State.Ledger.Post(t, sim.Period, "ledger.firmWork", "build:" + p.Id, new Posting(Account.InvestmentInBusinesses, q.MasonPay), new Posting(Account.Buildings, -q.MasonPay));
            p.Paid -= q.MasonPay;
            if (p.House == 0) return;
            if (p.Upgrade) { Land.Building h = sim.State.Land.Buildings.Find(x => x.Id == p.House); if (h != null) h.Cost -= q.MasonPay; }
            else { People.Construction c = sim.State.Citizens.Constructions.Find(x => x.Id == p.House); if (c != null) c.Cost -= q.MasonPay; }
        }

        /// <summary>The season ahead as planned: a usual season's work at today's rates against the crew, repairs and wear (spec 038 §3.4).</summary>
        internal static BusinessRules.Projection Projected(Simulation sim, BusinessTypeDef t, bool runYourself, long loan, int size)
        {
            CrewSize s = t.Crew.Sizes[size];
            long builders = s.Capacity * t.Firm.UsualBuildersPercent / 100, outside = s.Capacity - builders;
            long sales = Rate(sim, t.Firm, FirmState.Builders, builders) + Rate(sim, t.Firm, FirmState.Outside, outside);
            long cost = BusinessRules.Cost(sim, t, -1, size);
            long repairs = Money.MulRate(cost, t.RepairsShare);
            long depreciation = MarketRules.Indexed(sim, s.BuildingValue) / t.BuildingLifeSeasons + MarketRules.Indexed(sim, s.EquipmentValue) / t.EquipmentLifeSeasons;
            long wage = (runYourself ? 0 : BusinessRules.Wage(sim, t)) + CrewRules.SeasonWage(sim, t, size);
            long interest = loan <= 0 || sim.State.Credit == null ? 0
                : Money.MulRate(loan, CreditRules.Rate(sim.Config.Game.Credit.Lenders[sim.Config.Game.Credit.IndexOfLender(BusinessRules.Defs(sim).LenderId)], sim.State.Credit.Score));
            long costs = repairs + depreciation + wage + interest;
            return new BusinessRules.Projection
            {
                OwnGrams = builders, AreaGrams = outside, Sales = sales, Repairs = repairs, Depreciation = depreciation, Wage = wage, Interest = interest, Loan = loan,
                Revenue = sales, Costs = costs, Profit = sales - costs, Cost = cost, CashNeeded = cost + wage,
            };
        }

        /// <summary>The firm opens: its season's pool.</summary>
        internal static void Opened(Simulation sim, Business b)
        {
            if (b.Firm != null) b.Firm.PoolLeft = SeasonDays(sim, b);
        }

        /// <summary>At each close, before the new season's crew: what is left of the pool goes to outside contracts at their rate, the season is kept for the sheet and the pool refills.</summary>
        internal static void Close(Simulation sim, Business b)
        {
            FirmState s = b.Firm;
            if (s == null || b.Status != BusinessStatus.Open) return;
            // At the close the period has moved on: the crew paid for the season that ended is what counts (the new season's wages are paid after this).
            if (BusinessRules.Staffed(sim, b) && b.Crewed.PaidPeriod >= sim.Period - 1 && s.PoolLeft > 0)
            {
                long pay = Rate(sim, BusinessRules.TypeOf(sim, b).Firm, FirmState.Outside, s.PoolLeft);
                s.Days[FirmState.Outside] += s.PoolLeft;
                s.Earned[FirmState.Outside] += pay;
                b.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "ledger.firmOutside", "business:" + b.Id, new Posting(Account.Cash, pay), new Posting(Account.ServiceIncome, -pay));
                HaulageRules.ChargeDays(sim, b, s.PoolLeft);
            }
            for (int k = 0; k < FirmState.Kinds; k++) { s.LastDays[k] = s.Days[k]; s.LastEarned[k] = s.Earned[k]; s.Days[k] = 0; s.Earned[k] = 0; }
            s.PoolLeft = SeasonDays(sim, b);
        }
    }
}
