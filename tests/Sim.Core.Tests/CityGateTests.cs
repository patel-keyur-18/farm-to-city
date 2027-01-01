using System;
using System.Linq;
using NUnit.Framework;
using Tools.Balancer;

namespace Sim.Core.Tests
{
    /// <summary>How a Town grows into a City, with bots (spec 047 §9, US-344, ADRs 0341 and 0342). FTC_SEEDS, default 8; 200 on CI, apart from <see cref="GateTests"/>, whose job already takes three hours.</summary>
    [Category("Balance")]
    public class CityGateTests
    {
        private static int Seeds { get { return int.TryParse(Environment.GetEnvironmentVariable("FTC_SEEDS"), out int n) ? n : 8; } }

        // A mayor who goes on developing has 1,500 people at about day 400, the town levels off at about 2,500 and most fields stay.
        [Test]
        public void CityGrowth()
        {
            int seeds = Seeds;
            Gate.CityResult r = Gate.City(GateTests.LiveTownship(), () => new CityBot(), seeds, 1500, 150);
            double town = r.Town.OrderBy(d => d).ElementAt(seeds / 2), city = r.City.OrderBy(d => double.IsNaN(d) ? double.MaxValue : d).ElementAt(seeds / 2), unlocked = r.Unlocked.OrderBy(d => double.IsNaN(d) ? double.MaxValue : d).ElementAt(seeds / 2);
            TestContext.Out.WriteLine("city: Town day " + town.ToString("0") + ", 1,500 people on day " + city.ToString("0") + "; each " + GateTests.Days(r.City) + "; the City unlocked on day " + unlocked.ToString("0") + ", each " + GateTests.Days(r.Unlocked) + "; most residents " + string.Join(" ", r.Most)
                + "; farm acres with a house " + string.Join(" ", r.Farmland.Select(f => f.ToString("0.00"))) + "; broken " + r.Broken
                + "; roads jammed at the end " + string.Join(" ", r.Jammed) + ", avenues " + string.Join(" ", r.Avenues) + ", road-seasons jammed " + string.Join(" ", r.JamSeasons));
            Assert.That(r.Broken, Is.Zero, "the treasury never goes below zero");
            Assert.That(r.Jammed.Count(n => n > 1), Is.LessThanOrEqualTo(seeds / 20), "a mayor who answers a busy road has none or one jammed in a full City (US-328, spec 053 AC-13)");
            Assert.That(town, Is.InRange(230.0, 290.0), "the Town comes when it did");
            Assert.That(city, Is.InRange(370.0, 430.0), "1,500 people: about day 400");
            Assert.That(unlocked, Is.InRange(370.0, 430.0), "the City itself (US-338, spec 049 §3.6): the three buildings stand before the people do");
            Assert.That(r.Unlocked.Count(double.IsNaN), Is.LessThanOrEqualTo(seeds / 20), "and nearly every run becomes one");
            Assert.That(r.City.Count(double.IsNaN), Is.LessThanOrEqualTo(seeds / 20), "nearly every run gets there");
            Assert.That(r.Most.Max(), Is.LessThan(2750), "about 2,500 at the most: births go on when families stop coming");
            Assert.That(r.Farmland.Max(), Is.LessThan(0.33), "most fields stay (spec 047 §9)");
            Assert.That(r.Farmland.OrderBy(f => f).ElementAt(seeds / 2), Is.LessThan(0.22), "with water, drains and power the builders go upward: about 17%, where two-storey flats took about 29% (US-345)");
        }

        // US-373 (ADR 0388): the builders pay most of the house tax, so its top rate costs the founder little. It must buy him nothing: he is no richer, the City comes no sooner; the town's cash is reported.
        [Test]
        public void TopHouseTax_BuysNothingForYou()
        {
            int seeds = Seeds;
            double Mid(System.Collections.Generic.List<double> l) { return Archetypes.Median(l.Where(x => !double.IsNaN(x)).ToList()); }
            var rows = new[] { false, true }.Select(top => Gate.City(GateTests.LiveTownship(), () => new CityBot { TopHouseTax = top }, seeds, 1500, 115)).ToArray();
            for (int i = 0; i < 2; i++)
                TestContext.Out.WriteLine("HOUSETAX " + (i == 0 ? "usual" : "top") + ": the Town on day " + Mid(rows[i].Town).ToString("0") + ", the City on day " + Mid(rows[i].Unlocked).ToString("0") + "; the town holds " + Mid(rows[i].HeldMid).ToString("0.0")
                    + " seasons of its costs at 1,000 people and " + Mid(rows[i].Held).ToString("0.0") + " at the end; net worth " + Mid(rows[i].Worth).ToString("0") + "; happiness " + Mid(rows[i].Happy).ToString("0.0") + "; broken " + rows[i].Broken);
            Assert.That(rows.Sum(r => r.Broken), Is.Zero, "the treasury never goes below zero");
            Assert.That(Mid(rows[1].Worth), Is.LessThanOrEqualTo(Mid(rows[0].Worth) * (seeds >= 100 ? 1.05 : 1.3)), "a high tax never makes the founder richer (a few towns swing by a fifth either way)");
            Assert.That(Mid(rows[1].Unlocked), Is.GreaterThanOrEqualTo(Mid(rows[0].Unlocked) * 0.95), "nor brings the City much sooner");
        }

        // A mayor who builds no water works and no lane after the Town: it grows till every plot with a road and water has a house (about 460 people), and then the reason is the one the
        // growth line gives (no free plot with a road and water), with money in the treasury to mend it.
        [Test]
        public void LeftAlone_StopsForWantOfPlots()
        {
            int seeds = Seeds;
            Gate.CityResult r = Gate.City(GateTests.LiveTownship(), () => new TownBot(), seeds, 500, 100);
            TestContext.Out.WriteLine("left alone: most residents by day 400 " + string.Join(" ", r.Most) + "; free plots " + string.Join(" ", r.Plots) + "; families waiting " + string.Join(" ", r.Waiting) + "; broken " + r.Broken);
            Assert.That(r.Broken, Is.Zero, "the treasury never goes below zero");
            Assert.That(r.Most.OrderBy(n => n).ElementAt(seeds / 2), Is.InRange(420, 600), "it goes on growing past the Town's 350");
            Assert.That(r.Plots.Zip(r.Waiting, (plots, waiting) => plots == 0 && waiting > 0).Count(x => !x), Is.LessThanOrEqualTo(seeds / 20), "what stops it is plots, not families");
        }
    }
}
