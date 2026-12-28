using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;

namespace Sim.Core.Town
{
    /// <summary>
    /// The town's borrowing (spec 040 §3.1 to §3.4, US-166): development loans and town bonds for big works, at most 30% of the regular income a season, at a rate set by the council's credit
    /// rating on the day; debts are paid before the departments, and if the cash can't, the district pays and takes it back from the grants. From the Town the district's grants wait while the
    /// town holds more than a year's income (G10).
    /// </summary>
    public static class TownDebtRules
    {
        public static BorrowingDef Def(Simulation sim) { return TreasuryRules.Def(sim)?.Borrowing; }

        public static bool On(Simulation sim)
        {
            BorrowingDef d = Def(sim);
            return d != null && TreasuryRules.IsOpen(sim) && sim.State.Era != null && sim.State.Era.Current >= d.Era;
        }

        // ---- the regular income ----

        private static long Own(TreasuryReport r)
        {
            return -(r.Balance(Account.PitchRents) + r.Balance(Account.HouseTaxIncome) + r.Balance(Account.BusinessTaxIncome) + r.Balance(Account.MarketFeeIncome) + r.Balance(Account.TerminalFees) + r.Balance(Account.SortedWaste) + r.Balance(Account.SolarSales) + r.Balance(Account.ElectricityBills) + r.Balance(Account.WaterBills) + r.Balance(Account.Fees) + r.Balance(Account.LandUseFees));
        }

        /// <summary>A season with a surplus (spec 036 §3.8, ADR 0264): its regular income above what the departments needed plus the debt payments, nothing unpaid. Gifts and borrowing never count.</summary>
        public static bool IsSurplus(TreasuryReport r)
        {
            long needs = Needs(r), unpaid = 0;
            foreach (DepartmentRow row in r.Rows) unpaid += row.Unpaid;
            return unpaid == 0 && Regular(r) > needs + r.DebtService;
        }

        /// <summary>What the departments needed in the season.</summary>
        public static long Needs(TreasuryReport r)
        {
            long needs = 0;
            foreach (DepartmentRow row in r.Rows) needs += row.Needs;
            return needs;
        }

        /// <summary>The season's regular income: grants, taxes, rents and fees (never gifts, the start-up grant or borrowing).</summary>
        public static long Regular(TreasuryReport r) { return Own(r) - r.Balance(Account.GrantUntied) - r.Balance(Account.GrantTied) + r.PausedGrant; }

        private const int Closes = 4;

        /// <summary>The average a season of the last four closes' grants (held back or not), taxes, rents and fees. Gifts, the start-up grant and borrowed money never count.</summary>
        public static long RegularIncome(Simulation sim)
        {
            var reports = TreasuryRules.State(sim).Reports;
            long sum = 0;
            int n = System.Math.Min(Closes, reports.Count);
            for (int i = reports.Count - n; i < reports.Count; i++) sum += Regular(reports[i]);
            return n == 0 ? 0 : sum / n;
        }

        /// <summary>Whether the district holds its grant back at the next close: the town holds more than a year's regular income (G10).</summary>
        public static bool GrantsWait(Simulation sim)
        {
            if (!On(sim)) return false;
            long income = RegularIncome(sim);
            return income > 0 && TreasuryRules.State(sim).Cash > income * Def(sim).GrantWaitSeasons;
        }

        // ---- what debt costs ----

        private static long Share(TownDebt d) { return d.Borrowed / d.Seasons; }

        /// <summary>A season's cost of one debt: principal (a bond's set-aside counts the same) and this season's interest.</summary>
        public static long SeasonCost(TownDebt d) { return System.Math.Min(Share(d), d.Owed) + Money.MulRate(d.Owed, d.Rate); }

        public static long DebtCost(Simulation sim)
        {
            long sum = 0;
            foreach (TownDebt d in TreasuryRules.State(sim).Debts) sum += SeasonCost(d);
            return sum;
        }

        /// <summary>What a new debt of this amount would cost a season, at the rate of today's grade.</summary>
        public static long NewCost(Simulation sim, bool bond, long amount, int seasons)
        {
            Fixed rate = Rate(sim, bond);
            return rate < Fixed.Zero || seasons <= 0 ? 0 : amount / seasons + Money.MulRate(amount, rate);
        }

        /// <summary>The most that can be borrowed by a loan over <paramref name="seasons"/> for a work of this cost, in whole coins: what the room under the limit allows (0 when none).</summary>
        public static long MaxBorrow(Simulation sim, long cost, int seasons)
        {
            long room = Limit(sim) - DebtCost(sim);
            if (room <= 0) return 0;
            long lo = 0, hi = cost / Money.Coin;
            while (lo < hi)
            {
                long mid = (lo + hi + 1) / 2;
                if (NewCost(sim, false, mid * Money.Coin, seasons) <= room) lo = mid; else hi = mid - 1;
            }
            return lo * Money.Coin;
        }

