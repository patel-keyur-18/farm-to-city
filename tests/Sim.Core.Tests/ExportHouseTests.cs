using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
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
            Ok(sim, new CloseBusiness(Uses.T(sim), house.Id));
            Assert.That((ExportRules.State(sim).TrustOf("sagarbandar"), sim.State.Land.Tiles[house.TileId].Occupied), Is.EqualTo((12, false)));
        }
    }
}
