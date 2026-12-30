using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Maths;
using Sim.Core.Town;

namespace Sim.Core.Tests
{
    /// <summary>US-357's balance (spec 053 §9, AC-13): what a year does to 1,00,000 coins in each kind of company and in all six, with the town's own news, troubles and failures.</summary>
    public partial class GateTests
    {
        private static int ShareSeeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? Math.Max(40, n / 4) : 6; } } // 40 towns are 600 years: one year in ten can't be judged on fewer

        private sealed class ShareYears
        {
            /// <summary>What a year made of 1: each company held through (its failure too), all six in equal parts, and three who try to be clever.</summary>
            public readonly List<double[]> Held = new List<double[]>();
            public readonly List<double> AfterNews = new List<double>(), Dodger = new List<double>(), Lorries = new List<double>();
        }

        [Test]
        public void ShareTargets()
        {
            const int years = 15;
            var rows = new ShareYears[ShareSeeds];
            Tools.Balancer.Runs.Each(ShareSeeds, k => rows[k] = PlayShares((ulong)(k + 1), years));
            ShareDefs d = ShareRules.Def(MillKit.City());
            List<double[]> all = rows.SelectMany(r => r.Held).ToList();
            bool tight = all.Count >= 600;
            string[] what = d.Companies.Select(c => c.Id).Concat(new[] { "all six" }).ToArray();
            for (int i = 0; i < what.Length; i++)
            {
                double[] v = all.Select(r => r[i]).OrderBy(x => x).ToArray();
                double usual = v[v.Length / 2] * 100_000, bad = v[v.Length / 10] * 100_000, good = v[v.Length * 9 / 10] * 100_000;
                TestContext.Out.WriteLine("SHARES " + what[i] + ": a year makes 1,00,000 into " + usual.ToString("0") + " usually, " + bad.ToString("0") + " in one of ten, " + good.ToString("0") + " in another; average " + (v.Average() * 100_000).ToString("0") + " (" + v.Length + " years)");
                IReadOnlyList<long> said = i < d.Companies.Count ? d.Companies[i].Year : new long[] { 100_000_00, 111_000_00, 123_000_00 };
                double within = i == d.Companies.Count ? 0.02 : d.Companies[i].Risk == ShareRisk.Safe ? 0.02 : d.Companies[i].Risk == ShareRisk.Middle ? 0.03 : 0.05;
                if (!tight) within *= 3;
                Assert.That(usual, Is.EqualTo(said[1] / 100.0).Within(said[1] / 100.0 * within), what[i] + ": what its page says");
                Assert.That(bad, Is.EqualTo(said[0] / 100.0).Within(said[0] / 100.0 * within * 1.5), what[i] + " in a bad year");
                Assert.That(good, Is.EqualTo(said[2] / 100.0).Within(said[2] / 100.0 * within * 1.5), what[i] + " in a good year");
            }
            double held = all.Average(r => r[d.Companies.Count]), news = rows.SelectMany(r => r.AfterNews).Average(), dodge = rows.SelectMany(r => r.Dodger).Average(), lorries = rows.SelectMany(r => r.Lorries).Average();
            TestContext.Out.WriteLine("SHARES a year on average: all six held " + held.ToString("0.000") + ", buying after each fall and selling at the close " + news.ToString("0.000") + "; lorries held " + lorries.ToString("0.000") + ", sold before each Monsoon and bought back " + dodge.ToString("0.000"));
            Assert.That(news, Is.LessThan(held), "acting on the news earns no more than holding");
            Assert.That(dodge, Is.LessThan(lorries + (tight ? 0.01 : 0.05)), "nor does stepping round the season of floods");
            // Selling at the warning or holding on: the same on average, by the numbers themselves.
            Assert.That((d.Fails * d.Pays + (Fixed.One - d.Fails) * d.Recovers).Raw, Is.EqualTo(d.Halves.Raw).Within(4));
        }

        private static ShareYears PlayShares(ulong seed, int years)
        {
            var r = new ShareYears();
            Simulation sim = MillKit.City(seed);
            sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            while (sim.Period % 4 != 0) sim.AdvanceTo(TreasuryTests.NextClose(sim) + 60);
            ShareDefs def = ShareRules.Def(sim);
            int n = def.Companies.Count, lorry = def.IndexOf("lorries");
            const double fee = 0.995;
            double D(Fixed f) { return (double)f.Raw / Fixed.One.Raw; }
            for (int y = 0; y < years; y++)
            {
                double[] worth = Enumerable.Repeat(1.0, n + 1).ToArray(), at = ShareRules.State(sim).Companies.Select(c => (double)ShareRules.Price(c)).ToArray();
                var gone = new bool[n];
                double news = 1, dodge = 1, lorries = 1;
                int bought = -1;
                double boughtAt = 0;
                for (int s = 0; s < 4; s++)
                {
                    double lorryThen = ShareRules.Price(ShareRules.State(sim).Companies[lorry]);
                    for (int d = 0; d < 4; d++)
                    {
                        sim.State.Township.Events.Waiting.Clear();
                        sim.State.Treasury.Condition[5] = Fixed.One;
                        sim.AdvanceTo(Uses.T(sim) + 86400);
                        if (bought >= 0 || d == 3) continue;
                        CompanyState fell = ShareRules.State(sim).Companies.Find(c => c.Status == CompanyStatus.Trading && c.NewsDay == Uses.T(sim) / 86400 - 1 && c.NewsMove < 0); // told since yesterday's look
                        if (fell == null) continue;
                        bought = ShareRules.State(sim).Companies.IndexOf(fell);
                        boughtAt = ShareRules.Price(fell);
                    }
                    if (bought >= 0)
                    {
                        CompanyState c = ShareRules.State(sim).Companies[bought];
                        news *= (c.Status == CompanyStatus.Gone ? D(c.Before) * 100 * D(def.Pays) : ShareRules.Price(c)) / boughtAt * fee * fee;
                        bought = -1;
                    }
                    double move = ShareRules.Price(ShareRules.State(sim).Companies[lorry]) / lorryThen * (1 + D(def.Companies[lorry].Dividend));
                    lorries *= move;
                    dodge *= s == 2 ? fee * fee : s == 3 ? move / (1 + D(def.Companies[lorry].Dividend)) : move; // out for the Monsoon, and no dividend for the season it comes back in
                    for (int i = 0; i < n; i++)
                    {
                        CompanyState c = ShareRules.State(sim).Companies[i];
                        if (gone[i]) continue;
                        if (c.Status == CompanyStatus.Gone) { gone[i] = true; worth[i] *= D(def.Pays) * D(c.Before) * 100 / at[i]; continue; }
                        double p = ShareRules.Price(c);
                        worth[i] *= p / at[i] * (1 + D(def.Companies[i].Dividend));
                        at[i] = p;
                    }
                }
                worth[n] = worth.Take(n).Average();
                r.Held.Add(worth);
                r.AfterNews.Add(news);
                r.Dodger.Add(dodge);
                r.Lorries.Add(lorries);
            }
            return r;
        }
    }
}