        /// <summary>The most a season's debt may cost: 30% of the regular income.</summary>
        public static long Limit(Simulation sim) { return Money.MulRate(RegularIncome(sim), Def(sim).BurdenLimit); }

        public static long Advance(Simulation sim) { return -TreasuryRules.State(sim).Ledger.Balance(Account.DistrictAdvance); }

        public static long Reserve(Simulation sim) { return TreasuryRules.State(sim).Ledger.Balance(Account.TownBondReserve); }

        // ---- the rating ----

        /// <summary>The four parts (§3.3): each a figure and its points, 0 to 2.</summary>
        public struct Parts
        {
            public Fixed OwnShare, CashSeasons, Burden;
            public int Surplus, OwnPoints, SurplusPoints, CashPoints, BurdenPoints;
            public int Points { get { return OwnPoints + SurplusPoints + CashPoints + BurdenPoints; } }
        }

        private static int Score(Fixed v, Fixed[] bounds) { return v < bounds[0] ? 0 : v > bounds[1] ? 2 : 1; }

        public static Parts Read(Simulation sim)
        {
            BorrowingDef def = Def(sim);
            TreasuryState s = TreasuryRules.State(sim);
            var p = new Parts();
            long own = 0, regular = 0;
            int n = System.Math.Min(Closes, s.Reports.Count);
            for (int i = s.Reports.Count - n; i < s.Reports.Count; i++)
            {
                TreasuryReport r = s.Reports[i];
                own += Own(r);
                regular += Regular(r);
                long needs = 0, unpaid = 0;
                foreach (DepartmentRow row in r.Rows) { needs += row.Needs; unpaid += row.Unpaid; }
                if (unpaid == 0 && Regular(r) > needs + r.DebtService) p.Surplus++;
            }
            long spend = DebtCost(sim);
            for (int dept = 0; dept < TreasuryState.Departments; dept++) spend += TreasuryRules.Needs(sim, dept);
            long income = RegularIncome(sim);
            p.OwnShare = regular <= 0 ? Fixed.Zero : Fixed.FromRatio(own, regular);
            p.CashSeasons = spend <= 0 ? Fixed.FromInt(100) : Fixed.FromRatio(s.Cash, spend);
            p.Burden = income <= 0 ? (DebtCost(sim) > 0 ? Fixed.One : Fixed.Zero) : Fixed.FromRatio(DebtCost(sim), income);
            p.OwnPoints = Score(p.OwnShare, def.OwnIncome);
            p.SurplusPoints = p.Surplus < def.SurplusCloses[0].RoundToLong() ? 0 : p.Surplus >= def.SurplusCloses[1].RoundToLong() ? 2 : 1;
            p.CashPoints = Score(p.CashSeasons, def.CashSeasons);
            p.BurdenPoints = p.Burden > def.Burden[1] ? 0 : p.Burden < def.Burden[0] ? 2 : 1;
            return p;
        }

        /// <summary>The points in force: the last close's reading (today's before the first), or 0 while an advance is recent or unpaid.</summary>
        public static int Points(Simulation sim)
        {
            TreasuryState s = TreasuryRules.State(sim);
            if (s.LowCloses > 0 || Advance(sim) > 0) return 0;
            return s.RatingPoints >= 0 ? s.RatingPoints : Read(sim).Points;
        }

        /// <summary>The grade's index in content, best first.</summary>
        public static int Grade(Simulation sim)
        {
            var grades = Def(sim).Grades;
            int points = Points(sim);
            for (int i = 0; i < grades.Count; i++) if (points >= grades[i].Points) return i;
            return grades.Count - 1;
        }

        /// <summary>Today's rate a season for a loan or a bond; below zero when the grade takes no bond.</summary>
        public static Fixed Rate(Simulation sim, bool bond)
        {
            CreditGradeDef g = Def(sim).Grades[Grade(sim)];
            return bond ? g.BondRate : g.LoanRate;
        }

        // ---- borrowing ----

        /// <summary>Whether this much can be borrowed for a work of this cost (§3.1, §3.2, §3.4).</summary>
        public static RejectReason Check(Simulation sim, long cost, bool bond, long amount, int seasons)
        {
            if (!On(sim)) return RejectReason.NoBorrowing;
            BorrowingDef d = Def(sim);
            if (cost < MarketRules.Indexed(sim, bond ? d.BondMinWork : d.LoanMinWork)) return RejectReason.WorkTooSmall;
            if (amount <= 0 || amount > cost) return RejectReason.InvalidArgument;
            if (seasons < (bond ? d.BondMinSeasons : d.LoanMinSeasons) || seasons > (bond ? d.BondMaxSeasons : d.LoanMaxSeasons)) return RejectReason.InvalidArgument;
            if (Advance(sim) > 0) return RejectReason.DistrictOwed;
            if (Rate(sim, bond) < Fixed.Zero) return RejectReason.RatingTooLow;
            return DebtCost(sim) + NewCost(sim, bond, amount, seasons) > Limit(sim) ? RejectReason.OverDebtLimit : RejectReason.None;
        }

