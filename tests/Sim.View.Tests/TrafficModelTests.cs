using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-367 (ADR 0382, Preview 99): the moving traffic. Hours of it run here without the game: nobody drives through anybody, no queue is stuck for good, and it follows each road's word.</summary>
    public class TrafficModelTests
    {
        private static MapVm Map(int main = 0, bool police = false, float flow = 1f, bool yards = true)
        {
            Simulation sim = Situations.Traffic();
            ViewContext ctx = ViewKit2.Context(sim);
            ctx.WeatherShown = "sun";
            MapVm map = MapView.Build(ctx);
            map.Traffic.Flow = flow;
            map.Traffic.Cars = map.Traffic.Lorries = true;
            for (int r = 0; r < map.Traffic.Word.Length; r++) { map.Traffic.Word[r] = main; map.Traffic.Police[r] = police; }
            if (police) map.TrafficPolice.Add((map.At(18, 17).Id, map.At(18, 12).Id));
            map.Traffic.Buses.Clear();
            map.Traffic.Buses.AddRange(new[] { 0, 0, 1, 1, 1 }); // several on one road
            map.Traffic.Yards.Clear();
            if (yards)
            {
                map.Traffic.Yards.Add(new YardVm(901, "mall", 17.5f, 19, 4, true));
                map.Traffic.Yards.Add(new YardVm(902, "export_house", 10.5f, 19, 4, true));
                map.Traffic.Yards.Add(new YardVm(903, "it_firm", 23.5f, 19, 4, true));
            }
            return map;
        }

        private static void Set(object o, string property, object value) { o.GetType().GetProperty(property).GetSetMethod(true).Invoke(o, new[] { value }); }

        private static void Look(TrafficModel m, float u, float v, float halfWide)
        {
            float x = (u - v) * 0.5f, y = -(u + v) * 0.25f, h = halfWide / 2.16f;
            m.Look(x - halfWide, y - h, x + halfWide, y + h);
        }

        private static TrafficModel Run(MapVm map, float u, float v, float halfWide, float seconds, uint seed = 7, Action<TrafficModel> each = null)
        {
            var m = new TrafficModel(seed);
            m.Read(map);
            Look(m, u, v, halfWide);
            for (int i = 0; i < seconds * 30; i++) { m.Step(1f / 30f); if (i % 6 == 0) each?.Invoke(m); }
            return m;
        }

        // Two minutes at each word of the road and in each place: nobody lies over anybody but for a moment, nobody waits for good, and everybody keeps to the roads and forecourts.
        [Test, Combinatorial]
        public void Nobody_Is_Stuck_Or_Driven_Through([Values(0, 1, 2, 3)] int mode, [Values("crossing", "mall", "export", "it", "wide")] string place)
        {
            (float u, float v, float half) = place == "mall" ? (17.5f, 19f, 1.5f) : place == "export" ? (10.5f, 19f, 1.5f) : place == "it" ? (23.5f, 19f, 1.5f) : place == "wide" ? (18f, 14f, 8f) : (18f, 17f, 1.5f);
            MapVm map = Map(Math.Min(mode, 2), mode == 3);
            var over = new Dictionary<(int, int), float>();
            float still = 0f;
            Run(map, u, v, half, 120f, 7, m =>
            {
                for (int a = 0; a < m.Cars.Count; a++)
                {
                    TrafficCar c = m.Cars[a];
                    if (!c.Parked) still = Math.Max(still, c.Still);
                    TileVm on = map.At((int)Math.Floor(c.U + 0.5f), (int)Math.Floor(c.V + 0.5f));
                    Assert.That(on == null || on.RoadLinks != 0 || c.Yard >= 0, $"{c.Picture} at {c.U:0.00}, {c.V:0.00} is on a road or a forecourt");
                    for (int b = a + 1; b < m.Cars.Count; b++)
                        if (Math.Abs(c.U - m.Cars[b].U) + Math.Abs(c.V - m.Cars[b].V) < 0.6f && TrafficModel.Touch(c, m.Cars[b], -0.012f)) over[(c.Id, m.Cars[b].Id)] = over.GetValueOrDefault((c.Id, m.Cars[b].Id)) + 0.2f;
                }
            });
            Assert.That(over.Values.DefaultIfEmpty(0f).Max(), Is.LessThan(5f), "seconds one lay over another");
            Assert.That(still, Is.LessThan(60f), "seconds one stood still");
        }

        // The road's own word decides, and traffic police get a full road moving.
        [Test]
        public void TheWordDecides()
        {
            (double Cars, double Speed) At(int word, bool police)
            {
                var n = new List<(int, double)>();
                Run(Map(word, police, yards: false), 18f, 14f, 1.5f, 60f, 11, m => { TrafficCar[] lane = m.Cars.Where(c => c.V < 16.4f).ToArray(); n.Add((lane.Length, lane.Select(c => (double)c.Speed).DefaultIfEmpty(0).Average())); });
                return (n.Average(q => q.Item1), n.Average(q => q.Item2));
            }
            var clear = At(0, false); var busy = At(1, false); var jam = At(2, false); var helped = At(2, true);
            Assert.That(busy.Cars, Is.GreaterThan(1.8 * clear.Cars), "busy: more of them");
            Assert.That(jam.Cars, Is.GreaterThan(2 * busy.Cars), "jammed: bumper to bumper");
            Assert.That(jam.Speed, Is.LessThan(0.35 * busy.Speed), "and creeping");
            Assert.That(helped.Speed, Is.GreaterThan(2 * jam.Speed), "the constable gets it moving");
        }

        // They turn in, park, stay, and leave; nobody comes to a closed business, and who was inside drives home.
        [TestCase(901, 17.5f), TestCase(902, 10.5f), TestCase(903, 23.5f)]
        public void Visitors(int business, float u)
        {
            MapVm map = Map();
            var came = new HashSet<int>();
            var left = new HashSet<int>();
            int at = map.Traffic.Yards.FindIndex(y => y.Business == business);
            TrafficModel m = Run(map, u, 19f, 1.5f, 150f, 5, q =>
            {
                foreach (TrafficCar c in q.Cars) if (c.Yard == at && c.Parked) came.Add(c.Id); else if (c.Yard < 0 && came.Contains(c.Id)) left.Add(c.Id);
            });
            Assert.That(came.Count, Is.GreaterThan(5), "parked");
            Assert.That(left.Count, Is.GreaterThan(3), "and drove on along the highway");
            if (business == 902) Assert.That(m.Cars.Where(c => c.Yard == at).All(c => c.Picture == "traffic_lorry" || c.Picture == "traffic_tempo"), "goods vehicles only at the docks");
            YardVm y0 = map.Traffic.Yards[at];
            map.Traffic.Yards[at] = new YardVm(y0.Business, y0.TypeId, y0.Centre, y0.Row, y0.Bays, false);
            m.Read(map);
            for (int i = 0; i < 90 * 30; i++) m.Step(1f / 30f);
            Assert.That(m.Cars.Count(c => c.Yard == at), Is.Zero, "closed: an empty forecourt");
        }

        // Keep left; nothing before the Village; the same start gives the same traffic; what drives out of view is gone, and the roads are full as soon as they are seen.
        [Test]
        public void KeepsLeftAndFollowsTheView()
        {
            MapVm map = Map(1);
            TrafficModel m = Run(map, 12f, 17f, 1.2f, 20f), n = Run(map, 12f, 17f, 1.2f, 20f);
            Assert.That(m.Cars.Select(c => (c.Picture, c.U, c.V)), Is.EqualTo(n.Cars.Select(c => (c.Picture, c.U, c.V))));
            foreach (TrafficCar c in m.Cars.Where(c => Math.Abs(c.V - 17f) < 0.4f && Math.Abs(c.NoseU) > 0.99f)) Assert.That(Math.Sign(17f - c.V), Is.EqualTo(Math.Sign(c.NoseU)), "left of the middle");
            Look(m, 18f, 12f, 1.2f);
            Assert.That(m.Cars.Count(c => Math.Abs(c.U - 18f) < 0.4f), Is.GreaterThan(3), "the lane has its traffic at once");
            Assert.That(m.Cars.Count(c => c.U < 14f), Is.Zero);
            MapVm early = Map(flow: 0f);
            early.Traffic.Buses.Clear(); // the bus company comes with the Township
            Assert.That(Run(early, 18f, 17f, 4f, 20f).Cars, Is.Empty);
            Assert.That(Run(map, 16f, 12f, 16f, 5f).Cars.Count, Is.LessThanOrEqualTo(TrafficModel.MostFarOut + 25), "a wide view of a busy town");
        }

        // Your buses drive on the roads they serve.
        [Test]
        public void BusesKeepToTheirRoads()
        {
            MapVm map = Map(yards: false);
            map.Traffic.Buses.Clear();
            map.Traffic.Buses.AddRange(new[] { 1, 1 });
            int seen = 0, own = 0;
            float still = 0f;
            Run(map, 18f, 13f, 2f, 240f, 3, m => { foreach (TrafficCar c in m.Cars.Where(c => c.Picture == "bus" && c.V < 18f)) { seen++; still = Math.Max(still, c.Still); if (Math.Abs(c.U - 18f) < 0.5f) own++; } });
            Assert.That(seen, Is.GreaterThan(1800), "both there nearly all the time");
            Assert.That(still, Is.LessThan(20f), "and moving");
            Assert.That(own, Is.GreaterThan(0.95 * seen), "on its own lane");
        }

        // From the game itself: the open mall has its forecourt on the map, before the highway, and a closed or unbuilt one has not.
        [Test]
        public void TheMallHasVisitors()
        {
            Simulation sim = Situations.Mall();
            sim.AdvanceTo(sim.State.Clock.SimTime / 86_400 * 86_400 + 86_400 + 12 * 3600);
            YardVm y = MapView.Build(ViewKit2.Context(sim)).Traffic.Yards.Single(q => q.TypeId == "mall");
            Assert.That((y.Centre, y.Row, y.Bays, y.Open), Is.EqualTo((17.5f, 19, 4, true)));
            sim.AdvanceTo(sim.State.Clock.SimTime + 11 * 3600);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).Traffic.Yards.Single(q => q.TypeId == "mall").Open, Is.False, "at 23:00");
        }

        // The owner, 2026-12-31 (ADR 0386): the roads are empty from 20:00 to 6:00; a festival's evening brings out more, by the town's people, slowing from 21:00 and empty from 22:00.
        [Test]
        public void NobodyDrivesAtNight()
        {
            float At(double hour, bool festival, long people = 1000) { return MapTraffic.ByTime((long)(hour * 3600), festival, people); }
            for (double h = 0; h < 24; h += 0.25)
            {
                Assert.That(At(h, false) > 0f, Is.EqualTo(h >= 6 && h < 20), h + " h");
                Assert.That(At(h, true) > 0f, Is.EqualTo(h >= 6 && h < 22), h + " h on a festival's day");
                Assert.That((MapTraffic.Quiet((long)(h * 3600), false), MapTraffic.Quiet((long)(h * 3600), true)), Is.EqualTo((At(h, false) == 0f, At(h, true) == 0f)));
            }
            Assert.That((At(12, false), At(18.9, false)), Is.EqualTo((1f, 1f)));
            Assert.That((At(19.5, false), At(21.5, true) / At(20, true)), Is.EqualTo((0.5f, 0.5f)), "half gone half an hour before");
            Assert.That(At(12, true), Is.EqualTo(1f), "by day as any day");
            Assert.That((At(18, true, 0), At(18, true, 1000), At(18, true, 2000), At(18, true, 2500)), Is.EqualTo((1.1f, 1.3f, 1.5f, 1.5f)).Within(0.001f), "the evening, by the town's people");

            Simulation sim = Situations.Traffic();
            sim.AdvanceTo(sim.State.Clock.SimTime / 86_400 * 86_400 + 86_400 + 20 * 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            ctx.WeatherShown = "sun";
            Assert.That(MapView.Build(ctx).Traffic.Flow, Is.Zero, "at 20:00 on the dot");
            Sim.Core.Town.TownLifeState life = Sim.Core.Town.TownLifeRules.State(sim);
            Set(life, "FestivalOn", true);
            Set(life, "FestivalDay", Sim.Core.Town.FestivalRules.Today(sim));
            Assert.That(Sim.Core.Town.FestivalRules.IsDay(sim), Is.True);
            Assert.That(MapView.Build(ctx).Traffic.Flow, Is.GreaterThan(1f), "a festival's evening in a City");
        }

        // A festival's evening at its fullest is still traffic that moves: nobody for good behind anybody.
        [Test]
        public void AFestivalsEveningStillMoves([Values(0, 1, 2)] int mode)
        {
            float still = 0f;
            int most = 0;
            Run(Map(mode, false, 1.5f), 18f, 16f, 3.05f, 120f, 7, m => { most = Math.Max(most, m.Cars.Count); foreach (TrafficCar c in m.Cars) if (!c.Parked) still = Math.Max(still, c.Still); });
            TestContext.Out.WriteLine("mode " + mode + ": " + most + " vehicles, longest wait " + still.ToString("F0") + " s");
            Assert.That(still, Is.LessThan(45f));
            Assert.That(most, Is.LessThanOrEqualTo(TrafficModel.Most + 25));
        }

        // Whoever is on the road, parked or driving a bus at 20:00 goes home within a minute, for the last hour has thinned them out, and nobody comes after; opened at night, the roads are empty at once.
        [Test, Combinatorial]
        public void AtNightEverybodyDrivesHome([Values(0, 1, 2)] int mode, [Values("crossing", "mall", "export", "it", "furthest")] string place)
        {
            (float u, float v, float half) = place == "mall" ? (17.5f, 19f, 1.5f) : place == "export" ? (10.5f, 19f, 1.5f) : place == "it" ? (23.5f, 19f, 1.5f) : place == "furthest" ? (18f, 16f, 3.05f) : (18f, 17f, 1.5f);
            MapVm map = Map(mode);
            TrafficModel m = Run(map, u, v, half, 30f);
            Assert.That(m.Cars, Is.Not.Empty, "by day");
            foreach (float flow in new[] { 0.5f, 0.1f, 0f }) // the evening's last hour, played faster
            {
                map.Traffic.Flow = flow;
                m.Read(map);
                for (int i = 0; flow > 0f && i < 60 * 30; i++) m.Step(1f / 30f);
            }
            float left = 0f;
            for (int i = 0; i < 60 * 30 && m.Cars.Count > 0; i++) { m.Step(1f / 30f); left += 1f / 30f; }
            Assert.That(m.Cars, Is.Empty, "still out after " + left + " s");
            for (int i = 0; i < 60 * 30; i++) { m.Step(1f / 30f); Assert.That(m.Cars, Is.Empty); }
            TestContext.Out.WriteLine(place + " " + mode + ": empty after " + left.ToString("F0") + " s");
            Assert.That(Run(map, u, v, half, 20f).Cars, Is.Empty, "opened at night");
        }

        // How much of it by the town, the hour and the weather; the business's hours; the truck keeps left and waits off the lanes.
        [Test]
        public void TheMapSaysHowMuch()
        {
            Simulation sim = Situations.Traffic();
            TrafficVm At(int hour, string weather)
            {
                long day = 86_400, now = sim.State.Clock.SimTime;
                sim.AdvanceTo(now / day * day + day + hour * 3600);
                ViewContext ctx = ViewKit2.Context(sim);
                ctx.WeatherShown = weather;
                return MapView.Build(ctx).Traffic;
            }
            TrafficVm noon = At(12, "sun"), storm = At(12, "storm"), night = At(23, "sun");
            Assert.That((noon.Flow, noon.Cars, noon.Lorries), Is.EqualTo((1f, true, true)), "a City by day");
            Assert.That(storm.Flow, Is.LessThan(0.5f));
            Assert.That((night.Flow, night.Quiet, noon.Quiet), Is.EqualTo((0f, true, false)), "nobody on the road at night");
            Assert.That(noon.Word.Length, Is.EqualTo(6));
            Assert.That(noon.RoadOfTile.Count(r => r == 1), Is.EqualTo(8), "the lane's eight acres");
            Assert.That(MapView.Build(ViewKit2.Context(ViewKit.NewGame())).Traffic.Flow, Is.Zero, "none on a homestead's roads");

            var way = new TruckWay(new[] { (20, 17, false), (19, 17, false), (18, 17, false), (17, 17, false), (16, 17, false), (15, 17, false), (15, 16, false), (15, 15, false), (15, 14, false) });
            var wide = new TruckWay(new[] { (17, 17, true), (16, 17, true), (15, 17, true), (15, 16, true), (15, 15, true), (15, 14, true) });
            wide.At(false, wide.Length(false), out float wideU, out _, out _, out _);
            Assert.That(wideU, Is.EqualTo(14.58f).Within(0.001f), "on an avenue's grass, past its outer lane");
            foreach (bool leaving in new[] { false, true })
                for (float s = 0f; s < way.Length(leaving); s += 0.05f)
                {
                    way.At(leaving, s, out float u, out float v, out float du, out float dv);
                    if (Math.Abs(du) > 0.99f && u > 15.6f) Assert.That((v - 17f) * du, Is.EqualTo(-0.1f).Within(0.002f), "left of the main road");
                    if (Math.Abs(dv) > 0.99f && v > 14.8f && v < 16.6f) Assert.That((u - 15f) * dv, Is.EqualTo(0.1f).Within(0.002f), "left of the lane");
                }
            way.At(false, way.Length(false), out float stopU, out float stopV, out _, out _);
            Assert.That((stopU, stopV), Is.EqualTo((14.7f, 14f)).Within(0.001f), "on the verge");
        }
    }
}
