using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Business;
using Sim.Core.Commands;
using Sim.Core.Farm;
using Sim.Core.Town;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-325 (spec 037 §3.6, Preview 50): the stall's evening top-up, the shed's milk round and a field's takings beside its plot price.</summary>
    public class StallEveningViewTests
    {
        [Test]
        public void RowAndWhy()
        {
            Simulation sim = Situations.Shops();
            Business b = sim.State.Businesses.Businesses.First(x => BusinessRules.TypeOf(sim, x).Id == "veg_stall");
            int potato = sim.Config.Game.Market.IndexOf("potato");
            Assert.That(b.Round, Is.Not.Null, "stocked at 6:00");
            foreach (int g in BusinessRules.TypeOf(sim, b).Goods) { b.Round.FromStore[g] = 0; b.Round.FromMarket[g] = 0; }
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(Row(ctx, b, "Potato").Note, Is.Null.Or.Empty, "nothing topped up, no note");

            b.Round.Sold[potato] = 40_000; b.Round.Had[potato] = 10_000;
            b.Round.FromStore[potato] = 5_000; b.Round.FromMarket[potato] = 5_000;
            b.Round.MorningPrice[potato] = Sim.Core.Maths.Fixed.FromInt(14); b.Round.Price[potato] = Sim.Core.Maths.Fixed.FromInt(17);
            LineVm row = Row(ctx, b, "Potato");
            Assert.That(row.Note, Is.EqualTo("Topped up at 16:00: +10.0 kg (5.0 kg from your store, 5.0 kg from the mandi)"));
            string why = string.Join(" ", WhyView.Build(ctx, row.WhyKey, row.WhyId).Rows.Select(r => r.Label));
            Assert.That(why, Does.Contain("By 16:00 it had sold 40.0 kg in 8 hours").And.Contain("It had 10.0 kg, so it took 10.0 kg more")
                .And.Contain("5.0 kg from your store").And.Contain("the town wanted more than came in"));

            b.Round.FromMarket[potato] = 0;
            Assert.That(Row(ctx, b, "Potato").Note, Is.EqualTo("Topped up at 16:00: +5.0 kg from your store"));
            b.Round.FromStore[potato] = 0; b.Round.FromMarket[potato] = 30;
            Assert.That(Row(ctx, b, "Potato").Note, Is.Null, "a few grams would read +0.0 kg");
        }

        private static LineVm Row(ViewContext ctx, Business b, string good)
        {
            return BusinessSheet.Build(ctx, b.Id).Lines.Single(l => l.Label == good);
        }
    }

    public class MilkRoundViewTests
    {
        [Test]
        public void SwitchRowAndWhy()
        {
            Simulation sim = Situations.Township();
            Situations.SetCash(sim, 5_000_000_00);
            if (Sim.Core.Livestock.LivestockRules.Shed(sim) == null)
            {
                Situations.Ok(sim, new BuildShed(Situations.T(sim)));
                sim.AdvanceTo(Situations.T(sim) + 25 * 3600);
            }
            ViewContext ctx = ViewKit2.Context(sim);
            LineVm row = ShedSheet.Build(ctx).Lines.Single(l => l.Label == "Milk round");
            Assert.That((row.Value, row.Action.Label), Is.EqualTo(("Off", "Start")));
            Assert.That(row.Note, Does.Contain("1.3×").And.Contain("every 30 homes"));
            Assert.That(WhyView.Build(ctx, row.WhyKey, row.WhyId).Rows, Is.Not.Empty);

            Assert.That(sim.Execute(row.Action.Create(Situations.T(sim))).Accepted, Is.True);
            row = ShedSheet.Build(ViewKit2.Context(sim)).Lines.Single(l => l.Label == "Milk round");
            Assert.That((row.Value, row.Action.Label), Is.EqualTo(("On · next round at 6:00", "Stop")));

            var s = sim.State.Livestock;
            typeof(Sim.Core.Livestock.LivestockState).GetProperty("RoundMl").SetValue(s, 200_000L);
            typeof(Sim.Core.Livestock.LivestockState).GetProperty("RoundAmount").SetValue(s, 14_950_00L);
            typeof(Sim.Core.Livestock.LivestockState).GetProperty("RoundExtra").SetValue(s, 3_450_00L);
            typeof(Sim.Core.Livestock.LivestockState).GetProperty("RoundHouseholds").SetValue(s, 22);
            typeof(Sim.Core.Livestock.LivestockState).GetProperty("RoundHours").SetValue(s, Sim.Core.Maths.Fixed.One);
            ctx = ViewKit2.Context(sim);
            row = ShedSheet.Build(ctx).Lines.Single(l => l.Label == "Milk round this morning");
            Assert.That(row.Value, Does.Contain("200 L").And.Contain("14,950"));
            Assert.That(row.Note, Is.EqualTo("22 homes · 1 hour of work"));
            string why = string.Join(" ", WhyView.Build(ctx, row.WhyKey, row.WhyId).Rows.Select(r => r.Label));
            Assert.That(why, Does.Contain("3,450").And.Contain("11,500").And.Contain("22 homes"));
        }
    }

    public class LandValueWhyTests
    {
        // Spec 037 AC-15: a field's Why? shows last season's takings and what it would fetch as a building plot.
        [Test]
        public void CropIncome()
        {
            Simulation sim = Situations.Township();
            Situations.SetCash(sim, 5_000_000_00);
            var land = sim.State.Land;
            var buyable = sim.Config.Game.Map.Parcels.First(x => x.ForSale && !land.Parcels[sim.Config.Game.Map.IndexOfParcel(x.Id)].Owned
                && Sim.Core.Land.LandSystem.IsAdjacentToOwned(sim, sim.Config.Game.Map.IndexOfParcel(x.Id))
                && Sim.Core.Land.LandRules.Tillable(land.Tiles[x.Tiles[0]].Terrain));
            Situations.Ok(sim, new BuyParcel(Situations.T(sim), buyable.Id));
            int tile = land.Tiles.First(t => land.Parcels[t.ParcelId].Owned && !land.Parcels[t.ParcelId].Protected && Sim.Core.Land.LandRules.Tillable(t.Terrain)
                && sim.State.Farm.CropOn(t.Id) == null).Id;
            string Why() { return string.Join(" | ", WhyView.Build(ViewKit2.Context(sim), "landValue", tile).Rows.Select(r => r.Label + " = " + r.Value)); }

            Assert.That(Why(), Does.Contain("This field earned last season = no harvest").And.Contain("Sold as a building plot, once = about "));
            sim.State.Farm.Fields.Add(new FieldSeason(tile, sim.Period - 1, 11_500_00));
            Assert.That(Why(), Does.Contain("This field earned last season = 11,500 coins"));
            sim.State.Farm.Fields.Clear();
            sim.State.Farm.Fields.Add(new FieldSeason(tile, sim.Period - 1, -2_400_00));
            Assert.That(Why(), Does.Contain("This field lost last season = 2,400 coins"));

            int inherited = land.Tiles.First(t => land.Parcels[t.ParcelId].Protected && Sim.Core.Land.LandRules.Tillable(t.Terrain)).Id;
            string why = string.Join(" ", WhyView.Build(ViewKit2.Context(sim), "landValue", inherited).Rows.Select(r => r.Label));
            Assert.That(why, Does.Not.Contain("building plot").And.Contain("never sold"));
        }

        // A field with a crop on it has the row too, so its Why? is always reachable (Preview 50, screen 10).
        [Test]
        public void RowOnAGrowingField()
        {
            Simulation sim = Situations.Township();
            Situations.SetCash(sim, 5_000_000_00);
            Crop crop = sim.State.Farm.Crops.FirstOrDefault();
            if (crop == null)
            {
                int tile = sim.State.Land.Tiles.First(t => sim.State.Land.Parcels[t.ParcelId].Owned && Sim.Core.Land.LandRules.Tillable(t.Terrain)).Id;
                Situations.Ok(sim, new Sow(Situations.T(sim), tile, "radish", SeedSource.Certified, "none"));
                crop = sim.State.Farm.CropOn(tile);
            }
            Assert.That(FieldSheets.ForTile(ViewKit2.Context(sim), crop.TileId).Lines.Any(l => l.Label == "Land value of this acre"), Is.True);
        }
    }
}