        /// <summary>The part of this season left, by time: what the first close charges a new debt for (§3.4).</summary>
        public static Fixed PartLeft(Simulation sim)
        {
            long length = sim.Clock.SecondsPerSeason;
            return Fixed.FromRatio(length - sim.State.Clock.SimTime % length, length);
        }

        /// <summary>The money comes in as a debt (the caller has checked); the work is then paid from the town's cash.</summary>
        internal static void Borrow(Simulation sim, string workId, bool bond, long amount, int seasons)
        {
            TreasuryState s = TreasuryRules.State(sim);
            long now = sim.State.Clock.SimTime;
            var debt = new TownDebt
            {
                Id = s.NextDebtId++, Bond = bond, WorkId = workId, Borrowed = amount, Owed = amount, Rate = Rate(sim, bond), Seasons = seasons,
                FirstShare = PartLeft(sim),
            };
            s.Debts.Add(debt);
            s.Ledger.Post(now, sim.Period, bond ? "ledger.townBond" : "ledger.townLoan", "works:" + workId, new Posting(Account.Cash, amount), new Posting(bond ? Account.TownBonds : Account.TownLoans, -amount));
            sim.Emit(new TownBorrowed(now, bond, amount));
        }

        // ---- the close (§3.4) ----

        /// <summary>The district takes back what it advanced from the grants first.</summary>
        internal static void RepayAdvance(Simulation sim, long closing, long grants)
        {
            long repay = System.Math.Min(Advance(sim), grants);
            if (repay > 0) TreasuryRules.State(sim).Ledger.Post(sim.State.Clock.SimTime, closing, "ledger.townAdvanceRepaid", "district", new Posting(Account.DistrictAdvance, repay), new Posting(Account.Cash, -repay));
        }

        private static void Pay(Simulation sim, long closing, long amount, Account to, string key, string reference)
        {
            if (amount <= 0) return;
            TreasuryState s = TreasuryRules.State(sim);
            s.Ledger.Post(sim.State.Clock.SimTime, closing, key, reference, new Posting(to, amount), new Posting(Account.Cash, -amount));
        }

        /// <summary>Each debt's interest, principal or set-aside, and any bond due; the district pays what the cash can't. Returns the season's debt service.</summary>
        internal static long PayDebts(Simulation sim, long closing)
        {
            TreasuryState s = TreasuryRules.State(sim);
            if (s.LowCloses > 0) s.LowCloses--;
            long total = 0, now = sim.State.Clock.SimTime, redeemed = 0;
            for (int i = 0; i < s.Debts.Count; i++)
            {
                TownDebt d = s.Debts[i];
                bool last = d.FirstShare + Fixed.FromInt(d.Closes) >= Fixed.FromInt(d.Seasons);
                Fixed part = d.Closes == 0 ? d.FirstShare : Fixed.One;
                long interest = Money.MulRate(Money.MulRate(d.Owed, d.Rate), part);
                long principal = last ? (d.Bond ? d.Borrowed - d.SetAside : d.Owed) : System.Math.Min(Money.MulRate(Share(d), part), d.Bond ? d.Borrowed - d.SetAside : d.Owed);
                long due = interest + principal;
                if (due > s.Ledger.Cash)
                {
                    long short_ = due - s.Ledger.Cash;
                    s.Ledger.Post(now, closing, "ledger.townAdvance", "district", new Posting(Account.Cash, short_), new Posting(Account.DistrictAdvance, -short_));
                    s.LowCloses = Def(sim).AdvanceCloses;
                    sim.Emit(new DistrictAdvanced(now, short_));
                }
                string reference = "debt:" + d.Id;
                Pay(sim, closing, interest, Account.TownInterest, "ledger.townInterest", reference);
                if (d.Bond)
                {
                    Pay(sim, closing, principal, Account.TownBondReserve, "ledger.townSetAside", reference);
                    d.SetAside += principal;
                    if (last)
                    {
                        s.Ledger.Post(now, closing, "ledger.townBondRepaid", reference, new Posting(Account.TownBonds, d.Borrowed), new Posting(Account.TownBondReserve, -d.Borrowed));
                        redeemed += d.Borrowed;
                        d.Owed = 0;
                    }
                }
                else
                {
                    Pay(sim, closing, principal, Account.TownLoans, "ledger.townRepay", reference);
                    d.Owed -= principal;
                }
                d.Closes++;
                total += due;
            }
            s.Debts.RemoveAll(d => d.Owed <= 0);
            if (total > 0) sim.Emit(new TownDebtPaid(now, total));
            if (redeemed > 0) sim.Emit(new TownBondRedeemed(now, redeemed));
            return total;
        }

        /// <summary>The rating read at the close (§3.3).</summary>
        internal static void ReadAtClose(Simulation sim)
        {
            TreasuryState s = TreasuryRules.State(sim);
            int before = Grade(sim);
            s.RatingPoints = Read(sim).Points;
            int after = Grade(sim);
            if (after != before) sim.Emit(new RatingChanged(sim.State.Clock.SimTime, before, after));
        }
    }
}
