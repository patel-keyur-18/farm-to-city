using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The flood's, recession's and embankment's screens (spec 043 §3.3, US-318, Preview 46).</summary>
    public class FloodViewTests
    {
        [Test]
        public void Cards_SayWhatIsAtRiskAndWhatToDo()
        {
            Simulation sim = Situations.Flood();
            ViewContext ctx = ViewKit2.Context(sim);
            var waiting = EventRules.State(sim).Waiting;
            SheetVm flood = EventSheet.Card(ctx, waiting[waiting.Count - 2].Id);
            Assert.That(flood.Title, Is.EqualTo("The river may flood"));
            Assert.That(flood.Amber, Is.True);
            Assert.That(flood.Lines.First().Label, Does.Contain("family").Or.Contain("families"));
            Assert.That(flood.Lines.Select(l => l.Label), Has.Some.StartsWith("The embankment stands"));
            SheetVm recession = EventSheet.Card(ctx, waiting[waiting.Count - 1].Id);
            Assert.That(recession.Lines.Count(l => l.Action != null), Is.EqualTo(1));
            Assert.That(recession.Lines.First().Label, Does.Contain("8%"));
        }

        [Test]
        public void EmbankmentSheet_SaysWhatItProtects()
        {
            Simulation sim = Situations.Flood();
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm vm = FieldSheets.ForTile(ctx, sim.Config.Game.Town.Embankment.Tile);
            Assert.That(vm.Title, Is.EqualTo("River embankment"));
            Assert.That(vm.Lines.Single(l => l.Label == "A flood then takes").Value, Is.EqualTo("a quarter of each loss"));
            Assert.That(vm.Actions.Select(a => a.Id), Has.Member("budget"));
        }

        [Test]
        public void Map_DrawsTheEmbankmentWithNoProtestOn()
        {
            Simulation sim = Situations.Flood();
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.EmbankmentTile, Is.EqualTo(sim.Config.Game.Town.Embankment.Tile));
            Assert.That(map.EmbankmentStage, Is.EqualTo(2), "Situations.Flood has it standing");
            Assert.That(map.Banks, Is.Not.Empty);
        }

        [Test]
        public void CoverageOverlay_MarksTheLowGround()
        {
            Simulation sim = Situations.Flood();
            OverlayVm vm = OverlayView.Build(ViewKit2.Context(sim), OverlayKind.Coverage);
            Assert.That(vm.Plain, Is.Not.Empty);
            Assert.That(vm.Plain, Does.Not.Contain(84), "your home field stays dry");
        }
    }
}
