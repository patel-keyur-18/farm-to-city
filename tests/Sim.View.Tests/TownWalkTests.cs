using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Time;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-299 (F21.4): who the map draws waiting at a business.</summary>
    public class TownWalkTests
    {
        private static void ToHour(Simulation sim, int hour)
        {
            long day = sim.State.Clock.SimTime / 86_400 * 86_400, at = day + hour * 3600 + 60;
            sim.AdvanceTo(at > sim.State.Clock.SimTime ? at : at + 86_400);
        }

        // AC-b: the kiln grinds nothing, so nobody carries a sack to it or waits in its yard; the flour mill's queue is as it was.
        [Test]
        public void NoQueueAtKiln()
        {
            Simulation sim = Situations.Kiln();
            while (Calendar.SeasonAt(sim.State.Clock.SimTime + 1, sim.Clock) != Season.Winter)
                sim.AdvanceTo((sim.State.Clock.SimTime / sim.Clock.SecondsPerSeason + 1) * sim.Clock.SecondsPerSeason);
            ToHour(sim, 10);
            Business kiln = sim.State.Businesses.Businesses.Last();
            Assert.That(BusinessRules.TypeOf(sim, kiln).IsKiln && kiln.Status == BusinessStatus.Open, Is.True, "an open kiln");
            ViewContext ctx = ViewKit2.Context(sim);
            ctx.WeatherShown = "sun"; // a fine day: nothing keeps anyone in
            MapVm map = MapView.Build(ctx);
            Assert.That(map.Businesses.Single(v => v.Id == kiln.Id).Working, Is.True, "at work");
            Assert.That(map.People.Where(p => p.Kind == PersonKind.Customer && p.HomeHut == kiln.Id), Is.Empty);
        }

        // The flour mill keeps its three people with sacks while it grinds the area's grain.
        [Test]
        public void MillQueueStays()
        {
            Simulation sim = Situations.Mill();
            ToHour(sim, 10);
            Business mill = sim.State.Businesses.Businesses.Last();
            ViewContext ctx = ViewKit2.Context(sim);
            ctx.WeatherShown = "sun";
            MapVm map = MapView.Build(ctx);
            Assert.That(map.People.Count(p => p.Kind == PersonKind.Customer && p.HomeHut == mill.Id), Is.EqualTo(3));
        }
    }
}
