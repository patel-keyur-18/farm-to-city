using System.Collections.Generic;
using System.Numerics;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Maths;

namespace Sim.Core.Finance
{
    /// <summary>A lender's credit limit and the terms behind it, for the loan sheet and its Why? (spec 005 §3.6).</summary>
    public sealed class CreditLimit
    {
        public long Collateral { get; internal set; }

        /// <summary>The animals the lender lends against, at their fair value (spec 012 §3.12).</summary>
        public long Livestock { get; internal set; }

        /// <summary>Family houses at their book value (the home loan, spec 014 §3.4, ADR 0071).</summary>
        public long Houses { get; internal set; }

        /// <summary>Bought machines at their book value (the tractor loan, spec 013 §3.2).</summary>
        public long Equipment { get; internal set; }
        public long AverageFarmProfit { get; internal set; }
        public bool ScoreTooLow { get; internal set; }
        public Fixed ScoreFactor { get; internal set; }
        public long RawLimit { get; internal set; }
        public long EraCap { get; internal set; }
        public long Owed { get; internal set; }

        /// <summary>What can still be borrowed, rounded down to a whole 100 coins.</summary>
        public long Limit { get; internal set; }
    }

    /// <summary>Spec 005's pure credit formulas: rates, the credit limit, and interest.</summary>
    public static class CreditRules
    {
        private const long HundredCoins = 10_000;

        /// <summary>The rate fixed when a loan is taken: <c>baseRate + slope × max(0, refScore − score) ÷ 100</c> (spec 005 §3.6).</summary>
        public static Fixed Rate(LenderDef lender, int score)
        {
            int below = lender.RefScore - score;
            return below <= 0 ? lender.BaseRate : lender.BaseRate + lender.RateSlopePer100.MulRatio(below, 100);
        }

        /// <summary>Σ market value of owned non-protected land plus book value of non-protected buildings, plus <paramref name="extra"/> (a parcel being bought).</summary>
        public static long Collateral(Simulation sim, long extra = 0, int excludeParcel = -1)
        {
            long sum = extra;
            foreach (Parcel p in sim.State.Land.Parcels)
                if (p.Owned && !p.Protected && p.Id != excludeParcel) sum += LandRules.ParcelPrice(sim, p);
            foreach (Building b in sim.State.Land.Buildings)
                if (b.TileId >= 0 && !People.HouseRules.IsHouse(sim, b) && !sim.State.Land.Parcels[sim.State.Land.Tiles[b.TileId].ParcelId].Protected) sum += b.Cost - b.Depreciated; // the godown in town (no tile) can't be seized, so it isn't collateral (ADR 0087)
            return sum;
        }

        /// <summary>
        /// Σ family houses at book value, plus <paramref name="extra"/> (a house being built): the home loan counts them wherever they
        /// stand (spec 014 §3.4, ADR 0071); one on inherited land is never seized, so the bank carries that risk.
        /// </summary>
        public static long HouseCollateral(Simulation sim, long extra = 0)
        {
            long sum = extra;
            if (sim.State.Citizens == null) return sum;
            foreach (Building b in sim.State.Land.Buildings) if (People.HouseRules.IsHouse(sim, b)) sum += b.Cost - b.Depreciated;
            foreach (People.Construction c in sim.State.Citizens.Constructions) sum += c.Cost;
            return sum;
        }

        /// <summary>
        /// Σ owned animals at their fair value (price × index × health, the fair's full price before its cut), plus <paramref name="extra"/>
        /// (an animal being bought), less <paramref name="excludeAnimal"/> (spec 012 §3.12).
        /// </summary>
        public static long LivestockCollateral(Simulation sim, long extra = 0, long excludeAnimal = -1)
        {
            long sum = extra;
            if (sim.State.Livestock == null) return sum;
            foreach (Livestock.Animal a in sim.State.Livestock.Animals)
                if (a.Id != excludeAnimal && a.Stage != Livestock.AnimalStage.Heifer) // a growing heifer secures nothing (ADR 0135)
                    sum += Money.MulRate(Market.MarketRules.Indexed(sim, sim.Config.Game.Livestock.Animals[a.Kind].Price), a.Health);
            return sum;
        }

        /// <summary>max(0, mean farm profit of the last up to 4 closed seasons); 0 before the first close.</summary>
        public static long AverageFarmProfit(Simulation sim)
        {
            var reports = sim.State.Finance.Reports;
            int n = System.Math.Min(4, reports.Count);
            if (n == 0) return 0;
            long sum = 0;
            for (int i = reports.Count - n; i < reports.Count; i++) sum += reports[i].FarmProfit;
            return System.Math.Max(0, sum / n);
        }

        /// <summary>The principal outstanding to a lender (arrears included).</summary>
        public static long Owed(Simulation sim, int lender)
        {
            long sum = 0;
            foreach (Loan l in sim.State.Credit.Loans)
                if (l.IsOpen && l.Lender == lender) sum += l.Principal;
            return sum;
        }

