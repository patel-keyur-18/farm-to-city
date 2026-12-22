using System.Linq;
using NUnit.Framework;
using Sim.Core.Commands;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Town;
using static Sim.Core.Tests.PeopleKit;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>US-313 (spec 036 §3.6, AC-12, AC-13, ADR 0262): the secondary school, its build, its pupils and what Secondary gives.</summary>
    public class SecondarySchoolTests
    {
        private static long NextClose(Simulation sim) { return (sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason; }

        /// <summary>A Township town with a house, plenty of cash, a rich treasury and nobody to move in or out; <paramref name="edit"/> changes content.</summary>
        private static Simulation Start(System.Func<string, string, string> edit = null)
        {
            Simulation sim = TreasuryTests.Start(edit);
            Cash(sim, sim.State.Ledger, 3_000_000 * Coin);
            TreasuryTests.Township(sim);
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * Coin), new Posting(Account.GiftsFromFounder, -5_000_000 * Coin));
            sim.DrainEvents();
            return sim;
        }

        private static void Cash(Simulation sim, Ledger ledger, long amount)
        {
            ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, amount), new Posting(Account.Sales, -amount));
        }

        /// <summary>A house with a family of the given ages, all of whom can read, richly fed so nobody leaves.</summary>
        private static Household Teens(Simulation sim, params int[] ages)
        {
            Household x = TreasuryTests.Family(sim);
            TreasuryTests.Era(sim, "township"); // Family steps the era back to the Village
            Household teens = AddFamily(sim, x.HomeId, ages);
            teens.Savings = 1_000_000 * Coin;
            foreach (long id in teens.Members) sim.State.Citizens.Citizen(id).Education = 1;
            return teens;
        }

        private static Citizen[] Members(Simulation sim, Household x) { return x.Members.Select(id => sim.State.Citizens.Citizen(id)).ToArray(); }

        /// <summary>
        /// The school open, a day into a season (so the season it opens in is a part-season). <paramref name="ages"/> are the pupils' ages in the season it opens in:
        /// the build takes 96 h, a whole season, so they are made a year younger.
        /// </summary>
        private static Simulation Open(System.Func<string, string, string> edit, out Household teens, params int[] ages)
        {
            Simulation sim = Start(edit);
            sim.AdvanceTo(NextClose(sim) + Hour * 24);
            teens = Teens(sim, ages.Select(a => a - 1).ToArray());
            Ok(sim, new CommissionWorks(sim.State.Clock.SimTime, "secondary_school"));
            sim.AdvanceTo(SecondarySchoolRules.State(sim).ReadyAt);
            return sim;
        }

        // AC-12: before the Township it is locked; the treasury's share is the work's price, the district builds it in 96 h, at least 2 teachers; once only.
        [Test]
        public void Build()
        {
            Simulation early = TreasuryTests.Start();
            Assert.That(early.Execute(new GiftSecondarySchool(early.State.Clock.SimTime)).Reason, Is.EqualTo(RejectReason.EraLocked), "from the Township");

            Simulation sim = Start();
            long t = sim.State.Clock.SimTime, treasury = sim.State.Treasury.Cash;
            long share = SecondarySchoolRules.Share(sim);
            Assert.That(share, Is.EqualTo(Sim.Core.Market.MarketRules.Indexed(sim, 96_000 * Coin)), "40% of 2,40,000");
            Assert.That(SecondarySchoolRules.Cost(sim), Is.EqualTo(Sim.Core.Market.MarketRules.Indexed(sim, 240_000 * Coin)));
            Ok(sim, new CommissionWorks(t, "secondary_school"));
            Assert.That(treasury - sim.State.Treasury.Cash, Is.EqualTo(share), "the treasury pays the council's share");
            Assert.That(SecondarySchoolRules.Status(sim), Is.EqualTo(DistrictBuildStatus.Building));
            Assert.That(SecondarySchoolRules.State(sim).ReadyAt, Is.EqualTo(t + 96 * Hour));
            Assert.That(sim.Execute(new CommissionWorks(t, "secondary_school")).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            Assert.That(sim.Execute(new GiftSecondarySchool(t)).Reason, Is.EqualTo(RejectReason.AlreadyBuilt));
            sim.AdvanceTo(t + 96 * Hour - 1);
            Assert.That(SecondarySchoolRules.IsOpen(sim), Is.False, "not before the 96th hour");
            sim.AdvanceTo(t + 96 * Hour);
            Assert.That(SecondarySchoolRules.IsOpen(sim), Is.True);
            Assert.That(sim.PendingEvents.OfType<SecondarySchoolOpened>().Count(), Is.EqualTo(1));
            Assert.That(SecondarySchoolRules.Teachers(sim), Is.EqualTo(2), "at least two, even with no pupils");
            Assert.That(sim.State.Treasury.Ledger.Reconcile(), Is.Null);
            Assert.That(sim.State.Ledger.Reconcile(), Is.Null);
        }

        // AC-12: your gift is the same share, a gift to the village outside farm profit, and builds the same school.
        [Test]
        public void Gift()
        {
            Simulation sim = Start();
            long t = sim.State.Clock.SimTime, cash = sim.State.Ledger.Cash, treasury = sim.State.Treasury.Cash;
            Ok(sim, new GiftSecondarySchool(t));
            long share = SecondarySchoolRules.Share(sim);
            Assert.That(cash - sim.State.Ledger.Cash, Is.EqualTo(share));
            Assert.That(sim.State.Ledger.Balance(Account.GiftsToVillage), Is.EqualTo(share), "a gift to the village, outside farm profit");
            Assert.That(sim.State.Treasury.Cash, Is.EqualTo(treasury), "the treasury pays nothing");
            Assert.That(SecondarySchoolRules.State(sim).Gifted, Is.True);
            sim.AdvanceTo(t + 96 * Hour);
            Assert.That(SecondarySchoolRules.IsOpen(sim), Is.True);

            Simulation poor = Start();
            long left = poor.State.Ledger.Cash - 100 * Coin;
            poor.State.Ledger.Post(poor.State.Clock.SimTime, poor.Period, "test", "test", new Posting(Account.LivingCosts, left), new Posting(Account.Cash, -left));
            Assert.That(poor.Execute(new GiftSecondarySchool(poor.State.Clock.SimTime)).Reason, Is.EqualTo(RejectReason.InsufficientFunds));
            Assert.That(SecondarySchoolRules.Status(poor), Is.EqualTo(DistrictBuildStatus.None), "nothing started");
        }

        // AC-12 (ADR 0262 G10): pupils are 14 to 17 and can read (primary or an adult class), nearest first then by id up to the places.
        [Test]
        public void Pupils()
        {
            Simulation sim = Open(null, out Household x, 16, 14, 17, 18, 13, 15);
            Citizen[] k = Members(sim, x);
            k[5].Education = 0; // 15 and can't read: not a pupil
            k[1].Education = 2; // 14 who learned in an adult class: goes
            Assert.That(SecondarySchoolRules.Enrolled(sim).Select(c => c.Id), Is.EqualTo(new[] { k[0].Id, k[1].Id, k[2].Id }), "14 to 17 who can read, by id");
            Assert.That(SecondarySchoolRules.Teachers(sim), Is.EqualTo(2));

            Simulation tight = Open((f, j) => f == "town.json" ? j.Replace("\"capacity\": 120", "\"capacity\": 2") : j, out Household y, 16, 14, 17);
            Assert.That(SecondarySchoolRules.Enrolled(tight).Select(c => c.Id), Is.EqualTo(Members(tight, y).Take(2).Select(c => c.Id)), "two places: the first two by id");
            Assert.That(SecondarySchoolRules.Wanting(tight, CitizenRules.SeasonOf(tight, tight.State.Clock.SimTime)).Count, Is.EqualTo(3));
        }

        // AC-12 (ADR 0262 G9): the opening season doesn't count a year, as the primary school's. A child who is 13 then is 14 in the first whole season and holds
        // Secondary after 4 of them; a 14-year-old then and a 16-year-old attend and age out first.
        [Test]
        public void Finish()
        {
            Simulation sim = Open(null, out Household x, 13, 14, 16);
            Citizen young = sim.State.Citizens.Citizen(x.Members[0]), mid = sim.State.Citizens.Citizen(x.Members[1]), old = sim.State.Citizens.Citizen(x.Members[2]);
            Assert.That((SecondarySchoolRules.SeasonsToFinish(sim, mid), SecondarySchoolRules.SeasonsToFinish(sim, old)), Is.EqualTo((-1, -1)), "they turn 18 first");
            sim.AdvanceTo(NextClose(sim));
            Assert.That((young.SecondaryYears, mid.SecondaryYears, old.SecondaryYears), Is.EqualTo((0, 0, 0)), "it opened part-way through the season: no year");
            for (int year = 1; year <= 4; year++)
            {
                Assert.That(young.Education, Is.EqualTo(1), "not before 4 years");
                sim.AdvanceTo(NextClose(sim));
                Assert.That(young.SecondaryYears, Is.EqualTo(year));
            }
            Assert.That(young.Education, Is.EqualTo(SecondarySchoolRules.Level), "Secondary after 4 seasons");
            Assert.That(sim.PendingEvents.OfType<PupilFinishedSecondary>().Select(e => e.CitizenId), Is.EqualTo(new[] { young.Id }));
            Assert.That((mid.Education, old.Education), Is.EqualTo((1, 1)), "the others attended and aged out without it");
            Assert.That(mid.SecondaryYears, Is.LessThan(4));
            Assert.That(SecondarySchoolRules.Enrolled(sim), Does.Not.Contain(young), "a graduate doesn't go again");
            Assert.That(young.Literate, Is.True);
        }

        // AC-12 (spec 021 §3.5): a school the treasury lets decay below the minimum teaches nothing that year.
        [Test]
        public void Unfunded_NoYear()
        {
            Simulation sim = Open(null, out Household x, 14);
            Citizen c = sim.State.Citizens.Citizen(x.Members[0]);
            sim.AdvanceTo(NextClose(sim)); // the part-season it opened in
            long close = NextClose(sim);
            sim.AdvanceTo(close - 1);
            sim.State.Treasury.Condition[2] = Fixed.Parse("0.2");
            sim.AdvanceTo(close);
            Assert.That(c.SecondaryYears, Is.EqualTo(0), "Education below its minimum: the year doesn't count");
            sim.State.Treasury.Condition[2] = Fixed.One;
            close = NextClose(sim);
            sim.AdvanceTo(close - 1);
            sim.State.Treasury.Condition[2] = Fixed.One;
            sim.AdvanceTo(close);
            Assert.That(c.SecondaryYears, Is.EqualTo(1), "funded again: it counts");
        }

        // AC-13: Secondary adds 20% on top of the literate pay (4,500 → 4,950 → 5,940); a literate adult gets only the literate premium; land value +0.06 in reach.
        [Test]
        public void Effects()
        {
            Simulation sim = Open(null, out Household x, 14);
            Citizen c = sim.State.Citizens.Citizen(x.Members[0]);
            long day = 4_500 * Coin;
            Assert.That(SchoolRules.WithPremium(sim, c, day), Is.EqualTo(4_950 * Coin), "literate: +10%");
            c.Education = SecondarySchoolRules.Level;
            Assert.That(SchoolRules.WithPremium(sim, c, day), Is.EqualTo(5_940 * Coin), "Secondary: +20% on top of that");
            c.Education = 0;
            Assert.That(SchoolRules.WithPremium(sim, c, day), Is.EqualTo(day), "unlettered: the plain rate");

            int home = sim.State.Land.Buildings.Find(b => b.Id == x.HomeId).TileId;
            var part = LandValueRules.Parts(sim, home).Where(p => p.Key == "secondary").ToArray();
            Assert.That(part.Length, Is.EqualTo(1), "within 3,000 m of the school");
            Assert.That(part[0].Value, Is.EqualTo(Fixed.Parse("0.06")));
            Simulation closed = Start();
            Assert.That(LandValueRules.Parts(closed, home).Any(p => p.Key == "secondary"), Is.False, "none before it stands");
        }

        // The upkeep line (4,000 a season, Education) opens with the school.
        [Test]
        public void Upkeep()
        {
            Simulation sim = Open(null, out _, 14);
            long before = TreasuryRules.Needs(sim, 2);
            Assert.That(before, Is.GreaterThanOrEqualTo(SecondarySchoolRules.Upkeep(sim)));
            Assert.That(SecondarySchoolRules.Upkeep(sim), Is.EqualTo(Sim.Core.Market.MarketRules.Indexed(sim, 4_000 * Coin)));
            Simulation none = Start();
            Assert.That(before - TreasuryRules.Needs(none, 2), Is.GreaterThanOrEqualTo(SecondarySchoolRules.Upkeep(sim)), "the line is only there once it stands");
        }

        // Hashed once used; a save round-trips with the school building and a pupil's years.
        [Test]
        public void SaveRoundTrip()
        {
            Simulation sim = Open(null, out Household x, 14);
            Citizen c = sim.State.Citizens.Citizen(x.Members[0]);
            sim.AdvanceTo(NextClose(sim));
            sim.AdvanceTo(NextClose(sim));
            Assert.That(c.SecondaryYears, Is.GreaterThan(0));
            SimConfig config = sim.Config;
            LoadResult again = SaveCodec.Read(SaveCodec.Write(sim.State, config, TestSim.Wall0), config);
            Assert.That(again.Error, Is.EqualTo(SaveError.None));
            Assert.That(again.State.ComputeHash(), Is.EqualTo(sim.State.ComputeHash()));
            Assert.That(again.State.Township.Secondary.Status, Is.EqualTo(DistrictBuildStatus.Open));
            Assert.That(again.State.Citizens.Citizen(c.Id).SecondaryYears, Is.EqualTo(c.SecondaryYears));

            Simulation fresh = Start();
            ulong h = fresh.State.ComputeHash();
            Assert.That(fresh.State.Township.Secondary.IsDefault, Is.True);
            Ok(fresh, new GiftSecondarySchool(fresh.State.Clock.SimTime));
            Assert.That(fresh.State.ComputeHash(), Is.Not.EqualTo(h), "once used it is state");
        }
    }
}
