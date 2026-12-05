using System;
using System.Linq;
using NUnit.Framework;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    /// <summary>US-099 (ADR 0016, ADR 0107 §11): the archetype bots finish within 20% of each other; no stress bot beats the best archetype by over 20%.</summary>
    [Category("Balance")]
    public class ArchetypeTests
    {
        private static SimConfig Live() { return new SimConfig(TestContent.Clock(), TestContent.Weather(), game: TestContent.Game()); }

        private static int Env(string name, int fallback) { string v = Environment.GetEnvironmentVariable(name); return v == null ? fallback : int.Parse(v); }

        // ADR 0016 on Phase 2's systems (US-099): over seeds to game year 8 (the full 1,000 seeds at year 12 at the Phase 4 gate; 24 here so CI stays under its time limit, `FTC_SEEDS=200` for ADR 0107 §11's run, about 10 minutes),
        // the agri-hub, merchant and education towns finish within 20% of each other on median net worth (at year-0 prices) and on median town
        // happiness; no stress bot (debt-fuelled expansion, cautious saver, random) is over 20% above the best archetype on either; random is below every
        // archetype on both. Every archetype plants the mango orchard: it is the best use of 30,000 coins in the game (+24% net worth on the competent
        // bot by year 8) and a player of any town would do it, so leaving it to one archetype made that one 30% ahead (ADR 0112).
        [Test]
        public void Archetypes_WithinTwentyPercent()
        {
            int seeds = Env("FTC_SEEDS", 24), seasons = Env("FTC_SEASONS", 32);
            Archetypes.Row[] arch = { Archetypes.Measure(Live(), () => new AgriHubBot(), seeds, seasons), Archetypes.Measure(Live(), () => new MerchantBot(), seeds, seasons), Archetypes.Measure(Live(), () => new EducationBot(), seeds, seasons) };
            Archetypes.Row[] stress = { Archetypes.Measure(Live(), () => new LeverageBot(), seeds, seasons), Archetypes.Measure(Live(), () => new CautiousSaverBot(), seeds, seasons), Archetypes.Measure(Live(), () => new RandomBot(), seeds, seasons) };
            foreach (Archetypes.Row r in arch.Concat(stress))
                TestContext.Out.WriteLine(r.Bot.PadRight(15) + " net worth median " + r.MedianWorth.ToString("0").PadLeft(9) + "  happiness median " + r.MedianHappiness.ToString("0.0") + "  (" + seeds + " seeds, " + seasons + " seasons)");
            double bestWorth = arch.Max(r => r.MedianWorth), worstWorth = arch.Min(r => r.MedianWorth), bestHappy = arch.Max(r => r.MedianHappiness), worstHappy = arch.Min(r => r.MedianHappiness);
            TestContext.Out.WriteLine("archetypes: net worth best/worst " + (bestWorth / worstWorth).ToString("0.000") + ", happiness best/worst " + (bestHappy / worstHappy).ToString("0.000"));
            Assert.That(bestWorth / worstWorth, Is.LessThanOrEqualTo(1.2), "the best archetype's median net worth is at most 20% above the worst's");
            Assert.That(bestHappy / worstHappy, Is.LessThanOrEqualTo(1.2), "and its median happiness");
            foreach (Archetypes.Row r in stress)
            {
                Assert.That(r.MedianWorth, Is.LessThanOrEqualTo(bestWorth * 1.2), r.Bot + ": net worth against the best archetype");
                Assert.That(r.MedianHappiness, Is.LessThanOrEqualTo(bestHappy * 1.2), r.Bot + ": happiness against the best archetype");
            }
            Archetypes.Row random = stress.Single(r => r.Bot == "random");
            foreach (Archetypes.Row a in arch)
            {
                Assert.That(random.MedianWorth, Is.LessThan(a.MedianWorth), "random finishes below " + a.Bot + " on net worth");
                Assert.That(random.MedianHappiness, Is.LessThan(a.MedianHappiness), "and on happiness");
            }
        }

        [Test, Explicit("measure")]
        public void Measure()
        {
            int seeds = Env("FTC_SEEDS", 8), seasons = Env("FTC_SEASONS", 32);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            foreach (Func<Bot> make in new Func<Bot>[] { () => new AgriHubBot(), () => new MerchantBot(), () => new EducationBot(), () => new FarmerBot(),  () => new LeverageBot(), () => new CautiousSaverBot(), () => new RandomBot() })
            {
                Archetypes.Row r = Archetypes.Measure(Live(), make, seeds, seasons);
                TestContext.Out.WriteLine(r.Bot.PadRight(14) + " net worth median " + r.MedianWorth.ToString("0").PadLeft(10) + "  happiness median " + r.MedianHappiness.ToString("0.0")
                    + "  (" + watch.Elapsed.TotalSeconds.ToString("0") + " s) worths " + string.Join(" ", r.NetWorth.Select(x => (x / 1000).ToString("0")).Take(12)) + " k");
            }
        }

        // Spec 035 §9: when each archetype marries, the family at the end, and what the family is worth: median net worth with the family
        // against the same bot in a valley with no family content (the founder never marries).
        [Test, Explicit("measure")]
        public void Family()
        {
            int seeds = Env("FTC_SEEDS", 8), seasons = Env("FTC_SEASONS", 32);
            SimConfig none = Live();
            none.Game.Family = null;
            foreach (Func<Bot> make in new Func<Bot>[] { () => new AgriHubBot(), () => new MerchantBot(), () => new EducationBot() })
            {
                for (int seed = 1; seed <= Math.Min(seeds, 4); seed++)
                {
                    long married = -1;
                    Simulation sim = Economy.RunBot(Live(), make(), seasons, (ulong)seed, x => { if (married < 0 && Sim.Core.People.FamilyRules.Married(x)) married = x.State.Clock.SimTime / 86_400; }).Sim;
                    var members = Sim.Core.People.FamilyRules.Members(sim);
                    int grown = members.Count(c => Sim.Core.People.FamilyRules.Grown(sim, c)), outside = members.Count(c => Sim.Core.People.FamilyRules.WorksOutside(sim, c));
                    TestContext.Out.WriteLine(make().Name.PadRight(15) + " seed " + seed + ": married day " + married + ", children " + Sim.Core.People.FamilyRules.Children(sim)
                        + ", at home " + Sim.Core.People.FamilyRules.AtHome(sim) + " (grown " + grown + ", outside " + outside + "), scale " + Sim.Core.People.FamilyRules.ScalePct(sim) + "%; children " + string.Join(" ", sim.State.Citizens.Citizens.Where(c => c.Father == Sim.Core.People.Citizen.FounderId).Select(c => (c.Female ? "F" : "M") + Sim.Core.People.CitizenRules.Age(sim, c) + ":" + c.Gone + (c.Living && c.HouseholdId != sim.State.Citizens.Family.Id ? "@" + c.HouseholdId : ""))));
                }
                Archetypes.Row with = Archetypes.Measure(Live(), make, seeds, seasons), without = Archetypes.Measure(none, make, seeds, seasons);
                TestContext.Out.WriteLine(with.Bot.PadRight(15) + " net worth median with the family " + with.MedianWorth.ToString("N0") + ", without " + without.MedianWorth.ToString("N0")
                    + " (" + ((with.MedianWorth / without.MedianWorth - 1) * 100).ToString("0.0") + "%), happiness " + with.MedianHappiness.ToString("0.0") + " / " + without.MedianHappiness.ToString("0.0"));
            }
        }

        // US-290: when each archetype builds its home's steps (the day each step is done), and where it ends.
        [Test, Explicit("measure")]
        public void Homes()
        {
            foreach (Func<Bot> make in new Func<Bot>[] { () => new AgriHubBot(), () => new MerchantBot(), () => new EducationBot() })
                for (int seed = 1; seed <= Env("FTC_SEEDS", 4); seed++)
                {
                    var days = new System.Collections.Generic.List<string>();
                    int step = 0;
                    Simulation sim = Economy.RunBot(Live(), make(), Env("FTC_SEASONS", 32), (ulong)seed, x =>
                    {
                        if (x.State.Farm.Founder.HomeStep != step) { step = x.State.Farm.Founder.HomeStep; days.Add("step " + step + " day " + x.State.Clock.SimTime / 86_400); }
                    }).Sim;
                    TestContext.Out.WriteLine(make().Name.PadRight(15) + " seed " + seed + ": " + string.Join(", ", days) + " (era " + sim.State.Era.Current + ")");
                }
        }

        [Test, Explicit("measure")]
        public void Orchards()
        {
            foreach (Func<Bot> make in new Func<Bot>[] { () => new MerchantBot(true), () => new EducationBot(true), () => new AgriHubBot(false, "mango") })
            {
                Simulation sim = Economy.RunBot(Live(), make(), 32, 1, null).Sim;
                TestContext.Out.WriteLine(make().Name + ": orchards " + sim.State.Orchards?.Orchards.Count + " cash " + sim.State.Ledger.Cash / 100 + " worth " + Sim.Core.Finance.Reporting.NetWorth(sim).Total / 100
                    + " last acre " + Home.Acres(sim.Config.Game).Last() + " businesses " + sim.State.Businesses?.Businesses.Count);
            }
        }
    }
}
