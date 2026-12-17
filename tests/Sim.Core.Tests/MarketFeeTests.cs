using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;

namespace Sim.Core.Tests
{
    /// <summary>The market fee (spec 040 §3.6, §3.8, G11–G13; AC-9, AC-11, AC-13).</summary>
    public class MarketFeeTests
    {
        private static TreasuryState T(Simulation sim) { return sim.State.Treasury; }
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }
        private static readonly Fixed Two = Fixed.Parse("0.02");

        /// <summary>A Town with a tea stall on the square, staffed, built and past its first close.</summary>
        private static (Simulation, Business.Business) Stall()
        {
            Simulation sim = Uses.Town();
            sim.State.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 1_000_000_00), new Posting(Account.Sales, -1_000_000_00)); // posted, not commanded: the town is saved below
            Ok(sim, new FoundBusiness(Now(sim), "tea_stall", HomeTile, 200_000_00, false, null, 0));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 1);
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            sim.DrainEvents();
            return (sim, b);
        }

        /// <summary>Runs on, a day at a time, with no strike or fire of the town's events deciding what the stall sells.</summary>
        private static void Calm(Simulation sim, long until)
        {
            while (Now(sim) < until)
            {
                sim.State.Township.Events.Effects.Clear();
                sim.AdvanceTo(System.Math.Min(until, Now(sim) + 3600));
            }
        }

        // AC-9: nothing before the Town; from the Town the rate is set for the next season, up to the neutral ceiling of 2%.
        [Test]
        public void Setting()
        {
            Simulation early = Uses.Township();
            Assert.That(early.Execute(new SetTaxRate(Now(early), TaxKind.Market, Two)).Reason, Is.EqualTo(RejectReason.OutOfRange));
            Simulation sim = Uses.Town();
            Assert.That(sim.Execute(new SetTaxRate(Now(sim), TaxKind.Market, Fixed.Parse("0.025"))).Reason, Is.EqualTo(RejectReason.OutOfRange));
            Ok(sim, new SetTaxRate(Now(sim), TaxKind.Market, Two));
            Assert.That((T(sim).MarketRate, T(sim).PendingMarket), Is.EqualTo((Fixed.Zero, Two)));
            sim.AdvanceTo(TreasuryTests.NextClose(sim));
            Assert.That((T(sim).MarketRate, T(sim).PendingMarket), Is.EqualTo((Two, Fixed.FromInt(-1))));
        }

        // AC-9: shoppers pay it on top: fewer cups, the fee is never your sales, and it reaches the town at the close with the village shops' on their reference sales.
        [Test]
        public void Collects()
        {
            (Simulation free, Business.Business a) = Stall();
            (Simulation taxed, Business.Business b) = Stall();
            T(taxed).MarketRate = Two;
            long hours = 2 * 86_400;
            Calm(free, Now(free) + hours);
            Calm(taxed, Now(taxed) + hours);
            Assert.That(a.FeeHeld, Is.Zero, "at 0% nothing changes");
            Assert.That(b.SeasonCustomers, Is.LessThan(a.SeasonCustomers), "a dearer cup: fewer come (the stall sells out of milk either way)");
            Assert.That(b.SeasonCustomers, Is.GreaterThan(a.SeasonCustomers * 97 / 100), "about 1.6% fewer");
            long sales = -b.Ledger.Balance(Account.Sales);
            Assert.That(b.FeeHeld, Is.EqualTo(Money.MulRate(sales, Two)).Within(b.SeasonServed / 10), "2% of what you took, none of it in your sales");
            long held = b.FeeHeld;
            taxed.DrainEvents();
            taxed.AdvanceTo(TreasuryTests.NextClose(taxed));
            var billed = taxed.DrainEvents().OfType<TaxBilled>().Where(e => e.Tax == (int)TaxKind.Market).ToList();
            Assert.That(billed.Single(e => e.Payer == "business:" + b.Id).Billed, Is.GreaterThanOrEqualTo(held));
            Assert.That(billed.Where(e => e.Payer.StartsWith("shop:")).Select(e => e.Payer), Is.SupersetOf(new[] { "shop:grocer", "shop:village_tea" }));
            Assert.That(billed.Single(e => e.Payer == "shop:grocer").Billed, Is.EqualTo(Money.MulRate(Market.MarketRules.Indexed(taxed, 180_000 * Coin), Two)).Within(Coin * 100));
            Assert.That(-T(taxed).Reports.Last().Balance(Account.MarketFeeIncome), Is.EqualTo(billed.Sum(e => e.Collected)));
            Assert.That(b.FeeHeld, Is.LessThan(held), "handed over");
            Assert.That(b.Ledger.Reconcile(), Is.Null);
            Assert.That(T(taxed).Ledger.Reconcile(), Is.Null);
        }

        // AC-11: the ceilings follow the mood; a rate above one is lowered from the next season.
        [Test]
        public void Ceilings()
        {
            Simulation sim = Uses.Town();
            T(sim).HouseRate = Fixed.Parse("0.024");
            T(sim).MarketRate = Two;
            sim.DrainEvents();
            TaxRules.Cap(sim, Definitions.CouncilMood.Hostile);
            Assert.That((T(sim).PendingHouse, T(sim).PendingBusiness, T(sim).PendingMarket), Is.EqualTo((Fixed.Parse("0.020"), Fixed.FromInt(-1), Fixed.Parse("0.015"))), "business at 10% is under 15%");
            Assert.That(sim.DrainEvents().OfType<TaxRateCapped>().Count(), Is.EqualTo(2));
            TaxRules.Cap(sim, Definitions.CouncilMood.Hostile);
            Assert.That(sim.DrainEvents(), Is.Empty, "once");
            TaxRules.RollRates(sim);
            Assert.That((T(sim).HouseRate, T(sim).MarketRate), Is.EqualTo((Fixed.Parse("0.020"), Fixed.Parse("0.015"))), "from the next season");
        }

        // G13: daily staples are free: a grocery shop of yours holds no fee, and the grocer's staples are billed none.
        [Test]
        public void StaplesAreFree()
        {
            Simulation sim = InvoiceTests.Township();
            Business.Business kirana = KiranaTests.Open(sim);
            Assert.That(TaxRules.ChargesFee(sim, kirana), Is.False);
            T(sim).MarketRate = Two;
            sim.AdvanceTo(Now(sim) + 2 * 86_400);
            Assert.That(kirana.ServedToday + kirana.SeasonServed, Is.GreaterThan(0), "it sold");
            Assert.That(kirana.FeeHeld, Is.Zero);
            Assert.That(TaxRules.MarketBills(sim, Two).Select(b => b.Key), Has.None.EqualTo("grocer_staples"));
        }

        // AC-13: a town with a fee and money held saves, loads and hashes the same.
        [Test]
        public void SaveRoundTrip()
        {
            (Simulation sim, Business.Business b) = Stall();
            T(sim).MarketRate = Two;
            Calm(sim, Now(sim) + 86_400);
            Assert.That(b.FeeHeld, Is.GreaterThan(0));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State, sim.Config, 0L), sim.Config, SaveCodec.SchemaVersion);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That(r.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That((r.State.Treasury.MarketRate, r.State.Businesses.Businesses.Last().FeeHeld), Is.EqualTo((Two, b.FeeHeld)));
        }
    }
}
