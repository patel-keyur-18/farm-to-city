using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Events;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-328 (spec 053 §7, AC-12; Preview 90): the roads' traffic, making an avenue, the bell and the Traffic layer, every number with its Why?.</summary>
    public class TrafficViewTests
    {
        private const int Lane = 1, Farm = 2;

        private static void Words(ViewContext ctx, SheetVm vm)
        {
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label ?? l.WhyKey, WhyView.Build(ctx, l.WhyKey, l.WhyId));
            foreach (string text in vm.Lines.SelectMany(l => new[] { l.Label, l.Value, l.Note }).Concat(new[] { vm.Title, vm.Subtitle })) Assert.That(text ?? "", Does.Not.Contain("{").And.Not.Match(@"\btraffic\.[a-z]").And.Not.Contain("⟦"));
        }

        private static LineVm Line(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        private static SheetVm Road(ViewContext ctx, int road) { return FieldSheets.ForTile(ctx, RoadWayRules.Def(ctx.Sim).Roads[road].Tiles[0]); }

        /// <summary>The traffic town's lane, with this many people an acre by lorries.</summary>
        private static void Fill(Simulation sim, int road, int anAcre)
        {
            TrafficDef d = TrafficRules.Def(sim);
            RoadWayRules.Of(sim, road).HauledLast = System.Math.Max(0, anAcre * (long)RoadWayRules.OpenAcres(sim, road) - TrafficRules.People(sim)[road] + 2) * d.LoadGrams * 4 / d.LoadPeople;
        }

        // With a rival in the chair the reason is the chair, however little the town has, and a gift wouldn't help.
        [Test]
        public void ARivalInTheChair()
        {
            Simulation sim = Situations.Traffic();
            Fill(sim, Lane, 58);
            ViewContext ctx = ViewKit2.Context(sim);
            void Poor() { long c = sim.State.Treasury.Cash; sim.State.Treasury.Ledger.Post(Situations.T(sim), sim.Period, "test", "test", new Posting(Account.Depreciation, c), new Posting(Account.Cash, -c)); }
            Poor();
            SheetVm vm = TrafficViews.Avenue(ctx, Lane);
            Assert.That(vm.Lines.Where(l => l.Action != null).Select(l => l.Action.DisabledReason), Is.All.StartsWith("The town has 0 coins"));
            Assert.That(vm.Actions.Single().Id, Is.EqualTo("give"));
            sim.State.Township.Politics.Rival = 1;
            Assert.That(ElectionRules.InOpposition(sim), Is.True);
            foreach (SheetVm page in new[] { TrafficViews.Avenue(ctx, Lane) })
            {
                Assert.That(page.Lines.Where(l => l.Action != null).Select(l => (l.Action.Enabled, l.Action.DisabledReason)).Distinct().Single(), Is.EqualTo((false, ctx.Reject(RejectReason.NotTheChair))));
                Assert.That(page.Actions, Is.Empty);
            }
        }

        [Test]
        public void ABusyRoad()
        {
            Simulation sim = Situations.Traffic();
            ViewContext ctx = ViewKit2.Context(sim);
            Fill(sim, Lane, 58);
            SheetVm vm = Road(ctx, Lane);
            Words(ctx, vm);
            Assert.That((vm.Title, vm.Subtitle, vm.Lines[0].Label), Is.EqualTo(("Village lane", "Paved · 8 acres", "Traffic")));
            Assert.That((Line(vm, "How full it is").Value, Line(vm, "How full it is").Note), Is.EqualTo(("Busy · 58 people an acre, and it jams at 60", "Nothing costs more yet. It is worth making room now.")));
            Assert.That(Line(vm, "Let your buses serve it").Action.Label, Is.EqualTo("Start a bus company"));
            Assert.That(Line(vm, "Let your buses serve it").Note, Is.EqualTo("People on a bus take half the room"));
            LineVm make = Line(vm, "Make it an avenue");
            Assert.That((make.Value, make.Action.Enabled), Is.EqualTo(("58 people an acre, and it jams at 120", true)));
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("The road").And.Contain("Condition"));

            Fill(sim, Lane, 70); // it fills, but the word is the last close's
            Assert.That(Line(Road(ctx, Lane), "How full it is").Note, Is.EqualTo("It jams when the season ends, unless there is more room by then."));
            RoadWayRules.Of(sim, Lane).Traffic = TrafficRules.Jammed;
            vm = Road(ctx, Lane);
            Words(ctx, vm);
            Assert.That(vm.Lines[0].Label, Is.EqualTo("Jammed: lorries on it cost a quarter more, and buses make a quarter fewer trips."));
            Assert.That(Line(vm, "How full it is").Note, Is.EqualTo("It eases once it is under 60"));
            Assert.That(Alerts.Build(ctx).Single(a => a.Text == "The village lane is jammed: lorries on it cost a quarter more").Level, Is.EqualTo(AlertLevel.Decision));

            RoadWayRules.Of(sim, Farm).Status = WayStatus.Unpaved;
            vm = Road(ctx, Farm);
            Words(ctx, vm);
            Assert.That((Line(vm, "Make it an avenue").Action.Enabled, Line(vm, "Make it an avenue").Action.DisabledReason), Is.EqualTo((false, "Pave it first.")));
            Assert.That(vm.Lines.Any(l => l.Label == "Ask the district"), Is.True, "the paving is right below");
        }

        [Test]
        public void AnAvenue()
        {
            Simulation sim = Situations.Traffic();
            ViewContext ctx = ViewKit2.Context(sim);
            Fill(sim, Lane, 58);
            SheetVm vm = TrafficViews.Avenue(ctx, Lane);
            Words(ctx, vm);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("An avenue", "Village lane · two wide lanes, flowers and lamps between them")));
            Assert.That((Line(vm, "Its room").Value, Line(vm, "Its room").Note), Is.EqualTo(("58 people an acre today", "It is busy from 80 and jams at 120")));
            Assert.That(Line(vm, "Built in").Value, Is.EqualTo("2 d, and the road stays open"));
            LineVm ask = Line(vm, "Ask the district"), full = Line(vm, "Pay in full");
            Assert.That(ask.Note, Is.EqualTo("The town pays 30% and the district the rest. It says yes in 4 days, then masons build it."));
            Assert.That(full.Action.Enabled, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ctx, ask.Action.Create(Situations.T(sim)));
            Assert.That((card.Title, card.SafeLabel), Is.EqualTo(("Make the village lane an avenue?", "Not now")));
            Assert.That(card.GoLabel, Is.EqualTo("Pay " + ask.Action.Detail));
            Assert.That(card.Rows.Select(r => r.Label.Split('(')[0].Trim()), Is.EqualTo(new[] { "The town pays", "The district says yes in", "Then masons build it in about", "Then each season", "The treasury after" }));

            Situations.Ok(sim, ask.Action.Create(Situations.T(sim)));
            Assert.That(TrafficViews.Avenue(ctx, Lane), Is.Null);
            vm = Road(ctx, Lane);
            Words(ctx, vm);
            Assert.That(Line(vm, "It is becoming an avenue").Value, Is.EqualTo("The district says yes in 4 d"));
            RoadWayState w = RoadWayRules.Of(sim, Lane);
            w.Widening = 0;
            w.Avenue = true;
            w.WidenAt = ctx.Now;
            w.Traffic = TrafficRules.Clear;
            vm = Road(ctx, Lane);
            Words(ctx, vm);
            Assert.That((vm.Subtitle, vm.Icon, Line(vm, "How full it is").Value), Is.EqualTo(("Avenue · 8 acres", "avenue", "Clear · 58 people an acre, and busy from 80")));
            Assert.That(vm.Lines.Any(l => l.Label == "Make it an avenue"), Is.False);
            Assert.That(Alerts.Build(ctx).Any(a => a.Text == "The village lane is an avenue now"), Is.True);
            TileVm acre = MapView.Build(ctx).Tiles[RoadWayRules.Def(sim).Roads[Lane].Tiles[2]];
            Assert.That((acre.Avenue, acre.Surface, acre.RoadLinks), Is.EqualTo((true, 1, 12)));
        }

        // The owner, 2026-12-30: roads run on without a break. Every road beside another has an arm to it and the other one back, none runs into a field, and each shape has its picture in every surface.
        [Test]
        public void RoadsJoin()
        {
            Simulation sim = Situations.Traffic();
            var map = sim.Config.Game.Map;
            foreach (bool lanes in new[] { false, true })
            {
                sim.State.Township.LanesBuilt = lanes ? (1 << map.Lanes.Count) - 1 : 0;
                MapVm vm = MapView.Build(ViewKit2.Context(sim));
                bool Road(TileVm t) { return t.Kind == TileKind.Road || t.Kind == TileKind.Highway || t.Kind == TileKind.Lane && t.LaneBuilt || t.ParcelKey == "est_street"; }
                var arms = new[] { (Bit: 1, X: 1, Y: 0, Back: 2), (Bit: 2, X: -1, Y: 0, Back: 1), (Bit: 4, X: 0, Y: -1, Back: 8), (Bit: 8, X: 0, Y: 1, Back: 4) };
                int joints = 0;
                foreach (TileVm t in vm.Tiles.Where(Road))
                {
                    foreach (var arm in arms)
                    {
                        int id = map.TileAt(t.X + arm.X, t.Y + arm.Y);
                        if (id < 0 || !Road(vm.Tiles[id])) { if (id >= 0 && t.Kind == TileKind.Road) Assert.That(t.RoadLinks & arm.Bit, Is.Zero, "acre " + t.X + "," + t.Y + " runs into a field"); continue; }
                        Assert.That(t.RoadLinks & arm.Bit, Is.Not.Zero, "acre " + t.X + "," + t.Y + " to " + (t.X + arm.X) + "," + (t.Y + arm.Y));
                        Assert.That(vm.Tiles[id].RoadLinks & arm.Back, Is.Not.Zero, "and back");
                        joints++;
                    }
                    foreach (string surface in t.Kind == TileKind.Road ? new[] { "road", "paved", "worn", "potholed", "avenue" } : new[] { "paved" })
                        Assert.That(System.IO.File.Exists(System.IO.Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender", "ground_" + surface + "_" + t.RoadLinks + ".png")), Is.True, "ground_" + surface + "_" + t.RoadLinks);
                }
                Assert.That(joints, Is.GreaterThan(150));
                Assert.That(vm.Tiles[map.TileAt(6, 17)].RoadLinks, Is.EqualTo(lanes ? 7 : 3), "the west lane comes down to the main road once it is built");
            }
        }

        // The Traffic layer: the roads and nothing else, three steps; a tap says who fills it. The hall's list says the word too.
        [Test]
        public void TheLayer()
        {
            Simulation sim = Situations.Traffic();
            ViewContext ctx = ViewKit2.Context(sim);
            RoadWayRules.Of(sim, Farm).Traffic = TrafficRules.Jammed;
            Assert.That(OverlayView.Choices(ctx).Last().Name, Is.EqualTo("Traffic"));
            OverlayVm vm = OverlayView.Build(ctx, OverlayKind.Traffic);
            Assert.That(vm.Labels, Is.EqualTo(new[] { "Clear", "Busy", "Jammed" }));
            RoadsDef d = RoadWayRules.Def(sim);
            Assert.That(d.Roads[Farm].Tiles.Select(t => vm.Steps[t]), Is.All.EqualTo(2));
            Assert.That(vm.Steps.Count(x => x != OverlayVm.NoStep), Is.EqualTo(d.Roads.Where((r, i) => Sim.Core.Business.BusRules.Laid(sim, i)).Sum(r => r.Tiles.Count)));
            OverlayCardVm card = OverlayView.Card(ctx, OverlayKind.Traffic, d.Roads[Farm].Tiles[1]);
            Assert.That((card.Title, card.OpenLabel), Is.EqualTo(("Farm road", "Open the road")));
            Assert.That(card.Value, Does.StartWith("Jammed · "));
            Assert.That(card.Line, Does.EndWith("It eases when the season ends."), "few people on it now");
            WhyTests.AssertWords("traffic", WhyView.Build(ctx, card.WhyKey, card.WhyId));
            OverlayCardVm field = OverlayView.Card(ctx, OverlayKind.Traffic, 0);
            Assert.That((field.WhyKey, field.Line), Is.EqualTo(((string)null, "Only the six named roads fill with traffic.")));

            SheetVm hall = FieldSheets.ForTile(ctx, sim.Config.Game.Map.Places.First(p => p.Kind == "council_hall").Tile);
            Assert.That(hall.Lines.Single(l => l.Label == "Farm road").Note, Is.EqualTo("Traffic: jammed"));
            Assert.That(OverlayView.Choices(ViewKit2.Context(Situations.Township())).Any(c => c.Kind == OverlayKind.Traffic), Is.False, "from the City");
            Assert.That(TrafficViews.News(ctx, new TrafficChanged(0, Farm, 2, true)), Is.EqualTo("The farm road is jammed: lorries on it cost a quarter more."));
            Assert.That(TrafficViews.News(ctx, new AvenueOpened(0, Farm)), Is.EqualTo("The farm road is an avenue now."));
        }
    }
}
