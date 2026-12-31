using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-366 (ADR 0381, Preview 98): traffic police on a full road's page, the cards, the station's page, the bell and the map.</summary>
    public class TrafficPoliceViewTests
    {
        private const int Lane = 1, Farm = 2;

        /// <summary>The traffic town at 10:00 with its lane jammed at this many people an acre, the police station open or not.</summary>
        private static Simulation Jam(int anAcre = 64, bool station = true)
        {
            Simulation sim = Situations.Traffic();
            long day = ClockDef.SecondsPerDay;
            sim.AdvanceTo(Now(sim) / day * day + day + 10 * 3600);
            Fill(sim, Lane, anAcre);
            RoadWayRules.Of(sim, Lane).Traffic = TrafficRules.StepOf(sim, Lane, anAcre);
            StationRules.State(sim, StationRules.Police).Status = station ? DistrictBuildStatus.Open : DistrictBuildStatus.None;
            sim.DrainEvents();
            return sim;
        }

        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        private static void Fill(Simulation sim, int road, int anAcre)
        {
            TrafficDef d = TrafficRules.Def(sim);
            RoadWayRules.Of(sim, road).HauledLast = System.Math.Max(0, anAcre * (long)RoadWayRules.OpenAcres(sim, road) - TrafficRules.People(sim)[road] + 2) * d.LoadGrams * 4 / d.LoadPeople;
        }

        private static SheetVm Road(Simulation sim, int road) { return FieldSheets.ForTile(ViewKit2.Context(sim), RoadWayRules.Def(sim).Roads[road].Tiles[0]); }

        private static LineVm Row(Simulation sim, int road) { return Road(sim, road).Lines.SingleOrDefault(l => l.Label == "Traffic police" && !l.IsHeader); }

        private static void Words(Simulation sim, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label ?? l.WhyKey, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
        }

        [Test]
        public void TheRow()
        {
            Simulation sim = Jam();
            string fee = ViewKit2.Context(sim).Fmt.Coins(TrafficPoliceRules.Fee(sim));
            LineVm row = Row(sim, Lane);
            Assert.That(row.Value, Is.EqualTo("Busy from 50, and it jams at 75"));
            Assert.That(row.Note, Is.EqualTo("A quarter more room from 6:00 tomorrow. The town pays " + fee + " a season."));
            Assert.That((row.Action.Label, row.Action.Enabled, row.Icon), Is.EqualTo(("Post them", true, "portrait_constable")));
            Words(sim, Road(sim, Lane));

            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), row.Action.Create(Now(sim)));
            Assert.That(card.Title, Is.EqualTo("Post traffic police on the village lane?"));
            Assert.That(card.Rows.Select(r => r.Value), Is.EqualTo(new[] { "64 people an acre", "60 now, 75 with them", fee + " a season" }));
            Assert.That(card.Warning, Does.StartWith("They start at 6:00 tomorrow, and the jam ends then."));
            Assert.That((card.GoLabel, card.SafeLabel), Is.EqualTo(("Post them", "Not now")));

            Situations.Ok(sim, row.Action.Create(Now(sim)));
            Assert.That(Row(sim, Lane).Value, Is.EqualTo("They start at 6:00 tomorrow"));
            sim.AdvanceTo(RoadWayRules.Of(sim, Lane).PoliceAt + 3600);
            SheetVm page = Road(sim, Lane);
            row = Row(sim, Lane);
            Assert.That((row.Value, row.Note, row.Action.Label), Is.EqualTo(("Posted here · " + ViewKit2.Context(sim).Fmt.Coins(TrafficPoliceRules.Fee(sim)) + " a season", "They make room for 120 more people.", "Stop")));
            Assert.That(page.Lines.First(l => l.Label == "How full it is").Value, Does.StartWith("Busy · 64").And.EndsWith("jams at 75"));
            Assert.That(page.Lines.Any(l => l.Banner && (l.Label ?? "").StartsWith("Jammed")), Is.False);
            Words(sim, page);

            ConfirmCardVm stop = ConfirmCards.For(ViewKit2.Context(sim), row.Action.Create(Now(sim)));
            Assert.That((stop.Hold, stop.Title, stop.SafeLabel, stop.GoLabel), Is.EqualTo((true, "Stop the traffic police here?", "Keep them", "Hold to stop")));
            Assert.That(stop.Rows.Last().Label, Is.EqualTo("It still pays the day they worked"));
            Assert.That(stop.Warning, Is.EqualTo("At 64 people an acre the road jams again when this season ends."));
        }

        // The button is greyed where they can't help, and says what does; a clear road has no row at all.
        [Test]
        public void WhereTheyCant()
        {
            Simulation sim = Jam(station: false);
            Assert.That(Row(sim, Lane).Action.DisabledReason, Is.EqualTo("Open the police station first."));
            sim = Jam(80);
            Assert.That(Row(sim, Lane).Action.DisabledReason, Is.EqualTo("Not enough here: it would still jam. Make it an avenue."));
            Fill(sim, Lane, 160);
            RoadWayRules.Of(sim, Lane).Avenue = true;
            Assert.That(Row(sim, Lane).Action.DisabledReason, Is.EqualTo("Not enough here: it would still jam. Let your buses serve it."));
            Fill(sim, Farm, 0);
            RoadWayRules.Of(sim, Farm).Traffic = 0;
            Assert.That(Row(sim, Farm), Is.Null);
        }

        [Test]
        public void StationBellAndMap()
        {
            Simulation sim = Jam();
            Situations.Ok(sim, new PostTrafficPolice(Now(sim), Lane));
            Assert.That(MapView.Build(ViewKit2.Context(sim)).TrafficPolice, Is.Empty, "not before they start");
            sim.AdvanceTo(RoadWayRules.Of(sim, Lane).PoliceAt + 4 * 3600);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm station = FieldSheets.ForTile(ctx, StationRules.Def(sim, StationRules.Police).Tile);
            Assert.That(station.Lines.Single(l => l.Label == "Roads").Value, Is.EqualTo("1 of 2"));
            LineVm lane = station.Lines.Single(l => l.Label == "Village lane");
            WhyVm count = WhyView.Build(ctx, TrafficViews.Why, RoadWayRules.Count(sim) * 10L + TrafficPoliceViews.Row);
            Assert.That(count.Rows.Select(w => w.Label), Is.EqualTo(new[] { "The station has constables for", "Village lane" }));
            Assert.That((lane.Value, lane.Action.Opens.Value.Id), Is.EqualTo(("Busy · 64 people an acre", (long)RoadWayRules.Def(sim).Roads[Lane].Tiles[0])));
            Words(sim, station);

            ctx.WeatherShown = "sun";
            (int tile, int road) = MapView.Build(ctx).TrafficPolice.Single();
            Assert.That(tile, Is.EqualTo(186), "where the lane meets the main road");
            Assert.That(RoadWayRules.OfTile(sim, road), Is.EqualTo(Lane), "a tap opens the lane");
            ctx.WeatherShown = "storm";
            Assert.That(MapView.Build(ctx).TrafficPolice, Is.Empty);

            RoadWayRules.Of(sim, Lane).PoliceAt = 0;
            RoadWayRules.Of(sim, Lane).PoliceLeft = Now(sim);
            Assert.That(Alerts.Build(ViewKit2.Context(sim)).Select(a => a.Text), Has.Some.EqualTo("The town couldn't pay the traffic police on the village lane. They went back to the station."));
        }
    }
}
