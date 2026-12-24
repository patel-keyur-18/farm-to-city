using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.People;
using Sim.Core.Town;
using Sim.View.Views;
using U = Sim.View.Tests.UpgradeViewTests;

namespace Sim.View.Tests
{
    /// <summary>US-303 (spec 037 §7, Preview 5): the house flat by flat, the away rows, the divide and join card, the Build a home sheet, and every number's Why?.</summary>
    public class FlatViewTests
    {
        private static void Finish(Simulation sim, long id)
        {
            for (int i = 0; i < 400 && UpgradeRules.Underway(sim, id) != null; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * 3600);
            Assert.That(UpgradeRules.Underway(sim, id), Is.Null);
        }

        [Test]
        public void Upgrade_Move_Out_Flats_And_Join()
        {
            Simulation sim = U.Township();
            Building b = U.TheHouse(sim, "1.20", out Household x, out int tile);
            Assert.That(sim.Execute(new UpgradeHouse(sim.State.Clock.SimTime, b.Id)).Accepted, Is.True);
            for (int i = 0; i < 100 && !x.Away; i++) sim.AdvanceTo(sim.State.Clock.SimTime + 6 * 3600); // they leave when the masons really start
            SheetVm vm = U.Acre(sim, tile);
            Assert.That(vm.Lines.Any(l => l.Value != null && l.Value.StartsWith("With relatives")), Is.True, string.Join(" | ", vm.Lines.Select(l => l.Label + ": " + l.Value)));
            U.AssertWhys(sim, vm);
            U.AssertWhys(sim, HouseholdSheet.Build(ViewKit2.Context(sim), x.Id));

            Finish(sim, b.Id);
            Assert.That(sim.State.Chronicle.Entries.FindAll(e => e.Kind == Sim.Core.Definitions.ChronicleKind.FirstFlats).Count, Is.EqualTo(1)); // the first flats are let, once
            vm = U.Acre(sim, tile);
            Assert.That(vm.Lines.Select(l => l.Label), Does.Contain("Ground floor 1").And.Contain("Ground floor 2").And.Contain("First floor 1").And.Contain("First floor 2").And.Contain("Terrace"));
            Assert.That(vm.Lines.Single(l => l.Label == "Ground floor 1").Action.Opens.Value.Kind, Is.EqualTo("Household"));
            Assert.That(vm.Lines.Single(l => l.Label == "First floor 2").Value, Does.StartWith("Empty"));
            U.AssertWhys(sim, vm);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).Buildings.Single(v => v.Id == b.Id).Flats, Is.True);

            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm join = ConfirmCards.For(ctx, new SetHouseLayout(ctx.Now, b.Id, HouseLayout.OneFamily));
            Assert.That(join.Title, Is.EqualTo("Join into one house?"));
            Assert.That(join.Warning, Does.Contain("whole house"));
            Assert.That(join.Rows.Last().Label, Is.EqualTo("Cash after"));

            Assert.That(sim.Execute(new SetHouseLayout(ctx.Now, b.Id, HouseLayout.OneFamily)).Accepted, Is.True);
            Finish(sim, b.Id);
            ctx = ViewKit2.Context(sim);
            ConfirmCardVm divide = ConfirmCards.For(ctx, new SetHouseLayout(ctx.Now, b.Id, HouseLayout.Flats));
            Assert.That(divide.Title, Is.EqualTo("Divide into four flats?"));
            Assert.That(divide.Warning, Does.Contain("ground floor 1"));
        }

        [Test]
        public void Build_A_Home_Rows_And_Reason()
        {
            Simulation sim = U.Township();
            int tile = U.WaterTile(sim, "1.20");
            Parcel parcel = sim.State.Land.Parcels[sim.State.Land.Tiles[tile].ParcelId];
            parcel.InPlan = true;
            parcel.Zone = (int)Zone.Residential;
            Assert.That(FlatViews.Chooses(sim), Is.True);
            SheetVm vm = FlatViews.Build(ViewKit2.Context(sim), tile);
            Assert.That(vm.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Family house", "Pucca, four flats", "Pucca, one family", "Pucca, shop-house" }));
            Assert.That(vm.Lines.All(l => l.Action != null), Is.True);
            U.AssertWhys(sim, vm);
            ViewContext ctx = ViewKit2.Context(sim);
            ConfirmCardVm card = ConfirmCards.For(ctx, vm.Lines.Single(l => l.Label == "Pucca, four flats").Action.Create(ctx.Now));
            Assert.That(card, Is.Not.Null, vm.Lines[1].Action.DisabledReason);
            Assert.That(card.Title, Is.EqualTo("Build a pucca house of four flats?"));
            Assert.That(card.Rows.Any(r => r.Value.Contains(ctx.Fmt.Coins(ConstructionRules.Quote(sim, UpgradeDef.New, BuildProject.Yours, 1).Materials))), Is.True); // the pucca house's materials, not a kutcha one's
            sim.State.Township.LandValues[tile] = Sim.Core.Maths.Fixed.Parse("1.00");
            LineVm low = FlatViews.Build(ViewKit2.Context(sim), tile).Lines.Single(l => l.Label == "Pucca, four flats");
            Assert.That((low.Action.Enabled, low.Action.DisabledReason), Is.EqualTo((false, "Land value 100% of the 115% needed")));
        }
    }
}
