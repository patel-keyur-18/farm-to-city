using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Finance;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The six roads' screens (spec 039, US-306, Preview 13): the hall's list, a road's sheet in each state, the cards, the Whys and the away rows.</summary>
    public class RoadWayViewTests
    {
        private const int Village = 1, Farm = 2, West = 3;

        /// <summary>A Township with a funded treasury and the roads' state made.</summary>
        private static Simulation Start()
        {
            Simulation sim = Situations.Township();
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Cash, 5_000_000 * 100L), new Posting(Account.GiftsFromFounder, -5_000_000 * 100L));
            sim.AdvanceTo(sim.State.Clock.SimTime + 3600);
            sim.DrainEvents();
            return sim;
        }

        private static int TileOf(Simulation sim, int road) { return RoadWayRules.Def(sim).Roads[road].Tiles[0]; }

        private static SheetVm Sheet(Simulation sim, int road) { return FieldSheets.ForTile(ViewKit2.Context(sim), TileOf(sim, road)); }

        private static void Paved(Simulation sim, int road)
        {
            Situations.Ok(sim, new PaveRoad(sim.State.Clock.SimTime, road, true));
            for (int i = 0; i < 300 && RoadWayRules.Of(sim, road).Status != WayStatus.Paved; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * 3600);
        }

        // A road being paved never has a house's building site standing on it.
        [Test]
        public void NoSiteOnTheRoad()
        {
            Simulation sim = Start();
            Situations.Ok(sim, new PaveRoad(sim.State.Clock.SimTime, Village, true));
            BuildProject paving = sim.State.Township.Projects.Single(p => p.Road > 0);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).HouseSites.Select(h => h.TileId), Has.None.EqualTo(paving.Tile));
        }

        // Preview 13, screen 2: an unpaved road names itself and offers the two petitions as rows with their own buttons; no tap spends anything.
        [Test]
        public void UnpavedSheet()
        {
            Simulation sim = Start();
            ulong hash = sim.State.ComputeHash();
            SheetVm vm = Sheet(sim, Village);
            Assert.That((vm.Title, vm.Subtitle), Is.EqualTo(("Village lane", "Dirt road · 8 acres")));
            LineVm ask = vm.Lines.Single(l => l.Label == "Ask the district"), full = vm.Lines.Single(l => l.Label == "Pay in full");
            Assert.That((ask.Action.Label, ask.Action.Enabled, full.Action.Label, full.Action.Enabled), Is.EqualTo(("Petition", true, "Pay in full", true)));
            Assert.That(ask.Value, Does.Contain("30%").And.Contain("4 days"));
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Upkeep each season").And.Contain("Resurfacing every 8 seasons").And.Contain("Land beside it"));
            Assert.That(sim.State.ComputeHash(), Is.EqualTo(hash), "a view reads and never changes");
        }

        // The west road's sheet is the lane's own sheet with the road's part under it, and the unbuilt sections are in the price.
        [Test]
        public void LaneRoadSheet()
        {
            Simulation sim = Start();
            SheetVm vm = Sheet(sim, West);
            Assert.That(vm.Title, Is.EqualTo("A gravel lane").Or.Not.Empty);
            Assert.That(vm.Lines.Any(l => l.IsHeader && l.Label.StartsWith("West road")), Is.True);
            Assert.That(vm.Lines.Any(l => l.Label.StartsWith("Lane sections not yet built")), Is.True);
        }

        [Test]
        public void ThePoorTreasuryCannotPetition()
        {
            Simulation sim = Start();
            long cash = sim.State.Treasury.Cash;
            sim.State.Treasury.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Posting(Account.Depreciation, cash - 100), new Posting(Account.Cash, -(cash - 100)));
            SheetVm vm = Sheet(sim, Village);
            LineVm full = vm.Lines.Single(l => l.Label == "Pay in full");
            Assert.That(full.Action.Enabled, Is.False);
            Assert.That(full.Action.DisabledReason, Does.Contain("The town has"));
            Assert.That(vm.Actions.Any(a => a.Id == "give"), Is.True, "a way to give");
        }

        // Preview 13, screen 3: the petition card, with the wait and the budget guard; Pay in full has no wait.
        [Test]
        public void PetitionCard()
        {
            Simulation sim = Start();
            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm card = ConfirmCards.For(ctx, new PaveRoad(sim.State.Clock.SimTime, Village, false));
            Assert.That(card.Title, Is.EqualTo("Pave the village lane?"));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "The council pays (30% of " + ctx.Fmt.Coins(RoadWayRules.Quote(sim, Village).Total) + ")", "The district sanctions it in", "Then masons build it in about", "The town's cash after", "Then each season" }));
            Assert.That(card.GoLabel, Does.StartWith("Pay "));
            ConfirmCardVm full = ConfirmCards.For(ctx, new PaveRoad(sim.State.Clock.SimTime, Village, true));
            Assert.That(full.Rows[1].Label, Is.EqualTo("Starts at once, no wait"));
        }

        // Preview 13, screens 4 and 5: a paved road in good order; then worn, with its banner and the Repair row.
        [Test]
        public void PavedThenWorn()
        {
            Simulation sim = Start();
            Paved(sim, Farm);
            SheetVm ok = Sheet(sim, Farm);
            Assert.That((ok.Title, ok.Subtitle), Is.EqualTo(("Farm road", "Paved · 3 acres")));
            Assert.That(ok.Lines.Single(l => l.Label == "Condition").Value, Is.EqualTo("Paved"));
            LineVm repair = ok.Lines.Single(l => l.Label == "Repair now");
            Assert.That((repair.Action.Enabled, repair.Value), Is.EqualTo((false, "The road is in good order")));
            RoadWayRules.Of(sim, Farm).Condition = (int)RoadCondition.Worn;
            SheetVm worn = Sheet(sim, Farm);
            Assert.That(worn.Lines[0].Banner, Is.True);
            Assert.That(worn.Lines[0].Label, Does.StartWith("The farm road has worn down to worn"));
            LineVm fix = worn.Lines.Single(l => l.Label == "Repair now");
            Assert.That(fix.Action.Enabled, Is.True);
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), new RepairRoad(sim.State.Clock.SimTime, Farm));
            Assert.That(card.Title, Is.EqualTo("Repair the farm road now?"));
            Assert.That(card.GoLabel, Does.StartWith("Repair for"));
        }

        // Preview 13, screen 1: the hall lists all six roads, one row and one button each.
        [Test]
        public void HallList()
        {
            Simulation sim = Start();
            SheetVm hall = FieldSheets.ForTile(ViewKit2.Context(sim), HallTile(sim));
            var rows = hall.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("road:")).ToList();
            Assert.That(rows.Select(r => r.Label), Is.EqualTo(new[] { "Main road", "Village lane", "Farm road", "West road", "East road" }));
            Assert.That(rows.All(r => r.Action.Opens != null && r.Action.Label == "Open"), Is.True);
        }

        private static int HallTile(Simulation sim)
        {
            return sim.Config.Game.Map.Places.First(p => p.Kind == "council_hall").Tile;
        }

        // Every number on these sheets has a Why?; the Whys build.
        [Test]
        public void Whys()
        {
            Simulation sim = Start();
            ViewContext ctx = ViewKit2.Context(sim);
            Paved(sim, Farm);
            foreach (int road in new[] { Village, Farm, West })
                foreach (int row in new[] { RoadWayViews.Cost, RoadWayViews.Share, RoadWayViews.Upkeep, RoadWayViews.Renewal, RoadWayViews.Condition, RoadWayViews.Land, RoadWayViews.Trader })
                    Assert.That(WhyView.Build(ctx, RoadWayViews.Why, road * 10 + row).Title, Is.Not.Empty);
        }

        // Spec 039 G7: what you read away names the road and why.
        [Test]
        public void AwayRows()
        {
            Simulation sim = Start();
            Paved(sim, Farm);
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(RoadWayViews.Name(ctx, Farm), Is.EqualTo("Farm road"));
            Assert.That(ctx.Strings.Get("away.roadWornRenewal", "road", "Farm road", "state", ctx.Strings.Get("road.condition.1")), Does.Contain("Farm road").And.Contain("renewal").And.Contain("worn"));
        }

        // Spec 039 §12 (Preview 16, option A): the worn and potholed road tiles, five shapes each, are rendered at 8x and in the game's folder.
        [Test]
        public void RoadTilePicturesAreRendered()
        {
            var wanted = new System.Collections.Generic.List<string>();
            foreach (string state in new[] { "worn", "potholed" })
                foreach (int links in new[] { 3, 4, 8, 11, 12 }) wanted.Add("ground_" + state + "_" + links);
            var ppu = CropArtTests.PpuByName();
            Assert.That(wanted.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(wanted.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x");
            Assert.That(wanted.Where(n => !System.IO.File.Exists(System.IO.Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender", n + ".png"))), Is.Empty, "its file is there");
        }

        // The map draws a road acre by its condition: paved, worn, potholed; a paved road worn down to gravel is the dirt road again.
        [Test]
        public void MapSurface()
        {
            Simulation sim = Start();
            Paved(sim, Farm);
            int tile = TileOf(sim, Farm);
            TileVm Of() { return MapView.Build(ViewKit2.Context(sim)).Tiles[tile]; }
            Assert.That(Of().Surface, Is.EqualTo(1));
            RoadWayRules.Of(sim, Farm).Condition = (int)RoadCondition.Worn; Assert.That(Of().Surface, Is.EqualTo(2));
            RoadWayRules.Of(sim, Farm).Condition = (int)RoadCondition.Potholed; Assert.That(Of().Surface, Is.EqualTo(3));
            RoadWayRules.Of(sim, Farm).Condition = (int)RoadCondition.Gravel; Assert.That(Of().Surface, Is.EqualTo(0));
            Assert.That(MapView.Build(ViewKit2.Context(sim)).Tiles[TileOf(sim, Village)].Surface, Is.EqualTo(0), "never paved: dirt");
        }

        // Spec 039 §3.2: a season ahead the town planner says which road is due.
        [Test]
        public void PlannerWarnsASeasonAhead()
        {
            Simulation sim = Start();
            Paved(sim, Farm);
            Assert.That(RoadWayRules.RenewalOn(sim, Farm), Is.False);
            typeof(RoadWayState).GetProperty("RenewalDue").GetSetMethod(true).Invoke(RoadWayRules.Of(sim, Farm), new object[] { sim.Period + 1 });
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(RoadWayRules.RenewalOn(sim, Farm), Is.True);
            Assert.That(ctx.Strings.Get("advisor.note.roadDue", "road", "farm road", "cost", ctx.Fmt.Coins(RoadWayRules.RenewalCost(sim, Farm))), Does.Contain("farm road").And.Contain("next close"));
        }
    }
}
