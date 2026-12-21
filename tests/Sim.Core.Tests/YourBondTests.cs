using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>Your lots in the town's bonds (spec 040 §3.7, US-163; AC-10 and AC-12, ADR 0247).</summary>
    public class YourBondTests
    {
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static long Cash(Simulation sim) { return sim.State.Ledger.Cash; }

        /// <summary>A Town with the main road paved, a full treasury, four seasons of grants (so a bond fits the limit) and 80,000 coins of your own cash.</summary>
        internal static Simulation Ready(long income = 400_000, long yours = 80_000, ulong seed = 1)
        {
            Simulation sim = Uses.Town(seed);
            sim.State.Township.Road.Status = RoadStatus.Built;
            RoadWayRules.Mend(sim);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            T(sim).Reports.Clear();
            for (int i = 0; i < 4; i++)
                T(sim).Reports.Add(new TreasuryReport { Period = i, Balances = new List<KeyValuePair<Account, long>> { new KeyValuePair<Account, long>(Account.GrantUntied, -income * Coin) }, Rows = new List<DepartmentRow>() });
            T(sim).RatingPoints = 6; // A
            T(sim).Ledger.Post(Now(sim), sim.Period, "ledger.townGift", "test", new Posting(Account.Cash, 2_000_000 * Coin), new Posting(Account.GiftsFromFounder, -2_000_000 * Coin));
            long delta = yours * Coin - Cash(sim); // your cash is exactly this much
            sim.State.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, delta), new Posting(Account.OpeningEquity, -delta));
            return sim;
        }

        internal static TownDebt Issue(Simulation sim, int lots)
        {
            Ok(sim, new CommissionWorks(Now(sim), "highway_junction", 0, 300_000 * Coin, true, 8, lots));
            T(sim).Reports.Clear(); // the stand-in seasons did their work (the limit); the closes to come write their own
            return T(sim).Debts.Single();
        }

        // AC-10: whole lots, at most a quarter, only in the first season; the coupon from the day bought and the face at maturity reach you; an early sale pays 95% plus the coupon earned
        // and leaves the treasury unchanged.
        [Test]
        public void BuyHoldSell()
        {
            Simulation sim = Ready();
            long founder = Cash(sim);
            TownDebt d = Issue(sim, 4);
            long S = sim.Clock.SecondsPerSeason, bought = Now(sim);
            Assert.That(YourBondRules.Held(sim, d.Id), Is.EqualTo(4));
            Assert.That(Cash(sim), Is.EqualTo(founder - 40_000 * Coin), "4 lots cost 40,000");
            Assert.That(YourBondRules.MaxLots(sim, d.Borrowed), Is.EqualTo(7), "a quarter of 3,00,000 is 75,000, so 7 whole lots");
            Assert.That(sim.Execute(new BuyTownBond(Now(sim), d.Id, 4)).Reason, Is.EqualTo(RejectReason.OverBondCap));
            Assert.That(sim.Execute(new BuyTownBond(Now(sim), d.Id, 0)).Reason, Is.EqualTo(RejectReason.InvalidArgument));
            Ok(sim, new BuyTownBond(Now(sim), d.Id, 3));
            Assert.That(YourBondRules.Held(sim, d.Id), Is.EqualTo(7));
            Assert.That(sim.Execute(new BuyTownBond(Now(sim), d.Id, 1)).Reason, Is.EqualTo(RejectReason.OverBondCap));

            // The first close pays the part of the season from the day bought; the bond's first season then ends.
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            d = T(sim).Debts.Single();
            JournalEntry coupon = sim.State.Ledger.Entries.Last(e => e.DescriptionKey == "ledger.yourBondCoupon");
            long expected = Money.MulRate(Money.MulRate(70_000 * Coin, d.Rate), Fixed.FromRatio(coupon.SimTime - bought, S));
            Assert.That(coupon.Postings.Single(p => p.Account == Account.Cash).Amount, Is.EqualTo(expected));
            Assert.That(sim.Execute(new BuyTownBond(Now(sim), d.Id, 1)).Reason, Is.EqualTo(RejectReason.BondClosed));

            // An early sale: 95% of face plus the coupon earned since the last close; the treasury's books don't move.
            sim.AdvanceTo(Now(sim) + S / 2);
            long before = Cash(sim), townCash = T(sim).Cash, townEntries = T(sim).Ledger.Entries.Count;
            long accrued = Money.MulRate(Money.MulRate(20_000 * Coin, d.Rate), Fixed.Parse("0.5"));
            Assert.That(sim.Execute(new SellTownBond(Now(sim), d.Id, 8)).Reason, Is.EqualTo(RejectReason.InvalidArgument));
            Ok(sim, new SellTownBond(Now(sim), d.Id, 2));
            Assert.That(Cash(sim) - before, Is.EqualTo(19_000 * Coin + accrued), "95% of 20,000 plus the half season earned");
            Assert.That((T(sim).Cash, T(sim).Ledger.Entries.Count), Is.EqualTo((townCash, townEntries)));
            Assert.That(YourBondRules.Held(sim, d.Id), Is.EqualTo(5));
            Assert.That(YourBondRules.Face(sim), Is.EqualTo(50_000 * Coin));
            Assert.That(Reporting.NetWorth(sim).TownBonds, Is.EqualTo(50_000 * Coin), "at face in net worth");

            // Maturity: the face of the lots still held comes back, at the bond's last close.
            for (int i = 0; i < 10 && T(sim).Debts.Count > 0; i++) sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That(T(sim).Debts, Is.Empty);
            Assert.That(sim.State.Ledger.Entries.Last(e => e.DescriptionKey == "ledger.yourBondMatured").Postings.Single(p => p.Account == Account.Cash).Amount, Is.EqualTo(50_000 * Coin));
            Assert.That((YourBondRules.Face(sim), sim.State.Township.Politics.Lots.Count), Is.EqualTo((0L, 0)));
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
            Assert.That(T(sim).Ledger.Reconcile(), Is.Null);
        }

        // G16: one tap issues the bond and buys the lots, all or nothing.
        [Test]
        public void OneTap()
        {
            Simulation sim = Ready(yours: 30_000);
            Assert.That(sim.Execute(new CommissionWorks(Now(sim), "highway_junction", 0, 300_000 * Coin, true, 8, 4)).Reason, Is.EqualTo(RejectReason.InsufficientFunds));
            Assert.That(T(sim).Debts, Is.Empty, "nothing was issued");
            Assert.That(sim.Execute(new CommissionWorks(Now(sim), "highway_junction", 0, 300_000 * Coin, true, 8, 8)).Reason, Is.EqualTo(RejectReason.OverBondCap));
            Assert.That(sim.Execute(new CommissionWorks(Now(sim), "highway_junction", 0, 300_000 * Coin, false, 8, 2)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "no lots in a loan");
            Assert.That(sim.Execute(new CommissionWorks(Now(sim), "highway_junction", 0, 0, false, 0, 2)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "no lots in nothing");
            Assert.That(T(sim).Debts, Is.Empty);
            Ok(sim, new CommissionWorks(Now(sim), "highway_junction", 0, 300_000 * Coin, true, 8, 3));
            Assert.That(YourBondRules.Held(sim, T(sim).Debts.Single().Id), Is.EqualTo(3));
        }

        // AC-12: the treasury pays you only your own lots' coupon and principal (and a buyer's price in a sale); none of its own keys are in your books, and what you hold is never seized.
        [Test]
        public void NeverPaysYou()
        {
            Simulation sim = Ready();
            TownDebt d = Issue(sim, 7);
            for (int i = 0; i < 10 && T(sim).Debts.Count > 0; i++) sim.AdvanceTo(TreasuryTests.NextClose(sim));
            var allowed = new[] { "ledger.yourBondBought", "ledger.yourBondCoupon", "ledger.yourBondSold", "ledger.yourBondMatured" };
            Assert.That(sim.State.Ledger.Entries.Any(e => e.DescriptionKey.StartsWith("ledger.town")), Is.False, "none of the town's keys in your books");
            foreach (JournalEntry e in sim.State.Ledger.Entries.Where(e => e.Reference == "bonds" || (e.Reference ?? "").StartsWith("debt:")))
                Assert.That(allowed, Does.Contain(e.DescriptionKey));
            Assert.That(sim.State.Ledger.Entries.Count(e => e.DescriptionKey == "ledger.yourBondCoupon"), Is.EqualTo(8), "a coupon at each of the 8 closes");
            Assert.That(d.Seasons, Is.EqualTo(8));
        }

        // The lots are saved and replay to the same state.
        [Test]
        public void SaveRoundTrip()
        {
            Simulation sim = Ready();
            TownDebt d = Issue(sim, 4);
            sim.AdvanceTo(Now(sim) + sim.Clock.SecondsPerSeason / 3);
            Ok(sim, new SellTownBond(Now(sim), d.Id, 1));
            LoadResult loaded = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, TestSim.Wall0), sim.Config);
            Assert.That(loaded.Error, Is.EqualTo(SaveError.None), loaded.Detail);
            Assert.That(loaded.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(loaded.State.Township.Politics.Lots.Single().Lots, Is.EqualTo(3));
        }
    }
}
