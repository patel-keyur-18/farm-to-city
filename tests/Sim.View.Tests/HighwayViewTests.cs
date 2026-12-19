using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The highway junction on screen (spec 040 §3.5, §7, Preview 31, AC-8, AC-15): the hall's row, the sheet in each state, the build card, the away row, the trader's price *Why?* and the map's landmarks.</summary>
    public class HighwayViewTests
    {
        private static long Now(Simulation sim) { return sim.State.Clock.SimTime; }

        /// <summary>A Town with the link road built, the main road paved and money in the treasury.</summary>
        private static Simulation Town(long coins = 600_000)
        {
            Simulation sim = Situations.Estate();
            sim.State.Township.Road.Status = RoadStatus.Built;
            RoadWayRules.Mend(sim);
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, coins * 100), new Posting(Account.GiftsFromFounder, -coins * 100));
            return sim;
        }

        private static SheetVm Sheet(Simulation sim) { return FieldSheets.ForTile(ViewKit2.Context(sim), HighwayRules.Def(sim).Tile); }

        [Test]
        public void OfferedSheetAndCard()
        {
            Simulation sim = Town();
            SheetVm vm = Sheet(sim);
            Assert.That(vm.Title, Is.EqualTo("Highway junction"));
            var labels = vm.Lines.Select(l => l.Label).ToList();
            Assert.That(labels, Does.Contain("The council's share").And.Contain("Carting to the trader").And.Contain("This also earns you").And.Contain("Terminal fees to the town").And.Contain("Town money"));
            foreach (LineVm l in vm.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
            ActionVm build = vm.Lines.Where(l => l.Action != null && l.Action.Id == "commission").Select(l => l.Action).Concat(vm.Actions.Where(x => x.Id == "commission")).First();
            Assert.That(build.Enabled, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), build.Create(Now(sim)));
            Assert.That(card.Title, Is.EqualTo("Build the highway junction?"));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("The council pays").And.Contain("The town will hold").And.Contain("The trader's carting").And.Contain("This also earns you").And.Contain("The town earns"));
            Assert.That(card.Warning, Does.StartWith("The district starts at once"));
            foreach (var r in card.Rows) Assert.That(r.Label + r.Value, Does.Not.Contain("{").And.Not.Contain("highway."));
        }

        [Test]
        public void HallRowNeedsThePavedMainRoad()
        {
            Simulation sim = Situations.Estate();
            sim.State.Treasury.Ledger.Post(Now(sim), sim.Period, "test", "test", new Posting(Account.Cash, 600_000_00), new Posting(Account.GiftsFromFounder, -600_000_00));
            SheetVm no = Sheet(sim);
            Assert.That(no.Lines.Select(l => l.Label), Does.Contain("The main road must be paved before the highway can meet it."));
            Assert.That(no.Actions.Any(a => a.Id == "commission" && !a.Enabled), Is.True);
            Simulation ok = Town();
            Assert.That(ok.Execute(new CommissionWorks(Now(ok), "highway_junction")).Accepted, Is.True);
            sim = ok;
            SheetVm building = Sheet(sim);
            Assert.That(building.Lines.Select(l => l.Label), Does.Contain("Status"));
            Assert.That(building.Lines.Any(l => l.Meter >= 0), Is.True, "a progress bar while it is built");
            sim.AdvanceTo(Now(sim) + 9 * 86400);
            SheetVm built = Sheet(sim);
            Assert.That(built.Subtitle, Is.EqualTo("Open · the highway tier"));
            Assert.That(built.Lines.Select(l => l.Value), Does.Contain("Open"));
            foreach (LineVm l in built.Lines.Where(l => l.WhyKey != null)) WhyTests.AssertWords(l.Label, WhyView.Build(ViewKit2.Context(sim), l.WhyKey, l.WhyId));
        }

        [Test]
        public void TraderWhyAwayRowAndLandmarks()
        {
            Simulation sim = Town();
            Assert.That(sim.Execute(new CommissionWorks(Now(sim), "highway_junction")).Accepted, Is.True);
            sim.DrainEvents();
            sim.AdvanceTo(Now(sim) + 9 * 86400);
            var events = sim.DrainEvents();
            Assert.That(events.OfType<Sim.Core.Events.HighwayOpened>().Count(), Is.EqualTo(1));
            ViewContext ctx = ViewKit2.Context(sim);
            MapVm map = MapView.Build(ctx);
            Assert.That(map.Tiles.Single(t => t.Id == HighwayRules.Def(sim).Tile).Landmark, Is.EqualTo("highway_gantry"));
            Assert.That(map.Tiles.Single(t => t.Id == HighwayRules.Def(sim).TerminalTile).Landmark, Is.EqualTo("highway_terminal"));
            Assert.That(map.Tiles.Count(t => t.Landmark != null), Is.EqualTo(2));
            // The main road's last acre points at the junction.
            SheetVm road = FieldSheets.ForTile(ctx, HighwayRules.Def(sim).TerminalTile);
            Assert.That(road.Lines.Select(l => l.Label), Does.Contain("Highway junction"));
            // The hall lists it.
            SheetVm hallSheet = FieldSheets.ForTile(ctx, sim.Config.Game.Map.Places.First(p => p.Kind == "council_hall").Tile);
            Assert.That(hallSheet.Lines.Select(l => l.Label), Does.Contain("Highway"));
        }

        [Test]
        public void UnbuiltTownHasNoLandmarks()
        {
            Simulation sim = Town();
            Assert.That(MapView.Build(ViewKit2.Context(sim)).Tiles.Count(t => t.Landmark != null), Is.Zero);
        }
    }
}
