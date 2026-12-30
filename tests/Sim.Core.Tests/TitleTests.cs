using System.Linq;
using NUnit.Framework;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.History;
using Sim.Core.Market;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    internal static class TitleKit
    {
        /// <summary>A City a year old and more, in its Winter's last season day or so: the next close reads the year.</summary>
        public static Simulation Winter(ulong seed = 42)
        {
            Simulation sim = ShareKit.City(seed);
            while (sim.Period % 4 != 3) ShareKit.Close(sim);
            Old(sim);
            State(sim).NewYear();
            sim.DrainEvents();
            return sim;
        }

        public static void Old(Simulation sim, int seasons = 9) { sim.State.Era.UnlockedAt = Uses.T(sim) - seasons * sim.Clock.SecondsPerSeason; }

        public static TitleState State(Simulation sim) { return TitleRules.State(sim); }

        public static TitleRules.Reading Read(Simulation sim, string id) { return TitleRules.Read(sim, TitleRules.Defs(sim).Of(id)); }

        /// <summary>Holds a title from now on.</summary>
        public static void Hold(Simulation sim, string id) { State(sim).Held = id; }

        /// <summary>Environment scores so far this year that make any close end above the goal.</summary>
        public static void Clean(Simulation sim) { State(sim).Environment = Fixed.FromInt(3 * 100); State(sim).Closes = 3; }
    }

    /// <summary>US-165 (spec 053 §3.4; AC-7, AC-11): the City's title.</summary>
    public class TitleTests
    {
        // AC-7: one goal reached gives its title at Winter's close, to a City that has stood a whole game year, for a year.
        [Test]
        public void Given()
        {
            Simulation young = TitleKit.Winter();
            TitleKit.Old(young, 2);
            Assert.That((TitleRules.Counting(young), TitleRules.NextReading(young)), Is.EqualTo((false, TreasuryTests.NextClose(young) + 4 * young.Clock.SecondsPerSeason)), "it began this year: the whole of the next one is read");
            TitleKit.State(young).Cloth = 900_000;
            ShareKit.Close(young);
            Assert.That((TitleRules.Held(young), TitleKit.State(young).Cloth, young.DrainEvents().OfType<TitleLost>().Count()), Is.EqualTo(((TitleDef)null, 0L, 0)), "no title yet, and the year begins at nothing");

            Simulation sim = TitleKit.Winter();
            Assert.That((TitleRules.Counting(sim), TitleRules.NextReading(sim)), Is.EqualTo((true, TreasuryTests.NextClose(sim))));
            TitleKit.State(sim).Cloth = 300_000;
            ShareKit.Close(sim);
            TitleGiven given = sim.DrainEvents().OfType<TitleGiven>().Single();
            Assert.That((given.Title, given.Again, TitleRules.Held(sim).Id, TitleKit.State(sim).Cloth), Is.EqualTo(("weavers", false, "weavers", 0L)));
            Assert.That(sim.State.Chronicle.Entries.Last(e => e.Kind == ChronicleKind.Title).Id, Is.EqualTo("weavers"));
            Assert.That(sim.State.Chronicle.Almanac.Entries.Last().Title, Is.EqualTo("weavers"));
            for (int s = 0; s < 3; s++) { ShareKit.Close(sim); Assert.That(TitleRules.Held(sim).Id, Is.EqualTo("weavers"), "a year"); }
            TitleKit.State(sim).Cloth = 299_999;
            ShareKit.Close(sim);
            TitleLost lost = sim.DrainEvents().OfType<TitleLost>().Single();
            Assert.That((lost.Held, lost.Nearest, lost.Percent, TitleRules.Held(sim)), Is.EqualTo(("weavers", "weavers", 99, (TitleDef)null)), "a metre short is short, and never said to be 100%");
        }

        // AC-7: several reached are yours to choose until the next close; the first is taken then: the title held, else the furthest past its goal.
        [Test]
        public void Choose()
        {
            Simulation sim = TitleKit.Winter();
            Assert.That(sim.Execute(new ChooseTitle(Uses.T(sim), "weavers")).Reason, Is.EqualTo(RejectReason.TitleNotEarned), "nothing waits");
            TitleKit.State(sim).Cloth = 450_000;
            TitleKit.Clean(sim);
            Simulation left = Simulation.FromState(sim.Config, sim.State.Clone()), kept = Simulation.FromState(sim.Config, sim.State.Clone());
            ShareKit.Close(sim);
            Assert.That((sim.DrainEvents().OfType<TitleToChoose>().Single().Count, TitleRules.Held(sim)), Is.EqualTo((2, (TitleDef)null)));
            Assert.That(TitleKit.State(sim).Choice.Select(x => x.Id), Is.EqualTo(new[] { "weavers", "green" }), "the furthest past its goal first");
            Assert.That(sim.Execute(new ChooseTitle(Uses.T(sim), "farms")).Reason, Is.EqualTo(RejectReason.TitleNotEarned));
            Ok(sim, new ChooseTitle(Uses.T(sim), "green"));
            Assert.That((TitleRules.Held(sim).Id, TitleKit.State(sim).Choice.Count, sim.DrainEvents().OfType<TitleGiven>().Single().Title), Is.EqualTo(("green", 0, "green")));

            ShareKit.Close(left);
            ShareKit.Close(left);
            Assert.That((TitleRules.Held(left).Id, TitleKit.State(left).Choice.Count), Is.EqualTo(("weavers", 0)), "not chosen: the most points");

            TitleKit.Hold(kept, "green");
            ShareKit.Close(kept);
            Assert.That((TitleRules.Held(kept).Id, TitleKit.State(kept).Choice[0].Id), Is.EqualTo(("green", "green")), "reached again: it stays until you choose");
            ShareKit.Close(kept);
            Assert.That(TitleRules.Held(kept).Id, Is.EqualTo("green"), "and is kept if you don't");

            Simulation other = TitleKit.Winter();
            TitleKit.State(other).Cloth = 450_000;
            TitleKit.Clean(other);
            TitleKit.Hold(other, "farms");
            ShareKit.Close(other);
            Assert.That(TitleRules.Held(other), Is.Null, "a title not reached again ends with its year, whatever waits");
        }

        // AC-7: no goal reached, no title: the nearest is told.
        [Test]
        public void None()
        {
            Simulation sim = TitleKit.Winter();
            TitleKit.State(sim).Trade = 9_400_000 * Coin;
            ShareKit.Close(sim);
            TitleLost none = sim.DrainEvents().OfType<TitleLost>().Single();
            Assert.That((none.Held, none.Nearest, none.Percent), Is.EqualTo(((string)null, "trade", 94)));
            Assert.That((TitleKit.State(sim).Nearest, TitleKit.State(sim).NearestPercent, sim.State.Chronicle.Almanac.Entries.Last().Title), Is.EqualTo(("trade", 94, "")));
        }

        // What each goal goes by: the year's cloth, sales and contracts at first-year prices, the closes' mean, and the lower of graduates and readers.
        [Test]
        public void Readings()
        {
            Simulation sim = TitleKit.Winter();
            sim.State.Market.PriceIndex = Fixed.FromInt(2);
            long before = TitleKit.Read(sim, "farms").Got;
            sim.State.Ledger.Post(Uses.T(sim), sim.Period, "test", "test", new Posting(Account.Cash, 300_000 * Coin), new Posting(Account.CropSales, -200_000 * Coin), new Posting(Account.FruitSales, -100_000 * Coin));
            Assert.That(TitleKit.Read(sim, "farms").Got - before, Is.EqualTo(150_000 * Coin).Within(100), "this season's, in the first year's coins");
            TitleRules.Paid(sim, 1_000_000 * Coin);
            Assert.That((TitleKit.Read(sim, "trade").Got, TitleKit.Read(sim, "trade").Percent), Is.EqualTo((500_000 * Coin, 5)));
            ExportRules.Made(sim, MillKit.Good(sim, "cloth"), 1000);
            ExportRules.Made(sim, MillKit.Good(sim, "chips"), 1000);
            Assert.That(TitleKit.Read(sim, "weavers").Got, Is.EqualTo(1000));
            TitleKit.State(sim).Environment = Fixed.FromInt(70 + 90);
            TitleKit.State(sim).Closes = 2;
            Assert.That((TitleKit.Read(sim, "green").Got, TitleKit.Read(sim, "green").Percent), Is.EqualTo((80L, 100)));

            foreach (Citizen c in sim.State.Citizens.Citizens) c.Education = 1;
            Citizen[] living = sim.State.Citizens.Citizens.Where(c => c.Living).Take(4).ToArray();
            foreach (Citizen c in living) sim.State.Citizens.Scholars.Add(new Scholarship { CitizenId = c.Id, Subject = ScholarSubject.Teacher, StudyLeft = 0 });
            TitleRules.Reading r = TitleKit.Read(sim, "learning");
            Assert.That((r.Got, r.Readers, r.Percent), Is.EqualTo((4L, 100, 1)), "four graduates of 300, though everybody reads");
            foreach (Citizen c in sim.State.Citizens.Citizens) c.Education = 0;
            Assert.That(TitleKit.Read(sim, "learning").Percent, Is.EqualTo(0), "and nobody reads");
        }

        // A season's sales join the year at its close at that season's prices, once.
        [Test]
        public void TheYearAddsUp()
        {
            Simulation sim = TitleKit.Winter();
            ShareKit.Close(sim); // Spring
            TitleKit.State(sim).NewYear();
            long live = 0;
            for (int s = 0; s < 3; s++)
            {
                ShareKit.To(sim, 1, 12);
                sim.State.Ledger.Post(Uses.T(sim), sim.Period, "test", "test", new Posting(Account.Cash, 100_000 * Coin), new Posting(Account.CropSales, -100_000 * Coin));
                live = TitleKit.Read(sim, "farms").Got;
                ShareKit.Close(sim);
                Assert.That(TitleKit.Read(sim, "farms").Got, Is.EqualTo(live).Within(live / 20), "a close moves nothing but what was sold in its last days");
            }
            Assert.That((live >= 300_000 * Coin, TitleKit.State(sim).Closes), Is.EqualTo((true, 3)));
        }

        // AC-7: what a title gives, and only while it is held.
        [Test]
        public void Bonus()
        {
            Simulation sim = TitleKit.Winter();
            int wheat = MillKit.Good(sim, "wheat"), mango = MillKit.Good(sim, "mango"), atta = MillKit.Good(sim, "atta"), cloth = MillKit.Good(sim, "cloth");
            double D(Fixed f) { return (double)f.Raw / Fixed.One.Raw; }
            Fixed one = Fixed.FromInt(100), sick = Fixed.Parse("0.2");
            HotelDef hotel = BusinessRules.Defs(sim).Types.Single(t => t.IsHotel).Hotel;
            double[] Now() { return new[] { D(MarketRules.Floor(sim, wheat)), D(MarketRules.Floor(sim, mango)), D(MarketRules.Floor(sim, atta)), D(TitleRules.ClothSells(sim, cloth, one)), D(TitleRules.ClothSells(sim, atta, one)),
                D(TitleRules.ContractPays(sim, one)), D(TownLifeRules.Pull(sim)), D(ClinicRules.SickChance(sim, sick, Fixed.Zero)), D(HotelRules.OccupancyAt(sim, hotel, hotel.Usual, Fixed.FromInt(3))) }; }
            double[] none = Now();
            void Gives(string id, params double[] times)
            {
                TitleKit.Hold(sim, id);
                double[] now = Now();
                for (int i = 0; i < now.Length; i++) Assert.That(now[i] / none[i], Is.EqualTo(times[i]).Within(0.0001), id + " " + i);
            }
            Gives("weavers", 1, 1, 1, 1.005, 1, 1, 1, 1, 1);
            Gives("farms", 1.03, 1.03, 1, 1, 1, 1, 1, 1, 1);
            Gives("learning", 1, 1, 1, 1, 1, 1, 1.05, 1, 1);
            Gives("green", 1, 1, 1, 1, 1, 1, 1, 0.9, 1.1);
            Gives("trade", 1, 1, 1, 1, 1, 1.005, 1, 1, 1);
            Gives(null, 1, 1, 1, 1, 1, 1, 1, 1, 1);

            // Nothing you can buy is ever cheaper than what the trader pays you for it.
            TitleKit.Hold(sim, "farms");
            for (int g = 0; g < sim.Config.Game.Market.Goods.Count; g++) Assert.That(MarketRules.Ceiling(sim, g), Is.GreaterThanOrEqualTo(MarketRules.Floor(sim, g)), sim.Config.Game.Market.Goods[g].Id);

            Household x = sim.State.Citizens.Households.First(h => h.Happiness > Fixed.FromInt(20) && h.Happiness < Fixed.FromInt(90));
            TitleKit.Hold(sim, null);
            HappinessRules.Update(sim, x);
            Fixed was = x.Happiness;
            TitleKit.Hold(sim, "learning");
            HappinessRules.Update(sim, x);
            Assert.That(x.Happiness - was, Is.EqualTo(Fixed.FromInt(2)));
        }

        // A City of Trade: an offer shows what it would pay, and the contract keeps it.
        [Test]
        public void ContractSigned()
        {
            Simulation sim = TitleKit.Winter();
            ExportKit.Open(sim);
            int cloth = MillKit.Good(sim, "cloth");
            var o = new TradeOffer { Good = "cloth", Amount = 28_000, Prices = Enumerable.Range(0, 4).Select(k => ExportRules.OfferPrice(sim, cloth, k, 0)).ToArray() };
            (sim.State.Businesses.Trade ?? (sim.State.Businesses.Trade = new TradeState())).Offers.Add(o);
            Fixed[] plain = ExportRules.Prices(sim, o);
            Assert.That(plain, Is.EqualTo(o.Prices));
            TitleKit.Hold(sim, "trade");
            Fixed[] more = ExportRules.Prices(sim, o);
            Ok(sim, new SignContract(Uses.T(sim), "cloth"));
            SeasonContract c = ExportRules.State(sim).Contracts.Single();
            Assert.That((double)c.Prices[1].Raw / plain[1].Raw, Is.EqualTo(1.005).Within(0.0001));
            Assert.That(c.Prices, Is.EqualTo(more));
        }

        // AC-11: before the City nothing is kept or hashed; a title, a choice and the year so far save and load.
        [Test]
        public void SaveAndClone()
        {
            Simulation town = SolarKit.Town();
            ExportRules.Made(town, MillKit.Good(town, "cloth"), 500);
            Assert.That((TitleRules.On(town), TitleKit.State(town).IsDefault), Is.EqualTo((false, true)));
            Simulation sim = TitleKit.Winter();
            TitleKit.State(sim).Cloth = 450_000;
            TitleKit.Clean(sim);
            TitleKit.Hold(sim, "green");
            ShareKit.Close(sim);
            ExportRules.Made(sim, MillKit.Good(sim, "cloth"), 500);
            LoadResult r = SaveCodec.Read(SaveCodec.Write(sim.State.Clone(), sim.Config, 0, maxLogEntries: 0), sim.Config, SaveCodec.SchemaVersion);
            Assert.That(r.Error, Is.EqualTo(SaveError.None), r.Detail);
            Assert.That((r.State.ComputeHash(), r.State.Township.Titles.Held, r.State.Township.Titles.Choice.Count, r.State.Township.Titles.Cloth), Is.EqualTo((sim.State.ComputeHash(), "green", 2, 500L)));
        }
    }
}
