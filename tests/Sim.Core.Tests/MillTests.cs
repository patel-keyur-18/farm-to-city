using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A rice and oil mill on an estate plot of a Town (every plot there is ready), built and staffed.</summary>
    internal static class RiceMill
    {
        internal static Business.Business Open(Simulation sim, int size = 0, bool head = true)
        {
            CashTo(sim, 5_000_000 * Coin);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est1"));
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "rice_oil_mill", Uses.Tile(sim, "est1"), 3_000_000 * Coin, false, size: size));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (head) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            return b;
        }

        /// <summary>Runs past the next 18:00 at which the mill had worked (the town's events shut it on some days).</summary>
        internal static void Day(Simulation sim, Business.Business b)
        {
            for (int tries = 0; tries < 8; tries++)
            {
                long t = sim.State.Clock.SimTime, six = t / 86_400 * 86_400 + 18 * 3600 + 60;
                sim.AdvanceTo(six > t ? six : six + 86_400);
                if (b.Crewed.Last.AreaGrams + b.Crewed.Last.OwnGrams + b.Crewed.Last.BoughtGrams > 0 || !BusinessRules.Staffed(sim, b)) return;
            }
            Assert.Fail("the mill never worked");
        }

        internal static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }

        internal static void Set(Simulation sim, Business.Business b, long paddy, long mustard)
        {
            Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, b.OpenHour, b.CloseHour, b.Fee, paddy, true));
            Ok(sim, new SetMustardGrain(sim.State.Clock.SimTime, b.Id, mustard));
        }
    }

    /// <summary>The mills (spec 038 §3.3; spec 016 §3.5c).</summary>
    public class MillTests
    {
        // AC-4: a small mill takes at most 20,000 kg a day: villagers' grain first, then yours, then the valley's.
        [Test]
        public void Order()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Set(sim, b, 500_000, 0);
            sim.State.Market.Stock[RiceMill.Good(sim, "rice")] = 50_000_000;
            RiceMill.Day(sim, b);
            MillDay d = b.Crewed.Last;
            Assert.That(d.AreaGrams, Is.GreaterThan(0));
            Assert.That(d.OwnGrams, Is.EqualTo(500_000), "your paddy up to its setting, paddy only");
            Assert.That(d.AreaGrams + d.OwnGrams + d.BoughtGrams, Is.EqualTo(20_000_000).Within(10_000), "the day's capacity, the valley's grain filling the rest");
        }

        // AC-4: 0.67 kg of rice and 0.08 of bran a kg of paddy, 0.36 of oil and 0.62 of cake a kg of mustard; the day's split 75% paddy.
        [Test]
        public void Yields()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Set(sim, b, 0, 0);
            RiceMill.Day(sim, b);
            MillDay d = b.Crewed.Last;
            long grain = d.BoughtGrams, paddy = d.PaddyGrams, mustard = grain - paddy;
            Assert.That(paddy * 100 / grain, Is.EqualTo(75).Within(1));
            Assert.That(MillTradeRules.Made(sim, b, RiceMill.Good(sim, "rice_milled")), Is.EqualTo(paddy * 67 / 100).Within(1000));
            Assert.That(MillTradeRules.Made(sim, b, RiceMill.Good(sim, "bran")), Is.EqualTo(paddy * 8 / 100).Within(1000));
            Assert.That(MillTradeRules.Made(sim, b, RiceMill.Good(sim, "mustard_oil")), Is.EqualTo(mustard * 36 / 100).Within(1000));
            Assert.That(MillTradeRules.Made(sim, b, RiceMill.Good(sim, "oil_cake")), Is.EqualTo(mustard * 62 / 100).Within(1000));
        }

        // AC-4: villagers pay 2 a kg of paddy and 4 a kg of mustard and take everything home.
        [Test]
        public void Fee()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            long before = b.Ledger.Balance(Account.ServiceIncome);
            RiceMill.Day(sim, b);
            MillDay d = b.Crewed.Last;
            Fixed index = sim.State.Market.PriceIndex;
            long expected = Money.Value(d.AreaPaddyGrams, Fixed.FromInt(2) * index, 1000) + Money.Value(d.AreaGrams - d.AreaPaddyGrams, Fixed.FromInt(4) * index, 1000);
            Assert.That(before - b.Ledger.Balance(Account.ServiceIncome), Is.EqualTo(expected).Within(expected / 50 + 100));
        }

        // AC-7: a dearer fee than the next village's sends villagers there.
        [Test]
        public void FeeChoice()
        {
            long Area(Fixed fee)
            {
                Simulation sim = Uses.Town();
                Business.Business b = RiceMill.Open(sim);
                Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, b.OpenHour, b.CloseHour, fee, 0, true));
                RiceMill.Day(sim, b);
                return b.Crewed.Last.AreaGrams;
            }
            Assert.That(Area(Fixed.FromRatio(3, 2)), Is.LessThan(Area(Fixed.One)));
        }

        // AC-5: bought grain is paid at 18:00 from the day's sales: a mill with no cash still buys, and ends the day with its margin.
        [Test]
        public void Settlement()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Set(sim, b, 0, 0);
            RiceMill.Day(sim, b);
            Ok(sim, new TakeCash(sim.State.Clock.SimTime, b.Id, b.Ledger.Cash));
            RiceMill.Day(sim, b);
            MillDay d = b.Crewed.Last;
            Assert.That(d.BoughtGrams, Is.GreaterThan(19_000_000), "no cash needed for stock");
            Assert.That(d.Sales, Is.GreaterThan(d.Grain + d.Power), "the day leaves a margin");
            Assert.That(b.Ledger.Balance(Account.TradePayable), Is.Zero, "the commission agent is paid at 18:00");
            Assert.That(b.Ledger.Reconcile(), Is.Null);
        }

        // AC-4: the sales record (Your season) books what the mill paid you for each grain under its own good, not all as paddy.
        [Test]
        public void YourSalesByGood()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Set(sim, b, 500_000, 300_000);
            sim.State.Market.Stock[RiceMill.Good(sim, "rice")] = 600_000;
            sim.State.Market.Stock[RiceMill.Good(sim, "mustard")] = 400_000;
            RiceMill.Day(sim, b);
            long Sold(string good) { return sim.State.Finance.Sales.This.Where(x => x.Good == good && x.To == SoldTo.Business).Sum(x => x.Amount); }
            Assert.That(Sold("rice"), Is.GreaterThan(0), "paddy");
            Assert.That(Sold("mustard"), Is.GreaterThan(0), "mustard is its own line, not paddy");
        }

        // AC-6: with a losing price and the switch on, nothing of that grain is bought and the loss a kg is kept for the sheet.
        [Test]
        public void BuyOnlyWhilePays()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            RiceMill.Set(sim, b, 0, 0);
            sim.State.Market.DailyFactor[RiceMill.Good(sim, "rice")] = Fixed.FromRatio(13, 10);
            Assert.That(MillTradeRules.MarginPerKg(sim, b, 0), Is.LessThan(Fixed.Zero));
            Assert.That(MillTradeRules.Buys(sim, b, 0), Is.False);
            Ok(sim, new SetBuyOnlyIfPays(sim.State.Clock.SimTime, b.Id, false));
            Assert.That(MillTradeRules.Buys(sim, b, 0), Is.True);
        }

        // AC-8: enlarging charges the difference and the posts come when it is built.
        [Test]
        public void Enlarge()
        {
            Simulation sim = Uses.Town();
            Business.Business b = RiceMill.Open(sim);
            long yours = sim.State.Ledger.Cash, buildings = b.Ledger.Balance(Account.Buildings), machines = b.Ledger.Balance(Account.Equipment);
            Ok(sim, new EnlargeBusiness(sim.State.Clock.SimTime, b.Id, 1));
            long cost = MarketRules.Indexed(sim, (440_000 - 240_000) * Coin) + MarketRules.Indexed(sim, (660_000 - 360_000) * Coin);
            Assert.That(yours - sim.State.Ledger.Cash, Is.EqualTo(cost).Within(Coin));
            Assert.That(b.Ledger.Balance(Account.Buildings) - buildings + b.Ledger.Balance(Account.Equipment) - machines, Is.EqualTo(cost).Within(Coin));
            Assert.That(b.Crewed.Size, Is.Zero, "the old size runs meanwhile");
            sim.AdvanceTo(sim.State.Clock.SimTime + 49 * 3600);
            Assert.That(b.Crewed.Size, Is.EqualTo(1));
            RiceMill.Day(sim, b);
            Assert.That(CrewRules.Posts(sim, b), Is.EqualTo(12));
            Assert.That(sim.Execute(new EnlargeBusiness(sim.State.Clock.SimTime, b.Id, 1)).Reason, Is.EqualTo(RejectReason.InvalidArgument), "not larger");
        }

        // One mill: a second is refused (spec 038 §2).
        [Test]
        public void OnlyOne()
        {
            Simulation sim = Uses.Town();
            RiceMill.Open(sim);
            Ok(sim, new LeaseEstatePlot(sim.State.Clock.SimTime, "est2"));
            Assert.That(sim.Execute(new FoundBusiness(sim.State.Clock.SimTime, "rice_oil_mill", Uses.Tile(sim, "est2"), 3_000_000 * Coin, false)).Reason, Is.EqualTo(RejectReason.AlreadyHaveOne));
        }

        // Spec 038 AC-17 (G13): neither mill takes grain a forward contract you accepted still needs.
        [Test]
        public void ContractGrain()
        {
            Simulation sim = ForwardKit.WithOffers();
            Contract c = ForwardKit.Accept(sim, "wheat");
            CashTo(sim, 500_000_00);
            Ok(sim, new FoundBusiness(sim.State.Clock.SimTime, "flour_mill", HomeTile, 150_000_00, true));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            sim.AdvanceTo(b.ReadyAt + 60);
            Ok(sim, new SetBusiness(sim.State.Clock.SimTime, b.Id, b.OpenHour, b.CloseHour, b.Fee, 400_000, false));
            int wheat = ForwardKit.Good(sim, "wheat");
            sim.State.Market.Stock[wheat] = c.Left + 100_000;

            sim.AdvanceTo(sim.State.Clock.SimTime + 2 * 86_400);

            // What the mill itself took (the kitchen eats from the store too, so the store alone can't tell).
            Assert.That(b.OwnSeason, Is.GreaterThan(0), "it milled what was spare");
            Assert.That(b.OwnSeason, Is.LessThanOrEqualTo(100_000), "never the contract's wheat");
        }
    }
}