        /// <summary>
        /// <c>limit = max(0, min(eraCap, (base + ltv × collateral + incomeMultiple × avgIncome) × scoreFactor) − owed)</c>, rounded down
        /// to a whole 100 coins (spec 005 §3.6). <paramref name="extraCollateral"/> is the parcel a land-purchase loan buys (ADR 0028).
        /// </summary>
        public static CreditLimit Limit(Simulation sim, int lender, long extraCollateral = 0, long extraLivestock = 0, long extraHouse = 0, long extraEquipment = 0)
        {
            CreditDefs credit = sim.Config.Game.Credit;
            LenderDef def = credit.Lenders[lender];
            int score = sim.State.Credit.Score;
            var r = new CreditLimit
            {
                Collateral = def.Secured ? Collateral(sim, extraCollateral) : 0,
                Livestock = def.Secured ? LivestockCollateral(sim, extraLivestock) : 0,
                Houses = def.Secured && def.HouseLtv > Fixed.Zero ? HouseCollateral(sim, extraHouse) : 0,
                Equipment = def.Secured && def.EquipmentLtv > Fixed.Zero ? Sim.Core.Equipment.EquipmentRules.Collateral(sim, extraEquipment) : 0,
                AverageFarmProfit = AverageFarmProfit(sim),
                EraCap = EraCap(sim, def),
                Owed = Owed(sim, lender),
            };
            if (score < def.MinScore) { r.ScoreTooLow = true; r.ScoreFactor = Fixed.Zero; return r; }
            r.ScoreFactor = !def.ScoreScaledLimit || credit.Score.FullScore <= def.MinScore ? Fixed.One
                : Fixed.Parse("0.5") + Fixed.Parse("0.5") * Min1(Fixed.FromInt(score - def.MinScore) / Fixed.FromInt(credit.Score.FullScore - def.MinScore));
            r.RawLimit = def.BaseLimit + Money.MulRate(r.Collateral, def.CollateralLtv) + Money.MulRate(r.Livestock, def.LivestockLtv) + Money.MulRate(r.Houses, def.HouseLtv)
                + Money.MulRate(r.Equipment, def.EquipmentLtv) + Money.MulRate(r.AverageFarmProfit, def.IncomeMultiple);
            long scaled = Money.MulRate(r.RawLimit, r.ScoreFactor);
            long room = System.Math.Min(r.EraCap, scaled) - r.Owed;
            r.Limit = room <= 0 ? 0 : room - room % HundredCoins;
            return r;
        }

        /// <summary>The cap of the latest era reached that the lender names (the co-op bank's rises with the Village, spec 018 §3.5).</summary>
        public static long EraCap(Simulation sim, LenderDef def)
        {
            long cap = def.EraCaps[LenderDef.HomesteadEra];
            var eras = sim.Config.Game.Onboarding?.Eras;
            if (eras != null && sim.State.Era != null)
                for (int i = 0; i <= sim.State.Era.Current && i < eras.Count; i++)
                    if (def.EraCaps.TryGetValue(eras[i].Id, out long c)) cap = c;
            return cap;
        }

        private static Fixed Min1(Fixed v) { return v > Fixed.One ? Fixed.One : v; }

        /// <summary>
        /// Whether a loan could be taken (shared by TakeLoan and the financing of BuyParcel): the rejection reason, or None.
        /// <paramref name="lender"/> is the lender's index, or −1 for an unknown lender.
        /// </summary>
        internal static RejectReason Check(Simulation sim, string lenderId, long amount, int term, long extraCollateral, out int lender, long extraLivestock = 0, long extraHouse = 0, long extraEquipment = 0)
        {
            lender = -1;
            CreditDefs credit = sim.Config.Game == null ? null : sim.Config.Game.Credit;
            if (credit == null || sim.State.Credit == null) return RejectReason.UnknownLender;
            lender = credit.IndexOfLender(lenderId);
            if (lender < 0) return RejectReason.UnknownLender;
            LenderDef def = credit.Lenders[lender];
            if (amount <= 0 || amount % Money.Coin != 0) return RejectReason.InvalidAmount;
            if (amount < def.MinAmount) return RejectReason.BelowMinimum;
            if (term < def.MinTerm || term > def.MaxTerm) return RejectReason.InvalidTerm;
            CreditLimit limit = Limit(sim, lender, extraCollateral, extraLivestock, extraHouse, extraEquipment);
            if (limit.ScoreTooLow) return RejectReason.ScoreTooLow;
            if (amount > limit.Limit) return RejectReason.OverLimit;
            return RejectReason.None;
        }

        /// <summary><c>round(money × rate × seconds ÷ S)</c>, one exact product rounded once, ties away from zero (spec 005 §3.6).</summary>
        internal static long Interest(long money, Fixed rate, long seconds, long seasonSeconds)
        {
            if (money <= 0 || seconds <= 0 || rate.Raw == 0) return 0;
            BigInteger num = new BigInteger(money) * rate.Raw * seconds;
            BigInteger den = new BigInteger(seasonSeconds) << Fixed.FractionBits;
            BigInteger q = BigInteger.DivRem(num, den, out BigInteger r);
            if (r * 2 >= den) q += 1;
            return (long)q;
        }

