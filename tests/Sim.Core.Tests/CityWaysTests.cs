using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    /// <summary>US-358 (ADRs 0373, 0374): from the day the town is a City the same founder goes each way in turn: ADR 0016's 20% rule, the titles (spec 053 AC-13), prices, and tricks over time.</summary>
    [Category("Balance")]
    public class CityWaysTests
    {
        private static int Env(string name, int fallback) { string v = Environment.GetEnvironmentVariable(name); return string.IsNullOrEmpty(v) ? fallback : int.Parse(v); }

        private static double Median(List<Gate.WayRow> rows, CityWay way, int season) { return Archetypes.Median(rows.Where(r => r.Worth.ContainsKey(way)).Select(r => r.Worth[way][season - 1]).ToList()); }

        // Two game years after the City's day no way of spending his money leaves him over 20% richer than another (ADR 0016), and doing all of it is no more than 20% over the best single one; prices stay
        // off their rails, and neither he nor the town is ever below nothing.
        // Titles (spec 053 §3.4): he who goes for one mostly has it in the City's second year, he who goes for none has none, so about half of these towns hold one and none is in more than half of those.
        [Test]
        public void WaysAndTitles()
        {
            const int seasons = 8;
            CityWay[] single = { CityWay.Mill, CityWay.Mall, CityWay.It, CityWay.Trade, CityWay.Shares, CityWay.Green, CityWay.Farm, CityWay.Shops }, all = new[] { CityWay.None }.Concat(single).Concat(new[] { CityWay.All }).ToArray();
            int seeds = Env("FTC_SEEDS", 4);
            List<Gate.WayRow> rows = Gate.Ways(GateTests.LiveTownship(), 1, seeds, seasons, all);
            Assert.That(rows.Count(r => r.Worth.Count == 0), Is.LessThanOrEqualTo(seeds / 20), "nearly every run becomes a City");
            rows.RemoveAll(r => r.Worth.Count == 0);
            string Second(Gate.WayRow r, CityWay w) { return r.Title[w].LastOrDefault(x => x != null); }
            foreach (CityWay w in all)
                TestContext.Out.WriteLine("WAY " + w.ToString().PadRight(7) + " net worth after 1 and 2 years " + Median(rows, w, 4).ToString("0") + " " + Median(rows, w, seasons).ToString("0") + "; title "
                    + string.Join(", ", rows.GroupBy(r => Second(r, w) ?? "none").OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count())) + "; at a price's rail " + (100 * rows.Max(r => r.Rail[w])).ToString("0.000") + "%");
            double best = single.Max(w => Median(rows, w, seasons)), worst = single.Min(w => Median(rows, w, seasons));
            TestContext.Out.WriteLine("WAYS " + rows.Count + " towns: best to worst " + (best / worst).ToString("0.000") + ", everything to the best " + (Median(rows, CityWay.All, seasons) / best).ToString("0.000"));
            Assert.That(best / worst, Is.LessThanOrEqualTo(1.2));
            Assert.That(Median(rows, CityWay.All, seasons) / best, Is.LessThanOrEqualTo(1.2));
            foreach (CityWay w in all)
            {
                Assert.That(rows.Sum(r => r.Broke[w]), Is.Zero, w + ": below nothing");
                Assert.That(rows.Max(r => r.Rail[w]), Is.LessThan(0.001), w + ": prices within their bounds");
            }
            Assert.That(rows.Count(r => r.Jammed[CityWay.All] > 1), Is.LessThanOrEqualTo(rows.Count / 20), "with a mill's, a plant's and an export house's lorries on them, a mayor who answers a busy road has none or one jammed");
            foreach ((CityWay way, string title) in new[] { (CityWay.Mill, "weavers"), (CityWay.Trade, "trade"), (CityWay.Green, "green"), (CityWay.Farm, "farms") })
                Assert.That(rows.Count(r => Second(r, way) == title), Is.GreaterThanOrEqualTo(rows.Count * 3 / 5), way + ": goes for " + title);
            Assert.That(rows.Count(r => Second(r, CityWay.None) != null), Is.LessThanOrEqualTo(rows.Count / 10), "no title for nothing");
            List<string> held = rows.SelectMany(r => single.Concat(new[] { CityWay.None }).Select(w => Second(r, w))).ToList();
            Assert.That((double)held.Count(x => x != null) / held.Count, Is.InRange(0.35, 0.65), "about half");
            Assert.That(held.Where(x => x != null).GroupBy(x => x).Max(g => g.Count()), Is.LessThanOrEqualTo(held.Count(x => x != null) / 2), "and none in more than half of those");
        }

        // US-358 T4 over time, prices rising as in the game: being out of the risky companies whenever a season ends, when trouble strikes, and ending every contract after a season to sign the next offer.
        [Test]
        public void TricksPayNoBetterThanPlayingStraight()
        {
            const int seasons = 8;
            CityTrick[] tricks = { CityTrick.Shares, CityTrick.Contracts };
            List<Gate.WayRow> rows = Gate.Ways(GateTests.LiveTownship(), 1, Env("FTC_SEEDS", 4), seasons, new[] { CityTrick.None }.Concat(tricks).Select(x => (CityWay.All, x)).ToArray()).Where(r => r.Worth.Count == 3).ToList();
            foreach (CityTrick trick in tricks)
            {
                double ratio = Median(rows, Gate.KeyOf(trick), seasons) / Median(rows, CityWay.All, seasons);
                int played = rows.Sum(r => r.Tricks[Gate.KeyOf(trick)]);
                TestContext.Out.WriteLine("TRICK " + trick + " played " + played + " times over " + rows.Count + " towns: " + ratio.ToString("0.000") + " of playing straight");
                Assert.That(played, Is.GreaterThan(0), trick + " was really played");
                Assert.That(ratio, Is.LessThanOrEqualTo(1.02), trick.ToString());
            }
        }

        // How far each goal is at every Winter after the City's day, by way: is any title out of reach, or everybody's?
        [Test, Explicit("measure")]
        public void Goals()
        {
            int seeds = Env("FTC_SEEDS", 8), seasons = Env("FTC_SEASONS", 24);
            CityWay[] ways = Environment.GetEnvironmentVariable("WAYS") is string w0 && w0 != "" ? w0.Split(',').Select(x => (CityWay)int.Parse(x)).ToArray() : new[] { CityWay.None, CityWay.Trade, CityWay.Green, CityWay.Farm };
            var lines = new System.Collections.Concurrent.ConcurrentBag<(CityWay way, int year, string id, int percent)>();
            Runs.Each(seeds, i =>
            {
                var bot = new CityOwnerBot();
                Simulation town = Economy.Begin(GateTests.LiveTownship(), bot, (ulong)(i + 1));
                Economy.Play(town, bot, 140 * town.Clock.SecondsPerSeason, null, Town.TownshipRules.CityReached);
                foreach (CityWay way in ways)
                {
                    Simulation sim = Simulation.FromState(town.Config, town.State.Clone());
                    var last = new Dictionary<string, int>();
                    long year = sim.Clock.SecondsPerSeason * 4, first = Town.TitleRules.NextReading(sim);
                    Economy.Play(sim, bot.Fork(way), (sim.Period + seasons) * sim.Clock.SecondsPerSeason, s =>
                    {
                        long now = s.State.Clock.SimTime;
                        if (now % year == 600 && now >= first) foreach (var kv in last) lines.Add((way, (int)((now - first) / year) + 1, kv.Key, kv.Value));
                        foreach (Definitions.TitleDef d in Town.TitleRules.Defs(s).Titles) last[d.Id] = Town.TitleRules.Read(s, d).Percent; // as it stood in the year's last hour
                    });
                }
            });
            foreach (CityWay way in ways)
                foreach (string id in new[] { "weavers", "farms", "learning", "green", "trade" })
                    TestContext.Out.WriteLine("GOALS " + way + " " + id.PadRight(9) + string.Join(" | ", lines.Where(l => l.way == way && l.id == id).GroupBy(l => l.year).OrderBy(g => g.Key).Select(g => "year " + g.Key + ": " + Archetypes.Median(g.Select(l => (double)l.percent).ToList()).ToString("0") + "% (" + g.Count(l => l.percent >= 100) + " of " + g.Count() + ")")));
        }

        // ADR 0373: a founder who sells every business once it has a year's books and opens the same kind again as soon as he may. Without the year's wait he was 49% richer than one who keeps them
        // after four game years, and 36% over a whole round of his; with it about 11% (48 towns). Held to ADR 0016's 20%, as every stress bot is.
        [Test]
        public void ResellingPaysNoBetterThanKeeping()
        {
            int seeds = Env("FTC_SEEDS", 8), seasons = 16;
            CityWay own = CityWay.Mill | CityWay.Mall | CityWay.It;
            List<Gate.WayRow> rows = Gate.Ways(GateTests.LiveTownship(), 1, seeds, seasons, (own, CityTrick.None), (own, CityTrick.Resell)).Where(r => r.Worth.Count == 2).ToList();
            CityWay resold = Gate.KeyOf(CityTrick.Resell);
            TestContext.Out.WriteLine("RESELL over " + rows.Count + " towns, against keeping: " + string.Join(", ", new[] { 4, 8, 12, 16 }.Select(s => "+" + s + " seasons " + (Median(rows, resold, s) / Median(rows, own, s)).ToString("0.00"))));
            // Over one whole round of his (a year to build up books, a sale, a year's wait: seasons 9 to 16), not on one day of it: just after a sale he is ahead, as net worth counts a business you keep at
            // what it holds and not at what a buyer would pay; at the end of the wait he is behind.
            double round = Archetypes.Median(rows.Select(r => r.Worth[resold].Skip(seasons - 8).Take(8).Sum() / r.Worth[own].Skip(seasons - 8).Take(8).Sum()).ToList());
            TestContext.Out.WriteLine("RESELL over his last whole round " + round.ToString("0.000"));
            Assert.That(rows.Sum(r => r.Sales[resold]), Is.GreaterThan(rows.Count * 6), "he really sold them");
            Assert.That(round, Is.LessThanOrEqualTo(seeds >= 24 ? 1.2 : 1.3), "eight towns swing by a tenth either way; with no wait they gave 1.36");
        }
    }
}
