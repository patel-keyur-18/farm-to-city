using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Definitions;
using Sim.Core.Land;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-324 (spec 037 §3.5, Preview 51): a shop-house's choice, its shop rows, opening or moving your shop there.</summary>
    public class ShopHouseViewTests
    {
        private static void Ok(Simulation sim, Command c) { Assert.That(sim.Execute(c).Accepted, Is.True, c.GetType().Name + " " + sim.Preview(c).Reason); }

        private static Simulation Township()
        {
            Simulation sim = Situations.Township();
            Situations.SetCash(sim, 20_000_000_00);
            return sim;
        }

        /// <summary>A pucca one-family house of yours on an acre fronting a road (or not).</summary>
        private static Building House(Simulation sim, bool front, HouseLayout layout = HouseLayout.OneFamily)
        {
            Tile t = sim.State.Land.Tiles.First(x => x.Terrain == Terrain.Farm && ShopHouseRules.RoadFront(sim, x.Id) == front && sim.State.Farm.CropOn(x.Id) == null
                && BusinessRules.On(sim, x.Id) == null && Sim.Core.People.HouseRules.HousesOn(sim, x.Id) == 0);
            sim.State.Land.Parcels[t.ParcelId].GetType().GetProperty("Owned").SetValue(sim.State.Land.Parcels[t.ParcelId], true);
            var b = new Building();
            typeof(Building).GetProperty("Id").SetValue(b, sim.State.Land.Buildings.Max(x => x.Id) + 1);
            typeof(Building).GetProperty("Def").SetValue(b, sim.Config.Game.Population.House);
            typeof(Building).GetProperty("TileId").SetValue(b, t.Id);
            typeof(Building).GetProperty("Cost").SetValue(b, 6_000_000L);
            typeof(Building).GetProperty("Pucca").SetValue(b, true);
            typeof(Building).GetProperty("Layout").SetValue(b, layout);
            sim.State.Land.Buildings.Add(b);
            return b;
        }

        private static SheetVm Sheet(Simulation sim, Building b) { return FieldSheets.ForTile(ViewKit2.Context(sim), b.TileId); }

        private static LineVm Row(SheetVm vm, string label) { return vm.Lines.Single(l => l.Label == label); }

        // Spec 037 §12: the shutter up while a shop trades there by day, down at night or empty.
        [Test]
        public void MapShutter()
        {
            Simulation sim = Township();
            Building h = House(sim, true, HouseLayout.ShopHouse);
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400 + 1) * 86_400 + 12 * 3600);
            ShopShutter Shutter() { return MapView.Build(ViewKit2.Context(sim)).Buildings.Single(x => x.Id == h.Id).Shop; }
            Assert.That(Shutter(), Is.EqualTo(ShopShutter.Shut), "empty");
            typeof(Building).GetProperty("ShopRent").SetValue(h, 10_000_00L);
            Assert.That(Shutter(), Is.EqualTo(ShopShutter.Open), "let, at midday");
            sim.AdvanceTo((sim.State.Clock.SimTime / 86_400) * 86_400 + 22 * 3600);
            Assert.That(Shutter(), Is.EqualTo(ShopShutter.Shut), "at night");
        }

        [Test]
        public void MakeItPucca_ShopHouseNeedsARoad()
        {
            Simulation sim = Township();
            Building off = House(sim, false), on = House(sim, true);
            typeof(Building).GetProperty("Pucca").SetValue(off, false);
            typeof(Building).GetProperty("Pucca").SetValue(on, false);
            LineVm a = Row(FlatViews.Make(ViewKit2.Context(sim), off.Id), "Shop-house"), b = Row(FlatViews.Make(ViewKit2.Context(sim), on.Id), "Shop-house");
            Assert.That(a.Action.Enabled, Is.False);
            Assert.That(a.Action.DisabledReason, Does.Contain("road in front"));
            Assert.That(b.Value, Does.StartWith("A shop below, two flats above"));
        }

        [Test]
        public void HouseSheet_ShopRows_OpenLetAndLet()
        {
            Simulation sim = Township();
            Building h = House(sim, true, HouseLayout.ShopHouse);
            SheetVm vm = Sheet(sim, h);
            Assert.That(vm.Lines.Any(l => l.IsHeader && l.Label == "Shop"), Is.True);
            Assert.That(Row(vm, "Open your own shop here").Action.Label, Is.EqualTo("Open"));
            LineVm let = Row(vm, "Let it to a shopkeeper");
            Assert.That(let.Action.Label, Is.EqualTo("Let"));
            Assert.That(let.WhyKey, Is.Not.Null);
            Assert.That(WhyView.Build(ViewKit2.Context(sim), let.WhyKey, let.WhyId).Rows, Is.Not.Empty);
            Ok(sim, let.Action.Create(sim.State.Clock.SimTime));
            Assert.That(Row(Sheet(sim, h), "Waiting for a shopkeeper").Action.Label, Is.EqualTo("Take back"));

            typeof(Building).GetProperty("ShopOffered").SetValue(h, false);
            typeof(Building).GetProperty("ShopRent").SetValue(h, 10_593_00L);
            typeof(Building).GetProperty("ShopTrade").SetValue(h, 2);
            typeof(Building).GetProperty("ShopLeaseStart").SetValue(h, Sim.Core.People.LeaseRules.Season(sim));
            LineVm row = Row(Sheet(sim, h), "Cloth shop");
            Assert.That(row.Value, Does.Contain("10,593").And.Contain("lease 1 of 4"));
            Assert.That(row.Action.Label, Is.EqualTo("End lease"));
        }

        [Test]
        public void OneFamilyPuccaOnARoad_ConvertsStraightToAShopHouse()
        {
            Simulation sim = Township();
            Building h = House(sim, true);
            LineVm row = Sheet(sim, h).Lines.Single(l => l.Action != null && l.Action.Id == "shopify:" + h.Id);
            Assert.That(row.Action.Label, Is.EqualTo("Convert"));
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), row.Action.Create(sim.State.Clock.SimTime));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("Fitting out the shop, stair and door").And.Contain("Rent, shop and flats let"), "no partitions to take down in a one-family house");
            Ok(sim, row.Action.Create(sim.State.Clock.SimTime));
            Assert.That(Sheet(sim, h).Lines.Any(l => l.Action != null && l.Action.Id == "shopify:" + h.Id), Is.False, "not while it is being built");
        }

        [Test]
        public void ShopHere_PlanAndFound_InTheHouse_ThenMove()
        {
            Simulation sim = Township();
            Building h = House(sim, true, HouseLayout.ShopHouse);
            ViewContext ctx = ViewKit2.Context(sim);
            SheetVm here = ShopHereSheet.Build(ctx, h.Id);
            LineVm stall = here.Lines.First(l => l.Label == "Vegetable stall");
            Assert.That(stall.Value, Does.Contain("Fit-out 5,"));
            SheetRequest to = stall.Action.Opens.Value;
            Assert.That(to.Kind, Is.EqualTo("BusinessPlan"));
            Assert.That(BusinessWords.House(to.Arg), Is.EqualTo(h.Id));
            SheetVm plan = BusinessPlanSheet.Build(ctx, (int)to.Id, false, false, 0, -1, h.Id);
            ActionVm open = plan.Actions.Single(a => a.Id == "place");
            Ok(sim, open.Create(sim.State.Clock.SimTime));
            Business b = sim.State.Businesses.Businesses.Last();
            Assert.That(b.House, Is.EqualTo(h.Id));
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.Businesses.Single(x => x.Id == b.Id).InShopHouse, Is.True, "the house's picture is the shop's: no stall drawn beside it");
            Assert.That(map.Tiles[h.TileId].Business, Is.False);
            Assert.That(Row(Sheet(sim, h), "Vegetable stall").Action.Label, Is.EqualTo("See"));
            sim.AdvanceTo(b.ReadyAt + 60);
            Assert.That(WhyView.Build(ViewKit2.Context(sim), "shopShare", b.Id).Rows.Select(r => r.Label), Does.Contain("Road front: people passing stop"));
            Assert.That(ShopMoveSheet.Where(ViewKit2.Context(sim), b), Is.EqualTo(TownWords.Home(ViewKit2.Context(sim), h.Id)));

            LineVm move = BusinessSheet.Build(ViewKit2.Context(sim), b.Id, BusinessSheet.Settings).Lines.Single(l => l.Label == "Move it");
            Assert.That(move.Action.Opens.Value.Kind, Is.EqualTo(ShopMoveSheet.Kind));
            SheetVm targets = ShopMoveSheet.Build(ViewKit2.Context(sim), b.Id);
            ActionVm pitch = targets.Lines.First(l => l.Action != null).Action;
            ConfirmCardVm card = ConfirmCards.For(ViewKit2.Context(sim), pitch.Create(sim.State.Clock.SimTime));
            Assert.That(card.Title, Is.EqualTo("Move your shop?"));
            Assert.That(card.Rows.Select(r => r.Label), Does.Contain("Old building sold for").And.Contain("Shut while fitted").And.Contain("Keeps"));
        }
    }
}
