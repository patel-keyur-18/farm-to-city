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
