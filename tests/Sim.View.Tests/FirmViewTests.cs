using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-305 (spec 038 §3.4, §3.5, Previews 11 and 12): the construction firm's market, plan, sheet, settings, card line, and Build to sell.</summary>
    public class FirmViewTests
    {
        private static int Type(Simulation sim) { return sim.Config.Game.Businesses.IndexOfType("construction_firm"); }

        [Test]
        public void ResearchHasRatesAndSizeRows()
        {
            Simulation sim = Situations.Estate();
            SheetVm vm = BusinessResearchSheet.Build(ViewKit2.Context(sim), Type(sim));
            Assert.That(vm.Actions, Is.Empty, "the sizes are rows with their own buttons");
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("A mason-day on your own builds").And.Contain("The town's builders pay the firm"));
            LineVm[] sizes = vm.Lines.Where(l => l.Action != null && l.Action.Id.StartsWith("plan:")).ToArray();
            Assert.That(sizes.Select(l => l.Label), Is.EqualTo(new[] { "Small · 6 workers", "Medium · 12 workers", "Large · 20 workers" }));
            Assert.That(sizes[0].Value, Does.Contain("240 mason-days a season"));
        }

        [Test]
        public void PlanSplitsBuildersAndOutsideWork()
        {
            Simulation sim = Situations.Estate();
            SheetVm vm = BusinessPlanSheet.Build(ViewKit2.Context(sim), Type(sim), false, false, 0);
            Assert.That(vm.Title, Is.EqualTo("A small construction firm: the plan"));
            string[] labels = vm.Lines.Select(l => l.Label).ToArray();
            Assert.That(labels.Any(l => l.StartsWith("The town's builders · ")), Is.True);
            Assert.That(labels.Any(l => l.StartsWith("Outside contracts · ")), Is.True);
            Assert.That(labels, Does.Contain("Crew of 5"));
            Assert.That(labels.Any(l => l.Contains("kg")), Is.False, "no grain rows");
        }

        [Test]
        public void TodayShowsThePool()
        {
            Simulation sim = Situations.Firm();
            Business b = sim.State.Businesses.Businesses.Last();
            SheetVm vm = BusinessSheet.Build(ViewKit2.Context(sim), b.Id);
            Assert.That(vm.Title, Is.EqualTo("Construction firm · small"));
            Assert.That(vm.Lines.Single(l => l.Label == "Mason-days left this season").Value, Is.EqualTo("240 of 240"));
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Where this season's mason-days went").And.Contain("Last season"));
        }

        [Test]
        public void SettingsHaveOnlySizeAndTheUsualRows()
        {
            Simulation sim = Situations.Firm();
            Business b = sim.State.Businesses.Businesses.Last();
            SheetVm vm = BusinessSheet.Build(ViewKit2.Context(sim), b.Id, "settings");
            LineVm size = vm.Lines.Single(l => l.Label == "Size");
            Assert.That(size.Value, Is.EqualTo("Small: 6 workers, 240 mason-days a season"));
            Assert.That(size.Action.Label, Is.EqualTo("Make larger"));
            Assert.That(vm.Lines.Any(l => l.Label.StartsWith("Today's split")), Is.False);
        }

        // G16: one line about the firm on a build card, in every state.
        [Test]
        public void CardLineSaysWhatTheFirmDoes()
        {
            Simulation sim = Situations.Firm();
            ViewContext ctx = ViewKit2.Context(sim);
            Business b = sim.State.Businesses.Businesses.Last();
            (string Label, string Value) line = FirmSheets.CardLine(ctx, ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1)).Value;
            Assert.That(line.Label, Is.EqualTo("Your construction firm"));
            Assert.That(line.Value, Does.StartWith("builds this · 800 coins a mason-day"));
            b.Firm.PoolLeft = 12;
            Assert.That(FirmSheets.CardLine(ctx, ConstructionRules.Quote(sim, "family_house", BuildProject.Yours, 1)).Value.Value, Is.EqualTo("12 of 20 mason-days left: townspeople masons build it"));
            Assert.That(FirmSheets.CardLine(ctx, ConstructionRules.Quote(sim, "family_house", BuildProject.Town, 1)), Is.Null, "the council's works never show it");
        }

        [Test]
        public void BuildAHomeOffersBuildToSellWithAnOpenFirm()
        {
            Simulation sim = Situations.Firm();
            int tile = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("e1")].Tiles[0];
            SheetVm vm = FlatViews.Build(ViewKit2.Context(sim), tile);
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Family house, to sell").And.Contain("Families waiting for a home now"));
            LineVm row = vm.Lines.Single(l => l.Label == "Family house, to sell");
            Assert.That(row.Action.Label, Is.EqualTo("Build to sell"));
            Assert.That(vm.Actions, Is.Empty, "rows with their own buttons: no bottom button");
            // Without a firm the section is not there.
            Simulation none = Situations.Estate();
            Assert.That(none.State.Businesses.Businesses.Any(x => x.Firm != null), Is.False);
        }

        [Test]
        public void BuildToSellCardAndHouseRow()
        {
            Simulation sim = Situations.Firm();
            ViewContext ctx = ViewKit2.Context(sim);
            int tile = sim.Config.Game.Map.Parcels[sim.Config.Game.Map.IndexOfParcel("e1")].Tiles[0];
            ConfirmCardVm card = ConfirmCards.For(ctx, new BuildToSell(sim.State.Clock.SimTime, tile));
            Assert.That(card.Title, Is.EqualTo("Build a house to sell?"));
            Assert.That(card.Rows.Select(r => r.Label), Is.EqualTo(new[] { "Families waiting for a home now", "Your construction firm", "It costs you", "The land you give up", "It fetches about", "Cash after" }));
            Situations.Ok(sim, new BuildToSell(sim.State.Clock.SimTime, tile));
            for (int h = 0; h < 120 && !sim.State.Land.Buildings.Any(x => x.TileId == tile && x.ForSale); h++) sim.AdvanceTo(sim.State.Clock.SimTime + 3600); // until the firm has built it (and before a close could sell it)
            Building b = sim.State.Land.Buildings.Last(x => x.TileId == tile);
            Assert.That(b.ForSale, Is.True);
            SheetVm home = HomesteadSheet.Build(ViewKit2.Context(sim), sim.State.Land.Tiles[tile]);
            LineVm row = home.Lines.First(l => l.Action != null && l.Action.Id == "letToSell:" + b.Id);
            Assert.That(row.Note, Does.StartWith("For sale"));
            Assert.That(row.Action.Label, Is.EqualTo("Let it instead"));
        }
    }
}
