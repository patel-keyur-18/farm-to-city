using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Maths;
using Sim.Core.People;
using Sim.Core.Saves;
using Sim.Core.Time;

namespace Sim.Core.Tests
{
    /// <summary>
    /// US-343 (spec 047 §3.6): every person simulated. 72 hours away in under 2 seconds at 5,000 people, twice the largest City (ADR 0342), and a town twice as big may not cost
    /// four times as much: a walk over the whole town for each person in it is what these catch.
    /// </summary>
    [NonParallelizable]
    public class SpeedTests
    {
        private static double Away72(Simulation town)
        {
            double best = double.MaxValue;
            for (int run = 0; run < 4; run++) // the first run warms up the JIT
            {
                Simulation sim = Simulation.FromState(town.Config, town.State.Clone());
                var watch = Stopwatch.StartNew();
                sim.AdvanceTo(sim.State.Clock.SimTime + 72 * 3600, AdvanceMode.Away);
                watch.Stop();
                if (run > 0) best = Math.Min(best, watch.Elapsed.TotalMilliseconds);
            }
            return best;
        }

        // Spec 047 AC-9.
        [Test, Category("Perf")]
        public void FiveThousand()
        {
            Simulation city = Uses.City(5000), half = Uses.City(2500);
            Assert.That(city.State.Citizens.Population, Is.GreaterThanOrEqualTo(5000));
            double small = Away72(half), big = Away72(city);
            TestContext.Out.WriteLine("72 h away: 2,500 people " + small.ToString("0") + " ms, 5,000 people " + big.ToString("0") + " ms");
            Assert.That(big, Is.LessThan(2000), "the catch-up budget (GDD, performance budget)");
            Assert.That(big, Is.LessThan(small * 3), "twice the people cost about twice the time, not four times");
        }

        // People, homes and buildings are found by halving a list in id order: every save ever written must hold them so.
        [Test]
        public void ListsInIdOrder()
        {
            SimConfig config = SaveTests.Config();
            string[] files = Directory.GetFiles(TestContent.TestFile("saves"), "*.ftc");
            Assert.That(files.Length, Is.GreaterThan(30));
            foreach (string f in files)
            {
                LoadResult r = SaveCodec.Read(File.ReadAllBytes(f), config);
                if (r.Ok) InOrder(r.State, Path.GetFileName(f));
            }
            Simulation town = Uses.City(600);
            town.AdvanceTo(town.State.Clock.SimTime + 3 * town.Clock.SecondsPerSeason);
            InOrder(town.State, "a played town");
            foreach (Citizen c in town.State.Citizens.Citizens) Assert.That(town.State.Citizens.Citizen(c.Id), Is.SameAs(c));
            foreach (Household x in town.State.Citizens.Households) Assert.That(town.State.Citizens.Household(x.Id), Is.SameAs(x));
            foreach (var b in town.State.Land.Buildings) Assert.That(town.State.Land.FindBuilding(b.Id), Is.SameAs(b));
            Assert.That(town.State.Citizens.Citizen(long.MaxValue), Is.Null);
            Assert.That(town.State.Land.FindBuilding(0), Is.Null);
        }

        private static void InOrder(GameState s, string where)
        {
            Rising(s.Land?.Buildings.Select(b => b.Id), where + ": buildings");
            Rising(s.Citizens?.Citizens.Select(c => c.Id), where + ": citizens");
            Rising(s.Citizens?.Households.Select(x => x.Id), where + ": households");
        }

        private static void Rising(IEnumerable<long> ids, string what)
        {
            if (ids == null) return;
            long last = 0;
            foreach (long id in ids)
            {
                Assert.That(id, Is.GreaterThan(last), what);
                last = id;
            }
        }

        // The count is kept between changes: it must be the count at every hour of a town where people are born, die, marry away, come and leave.
        [Test]
        public void PopulationIsCounted()
        {
            Simulation town = Uses.City(600);
            int before = town.State.Citizens.Population;
            bool changed = false;
            for (int h = 0; h < 24 * 24; h++)
            {
                town.AdvanceTo(town.State.Clock.SimTime + 3600);
                int now = town.State.Citizens.Population;
                Assert.That(now, Is.EqualTo(town.State.Citizens.Citizens.Count(c => c.Living)));
                changed |= now != before;
            }
            Assert.That(changed, Is.True, "somebody came or went");
            Simulation copy = Simulation.FromState(town.Config, town.State.Clone());
            copy.State.Citizens.Depart(copy.State.Citizens.Citizens.First(c => c.Living), CitizenGone.Left);
            Assert.That(copy.State.Citizens.Population, Is.EqualTo(town.State.Citizens.Population - 1), "a copy counts for itself");
        }

        // Multiplying by exactly 1 takes a short way: it must be the long way's answer, for every sign and size.
        [Test]
        public void TimesOne()
        {
            Fixed one = Fixed.FromInt(1);
            var rng = new Random(7);
            for (int i = 0; i < 20_000; i++)
            {
                Fixed x = i == 0 ? Fixed.Zero : i == 1 ? one : Fixed.FromRatio(rng.Next(int.MinValue, int.MaxValue), rng.Next(1, 1_000_000));
                Assert.That(x * one, Is.EqualTo(x));
                Assert.That(one * x, Is.EqualTo(x));
            }
        }

        // A walk over many houses asks one list of taken homes; it must give what asking each house gives.
        [Test]
        public void FreeHomesAgree()
        {
            Simulation town = Uses.City(600);
            for (int d = 0; d < 12; d++)
            {
                town.AdvanceTo(town.State.Clock.SimTime + 86400);
                HashSet<long> taken = Sim.Core.Town.FlatRules.AllTaken(town);
                foreach (var b in town.State.Land.Buildings)
                    Assert.That(Sim.Core.Town.FlatRules.FreeFlat(town, b, taken: taken), Is.EqualTo(Sim.Core.Town.FlatRules.FreeFlat(town, b)));
            }
        }
    }
}
