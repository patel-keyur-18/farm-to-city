using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>A City with an export house on the town's plot west of the solar park, and contracts put in its book by hand.</summary>
    internal static class ExportKit
    {
        public static BusinessTypeDef Def(Simulation sim) { return BusinessRules.Defs(sim).Types.Single(t => t.IsExport); }

        public static CommandResult Found(Simulation sim, long coins = 2_000_000) { return sim.Execute(new FoundBusiness(Uses.T(sim), "export_house", -1, coins * Coin, false)); }

        public static Business.Business Open(Simulation sim, bool staffed = true)
        {
            Assert.That(Found(sim).Reason, Is.EqualTo(RejectReason.None));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            if (staffed) BusinessTests.Staff(sim, b);
            sim.AdvanceTo(b.ReadyAt + 60);
            sim.DrainEvents();
            return b;
        }

        public static int Good(Simulation sim, string id) { return sim.Config.Game.Market.IndexOf(id); }

        /// <summary>A contract that runs from this season, at the terms a city gives with this trust.</summary>
        public static SeasonContract Sign(Simulation sim, string good, long amount, int trust = 0)
        {
            int g = Good(sim, good);
            var c = new SeasonContract { Good = good, Amount = amount, From = sim.Period, Prices = Enumerable.Range(0, 4).Select(k => ExportRules.Price(sim, g, k, trust)).ToArray() };
            (sim.State.Businesses.Trade ?? (sim.State.Businesses.Trade = new TradeState())).Contracts.Add(c);
            return c;
        }

        /// <summary>To an hour of the day, some days on, with no event of the town in the way.</summary>
        public static void To(Simulation sim, int days, int hour)
        {
            sim.State.Township.Events.Waiting.Clear();
            sim.State.Township.Events.Effects.Clear();
            sim.AdvanceTo((Uses.T(sim) / 86400 + days) * 86400 + hour * 3600L + 60);
        }

        public static long Sum(Business.Business b, string key, Account account) { return b.Ledger.Entries.Where(e => e.DescriptionKey == key).SelectMany(e => e.Postings).Where(p => p.Account == account).Sum(p => p.Amount); }
    }

    /// <summary>US-356 (spec 052 §3.1, AC-1, AC-2): the export house, its place, its costs and what its plan reckons on.</summary>
    public class ExportHouseTests
    {
        [Test]
        public void Ready()
        {
            Assert.That(ExportKit.Found(SolarKit.Town()).Reason, Is.EqualTo(RejectReason.EraLocked));
            Simulation sim = MillKit.City();
            Assert.That(ExportKit.Found(sim).Reason, Is.EqualTo(RejectReason.None));
            Business.Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(new[] { b.TileId, b.SecondTile }, Is.EqualTo(LandUseRules.TownPlot(sim, "export_plot")));
            Assert.That(b.SecondTile + 1, Is.EqualTo(SolarRules.Def(sim).Tiles.Min()), "beside the solar park");
            Assert.That(ExportKit.Found(sim).Reason, Is.EqualTo(RejectReason.AlreadyHaveOne));
            Assert.That(b.ReadyAt - b.FoundedAt, Is.EqualTo(72 * 3600L));
        }

        // AC-2: with no contract a season costs its head and the town's plot; the rent is the town's income.
        [Test]
        public void Costs()
        {
            Simulation sim = MillKit.City();
            Business.Business b = ExportKit.Open(sim);
            MallKit.Close(sim);
            MallKit.Close(sim);
            BusinessReport r = b.Reports.Last();
            BusinessTypeDef t = ExportKit.Def(sim);
            Assert.That(r.Balance(Account.Sales), Is.EqualTo(0L));
            Assert.That(ItKit.Coins(sim, r.Balance(Account.Rent)), Is.EqualTo(6_000).Within(300.0));
            Assert.That(-BusinessBooks.NetProfit(r), Is.EqualTo(r.Balance(Account.HiredLabour) + r.Balance(Account.Rent) + r.Balance(Account.Depreciation)));
            Assert.That((double)r.Balance(Account.HiredLabour), Is.EqualTo((double)BusinessRules.Wage(sim, t)).Within(BusinessRules.Wage(sim, t) * 0.12));
        }

        // What your mills make is counted by season; the plan asks a quarter of it, in whole hundreds, and leaves out what is too little or nothing.
        [Test]
        public void MadeAndPlan()
        {
            Simulation sim = MillKit.City();
            BusinessTypeDef t = ExportKit.Def(sim);
            Assert.That(ExportRules.Projected(sim, t, false, 0).OwnGrams, Is.EqualTo(0L), "nothing made: nothing to send");
            Assert.That(ExportRules.Projected(sim, t, false, 0).Profit, Is.LessThan(0L));
            Business.Business mill = MillKit.Open(sim, 2);
            int cloth = ExportKit.Good(sim, "cloth");
            ExportKit.To(sim, 1, 20);
            long day = ExportRules.MadeOf(sim, cloth).Now;
            Assert.That(day, Is.GreaterThan(20_000L));
            MallKit.Close(sim);
            GoodMade m = ExportRules.MadeOf(sim, cloth);
            Assert.That((m.Last >= day, m.Now), Is.EqualTo((true, 0L)));
            m.Last = 112_000;
            Assert.That(ExportRules.First(sim, cloth), Is.EqualTo(28_000L));
            Assert.That(ExportRules.Amount(sim, cloth, 112_000, 100), Is.EqualTo(56_000L), "a half with full trust");
            Assert.That(ExportRules.Amount(sim, ExportKit.Good(sim, "rice_milled"), 140_700_000, 0), Is.EqualTo(35_100_000L), "in whole hundreds of kilos");
            ExportRules.Terms a = ExportRules.Average(sim, cloth, 28_000, 0);
            Assert.That(ItKit.Coins(sim, a.Left), Is.EqualTo(93_296).Within(60.0), "the preview's example");
            Assert.That(ItKit.Coins(sim, a.MillKeeps), Is.EqualTo(98_000).Within(60.0));
            m.Last = 500;
            Assert.That(ExportRules.First(sim, cloth), Is.EqualTo(0L), "worth too little for a city to write");
            Assert.That(mill.Status, Is.EqualTo(BusinessStatus.Open));
        }
    }

    /// <summary>US-356 (spec 052 §3.4, AC-2, AC-4): each evening the contract is served first.</summary>
    public class SeasonContractTests
    {
        private static Simulation City(out Business.Business mill, out Business.Business house, bool staffed = true)
        {
            Simulation sim = MillKit.City();
            house = ExportKit.Open(sim, staffed);
            mill = MillKit.Open(sim, 2);
            MallKit.Close(sim);
            return sim;
        }

        // The mill gets the day's market price and the house the contract's less 3%, to the coin; the rest is sold as before.
        [Test]
        public void Delivers()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            int cloth = ExportKit.Good(sim, "cloth");
            SeasonContract c = ExportKit.Sign(sim, "cloth", 28_000);
            long before = house.Ledger.Cash;
            ExportKit.To(sim, 0, 19);
            Assert.That(c.Delivered, Is.EqualTo(7_000L), "a quarter each evening");
            long city = MarketRules.Value(sim, cloth, 7_000, c.Prices[(int)(sim.Period % 4)]), market = MarketRules.Value(sim, cloth, 7_000, MarketRules.RegionalPrice(sim, cloth)), freight = Money.MulRate(city, ExportRules.Def(sim).FreightShare);
            Assert.That((-ExportKit.Sum(house, "ledger.exportSales", Account.Sales), ExportKit.Sum(house, "ledger.exportGoods", Account.CostOfGoodsSold), ExportKit.Sum(house, "ledger.exportFreight", Account.TransportAndSelling)), Is.EqualTo((city, market, freight)));
            Assert.That(house.Ledger.Cash - before, Is.EqualTo(city - market - freight), "paid the same evening: it needs no money of its own for goods");
            Assert.That(mill.Plant.Last.Sales, Is.GreaterThan(market), "the rest went to the wholesaler");
            MallKit.Close(sim);
            Assert.That(ExportRules.Running(sim, cloth), Is.SameAs(c));
            Assert.That(c.Delivered, Is.EqualTo(0L), "a new season of the same contract");
            for (int i = 0; i < 3; i++) MallKit.Close(sim);
            Assert.That(ExportRules.State(sim).Contracts, Is.Empty, "a year, then it is over");
        }

        // A stop is spread over the evenings left, so the season is still delivered in full.
        [Test]
        public void CatchesUp()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            SeasonContract c = ExportKit.Sign(sim, "cloth", 28_000);
            SolarRules.State(sim).Status = DistrictBuildStatus.None; // the mill stands still for a day
            ExportKit.To(sim, 0, 20);
            long first = c.Delivered;
            Assert.That(first, Is.LessThan(7_000L));
            SolarKit.Works(sim);
            ExportKit.To(sim, 1, 20);
            Assert.That(c.Delivered - first, Is.EqualTo((28_000 - first + 2) / 3), "what is missing, over the three evenings left");
            ExportKit.To(sim, 2, 20);
            Assert.That(c.Delivered, Is.EqualTo(28_000L));
            Assert.That(house.Status, Is.EqualTo(BusinessStatus.Open));
        }

        // With nobody to run it nothing leaves; the mill sells to the wholesaler as if there were no house.
        [Test]
        public void NobodyRunsIt()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house, false);
            SeasonContract c = ExportKit.Sign(sim, "cloth", 28_000);
            ExportKit.To(sim, 0, 20);
            Assert.That((c.Delivered, mill.Plant.Last.Sales > 0), Is.EqualTo((0L, true)));
            BusinessTests.Staff(sim, house);
            ExportKit.To(sim, 1, 20);
            Assert.That(c.Delivered, Is.EqualTo((28_000 + 2) / 3));
        }

        // The rice and oil mill serves its two contracts the same way; away it all runs on as if you had stayed.
        [Test]
        public void RiceAndAway()
        {
            Simulation Run(bool away)
            {
                Simulation sim = MillKit.City();
                ExportKit.Open(sim);
                Ok(sim, new LeaseEstatePlot(Uses.T(sim), "est2"));
                Ok(sim, new FoundBusiness(Uses.T(sim), "rice_oil_mill", Uses.Tile(sim, "est2"), 9_000_000 * Coin, false, size: 2));
                Business.Business mill = sim.State.Businesses.Businesses.Last();
                BusinessTests.Staff(sim, mill);
                sim.AdvanceTo(mill.ReadyAt + 60);
                MallKit.Close(sim);
                ExportKit.Sign(sim, "rice_milled", 35_100_000);
                ExportKit.Sign(sim, "mustard_oil", 6_300_000);
                sim.State.Township.Events.Waiting.Clear();
                sim.State.Township.Events.Effects.Clear();
                sim.State.Township.Events.StartedAt = Uses.T(sim) + 30 * 86400; // a breakdown is answered or left: not what is compared here
                long to = Uses.T(sim) + 3 * 86400;
                if (away) sim.AdvanceAway(3 * 86400, 3 * 86400, false); else sim.AdvanceTo(to);
                return sim;
            }
            Simulation stayed = Run(false), gone = Run(true);
            foreach (Simulation sim in new[] { stayed, gone })
                Assert.That(ExportRules.State(sim).Contracts.Select(c => c.Delivered > c.Amount / 4), Is.All.True);
            Assert.That(ExportRules.State(gone).Contracts.Select(c => c.Delivered), Is.EqualTo(ExportRules.State(stayed).Contracts.Select(c => c.Delivered)));
        }

        private static T Last<T>(Simulation sim) where T : SimEvent { return sim.DrainEvents().OfType<T>().LastOrDefault(); }

        // AC-3: at a close the cities write for a quarter of last season's output, 8% over each season's usual price, at most two, the largest first; signed, it runs from the next close.
        [Test]
        public void Offers()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            int cloth = ExportKit.Good(sim, "cloth"), chips = ExportKit.Good(sim, "chips");
            void Made(string good, long n) { ExportRules.Made(sim, ExportKit.Good(sim, good), 1); ExportRules.MadeOf(sim, ExportKit.Good(sim, good)).Now = n; }
            Ok(sim, new CloseBusiness(Uses.T(sim), mill.Id)); // what is made is put in by hand
            sim.State.Township.Events.Effects.Clear();
            Made("rice_milled", 140_700_000); // about 15 lakh of contract
            Made("mustard_oil", 25_200_000); // about 9 lakh
            Made("chips", 24_000_000); // about 4 lakh
            Made("cornflakes", 100_000); // a hundred kilos: too little
            ExportRules.MadeOf(sim, cloth).Now = 112_000; // about 21 lakh
            sim.DrainEvents();
            MallKit.Close(sim);
            Assert.That(Last<ContractsOffered>(sim).Goods, Is.EqualTo(new[] { "cloth", "rice_milled" }), "two at most, the largest first");
            TradeOffer o = ExportRules.OfferFor(sim, "cloth");
            Assert.That((o.Amount, o.Trust), Is.EqualTo((28_000L, 0)));
            Assert.That(o.Prices, Is.EqualTo(Enumerable.Range(0, 4).Select(k => ExportRules.OfferPrice(sim, cloth, k, 0))));
            Assert.That((double)ExportRules.Price(sim, chips, 2, 100).Raw / ExportRules.Price(sim, chips, 1, 0).Raw, Is.EqualTo(1.15 * 1.12 / 1.08).Within(0.0001), "each season its own price; 12% with full trust");

            Assert.That(sim.Execute(new SignContract(Uses.T(sim), "chips")).Reason, Is.EqualTo(RejectReason.UnknownOffer));
            Ok(sim, new SignContract(Uses.T(sim), "cloth"));
            Ok(sim, new RefuseOffer(Uses.T(sim), "rice_milled"));
            Assert.That((ExportRules.State(sim).Offers.Count, ExportRules.TrustFor(sim, ExportKit.Good(sim, "rice_milled"))), Is.EqualTo((0, 0)), "refusing costs nothing");
            Assert.That(ExportRules.Running(sim, cloth), Is.Null, "not before the next close");
            Made("rice_milled", 140_700_000);
            Made("cloth", 200_000);
            MallKit.Close(sim);
            SeasonContract c = ExportRules.Running(sim, cloth);
            Assert.That((c.Amount, c.Prices[0]), Is.EqualTo((28_000L, o.Prices[0])), "as signed, whatever you make since");
            Assert.That(ExportRules.State(sim).Offers.Select(x => x.Good), Is.EqualTo(new[] { "rice_milled" }), "one contract a good");
            MallKit.Close(sim);
            Assert.That(ExportRules.OfferFor(sim, "cloth"), Is.Null);
            Assert.That(sim.State.Businesses.Trade.Offers.Exists(x => x.Good == "rice_milled"), Is.False, "last season's offer lapsed, and no rice was made since");
            MallKit.Close(sim); // its third
            Made("cloth", 112_000);
            MallKit.Close(sim); // its last season begins
            Assert.That(ExportRules.OfferFor(sim, "cloth"), Is.Not.Null, "the next year follows on");
            Ok(sim, new SignContract(Uses.T(sim), "cloth"));
            Assert.That(ExportRules.State(sim).Contracts.Count, Is.EqualTo(2));
            MallKit.Close(sim);
            Assert.That((ExportRules.State(sim).Contracts.Count, ExportRules.Running(sim, cloth) != null, ExportRules.Running(sim, cloth) != c), Is.EqualTo((1, true, true)), "without a gap");
            Assert.That(house.Status, Is.EqualTo(BusinessStatus.Open));
        }

        // AC-3 (ADR 0370): with prices rising as in the game, each season's price allows for the usual rise until then, so an offer earns about what its page says.
        [Test]
        public void OffersAllowForRisingPrices()
        {
            double promised = 0, earned = 0;
            for (ulong seed = 1; seed <= 6; seed++)
            {
                Simulation sim;
                Business.Business house;
                TestSim.RealPrices = true;
                try { sim = MillKit.City(seed); } finally { TestSim.RealPrices = false; }
                Assert.That((double)MarketRules.UsualRise(sim).Raw / Fixed.One.Raw, Is.EqualTo(0.04).Within(0.0001), "the content's own");
                house = ExportKit.Open(sim);
                MillKit.Open(sim, 2);
                void Season() { for (int d = 0; d < 3; d++) { Calm(sim); sim.AdvanceTo(Uses.T(sim) + 86400); } Calm(sim); MallKit.Close(sim); }
                Season(); Season();
                TradeOffer o = ExportRules.OfferFor(sim, "cloth");
                int cloth = ExportKit.Good(sim, "cloth"), next = (int)((sim.Period + 1) % 4);
                Assert.That((double)o.Prices[next].Raw / ExportRules.Price(sim, cloth, next, o.Trust).Raw, Is.EqualTo(1.01).Within(0.0001));
                Assert.That((double)o.Prices[(next + 3) % 4].Raw / ExportRules.Price(sim, cloth, (next + 3) % 4, o.Trust).Raw, Is.EqualTo(System.Math.Pow(1.01, 4)).Within(0.0001));
                promised += ExportRules.Average(sim, cloth, o.Amount, o.Trust, true).Left;
                Ok(sim, new SignContract(Uses.T(sim), "cloth"));
                Season();
                for (int k = 0; k < 4; k++)
                {
                    Season();
                    BusinessReport r = house.Reports.Last();
                    earned += (-r.Balance(Account.Sales) - r.Balance(Account.CostOfGoodsSold) - r.Balance(Account.TransportAndSelling)) / 4.0;
                }
            }
            TestContext.Out.WriteLine("an offer: " + (promised / 600).ToString("0") + " a season promised, " + (earned / 600).ToString("0") + " earned");
            Assert.That(earned, Is.EqualTo(promised).Within(promised * 0.2));
        }

        private static void Calm(Simulation sim) { sim.State.Township.Events.Waiting.Clear(); sim.State.Township.Events.Effects.Clear(); sim.State.Treasury.Condition[5] = Fixed.One; }

        // AC-3: no house, no offers; and none under the floor.
        [Test]
        public void NoHouseNoOffers()
        {
            Simulation sim = MillKit.City();
            MillKit.Open(sim, 2);
            MallKit.Close(sim);
            MallKit.Close(sim);
            Assert.That((ExportRules.MadeOf(sim, ExportKit.Good(sim, "cloth")).Last > 0, ExportRules.State(sim).Offers.Count), Is.EqualTo((true, 0)));
        }

        // AC-5: the spec's example to the coin: 28,000 m promised at 75.60 and 18,000 sent at a market of 70 cost 84,000; what can't be paid is owed and comes first at the next close.
        [Test]
        public void Short()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            SeasonContract c = ExportKit.Sign(sim, "cloth", 28_000);
            int cloth = ExportKit.Good(sim, "cloth"), season = (int)(sim.Period % 4);
            c.Prices[season] = MarketRules.RegionalPrice(sim, cloth) * Fixed.Parse("1.08");
            Assert.That((double)ExportRules.Missed(sim, c, 10_000, season) / MarketRules.Value(sim, cloth, 10_000, MarketRules.RegionalPrice(sim, cloth)), Is.EqualTo(0.12).Within(0.0001), "84,000 of 7,00,000");
            Assert.That(ExportRules.Missed(sim, c, 0, season), Is.EqualTo(0L));
            Fixed was = c.Prices[season];
            c.Prices[season] = was * Fixed.Parse("1.2");
            Assert.That(ExportRules.Missed(sim, c, 10_000, season), Is.EqualTo(0L), "nothing when the city finds it cheaper");
            c.Prices[season] = was;

            // Nobody runs the house: the whole season is short.
            Ok(sim, new LetWorkerGo(Uses.T(sim), house.Id));
            ExportKit.To(sim, 3, 23);
            Assert.That(sim.DrainEvents().OfType<ContractBehind>().Select(e => (e.GoodId, e.Missing)), Is.EqualTo(new[] { ("cloth", 28_000L) }), "told once, two days before");
            BusinessBooks.TakeCash(sim, house.Id, house.Ledger.Cash);
            Fixed closing = MarketRules.RegionalPrice(sim, cloth);
            long cost = MarketRules.Value(sim, cloth, 28_000, closing * Fixed.Parse("1.2") - was), limit = BusinessBooks.OverdraftLimit(sim, house);
            MallKit.Close(sim);
            ContractSeason told = Last<ContractSeason>(sim);
            Assert.That((told.Delivered, told.Amount), Is.EqualTo((0L, 28_000L)));
            Assert.That((double)told.Cost, Is.EqualTo((double)cost).Within(cost * 0.04), "at the closing day's market");
            long paid = ExportKit.Sum(house, "ledger.exportMissed", Account.ContractSettlement), owed = ExportRules.State(sim).Owed;
            Assert.That((paid + owed, paid <= limit, owed > 0), Is.EqualTo((told.Cost, true, true)), "from its overdraft, the rest carried");
            Ok(sim, new PutCash(Uses.T(sim), house.Id, 2_000_000 * Coin));
            c.Delivered = c.Amount;
            MallKit.Close(sim);
            Assert.That((ExportRules.State(sim).Owed, ExportKit.Sum(house, "ledger.exportMissed", Account.ContractSettlement)), Is.EqualTo((0L, told.Cost)));
        }

        // AC-5: one evening with nothing (a festival on the season's second day) is made up, so no bell rings; a second one is a pace, and is told then.
        [TestCase(false)]
        [TestCase(true)]
        public void OneEveningMissed(bool again)
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            SeasonContract c = ExportKit.Sign(sim, "cloth", 28_000);
            ExportKit.To(sim, 0, 21);
            Assert.That(c.Delivered, Is.EqualTo(7_000L));
            sim.DrainEvents();
            void Rest() { TownLifeRules.State(sim).FestivalOn = true; TownLifeRules.State(sim).FestivalDay = Uses.T(sim) / 86400 + 1; ExportKit.To(sim, 1, 21); }
            Rest();
            Assert.That((c.Delivered, ExportRules.Behind(sim, c), sim.DrainEvents().OfType<ContractBehind>().Count()), Is.EqualTo((7_000L, 0L, 0)), "the mill makes 28,000 in a day");
            if (again)
            {
                Rest();
                Assert.That((c.Delivered, sim.DrainEvents().OfType<ContractBehind>().Select(e => e.Missing).Single()), Is.EqualTo((7_000L, 21_000L)));
                return;
            }
            ExportKit.To(sim, 1, 21);
            Assert.That((c.Delivered, ExportRules.Behind(sim, c), sim.DrainEvents().OfType<ContractBehind>().Count()), Is.EqualTo((17_500L, 0L, 0)));
            MallKit.Close(sim);
            Assert.That(ExportRules.State(sim).Records.Single().Delivered, Is.EqualTo(28_000L));
        }

        // AC-5: the same evening with the mill gone, or more left than it makes in a day, is told at once.
        [Test]
        public void OneEveningMissed_NothingToMakeItUp()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            SeasonContract c = ExportKit.Sign(sim, "cloth", 28_000);
            ExportKit.To(sim, 0, 21);
            Ok(sim, new CloseBusiness(Uses.T(sim), mill.Id));
            sim.DrainEvents();
            ExportKit.To(sim, 1, 21);
            Assert.That(sim.DrainEvents().OfType<ContractBehind>().Single().Missing, Is.EqualTo(21_000L));
        }

        // AC-6: a season you ended early is one you had a contract, not one sent in full; counted once.
        [Test]
        public void EndedEarly_Counts()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            Ok(sim, new PutCash(Uses.T(sim), house.Id, 1_000_000 * Coin));
            ExportKit.Sign(sim, "cloth", 28_000);
            MallKit.Close(sim);
            ExportKit.To(sim, 1, 10);
            Ok(sim, new EndContract(Uses.T(sim), "cloth"));
            CityBook book = ExportRules.State(sim).BookOf("sagarbandar");
            Assert.That((book.Seasons, book.Full), Is.EqualTo((2, 1)));
            ExportKit.Sign(sim, "cloth", 100).Delivered = 100;
            MallKit.Close(sim);
            Assert.That((book.Seasons, book.Full), Is.EqualTo((2, 1)), "the same season");
        }

        // AC-6: one step a season for a city whatever its contracts; 99% counts as full; the worst one counts; signed contracts keep their terms.
        [Test]
        public void Trust()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            Ok(sim, new PutCash(Uses.T(sim), house.Id, 5_000_000 * Coin));
            Ok(sim, new CloseBusiness(Uses.T(sim), mill.Id));
            SeasonContract rice = ExportKit.Sign(sim, "rice_milled", 35_100_000), oil = ExportKit.Sign(sim, "mustard_oil", 6_300_000), cloth = ExportKit.Sign(sim, "cloth", 28_000);
            Fixed[] prices = rice.Prices.ToArray();
            int Step(long r, long o, long c)
            {
                rice.Delivered = r; oil.Delivered = o; cloth.Delivered = c;
                MallKit.Close(sim);
                return ExportRules.State(sim).TrustOf("meghgiri");
            }
            Assert.That(Step(35_100_000, 6_300_000, 27_720), Is.EqualTo(6), "two contracts, one step");
            Assert.That(ExportRules.State(sim).TrustOf("sagarbandar"), Is.EqualTo(6), "99% counts as full");
            Assert.That(Step(35_100_000, 6_300_000, 27_000), Is.EqualTo(12));
            Assert.That(ExportRules.State(sim).TrustOf("sagarbandar"), Is.EqualTo(5), "a little short: 1 at least");
            Assert.That(Step(26_325_000, 3_150_000, 0), Is.EqualTo(2), "half of the oil is missing: 10 less, not 5 and 10");
            Assert.That(ExportRules.State(sim).TrustOf("sagarbandar"), Is.EqualTo(0), "never under 0");
            Assert.That(rice.Prices, Is.EqualTo(prices));
            CityBook book = ExportRules.State(sim).BookOf("meghgiri");
            Assert.That((book.Seasons, book.Full, ExportRules.State(sim).Records.Count), Is.EqualTo((3, 2, 9)));
            ExportRules.State(sim).SetTrust("meghgiri", 96);
            Assert.That(Step(35_100_000, 6_300_000, 28_000), Is.EqualTo(100), "and never over 100");
            Assert.That(sim.State.Chronicle == null || sim.State.Chronicle.Entries.Count(e => e.Kind == ChronicleKind.FullTrust) == 1, Is.True);
        }

        // AC-7: ending one costs what is still missing this season and 20 trust; the house is not sold while a contract runs; closing it ends them all, from what its building brings.
        [Test]
        public void Ending()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            Ok(sim, new PutCash(Uses.T(sim), house.Id, 1_000_000 * Coin));
            int cloth = ExportKit.Good(sim, "cloth");
            SeasonContract c = ExportKit.Sign(sim, "cloth", 28_000);
            ExportRules.State(sim).SetTrust("sagarbandar", 26);
            ExportKit.To(sim, 1, 10);
            long cost = ExportRules.EndCost(sim, c);
            Assert.That(cost, Is.EqualTo(MarketRules.Value(sim, cloth, 21_000, MarketRules.RegionalPrice(sim, cloth) * Fixed.Parse("1.2") - c.Prices[(int)(sim.Period % 4)])).Within(100L));
            Assert.That(sim.Execute(new ListBusiness(Uses.T(sim), house.Id, false)).Reason, Is.EqualTo(RejectReason.ContractRunning));
            Ok(sim, new EndContract(Uses.T(sim), "cloth"));
            Assert.That((ExportRules.State(sim).Contracts.Count, ExportRules.State(sim).TrustOf("sagarbandar"), ExportKit.Sum(house, "ledger.exportMissed", Account.ContractSettlement)), Is.EqualTo((0, 6, cost)));
            Assert.That(sim.Execute(new EndContract(Uses.T(sim), "cloth")).Reason, Is.EqualTo(RejectReason.NoContract));
            ExportRules.State(sim).Offers.Add(new TradeOffer { Good = "cloth", Amount = 28_000, Prices = c.Prices.ToArray() });
            Ok(sim, new ListBusiness(Uses.T(sim), house.Id, false));
            Assert.That(sim.Execute(new SignContract(Uses.T(sim), "cloth")).Reason, Is.EqualTo(RejectReason.ExportForSale));
            Ok(sim, new CancelBusinessSale(Uses.T(sim), house.Id));

            // The mill closes: the contract stays, and falls short.
            ExportKit.Sign(sim, "cloth", 28_000);
            Ok(sim, new CloseBusiness(Uses.T(sim), mill.Id));
            Assert.That(ExportRules.State(sim).Contracts.Count, Is.EqualTo(1));
            BusinessBooks.TakeCash(sim, house.Id, house.Ledger.Cash);
            long before = sim.State.Ledger.Cash, due = ExportRules.EndCost(sim, ExportRules.State(sim).Contracts[0]);
            Assert.That(due, Is.GreaterThan(0L));
            Ok(sim, new CloseBusiness(Uses.T(sim), house.Id));
            Assert.That((ExportRules.State(sim).Contracts.Count, ExportRules.State(sim).Offers.Count, ExportRules.State(sim).Owed, ExportRules.State(sim).TrustOf("sagarbandar")), Is.EqualTo((0, 0, 0L, 0)));
            Assert.That(sim.State.Ledger.Cash, Is.GreaterThan(before), "what its building brought, less the contract");
            Assert.That(house.Ledger.Reconcile() ?? sim.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-11: no money in the terms themselves: a boom on the day the cities write moves no price, and signing to end it at once, or letting a season go by, earns nothing.
        [Test]
        public void NoMoneyLoop()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            int cloth = ExportKit.Good(sim, "cloth");
            Fixed usual = ExportRules.Price(sim, cloth, 0, 0);
            sim.State.Township.Events.Effects.Add(new EventEffect { Kind = EventEffect.Price, Code = cloth, Percent = 40, Until = long.MaxValue });
            MallKit.Close(sim);
            Assert.That((double)ExportRules.OfferFor(sim, "cloth").Prices[0].Raw / usual.Raw, Is.EqualTo(1.0).Within(0.05), "only the price index moved");
            Ok(sim, new CloseBusiness(Uses.T(sim), mill.Id));
            long cash = house.Ledger.Cash;
            Ok(sim, new SignContract(Uses.T(sim), "cloth"));
            Ok(sim, new EndContract(Uses.T(sim), "cloth"));
            Assert.That((house.Ledger.Cash, ExportKit.Sum(house, "ledger.exportSales", Account.Sales)), Is.EqualTo((cash, 0L)), "ended before it began");
            Ok(sim, new PutCash(Uses.T(sim), house.Id, 5_000_000 * Coin));
            foreach (string good in new[] { "cloth", "rice_milled", "chips" })
                for (int day = 0; day < 4; day++)
                {
                    SeasonContract c = ExportKit.Sign(sim, good, ExportKit.Good(sim, good) == cloth ? 28_000 : 6_000_000);
                    ExportKit.To(sim, 1, 9);
                    cash = house.Ledger.Cash;
                    Ok(sim, new EndContract(Uses.T(sim), good));
                    Assert.That(house.Ledger.Cash, Is.LessThanOrEqualTo(cash), good);
                }
        }

        // AC-8: 72 hours away, over a close, give the same trade as staying; nothing is signed for you.
        [Test]
        public void Away()
        {
            Simulation Run(bool away)
            {
                Simulation sim = City(out Business.Business mill, out Business.Business house);
                ExportKit.Sign(sim, "cloth", 28_000);
                ExportKit.To(sim, 2, 12);
                sim.State.Township.Events.StartedAt = Uses.T(sim) + 30 * 86400;
                if (away) sim.AdvanceAway(3 * 86400, 3 * 86400, false); else sim.AdvanceTo(Uses.T(sim) + 3 * 86400);
                return sim;
            }
            Simulation stayed = Run(false), gone = Run(true);
            TradeState a = ExportRules.State(stayed), b = ExportRules.State(gone);
            Assert.That((b.TrustOf("sagarbandar"), b.Contracts.Single().Delivered, b.Records.Count), Is.EqualTo((a.TrustOf("sagarbandar"), a.Contracts.Single().Delivered, a.Records.Count)));
            Assert.That((b.TrustOf("sagarbandar"), b.Records.Count), Is.EqualTo((6, 1)), "a full season");
            Assert.That(ExportRules.Of(gone).Ledger.Cash, Is.EqualTo(ExportRules.Of(stayed).Ledger.Cash));
        }

        // AC-9: a clone and a save hold it and go on alike; a closed house keeps the cities' trust.
        [Test]
        public void SaveAndGoOn()
        {
            Simulation sim = City(out Business.Business mill, out Business.Business house);
            ExportKit.Sign(sim, "cloth", 28_000);
            ExportRules.State(sim).SetTrust("sagarbandar", 12);
            ExportKit.To(sim, 1, 10);
            Saves.LoadResult r = Saves.SaveCodec.Read(Saves.SaveCodec.Write(sim.State.Clone(), sim.Config, Wall0, maxLogEntries: 0), sim.Config, 3);
            Assert.That(r.Error, Is.EqualTo(Saves.SaveError.None), r.Detail);
            Simulation again = Simulation.FromState(sim.Config, r.State);
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            sim.AdvanceTo(Uses.T(sim) + 4 * 86400);
            again.AdvanceTo(Uses.T(sim));
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            ExportRules.State(sim).Contracts.Clear();
            int trust = ExportRules.State(sim).TrustOf("sagarbandar");
            Assert.That(trust, Is.EqualTo(18), "12 and a full season");
            Ok(sim, new CloseBusiness(Uses.T(sim), house.Id));
            Assert.That((ExportRules.State(sim).TrustOf("sagarbandar"), sim.State.Land.Tiles[house.TileId].Occupied), Is.EqualTo((trust, false)));
        }
    }
}
