using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Farm;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-327, Preview 56: the yard's sheet tells what the store, the well and the beds are doing, each with one button there.</summary>
    public class YardViewTests
    {
        private static SheetVm Yard(Simulation sim)
        {
            int yard = sim.State.Land.Tiles.First(t => t.Terrain == Terrain.Yard && sim.State.Land.Parcels[t.ParcelId].Owned).Id;
            return FieldSheets.ForTile(ViewKit2.Context(sim), yard);
        }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        [Test]
        public void Rows_StoreWellAndBeds_EachWithAButtonAndAWhy()
        {
            Simulation sim = ViewKit.NewGame();
            SheetVm vm = Yard(sim);
            Assert.That(vm.Lines.Select(l => l.Label), Is.EqualTo(new[] { "Your store", "The well", "Bed 1", "Bed 2" }));
            Assert.That(vm.Actions, Is.Empty, "the store's row has its own button");
            Assert.That(vm.Lines.All(l => l.Action != null && l.WhyKey != null), Is.True);
            Assert.That(Row(vm, "Your store").Value, Does.Match("^.+ of .+$"));
            Assert.That(Row(vm, "Your store").Action.Opens.Value, Is.EqualTo(new SheetRequest("Store", 0)));
            Assert.That(Row(vm, "The well").Value, Is.EqualTo("Waters 2 fields by bucket"));
            Assert.That(Row(vm, "The well").Action.Opens.Value, Is.EqualTo(new SheetRequest("ShowTile", sim.Config.Game.Land.WellTiles[0])));
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(WhyView.Build(ctx, Row(vm, "The well").WhyKey, Row(vm, "The well").WhyId).Rows, Is.Not.Empty);
            Assert.That(Row(vm, "Bed 1").Value, Is.EqualTo("Empty"));
            Assert.That((Row(vm, "Bed 1").Action.Label, Row(vm, "Bed 1").Action.Opens.Value), Is.EqualTo(("Sow", new SheetRequest("Bed", sim.State.Farm.Beds[0].Id))));
        }

        [Test]
        public void AReadyBed_IsPickedFromTheYard()
        {
            Simulation sim = ViewKit.NewGame();
            GardenBed bed = sim.State.Farm.Beds[0];
            GardenCropDef crop = sim.Config.Game.Farm.GardenCrops[0];
            Assert.That(sim.Execute(new SowGarden(sim.State.Clock.SimTime, bed.Id, crop.Id)).Accepted, Is.True);
            LineVm growing = Row(Yard(sim), "Bed 1");
            Assert.That(growing.Value, Does.Contain(" · ready in "));
            Assert.That(growing.Action.Label, Is.EqualTo("See"));

            sim.AdvanceTo(sim.State.Clock.SimTime + crop.GrowthMinutes * 60L + 3600);
            LineVm ready = Row(Yard(sim), "Bed 1");
            Assert.That(ready.Value, Does.EndWith(" · ready"));
            Assert.That(ready.Action.Label, Does.StartWith("Pick "));
            Assert.That(sim.Execute(ready.Action.Create(sim.State.Clock.SimTime)).Accepted, Is.True);
            Assert.That(Row(Yard(sim), "Bed 1").Value, Is.EqualTo("Empty"));
        }

        [Test]
        public void APumpOnTheWell_IsSaidInstead()
        {
            Simulation sim = ViewKit.NewGame(edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "hamlet") sim.State.Era.Current = i;
            Assert.That(sim.Execute(new InstallPump(sim.State.Clock.SimTime)).Accepted, Is.True);
            int n = sim.State.Irrigation.PumpAcres.Count;
            Assert.That(Row(Yard(sim), "The well").Value, Is.EqualTo(n == 1 ? "Its pump waters 1 field" : "Its pump waters " + n + " fields"));
        }

        [Test]
        public void AFullStore_SaysSo_AndGreysThePick()
        {
            Simulation sim = ViewKit.NewGame();
            GardenCropDef crop = sim.Config.Game.Farm.GardenCrops[0];
            Assert.That(sim.Execute(new SowGarden(sim.State.Clock.SimTime, sim.State.Farm.Beds[0].Id, crop.Id)).Accepted, Is.True);
            sim.AdvanceTo(sim.State.Clock.SimTime + crop.GrowthMinutes * 60L + 3600);
            sim.State.Market.Stock[sim.Config.Game.Market.IndexOf("wheat")] += Sim.Core.Market.Store.CapacityGrams(sim);
            SheetVm vm = Yard(sim);
            Assert.That(Row(vm, "Your store").Note, Is.EqualTo("No room: a harvest waits where it is."));
            LineVm ready = Row(vm, "Bed 1");
            Assert.That(ready.Action.Enabled, Is.False);
            Assert.That(ready.Action.DisabledReason, Is.Not.Empty);
            TestContext.Progress.WriteLine(ready.Action.DisabledReason);
        }
    }
}