        /// <summary>
        /// What the next season close will ask (spec 005 §3.6): the interest owed and accruing up to the close, any arrears, and the
        /// principal due then (none at a part-season first close; all of it at the last; a bank's part of it in between). Paying back
        /// what you borrowed is principal, not a cost.
        /// </summary>
        public static long NextPayment(Simulation sim, Loan loan, out long interestDue, out long principalDue, bool atClose = false)
        {
            interestDue = principalDue = 0;
            if (!loan.IsOpen) return 0;
            // atClose: asked inside the close itself, once interest is accrued to the boundary: the close is now, not a season on.
            long S = sim.Clock.SecondsPerSeason, close = atClose ? sim.State.Clock.SimTime : (sim.State.Clock.SimTime / S + 1) * S;
            AccruedSince(sim, loan, close, out long interest, out long penalty);
            long principal = loan.FirstClosePartial ? loan.ArrearsPrincipal
                : loan.Remaining <= 1 ? loan.Principal
                : loan.ArrearsPrincipal + (loan.Schedule == LoanSchedule.Bullet ? 0 : System.Math.Min(loan.InstalmentBase, loan.Principal - loan.ArrearsPrincipal));
            interestDue = loan.ArrearsInterest + loan.InterestAccrued + interest + penalty;
            principalDue = principal;
            return interestDue + principalDue;
        }

        /// <summary>
        /// Interest and penalty interest accrued on a loan from its segment start to <paramref name="now"/> (not yet posted).
        /// Scheduled principal accrues at the rate; arrears (unpaid principal and interest) at rate + penalty rate, the penalty
        /// part being penalty interest (spec 005 §3.6).
        /// </summary>
        public static void AccruedSince(Simulation sim, Loan loan, long now, out long interest, out long penalty)
        {
            long S = sim.Clock.SecondsPerSeason, secs = now - loan.SegmentStart;
            long arrears = loan.ArrearsPrincipal + loan.ArrearsInterest;
            interest = Interest(loan.Principal - loan.ArrearsPrincipal, loan.Rate, secs, S) + Interest(arrears, loan.Rate, secs, S);
            penalty = Interest(arrears, loan.PenaltyRate, secs, S);
        }

        /// <summary>Interest and penalty accrued but not yet posted, over all open loans: part of what is owed now (net worth, ADR 0038).</summary>
        public static long AccruedUnposted(Simulation sim)
        {
            if (sim.State.Credit == null) return 0;
            long sum = 0, now = sim.State.Clock.SimTime;
            foreach (Loan l in sim.State.Credit.Loans)
            {
                if (!l.IsOpen || l.BusinessId != 0) continue; // a business loan's interest is on its books
                AccruedSince(sim, l, now, out long i, out long p);
                sum += i + p;
            }
            return sum;
        }

        /// <summary>What a loan in arrears needs paid to be cured, now: the missed instalments with all the interest run up (ADR 0330).</summary>
        public static long OverdueNow(Simulation sim, Loan loan)
        {
            if (!loan.IsOpen || !loan.HasArrears) return 0;
            AccruedSince(sim, loan, sim.State.Clock.SimTime, out long i, out long p);
            return loan.ArrearsPrincipal + loan.ArrearsInterest + loan.InterestAccrued + i + p;
        }

        /// <summary>What of a loan's overdue falls on the founder's own money: all of it, or for a business's loan what its cash can't pay (your guarantee).</summary>
        public static long OverdueYours(Simulation sim, Loan loan)
        {
            long due = OverdueNow(sim, loan);
            return loan.BusinessId == 0 ? due : System.Math.Max(0, due - sim.State.Businesses.Find(loan.BusinessId).Ledger.Cash);
        }

        /// <summary>The businesses whose cash a lender may reach when a notice runs out (ADR 0331): open or being built, and not in default themselves.</summary>
        internal static IEnumerable<Business.Business> Reached(Simulation sim)
        {
            if (sim.State.Businesses == null) yield break;
            foreach (Business.Business b in sim.State.Businesses.Businesses)
            {
                Loan own = b.LoanId == 0 ? null : sim.State.Credit.Find(b.LoanId);
                if (b.Status != Business.BusinessStatus.Closed && (own == null || own.State != LoanState.Defaulted)) yield return b;
            }
        }

        /// <summary>The money of yours a lender takes after your cash: the savings deposit, your shares and what you could draw from your businesses (ADR 0331, spec 053 §3.3).</summary>
        public static long Reachable(Simulation sim)
        {
            long sum = SavingsRules.Balance(sim) + ShareRules.Raisable(sim);
            foreach (Business.Business b in Reached(sim)) sum += Business.BusinessBooks.Drawable(b);
            return sum;
        }

        /// <summary>Everything owed on a loan now: principal, arrears interest, interest accrued and not yet posted.</summary>
        public static long OwedNow(Simulation sim, Loan loan)
        {
            if (!loan.IsOpen) return 0;
            AccruedSince(sim, loan, sim.State.Clock.SimTime, out long i, out long p);
            return loan.Principal + loan.ArrearsInterest + loan.InterestAccrued + i + p;
        }
    }
}
