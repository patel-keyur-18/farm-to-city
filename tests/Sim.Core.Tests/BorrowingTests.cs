using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>The town's borrowing (spec 040 §3.1 to §3.4, G10; AC-1 to AC-7, AC-13).</summary>
    public class BorrowingTests
    {
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        /// <summary>A Town just past a close, its books holding four seasons of 1,00,000 coins of grant each (a regular income of 1,00,000).</summary>
        private static Simulation Town(long income = 100_000)
        {
            Simulation sim = Uses.Town();
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Books(sim, income);
            return sim;
        }

        /// <summary>Four closed seasons of this much grant each and an A rating: a town that may borrow.</summary>
        internal static void Books(Simulation sim, long income)
        {
            T(sim).Reports.Clear();
            for (int i = 0; i < 4; i++)
                T(sim).Reports.Add(new TreasuryReport { Period = i, Balances = new List<KeyValuePair<Account, long>> { new KeyValuePair<Account, long>(Account.GrantUntied, -income * Coin) }, Rows = new List<DepartmentRow>() });
            T(sim).RatingPoints = 6; // A
        }

        private static void Fill(Simulation sim, long coins)
        {
            T(sim).Ledger.Post(Now(sim), sim.Period, "ledger.townGift", "test", new Posting(Account.Cash, coins * Coin), new Posting(Account.GiftsFromFounder, -coins * Coin));
        }

        // AC-1: nothing before the Town; a loan needs a work of 1,00,000 and a bond one of 3,00,000 at BBB or better; nothing while the district is owed.
        [Test]
        public void Eligible()
        {
            Assert.That(TownDebtRules.Check(Uses.Township(), 150_000 * Coin, false, 10_000 * Coin, 8), Is.EqualTo(RejectReason.NoBorrowing));
            Simulation sim = Town(1_000_000);
            Assert.That(TownDebtRules.Check(sim, 30_000 * Coin, false, 10_000 * Coin, 8), Is.EqualTo(RejectReason.WorkTooSmall));
            Assert.That(TownDebtRules.Check(sim, 200_000 * Coin, true, 10_000 * Coin, 8), Is.EqualTo(RejectReason.WorkTooSmall));
            Assert.That(TownDebtRules.Check(sim, 200_000 * Coin, false, 10_000 * Coin, 3), Is.EqualTo(RejectReason.InvalidArgument), "at least 4 seasons");
            T(sim).RatingPoints = 0;
            Assert.That(TownDebtRules.Check(sim, 5_000_000 * Coin, true, 100_000 * Coin, 8), Is.EqualTo(RejectReason.RatingTooLow));
            T(sim).Ledger.Post(Now(sim), sim.Period, "x", "x", new Posting(Account.Cash, Coin), new Posting(Account.DistrictAdvance, -Coin));
            Assert.That(TownDebtRules.Check(sim, 200_000 * Coin, false, 10_000 * Coin, 8), Is.EqualTo(RejectReason.DistrictOwed));
        }

        // AC-4: the season's debt cost may not pass 30% of the regular income; a gift or what is borrowed does not raise the room.
        [Test]
        public void Limit()
        {
            Simulation sim = Town();
            Assert.That(TownDebtRules.Limit(sim), Is.EqualTo(30_000 * Coin));
            Assert.That(TownDebtRules.Check(sim, 300_000 * Coin, false, 300_000 * Coin, 16), Is.EqualTo(RejectReason.None), "18,750 + 7,500");
            Assert.That(TownDebtRules.Check(sim, 300_000 * Coin, false, 300_000 * Coin, 8), Is.EqualTo(RejectReason.OverDebtLimit), "37,500 + 7,500");
            Fill(sim, 10_000_000);
            Assert.That(TownDebtRules.Limit(sim), Is.EqualTo(30_000 * Coin));
        }

        // AC-2: 6,00,000 for 8 seasons at 2.5%: a loan pays 75,000 and interest on what is owed (67,500 in all); a bond pays 15,000 a season, sets 75,000 aside and repays at the 8th close.
        [TestCase(false)]
        [TestCase(true)]
        public void LoanAndBond(bool bond)
        {
            Simulation sim = Town();
            Fill(sim, 2_000_000);
            TownDebtRules.Borrow(sim, "water_tower", bond, 600_000 * Coin, 8);
            TownDebt d = T(sim).Debts.Single();
            d.Rate = Maths.Fixed.Parse("0.025"); // the bond's grade rate is 2.3%; the example is at 2.5%
            d.FirstShare = Maths.Fixed.One;
            long interest = 0;
            for (int close = 1; close <= 8; close++)
            {
                long before = T(sim).Ledger.Balance(Account.TownInterest), paid = TownDebtRules.PayDebts(sim, sim.Period);
                interest += T(sim).Ledger.Balance(Account.TownInterest) - before;
                Assert.That(paid, Is.EqualTo(75_000 * Coin + (bond ? 15_000 * Coin : Money.MulRate((600_000 - 75_000 * (close - 1)) * Coin, d.Rate))), "close " + close);
                if (bond && close < 8) Assert.That(TownDebtRules.Reserve(sim), Is.EqualTo(75_000 * close * Coin));
            }
            Assert.That(interest, Is.EqualTo((bond ? 120_000 : 67_500) * Coin));
            Assert.That(T(sim).Debts, Is.Empty);
            Assert.That(TownDebtRules.Reserve(sim), Is.Zero);
            Assert.That(-T(sim).Ledger.Balance(bond ? Account.TownBonds : Account.TownLoans), Is.Zero);
            Assert.That(T(sim).Ledger.Reconcile(), Is.Null);
        }

        // AC-3: the first close charges the part of the season that was left.
        [Test]
        public void FirstClose()
        {
            Simulation sim = Town();
            Fill(sim, 2_000_000);
            sim.AdvanceTo(Now(sim) + sim.Clock.SecondsPerSeason / 2);
            TownDebtRules.Borrow(sim, "water_tower", false, 600_000 * Coin, 8);
            Assert.That(TownDebtRules.PayDebts(sim, sim.Period), Is.EqualTo(37_500 * Coin + Money.MulRate(Money.MulRate(600_000 * Coin, Maths.Fixed.Parse("0.025")), Maths.Fixed.FromRatio(1, 2))));
        }

        // AC-5: own income's boundaries: under 25% nothing, from 25% to 40% one point, over 40% two.
        [TestCase(24, 0)]
        [TestCase(25, 1)]
        [TestCase(40, 1)]
        [TestCase(41, 2)]
        public void OwnIncomePoints(int own, int points)
        {
            Simulation sim = Town();
            T(sim).Reports.Clear();
            for (int i = 0; i < 4; i++)
                T(sim).Reports.Add(new TreasuryReport { Period = i, Rows = new List<DepartmentRow>(), Balances = new List<KeyValuePair<Account, long>>
                    { new KeyValuePair<Account, long>(Account.GrantUntied, -(100 - own) * 1_000 * Coin), new KeyValuePair<Account, long>(Account.HouseTaxIncome, -own * 1_000 * Coin) } });
            Assert.That(TownDebtRules.Read(sim).OwnPoints, Is.EqualTo(points));
        }

        // The day-ahead warning counts the grants less what the district takes back of its advance first.
        [Test]
        public void ForecastTakesTheAdvance()
        {
            Simulation sim = Town();
            long before = TreasuryRules.Forecast(sim).Income;
            T(sim).Ledger.Post(Now(sim), sim.Period, "x", "x", new Posting(Account.Cash, 1_000 * Coin), new Posting(Account.DistrictAdvance, -1_000 * Coin));
            Assert.That(before - TreasuryRules.Forecast(sim).Income, Is.EqualTo(1_000 * Coin));
        }

        // AC-5: the four parts and their boundaries give the points and grade; a debt keeps its rate.
        [Test]
        public void RatingParts()
        {
            Simulation sim = Town();
            Fill(sim, 10_000_000);
            T(sim).RatingPoints = -1;
            TownDebtRules.Parts p = TownDebtRules.Read(sim);
            Assert.That((p.OwnPoints, p.CashPoints, p.BurdenPoints), Is.EqualTo((0, 2, 2)), "no own income, much cash, no debt");
            T(sim).RatingPoints = 7;
            Assert.That(TownDebtRules.Def(sim).Grades[TownDebtRules.Grade(sim)].Id, Is.EqualTo("aa"));
            TownDebtRules.Borrow(sim, "water_tower", false, 100_000 * Coin, 8);
            Maths.Fixed rate = T(sim).Debts[0].Rate;
            T(sim).RatingPoints = 0;
            Assert.That(T(sim).Debts[0].Rate, Is.EqualTo(rate).And.EqualTo(Maths.Fixed.Parse("0.02")));
        }

        // AC-6, AC-7: debt is paid before the departments; short of cash the district pays the rest, the grade falls to the lowest and nothing new is borrowed until the grants repay it.
        [Test]
        public void Advance()
        {
            Simulation sim = Town();
            TownDebtRules.Borrow(sim, "water_tower", false, 2_000_000 * Coin, 4); // 5,00,000 a season: more than the grants
            T(sim).Ledger.Post(Now(sim), sim.Period, "x", "x", new Posting(Account.Buildings, T(sim).Cash), new Posting(Account.Cash, -T(sim).Cash)); // the money is all spent
            sim.DrainEvents();
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(sim.DrainEvents().OfType<Events.DistrictAdvanced>().Count(), Is.EqualTo(1));
            Assert.That(T(sim).Cash, Is.GreaterThanOrEqualTo(0));
            TreasuryReport r = T(sim).Reports.Last();
            Assert.That(r.DebtService, Is.GreaterThan(0));
            Assert.That(r.Rows.Sum(x => x.Paid), Is.Zero, "the debt came first: nothing is left for the departments");
            Assert.That(TownDebtRules.Points(sim), Is.Zero);
            Assert.That(T(sim).Ledger.Reconcile(), Is.Null);
        }

        // G10: a town holding more than a year's income gets no grant, and the held-back grant still counts as income.
        [Test]
        public void GrantsWaitWhileRich()
        {
            Simulation sim = Town();
            Fill(sim, 10_000_000);
            long income = TownDebtRules.RegularIncome(sim);
            Assert.That(TownDebtRules.GrantsWait(sim), Is.True);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            TreasuryReport r = T(sim).Reports.Last();
            Assert.That(r.Balance(Account.GrantUntied), Is.Zero);
            Assert.That(r.PausedGrant, Is.GreaterThan(0));
        }

        // AC-13: a town with debts saves and loads to the same state.
        [Test]
        public void SaveRoundTrip()
        {
            Simulation sim = Town();
            Fill(sim, 2_000_000);
            TownDebtRules.Borrow(sim, "water_tower", true, 300_000 * Coin, 16);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, 0L), sim.Config, SaveCodec.SchemaVersion);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(r.State.Treasury.Debts.Single().SetAside, Is.EqualTo(T(sim).Debts.Single().SetAside));
        }

        // Preview 30: when the whole cost is over the limit, the largest sum the limit allows can be borrowed and the town adds the rest.
        [Test]
        public void BorrowWhatTheLimitAllows()
        {
            Simulation sim = Town(40_000); // a young town: 12,000 a season of debt at most
            Fill(sim, 500_000);
            long cost = UtilityRules.Cost(sim, Definitions.UtilityDef.Tower), max = TownDebtRules.MaxBorrow(sim, cost, 16);
            Assert.That(TownDebtRules.Check(sim, cost, false, cost, 16), Is.EqualTo(RejectReason.OverDebtLimit), "the whole is over");
            Assert.That(max, Is.GreaterThan(0).And.LessThan(cost));
            Assert.That(TownDebtRules.Check(sim, cost, false, max, 16), Is.EqualTo(RejectReason.None));
            Assert.That(TownDebtRules.Check(sim, cost, false, max + Coin, 16), Is.EqualTo(RejectReason.OverDebtLimit), "a coin more is over");
            long cash = T(sim).Cash;
            Ok(sim, new CommissionWorks(Now(sim), "water_tower", borrow: max, seasons: 16));
            Assert.That(T(sim).Debts.Single().Borrowed, Is.EqualTo(max));
            Assert.That(cash - T(sim).Cash, Is.EqualTo(cost - max), "the town adds the rest");
        }

        // The command: borrow for the tower and pay it from the town's cash and the loan.
        [Test]
        public void Command()
        {
            Simulation sim = Town(1_000_000);
            Fill(sim, 500_000);
            long cash = T(sim).Cash;
            Ok(sim, new CommissionWorks(Now(sim), "water_tower", borrow: 100_000 * Coin, seasons: 8));
            Assert.That(T(sim).Debts.Single().Borrowed, Is.EqualTo(100_000 * Coin));
            Assert.That(cash - T(sim).Cash, Is.GreaterThan(0), "the rest from cash");
        }
    }
}
