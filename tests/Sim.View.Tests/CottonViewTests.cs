using System.Linq;
using NUnit.Framework;
using Sim.Core;
using Sim.Core.Definitions;
using Sim.Core.Time;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-352 (spec 050 §3.1, §7; Preview 84): cotton is on the crop calendar alone until the Village, and on every list from it.</summary>
    public class CottonViewTests
    {
        private static ViewContext At(Season season, string era, out int tile)
        {
            Simulation sim = ViewKit.NewGame();
            sim.AdvanceTo((int)season * sim.Clock.SecondsPerSeason + 3600);
            sim.State.Era.Current = sim.Config.Game.Onboarding.Eras.ToList().FindIndex(e => e.Id == era);
            tile = sim.State.Land.Tiles.First(t => sim.State.Land.Parcels[t.ParcelId].Owned && t.Terrain == Terrain.Farm && !t.Occupied).Id;
            return ViewKit2.Context(sim);
        }

        private static CalendarCropVm OnCalendar(ViewContext ctx) { return CropCalendar.Build(ctx).Rows.Last(r => !r.Fodder).Cells[2].Single(c => c.CropId == "cotton"); }

        [TestCase("hamlet", false)]
        [TestCase("village", true)]
        public void ListsFromTheVillage(string era, bool open)
        {
            ViewContext wet = At(Season.Monsoon, era, out int tile), dry = At(Season.Spring, era, out _);
            int cotton = wet.Sim.Config.Game.Farm.IndexOfCrop("cotton");
            Assert.That(SowSheet.Build(wet, tile).Rows.Any(r => r.CropId == "cotton"), Is.EqualTo(open), "the sow sheet");
            Assert.That(OrderSheet.OtherSeasonCrops(dry).Contains(cotton), Is.EqualTo(open), "a hand's other seasons");
            Assert.That(BuyInputsSheet.Build(dry).Lines.Any(l => l.Icon == "seed_cotton"), Is.EqualTo(open), "seed to buy");
            Assert.That(Hints.Season(wet, "monsoon").Contains("cotton"), Is.EqualTo(open), "Dadi's Monsoon letter");
            Assert.That(Hints.Season(wet, "summer").Contains("cotton"), Is.EqualTo(open), "and the seed to buy before it");

            Assert.That(OnCalendar(wet).From, Is.EqualTo(open ? null : "from the Village"));
            var first = CropCalendar.Page(wet, cotton).Lines[0];
            Assert.That((first.Label, first.Value), Is.EqualTo(open ? ("Sow in", "Monsoon") : ("Opens", "From the Village")));
        }

        [Test]
        public void SowRow()
        {
            ViewContext ctx = At(Season.Monsoon, "village", out int tile);
            SowSheetVm sheet = SowSheet.Build(ctx, tile);
            CropRowVm row = sheet.Rows.Last();
            Assert.That((row.CropId, row.TimeText, row.ReadyText), Is.EqualTo(("cotton", "2 d", "Ready in 2 days")), "the longest crop is the last row");
            Assert.That(row.Profit, Is.GreaterThan(0));
        }
    }
}
