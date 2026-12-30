using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    internal static class ShareKit
    {
        /// <summary>A City in its second season of the market, with cash and no event in the way.</summary>
        public static Simulation City(ulong seed = 42, long coins = 10_000_000)
        {
            Simulation sim = MillKit.City(seed);
            CashTo(sim, coins * Coin);
            Close(sim);
            return sim;
        }

        public static CompanyState Of(Simulation sim, string id) { return ShareRules.Of(sim, id); }

        /// <summary>Just past the next close.</summary>
        public static void Close(Simulation sim) { Calm(sim); sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60); }

        public static void Calm(Simulation sim)
        {
            sim.State.Township.Events.Waiting.Clear();
            sim.State.Township.Events.Effects.Clear();
            sim.State.Township.Events.StartedAt = Uses.T(sim) + 10 * 86400; // no new one for a while
        }

        public static void To(Simulation sim, int days, int hour) { Calm(sim); sim.AdvanceTo((Uses.T(sim) / 86400 + days) * 86400 + hour * 3600L + 60); }

        /// <summary>A seed whose next step of the season gives this for a company: warned (trouble), or its end.</summary>
        public static bool Rolls(Simulation sim, int company, long period, int what, Fixed chance) { return Rng.Chance(Rng.Next(sim.State.Seed, RngStream.Shares, 100 + (ulong)company, (ulong)period * 2 + (ulong)what), chance); }

        /// <summary>In trouble since the last close, as a warning leaves it.</summary>
        public static CompanyState Trouble(Simulation sim, string id)
        {
            CompanyState c = Of(sim, id);
            c.Before = c.Price;
            c.Price *= ShareRules.Def(sim).Halves;
            c.Status = CompanyStatus.Trouble;
            c.Past[c.Past.Count - 1] = ShareRules.Price(c);
            return c;
        }
    }

    /// <summary>US-357 (spec 053 §3.1 to §3.3; AC-1 to AC-5, AC-11): the share market.</summary>
    public class ShareTests
    {
        private const int Cement = 4;

        private static string Err(Simulation sim) { return sim.State.Ledger.Reconcile(); }

        // AC-1: all open at 100 with the City; the same seed and day give the same price, whatever is done meanwhile; no ordinary day moves one more than its most.
        [Test]
        public void Prices()
        {
            Simulation town = SolarKit.Town();
            Assert.That((ShareRules.On(town), town.State.Finance.Shares, town.Execute(new BuyShares(Uses.T(town), "salt", 1)).Reason), Is.EqualTo((false, (SharesState)null, RejectReason.EraLocked)), "from the City");
            Simulation a = MillKit.City(), b = MillKit.City();
            Assert.That(ShareRules.State(a).Companies.Select(ShareRules.Price), Is.EqualTo(Enumerable.Repeat(10_000L, 6)), "the page says six; 100 coins a share");
            CashTo(b, 5_000_000 * Coin);
            Ok(b, new BuyShares(Uses.T(b), "salt", 100));
            for (int day = 0; day < 40; day++)
            {
                ShareKit.To(a, 1, 7);
                ShareKit.To(b, 1, 5);
                long[] before = ShareRules.State(b).Companies.Select(ShareRules.Price).ToArray(); // at 5:00: still yesterday's, whatever the night held
                for (int i = 0; i < 6; i++) if (ShareRules.State(b).Companies[i].NewsDay < ShareRules.State(b).Day) Assert.That(before[i], Is.EqualTo(ShareRules.State(b).Companies[i].Past.Last()), "no step before 6:00");
                long last = ShareRules.State(b).Day;
                ShareKit.To(b, 0, 7);
                Assert.That(ShareRules.State(b).Day, Is.EqualTo(last + 1), "one step a day, at 6:00");
                for (int i = 0; i < 6; i++)
                {
                    CompanyState x = ShareRules.State(a).Companies[i], y = ShareRules.State(b).Companies[i];
                    if (x.Status != CompanyStatus.Trading || y.Status != CompanyStatus.Trading) continue;
                    Assert.That(ShareRules.Price(x), Is.EqualTo(ShareRules.Price(y)));
                    double most = (double)ShareRules.Def(a).Companies[i].Most.Raw / Fixed.One.Raw, growth = (double)ShareRules.Def(a).Companies[i].Growth.Raw / Fixed.One.Raw / 4;
                    double step = (double)ShareRules.DayStep(a, i, Uses.T(a) / 86400).Raw / Fixed.One.Raw;
                    Assert.That(step, Is.InRange(1 + growth - most, 1 + growth + most));
                    Assert.That((double)x.Past[x.Past.Count - 1] / x.Past[x.Past.Count - 2], Is.EqualTo(step).Within(0.001), "one price a day");
                }
            }
            Assert.That(ShareKit.Of(a, "salt").Past.Count, Is.EqualTo(16));
        }

        // AC-2: news moves the companies that live by it in the step it is told, after the day's own step, and no others.
        [Test]
        public void News()
        {
            Simulation sim = ShareKit.City();
            ShareKit.To(sim, 1, 10);
            long[] was = ShareRules.State(sim).Companies.Select(ShareRules.Price).ToArray();
            sim.DrainEvents();
            EventsState e = EventRules.State(sim);
            EventRules.Raise(sim, e, EventRules.Def(sim).IndexOf(EventsDef.Recession), 0, 0, 0, Uses.T(sim), true);
            var now = ShareRules.State(sim).Companies;
            double Move(int i) { return (double)ShareRules.Price(now[i]) / was[i]; }
            Assert.That(new[] { Move(0), Move(1), Move(2), Move(3), Move(4), Move(5) }.Select(x => System.Math.Round(x, 3)), Is.EqualTo(new[] { 1, 1, 1, 0.94, 0.85, 0.9 }));
            Assert.That((now[4].News, now[4].NewsDay, now[4].NewsMove, now[4].Past.Last()), Is.EqualTo(("recession", Uses.T(sim) / 86400, ShareRules.Price(now[4]) - was[4], ShareRules.Price(now[4]))));
            Assert.That(sim.DrainEvents().OfType<SharePriceNews>().Select(x => x.Company), Is.EqualTo(new[] { "lorries", "cement", "computers" }));
            // Told at 6:00 sharp the day's step comes first, so yesterday's price is not touched.
            CompanyState c = now[4];
            int n = c.Past.Count;
            ShareKit.To(sim, 1, 5);
            long yesterday = c.Past.Last();
            sim.State.Clock.SimTime += 3600;
            ShareRules.Told(sim, "recession");
            Assert.That((c.Past.Count, c.Past[n - 1]), Is.EqualTo((n + 1, yesterday)));
        }

        // AC-3: at the close, of the price that day, on shares held since the last one; none from the risky.
        [Test]
        public void Dividends()
        {
            Simulation sim = ShareKit.City();
            foreach (string id in new[] { "salt", "foods", "cement" }) Ok(sim, new BuyShares(Uses.T(sim), id, 1_000));
            ShareKit.Close(sim);
            Assert.That(sim.DrainEvents().OfType<DividendPaid>(), Is.Empty, "bought this season: the next close's");
            ShareKit.To(sim, 3, 23);
            long due = Money.MulRate(1_000 * ShareRules.Price(ShareKit.Of(sim, "salt")), Fixed.Parse("0.015")) + Money.MulRate(1_000 * ShareRules.Price(ShareKit.Of(sim, "foods")), Fixed.Parse("0.01"));
            Assert.That(ShareRules.State(sim).Companies.Sum(c => ShareRules.Dividend(sim, c)), Is.EqualTo(due));
            ShareKit.Close(sim);
            Assert.That(sim.DrainEvents().OfType<DividendPaid>().Single().Amount, Is.EqualTo(due));
            SeasonReport r = sim.State.Finance.Reports.Last();
            Assert.That(r.ByAccount.Single(x => x.Key == Account.Dividends).Value, Is.EqualTo(due));
            Assert.That(r.Line("otherIncome").Accounts, Does.Contain(Account.Dividends));
            Hub.Passive(sim, out _, out long interest, out _);
            Assert.That(interest, Is.GreaterThanOrEqualTo(due), "passive income");
            Assert.That(Err(sim), Is.Null);
        }

        // AC-3 (G8): bought on a season's last evening and sold before 6:00 it earns nothing but the fees; the newest are sold first, so older shares keep their dividend.
        [Test]
        public void BoughtLastEvening()
        {
            Simulation sim = ShareKit.City();
            Ok(sim, new BuyShares(Uses.T(sim), "salt", 100));
            ShareKit.Close(sim);
            ShareKit.To(sim, 3, 22);
            CompanyState c = ShareKit.Of(sim, "salt");
            Ok(sim, new BuyShares(Uses.T(sim), "salt", 900));
            Assert.That((c.Shares, c.Held), Is.EqualTo((1_000L, 100L)));
            long next = ShareRules.Dividend(sim, c);
            Ok(sim, new SellShares(Uses.T(sim), "salt", 900));
            Assert.That((c.Shares, c.Held, ShareRules.Dividend(sim, c)), Is.EqualTo((100L, 100L, next)));
            Ok(sim, new SellShares(Uses.T(sim), "salt", 40));
            Assert.That(c.Held, Is.EqualTo(60L));
        }

        // AC-4: a warning halves the price and stands still; a season later it recovers to nine tenths, or fails for a tenth and another company comes at the close after, at 100.
        [Test]
        public void Trouble([Values(false, true)] bool fails)
        {
            ShareDefs d = null;
            Simulation sim = null;
            for (ulong seed = 1; ; seed++) // a town whose cement company is warned at the next close and then ends this way
            {
                sim = ShareKit.City(seed);
                d = ShareRules.Def(sim);
                if (ShareRules.State(sim).Companies[Cement].Status != CompanyStatus.Trading) continue;
                if (ShareKit.Rolls(sim, Cement, sim.Period + 1, 0, Fixed.FromRatio(1, 5)) && ShareKit.Rolls(sim, Cement, sim.Period + 2, 1, d.Fails) == fails) break;
            }
            Assert.That(d.Trouble, Is.EqualTo(Fixed.Parse("0.01")), "one close in a hundred, before the test makes it certain");
            CompanyState c = ShareKit.Of(sim, "cement");
            Ok(sim, new BuyShares(Uses.T(sim), "cement", 1_000));
            Fixed was = d.Trouble;
            d.Trouble = Fixed.One; // its roll comes up
            try
            {
                ShareKit.To(sim, 3, 23);
                long price = ShareRules.Price(c);
                sim.DrainEvents();
                ShareKit.Close(sim);
                Assert.That((c.Status, ShareRules.Price(c)), Is.EqualTo((CompanyStatus.Trouble, (price + 1) / 2)).Within(1L));
                Assert.That(sim.DrainEvents().OfType<CompanyInTrouble>().Single(x => x.Company == "cement").Shares, Is.EqualTo(1_000L));
                ShareKit.To(sim, 3, 23);
                Assert.That((double)ShareRules.Price(c), Is.EqualTo(price / 2.0).Within(1.0), "it stands still");
                long cash = sim.State.Ledger.Balance(Account.SharesHeld), paid = c.Paid;
                ShareKit.Close(sim);
                var told = sim.DrainEvents();
                Assert.That(Err(sim), Is.Null);
                if (!fails)
                {
                    Assert.That((c.Status, c.Shares), Is.EqualTo((CompanyStatus.Trading, 1_000L)));
                    Assert.That((double)told.OfType<CompanyRecovered>().Single(x => x.Company == "cement").Price, Is.EqualTo(price * 0.9).Within(1.0));
                    return;
                }
                CompanyFailed f = told.OfType<CompanyFailed>().Single(x => x.Company == "cement");
                Assert.That((double)f.Paid, Is.EqualTo(1_000 * price * 0.1).Within(200.0));
                Assert.That((c.Status, c.Shares, c.Paid, sim.State.Ledger.Balance(Account.SharesHeld)), Is.EqualTo((CompanyStatus.Gone, 0L, 0L, cash - paid)));
                Assert.That(sim.Execute(new BuyShares(Uses.T(sim), "cement", 1)).Reason, Is.EqualTo(RejectReason.CompanyGone));
                ShareKit.Close(sim);
                CompanyState next = ShareKit.Of(sim, "cement");
                Assert.That((next.Status, ShareRules.Price(next), ShareRules.NameOf(sim, next)), Is.EqualTo((CompanyStatus.Trading, 10_000L, "cement2")));
            }
            finally { d.Trouble = was; }
        }

        // AC-4 (G9): neither the warning nor the end falls while you are away; both land when you are back, also for a player asleep at every close.
        [Test]
        public void Away()
        {
            Simulation sim = ShareKit.City();
            CompanyState c = ShareKit.Of(sim, "cement");
            ShareDefs d = ShareRules.Def(sim);
            Fixed was = d.Trouble;
            d.Trouble = Fixed.One;
            try
            {
                Ok(sim, new BuyShares(Uses.T(sim), "cement", 10));
                foreach (CompanyStatus then in new[] { CompanyStatus.Trouble, (CompanyStatus)(-1) })
                {
                    ShareKit.To(sim, 3, 22);
                    CompanyStatus before = c.Status;
                    sim.DrainEvents();
                    sim.StepAway(TreasuryTests.NextClose(sim) + 3 * 3600);
                    Assert.That(c.Status, Is.EqualTo(before), "not while you are away");
                    sim.AdvanceAway(3600, 3600, false);
                    var told = sim.DrainEvents();
                    if (then == CompanyStatus.Trouble) Assert.That(c.Status, Is.EqualTo(then));
                    else Assert.That(c.Status, Is.Not.EqualTo(CompanyStatus.Trouble));
                    int at = told.FindIndex(x => x is CompanyInTrouble || x is CompanyFailed || x is CompanyRecovered);
                    Assert.That(at, Is.InRange(0, told.FindIndex(x => x is AwayAdvanceCompleted)), "in the away card");
                }
                // A phone note says that a season's end waits: only for a company you hold.
                Simulation left = ShareKit.City();
                Ok(left, new BuyShares(Uses.T(left), "computers", 10));
                ShareKit.Trouble(left, "computers");
                ShareKit.Trouble(left, "cement");
                ShareKit.To(left, 2, 12);
                Assert.That(NotificationPlanner.Absence(left).Where(x => x.Kind == NotifyKind.CompanyDecides).Select(x => x.CropId), Is.EqualTo(new[] { "computers" }));
            }
            finally { d.Trouble = was; }
        }

        // AC-5: the room is the less of your cash beyond what you owe and the company's limit; each has its own reason; the fee both ways.
        [Test]
        public void Room()
        {
            Simulation sim = ShareKit.City(coins: 10_000_000);
            CompanyState salt = ShareKit.Of(sim, "salt");
            long limit = ShareRules.Limit(sim);
            Assert.That((limit, ShareRules.Room(sim, salt)), Is.EqualTo((Market.MarketRules.Indexed(sim, 500_000 * Coin) / (1_000 * Coin) * (1_000 * Coin), limit)));
            long most = ShareRules.For(sim, salt, ShareRules.Room(sim, salt)), price = ShareRules.Price(salt), cash = sim.State.Ledger.Cash;
            Assert.That((ShareRules.Cost(sim, salt, most) <= limit, ShareRules.Cost(sim, salt, most + 1) > limit), Is.EqualTo((true, true)));
            Assert.That(sim.Execute(new BuyShares(Uses.T(sim), "salt", most + 1)).Reason, Is.EqualTo(RejectReason.SharesFull));
            Assert.That(sim.Execute(new BuyShares(Uses.T(sim), "salt", long.MaxValue)).Reason, Is.EqualTo(RejectReason.SharesFull));
            Ok(sim, new BuyShares(Uses.T(sim), "salt", most));
            long cost = most * price + Money.MulRate(most * price, Fixed.Parse("0.005"));
            Assert.That((cash - sim.State.Ledger.Cash, salt.Paid, sim.State.Ledger.Balance(Account.SharesHeld)), Is.EqualTo((cost, cost, cost)));
            Assert.That(sim.Execute(new BuyShares(Uses.T(sim), "salt", most)).Reason, Is.EqualTo(RejectReason.SharesFull));
            Assert.That(Reporting.NetWorth(sim).Shares, Is.EqualTo(most * price), "at today's price");

            cash = sim.State.Ledger.Cash;
            Assert.That(sim.Execute(new SellShares(Uses.T(sim), "salt", most + 1)).Reason, Is.EqualTo(RejectReason.NotEnoughShares));
            Ok(sim, new SellShares(Uses.T(sim), "salt", most / 2));
            Assert.That(sim.State.Ledger.Cash - cash, Is.EqualTo(ShareRules.Proceeds(sim, salt, most / 2)));
            Ok(sim, new SellShares(Uses.T(sim), "salt", salt.Shares));
            Assert.That((salt.Shares, salt.Paid, sim.State.Ledger.Balance(Account.SharesHeld)), Is.EqualTo((0L, 0L, 0L)));
            Assert.That(Err(sim), Is.Null);

            // A loan of your own takes from the room, a business's does not.
            CashTo(sim, 300_000 * Coin);
            Loan own = CreditSystem.Create(sim, 0, 200_000 * Coin, 4);
            CashTo(sim, 300_000 * Coin);
            Assert.That(ShareRules.Room(sim, salt), Is.EqualTo(100_000 * Coin));
            Assert.That(sim.Execute(new BuyShares(Uses.T(sim), "salt", ShareRules.For(sim, salt, 150_000 * Coin))).Reason, Is.EqualTo(RejectReason.SharesOnlyWithSpareCash));
            own.BusinessId = 1;
            Assert.That(ShareRules.Room(sim, salt), Is.EqualTo(300_000 * Coin));
            own.BusinessId = 0;
            CashTo(sim, 100_000 * Coin);
            Assert.That(ShareRules.Room(sim, salt), Is.EqualTo(0L));
        }

        // AC-6 (ADR 0331): when a final notice runs out the lender sells shares after your cash and savings, before your businesses' cash and any land, and only what is overdue.
        [Test]
        public void Lender()
        {
            Simulation sim = ShareKit.City();
            Ok(sim, new BuyShares(Uses.T(sim), "salt", 1_000));
            Ok(sim, new BuyShares(Uses.T(sim), "foods", 1_000));
            ShareKit.To(sim, 1, 7);
            CashTo(sim, 20_000 * Coin);
            Loan own = CreditSystem.Create(sim, 0, 50_000 * Coin, 1);
            CashTo(sim, 20_000 * Coin);
            own.ArrearsPrincipal = own.Principal; own.ArrearsCloses = 2; own.State = LoanState.Defaulted;
            sim.State.Credit.PendingForeclosure = true;
            sim.State.Credit.NoticeLiveSeconds = 23 * 3600;
            CompanyState salt = ShareKit.Of(sim, "salt"), foods = ShareKit.Of(sim, "foods");
            Assert.That(CreditRules.Reachable(sim), Is.GreaterThanOrEqualTo(ShareRules.Raisable(sim)).And.GreaterThan(190_000 * Coin));
            sim.DrainEvents();
            sim.AdvanceTo(Uses.T(sim) + 3600);
            OverdueTaken taken = sim.DrainEvents().OfType<OverdueTaken>().Single();
            Assert.That(taken.Amount, Is.GreaterThanOrEqualTo(50_000 * Coin));
            Assert.That((own.State, sim.State.Credit.Foreclosures, foods.Shares), Is.EqualTo((LoanState.Repaid, 0, 1_000L)));
            Assert.That(salt.Shares, Is.InRange(650L, 720L), "about 30,000 coins of them, no more");
            Assert.That(sim.State.Ledger.Cash, Is.LessThan(500 * Coin));
            Assert.That(Err(sim), Is.Null);
        }

        // AC-11: a clone and a save hold it and go on alike, in one step or many.
        [Test]
        public void SaveAndGoOn()
        {
            Simulation sim = ShareKit.City();
            Ok(sim, new BuyShares(Uses.T(sim), "foods", 250));
            ShareKit.Trouble(sim, "computers");
            ulong before = sim.State.ComputeHash();
            Assert.That(sim.State.Clone().ComputeHash(), Is.EqualTo(before));
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Simulation again = Simulation.FromState(sim.Config, r.State);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(before));
            long to = Uses.T(sim) + 9 * 86400;
            sim.AdvanceTo(to);
            while (Uses.T(again) < to) again.AdvanceTo(System.Math.Min(to, Uses.T(again) + 5_003));
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            foreach (Command c in new Command[] { new BuyShares(5, "salt", 12), new SellShares(6, "foods", 3) })
            {
                var stream = new System.IO.MemoryStream();
                var w = new SaveWriter(stream);
                CommandCodec.Write(w, c);
                w.Flush();
                stream.Position = 0;
                Assert.That(CommandCodec.Read(new SaveReader(stream, SaveCodec.SchemaVersion, null, null)).ToString(), Is.EqualTo(c.ToString()));
            }
        }
    }
}
