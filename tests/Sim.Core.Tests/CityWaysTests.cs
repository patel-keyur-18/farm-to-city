using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    /// <summary>US-358: ADR 0016's 20% rule past the City (T2, T3), and how often a City holds a title (spec 053 AC-13).</summary>
    [Category("Balance")]
    public class CityWaysTests
    {
        private static int Env(string name, int fallback) { string v = Environment.GetEnvironmentVariable(name); return string.IsNullOrEmpty(v) ? fallback : int.Parse(v); }

        private static readonly CityWay[] Ways = { CityWay.None, CityWay.Mill, CityWay.Mall, CityWay.It, CityWay.Trade, CityWay.Shares, CityWay.All };

        [Test, Explicit("measure")]
        public void Measure()
        {
            int seeds = Env("FTC_SEEDS", 4), seasons = Env("FTC_SEASONS", 12);
            var watch = System.Diagnostics.Stopwatch.StartNew();
            List<Gate.WayRow> rows = Gate.Ways(GateTests.LiveTownship(), 1, seeds, seasons, Ways);
            TestContext.Out.WriteLine("WAYS " + seeds + " towns, " + watch.Elapsed.TotalSeconds.ToString("0") + " s; City days " + string.Join(" ", rows.Select(r => r.CityDay.ToString("0"))));
            foreach (CityWay w in Ways)
            {
                foreach (int s in new[] { 0, 3, 7, 11 })
                    if (s < seasons) TestContext.Out.Write((s == 0 ? w.ToString().PadRight(14) : "") + " +" + (s + 1) + ": " + Archetypes.Median(rows.Where(r => r.Worth.ContainsKey(w)).Select(r => r.Worth[w][s]).ToList()).ToString("0").PadLeft(9));
                TestContext.Out.WriteLine();
                Gate.WayRow one = rows.First(r => r.End.ContainsKey(w));
                var second = rows.Where(r => r.Title.ContainsKey(w)).Select(r => r.Title[w].Skip(4).FirstOrDefault(x => x != null) ?? "-").GroupBy(x => x).OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count());
                TestContext.Out.WriteLine("    second-year title: " + string.Join(", ", second) + " | rail " + rows.Where(r => r.Rail.ContainsKey(w)).Max(r => r.Rail[w]).ToString("0.0000") + " | below zero " + rows.Sum(r => r.Broke.TryGetValue(w, out int n) ? n : 0));
                TestContext.Out.WriteLine("    " + one.End[w] + " | titles " + string.Join(" ", one.Title[w].Select(x => x ?? "-")));
            }
        }

        // What each business leaves a season, from the Town to past the City, in first-year thousands: where an owner's money comes from.
        [Test, Explicit("measure")]
        public void Books()
        {
            var bot = new CityOwnerBot { Way = CityWay.None };
            Simulation sim = Economy.Begin(GateTests.LiveTownship(), bot, 1);
            long period = 0;
            Economy.Play(sim, bot, Env("FTC_SEASONS", 100) * sim.Clock.SecondsPerSeason, s =>
            {
                if (s.Period == period) return;
                period = s.Period;
                if (period < 60 || period % 4 != 0 || s.State.Businesses == null) return;
                double index = (double)s.State.Market.PriceIndex.Raw / (1L << Maths.Fixed.FractionBits);
                TestContext.Out.WriteLine("S" + period + " worth " + (Finance.Reporting.NetWorth(s).Total / 100.0 / index / 1000).ToString("0") + "k cash " + (s.State.Ledger.Cash / 100.0 / index / 1000).ToString("0") + "k people " + Town.TreasuryRules.Residents(s) + ": "
                    + string.Join(" ", s.State.Businesses.Businesses.Where(b => b.Status != Business.BusinessStatus.Closed && b.Reports.Count > 0).Select(b => Business.BusinessRules.TypeOf(s, b).Id + (b.Crewed?.Size.ToString() ?? "") + ":" + (Business.BusinessBooks.NetProfit(b.Reports.Last()) / 100.0 / index / 1000).ToString("0"))));
                Business.Business mill = s.State.Businesses.Businesses.Find(b => b.Status != Business.BusinessStatus.Closed && Business.BusinessRules.TypeOf(s, b).Id == "rice_oil_mill");
                if (mill != null && mill.Reports.Count > 0 && period % 12 == 0) TestContext.Out.WriteLine("   mill: head " + mill.Worker + " crew " + mill.Crewed.Members.Count + " of " + Business.CrewRules.Posts(s, mill) + "; " + string.Join(" ", mill.Reports.Last().Balances.Select(kv => kv.Key + " " + (kv.Value / 100.0 / index / 1000).ToString("0"))));
            });
        }

        // How far each goal is at every Winter after the City's day, by way: is any title out of reach, or everybody's?
        [Test, Explicit("measure")]
        public void Goals()
        {
            int seeds = Env("FTC_SEEDS", 8), seasons = Env("FTC_SEASONS", 24);
            CityWay[] ways = { CityWay.None, CityWay.Trade };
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

        // What stands behind Learning and Green at every Winter: graduates, grown-ups, people, the five parts of the environment; and Green with waste collected and the sewage plant.
        [Test, Explicit("measure")]
        public void Behind()
        {
            var lines = new System.Collections.Concurrent.ConcurrentBag<string>();
            var tally = new System.Collections.Concurrent.ConcurrentDictionary<string, int>();
            Runs.Each(Env("FTC_SEEDS", 6), i =>
            {
                var bot = new CityOwnerBot();
                Simulation town = Economy.Begin(GateTests.LiveTownship(), bot, (ulong)(i + 1));
                Economy.Play(town, bot, 140 * town.Clock.SecondsPerSeason, null, Town.TownshipRules.CityReached);
                foreach (bool works in new[] { false, true }) foreach (CityWay way in new[] { CityWay.None, CityWay.Trade }) foreach (bool clean in way == CityWay.None ? new[] { false } : new[] { false, true })
                {
                    if (clean && !works) continue;
                    Simulation sim = Simulation.FromState(town.Config, town.State.Clone());
                    long period = sim.Period, cityYear = sim.Period / 4;
                    Economy.Play(sim, bot.Fork(way), (sim.Period + 32) * sim.Clock.SecondsPerSeason, s =>
                    {
                        long t = s.State.Clock.SimTime;
                        if (works && t % 86_400 / 3600 == 9) foreach (string w in new[] { "collection_post", "recycling_centre", "sewage_plant" }) s.Execute(new Commands.CommissionWorks(t, w));
                        if (clean && t % 86_400 / 3600 == 9 && s.State.Businesses.Businesses.Find(b => b.Status == Business.BusinessStatus.Open && Business.BusinessRules.TypeOf(s, b).Id == "textile_mill") is Business.Business mill) s.Execute(new Commands.BuildCleaningPlant(t, mill.Id));
                        if (s.Period == period) return;
                        period = s.Period;
                        if (period % 4 != 0) return;
                        var people = s.State.Citizens.Citizens.Where(c => c.Living).ToList();
                        int grads = people.Count(c => Town.ScholarshipRules.Trade(s, c.Id) != null), adults = people.Count(c => People.CitizenRules.Age(s, c) >= 18);
                        Town.TownLifeState life = Town.TownLifeRules.State(s);
                        string D(Maths.Fixed f) { return ((double)f.Raw / (1L << Maths.Fixed.FractionBits)).ToString("0"); }
                        int reads = People.SchoolRules.LiteracyRate(s);
                        string who = way + (works ? " works" : " plain") + (clean ? " cleaning" : ""), year = "y" + (period / 4 - cityYear);
                        foreach (int g in new[] { 220, 260, 300, 350 }) foreach (int need in new[] { 90, 95 }) if (way == CityWay.None && !works) tally.AddOrUpdate("learning " + g + "/" + need + " " + year, grads >= g && reads >= need ? 1 : 0, (k, v) => v + (grads >= g && reads >= need ? 1 : 0));
                        lines.Add("BEHIND " + who + " " + year + " green " + D(life.Reputation[4]) + " (smoke " + D(life.Parts[12]) + " river " + Town.RiverRules.EnvironmentPenalty(s) + ") reads " + reads);
                    });
                }
            });
            foreach (var g in lines.GroupBy(x => x.Substring(0, x.IndexOf(" green", StringComparison.Ordinal))).OrderBy(g => g.Key, StringComparer.Ordinal)) TestContext.Out.WriteLine(g.Key + ": " + string.Join(", ", g.Select(x => x.Substring(x.IndexOf(" green", StringComparison.Ordinal) + 7))));
            foreach (var g in tally.GroupBy(k => k.Key.Substring(0, k.Key.LastIndexOf(' '))).OrderBy(g => g.Key, StringComparer.Ordinal)) TestContext.Out.WriteLine(g.Key + ": " + string.Join("  ", g.OrderBy(k => k.Key, StringComparer.Ordinal).Select(k => k.Key.Substring(k.Key.LastIndexOf(' ') + 1) + " " + k.Value)));
        }

        // ADR 0373: a founder who sells every business once it has a year's books and opens the same kind again as soon as he may. Without the year's wait he was 49% richer than one who keeps them
        // after four game years; with it about level. Held to ADR 0016's 20%, as every stress bot is.
        [Test]
        public void ResellingPaysNoBetterThanKeeping()
        {
            int seeds = Env("FTC_SEEDS", 4), seasons = 16;
            CityWay own = CityWay.Mill | CityWay.Mall | CityWay.It;
            List<Gate.WayRow> rows = Gate.Ways(GateTests.LiveTownship(), 1, seeds, seasons, (own, CityTrick.None), (own, CityTrick.Resell)).Where(r => r.Worth.Count == 2).ToList();
            double Worth(CityWay key, int season) { return Archetypes.Median(rows.Select(r => r.Worth[key][season - 1]).ToList()); }
            CityWay resold = Gate.KeyOf(CityTrick.Resell);
            TestContext.Out.WriteLine("RESELL over " + rows.Count + " towns, against keeping: " + string.Join(", ", new[] { 4, 8, 12, 16 }.Select(s => "+" + s + " seasons " + (Worth(resold, s) / Worth(own, s)).ToString("0.00"))));
            Assert.That(rows.Sum(r => r.Sales[resold]), Is.GreaterThan(rows.Count * 6), "he really sold them");
            Assert.That(Worth(resold, seasons) / Worth(own, seasons), Is.LessThanOrEqualTo(1.2));
        }

        [Test, Explicit("measure")]
        public void Tricks()
        {
            CityWay all = (CityWay)Env("WAY", (int)CityWay.All);
            string wanted = "," + (Environment.GetEnvironmentVariable("TRICKS") ?? "None,Shares,Contracts,Resell") + ",";
            var plays = ((CityTrick[])Enum.GetValues(typeof(CityTrick))).Where(p => wanted.Contains("," + p + ",")).Select(p => (all, p)).ToArray();
            List<Gate.WayRow> rows = Gate.Ways(GateTests.LiveTownship(), 1, Env("FTC_SEEDS", 8), Env("FTC_SEASONS", 12), plays);
            foreach ((CityWay way, CityTrick trick) in plays)
            {
                CityWay key = trick == CityTrick.None ? way : Gate.KeyOf(trick);
                TestContext.Out.WriteLine("TRICK " + trick + ": " + string.Join("  ", Enumerable.Range(0, Env("FTC_SEASONS", 12)).Where(s => s % 4 == 3).Select(s => "+" + (s + 1) + " " + Archetypes.Median(rows.Where(r => r.Worth.ContainsKey(key)).Select(r => r.Worth[key][s]).ToList()).ToString("0"))));
                TestContext.Out.WriteLine("   " + rows[0].End[key]);
            }
        }
    }
}
