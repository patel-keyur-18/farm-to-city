using System.Linq;
using NUnit.Framework;
using Sim.Content;
using Sim.Core;
using Sim.Core.Commands;
using Sim.Core.Land;
using Sim.View.Content;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>Spec 008 §3.4: the map view model, the isometric geometry, the camera and the tints.</summary>
    public partial class MapTests
    {
        private const long Hour = 3600, Day = 86400;

        [Test]
        public void CattleAcre_ShedStocksAnimals()
        {
            // ADR 0064: before the Hamlet the acre is locked, with the compost pit only.
            Simulation sim = ViewKit.NewGame();
            CattleAcreVm acre = MapView.Build(ViewKit2.Context(sim)).Cattle;
            Assert.That((acre.TileId, acre.Locked, acre.Shed, acre.Straw, acre.Compost, acre.Animals.Count), Is.EqualTo((104, true, 0, 0, 0, 0)));

            // A Hamlet: the shed builds (1), then stands (2); animals take places 1, 2, 3, then the neem's shade (0).
            sim.State.Era.Current = sim.Config.Game.Livestock.UnlockEra;
            sim.State.Ledger.Post(0, sim.Period, "ledger.opening", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 10_00_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.OpeningEquity, -10_00_000_00));
            long t = sim.State.Clock.SimTime;
            Assert.That(sim.Execute(new BuildShed(t)).Accepted, Is.True);
            Assert.That(MapView.Build(ViewKit2.Context(sim)).Cattle.Shed, Is.EqualTo(1));
            sim.AdvanceTo(t + 25 * 3600);
            t = sim.State.Clock.SimTime;
            foreach (string k in new[] { "buffalo", "cow", "buffalo", "cow" }) Assert.That(sim.Execute(new BuyAnimal(t, k)).Accepted, Is.True);
            Assert.That(sim.Execute(new Buy(t, "straw", 5_000_000)).Accepted, Is.True); // half the stack's 10 t
            acre = MapView.Build(ViewKit2.Context(sim)).Cattle;
            Assert.That((acre.Locked, acre.Shed, acre.Straw), Is.EqualTo((false, 2, 2)));
            Assert.That(acre.Animals.Select(a => (a.Kind, a.Place)), Is.EqualTo(new[] { ("buffalo", 1), ("cow", 2), ("buffalo", 3), ("cow", 0) }));
            Assert.That(MapView.CattleAcre(sim, 22 * 3600).Animals.All(a => a.Pose == "lie"), Is.True, "lying at night");
            Assert.That(MapView.CattleAcre(sim, 7 * 3600).Animals.All(a => a.Pose == "eat"), Is.True, "the morning feed");
            Assert.That(MapView.CattleAcre(sim, 13 * 3600).Animals.Select(a => a.Pose).Distinct().Count(), Is.GreaterThan(1), "by day, turn by turn");
        }

        [Test]
        public void NewGame_TilesSlotsAndBuildings()
        {
            Simulation sim = ViewKit.NewGame();
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.Width, Is.EqualTo(32));
            Assert.That(map.Height, Is.EqualTo(24));
            Assert.That(map.Tiles.Count, Is.EqualTo(768), "the 16 × 12 map's 192, the Township ring's 240 and the Town ring's 336");
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Farm), Is.EqualTo(6));
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Yard), Is.EqualTo(2));
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Unowned), Is.EqualTo(123 + 53 + 148), "neighbours' farms (77 for sale, 46 not yet), the ring's 53 acres for sale and the Town ring's 148");
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Hill), Is.EqualTo(42 + 24), "the hills, locked until Sprint 24, and the Town ring's 24");
            Assert.That(map.Tiles.Where(t => t.Id >= 192).All(t => t.Locked), Is.True, "the rings are closed before the Township");
            Assert.That(map.Tiles.Where(t => t.Id < 192).Any(t => t.Locked), Is.False);
            Assert.That(map.Tiles.Single(t => t.Kind == TileKind.Cattle).Id, Is.EqualTo(104), "the cattle acre (ADR 0064)");
            Assert.That(map.Tiles.Where(t => t.WellAcre).Select(t => t.Id), Is.EqualTo(new[] { 86, 102 }));
            Assert.That(map.Tiles[87].Kind, Is.EqualTo(TileKind.Yard));
            Assert.That(map.Tiles[86].X, Is.EqualTo(14), "the old map's column 6, eight columns in");
            Assert.That(map.Tiles[86].Y, Is.EqualTo(11), "the old map's row 5, six rows in");
            Assert.That(map.Tiles.Where(t => t.Kind == TileKind.Farm || t.Kind == TileKind.Yard || t.Kind == TileKind.Quarters || t.Kind == TileKind.Cattle).All(t => t.Protected), Is.True);
            Assert.That(map.Buildings.Select(b => b.DefId), Is.EqualTo(new[] { "hut", "well" }));
            Assert.That(map.Slots.Count(s => s.Yard), Is.EqualTo(4));
            Assert.That(map.Slots.Count(s => !s.Yard), Is.EqualTo(12));
            Assert.That(map.Slots.All(s => s.Stage == TreeStage.Empty), Is.True);
            Assert.That(map.Slots.All(s => s.Owned), Is.True, "the inherited land's slots: drawn as planting spots and tappable");
            Assert.That(map.Beds.Count, Is.EqualTo(2));
            Assert.That(map.Slots.Where(s => s.TileId == 86).Select(s => s.Index), Is.EqualTo(new[] { 0, 1 }));
            Assert.That(map.Slots.Any(s => s.TileId == 104), Is.False, "no trees on the cattle acre");

            // ADR 0064: its sheet says what it's for and when it opens.
            SheetVm cattle = FieldSheets.ForTile(ViewKit2.Context(sim), 104);
            Assert.That((cattle.Title, cattle.Subtitle), Is.EqualTo(("Your cattle yard", "Poor, sandy ground kept for animals. A shed, buffalo and cows can come here once you're a Hamlet")));
        }

        [Test]
        public void CropStages_ByProgress_ThenReadyThenSpoiling()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            long t = sim.State.Clock.SimTime;
            Assert.That(sim.Execute(new Sow(t, 86, "potato", Sim.Core.Farm.SeedSource.Certified, "none")).Accepted, Is.True); // 15 h
            Assert.That(MapView.Build(ctx).Tiles[86].Stage, Is.EqualTo(CropStage.Growing1));
            Assert.That(MapView.Build(ctx).Tiles[86].CropId, Is.EqualTo("potato"));
            sim.AdvanceTo(t + 6 * Hour);
            Assert.That(MapView.Build(ctx).Tiles[86].Stage, Is.EqualTo(CropStage.Growing2), "6 of 15 hours");
            sim.AdvanceTo(t + 13 * Hour);
            Assert.That(MapView.Build(ctx).Tiles[86].Stage, Is.EqualTo(CropStage.Growing3), "13 of 15 hours");
            Assert.That(MapView.Build(ctx).Tiles[86].Progress, Is.InRange(0.85f, 0.9f));
            sim.AdvanceTo(t + 15 * Hour);
            Assert.That(MapView.Build(ctx).Tiles[86].Stage, Is.EqualTo(CropStage.Ready));
            sim.AdvanceTo(t + 15 * Hour + 72 * Hour);
            Assert.That(MapView.Build(ctx).Tiles[86].Stage, Is.EqualTo(CropStage.Ready), "the grace is inclusive");
            sim.AdvanceTo(t + 15 * Hour + 72 * Hour + 1);
            Assert.That(MapView.Build(ctx).Tiles[86].Stage, Is.EqualTo(CropStage.Spoiling));
            Assert.That(sim.Execute(new Harvest(sim.State.Clock.SimTime, 86, Sim.Core.Market.Overflow.SellRestToTrader)).Accepted, Is.True);
            Assert.That(MapView.Build(ctx).Tiles[86].Stage, Is.EqualTo(CropStage.None));
        }

        [Test]
        public void TreeStages_AndBeds()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            long t = sim.State.Clock.SimTime;
            long slot = sim.State.Land.Slots.First(s => s.Kind == SlotKind.Yard).Id;
            Assert.That(sim.Execute(new PlantTree(t, slot, "banana")).Accepted, Is.True); // grows 1 week
            SlotVm vm = MapView.Build(ctx).Slots.Single(s => s.Id == slot);
            Assert.That(vm.Stage, Is.EqualTo(TreeStage.Sapling));
            Assert.That(vm.TreeId, Is.EqualTo("banana"));
            sim.AdvanceTo(t + 5 * Day);
            Assert.That(MapView.Build(ctx).Slots.Single(s => s.Id == slot).Stage, Is.EqualTo(TreeStage.Young));
            sim.AdvanceTo(t + 7 * Day + Hour);
            Assert.That(MapView.Build(ctx).Slots.Single(s => s.Id == slot).Stage, Is.AnyOf(TreeStage.Mature, TreeStage.Ripe), "grown");

            Assert.That(sim.Execute(new SowGarden(sim.State.Clock.SimTime, 1, "garden_radish")).Accepted, Is.True);
            BedVm bed = MapView.Build(ctx).Beds.Single(b => b.Id == 1);
            Assert.That(bed.Stage, Is.EqualTo(CropStage.Growing1));
            Assert.That(bed.CropId, Is.EqualTo("garden_radish"));
            sim.AdvanceTo(sim.State.Clock.SimTime + 11 * 60);
            Assert.That(MapView.Build(ctx).Beds.Single(b => b.Id == 1).Stage, Is.EqualTo(CropStage.Ready));
            Assert.That(MapView.Build(ctx).Beds.Single(b => b.Id == 2).Stage, Is.EqualTo(CropStage.None));
        }

        [Test]
        public void BoughtLand_BecomesOwnedAndUnprotected()
        {
            Simulation sim = ViewKit.NewGame(edit: (f, j) => f == "start.json" ? j.Replace("\"startingCash\": 20000", "\"startingCash\": 2000000") : j);
            Assert.That(sim.Execute(new BuyParcel(sim.State.Clock.SimTime, "w1")).Accepted, Is.True);
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            Assert.That(map.Tiles[82].Kind, Is.EqualTo(TileKind.Farm));
            Assert.That(map.Tiles[82].Protected, Is.False);
            Assert.That(map.Tiles[82].ParcelKey, Is.EqualTo("w1"));
            Assert.That(map.Slots.Count(s => s.TileId == 82), Is.EqualTo(2));
        }

        // ---- geometry ----

        [Test]
        public void IsoGrid_CentreAndPick_RoundTrip()
        {
            var g = new IsoGrid(8, 6, 1f);
            for (int ty = 0; ty < 6; ty++)
                for (int tx = 0; tx < 8; tx++)
                {
                    (float x, float y) = g.Centre(tx, ty);
                    Assert.That(g.Pick(x, y), Is.EqualTo(ty * 8 + tx), tx + "," + ty);
                    (float fx, float fy) = g.ToTile(x, y);
                    Assert.That(fx, Is.EqualTo(tx).Within(1e-4f));
                    Assert.That(fy, Is.EqualTo(ty).Within(1e-4f));
                    // Just inside each corner of the diamond is still this tile; just outside is a neighbour or off the map.
                    Assert.That(g.Pick(x + 0.9f, y), Is.EqualTo(ty * 8 + tx));
                    Assert.That(g.Pick(x, y + 0.4f * g.HalfHeight * 2f), Is.EqualTo(ty * 8 + tx));
                }
            Assert.That(g.Pick(-100, 0), Is.EqualTo(-1));
            Assert.That(g.Pick(0, 100), Is.EqualTo(-1));
        }

        [Test]
        public void IsoGrid_Bounds_ContainEveryTile()
        {
            var g = new IsoGrid(8, 6, 2f);
            var b = g.Bounds();
            for (int ty = 0; ty < 6; ty++)
                for (int tx = 0; tx < 8; tx++)
                {
                    (float x, float y) = g.Centre(tx, ty);
                    Assert.That(x - g.HalfWidth, Is.GreaterThanOrEqualTo(b.left - 1e-4f));
                    Assert.That(x + g.HalfWidth, Is.LessThanOrEqualTo(b.right + 1e-4f));
                    Assert.That(y + g.HalfHeight, Is.LessThanOrEqualTo(b.top + 1e-4f));
                    Assert.That(y - g.HalfHeight, Is.GreaterThanOrEqualTo(b.bottom - 1e-4f));
                }
        }

        [Test]
        public void MapCamera_ZoomAndPan_AreClamped()
        {
            var g = new IsoGrid(8, 6, 1f);
            var cam = new MapCamera(g, 16f / 9f);
            Assert.That(cam.HalfHeight, Is.EqualTo(cam.MaxHalfHeight), "starts zoomed out: the whole map");
            var b = g.Bounds();
            Assert.That(cam.CentreX, Is.EqualTo((b.left + b.right) / 2f).Within(1e-4f));

            cam.Zoom(0.01f, cam.CentreX, cam.CentreY);
            Assert.That(cam.HalfHeight, Is.EqualTo(cam.MinHalfHeight), "pinch in stops at about three acres");
            cam.Zoom(100f, cam.CentreX, cam.CentreY);
            Assert.That(cam.HalfHeight, Is.EqualTo(cam.MaxHalfHeight), "pinch out stops at the whole map");

            cam.Focus(4, 2, cam.MinHalfHeight);
            cam.Pan(1000, 1000);
            float halfW = cam.HalfHeight * 16f / 9f;
            Assert.That(cam.CentreX + halfW, Is.LessThanOrEqualTo(b.right + 1e-3f), "the view never leaves the map");
            Assert.That(cam.CentreY + cam.HalfHeight, Is.LessThanOrEqualTo(b.top + 1e-3f));
            cam.Pan(-5000, -5000);
            Assert.That(cam.CentreX - halfW, Is.GreaterThanOrEqualTo(b.left - 1e-3f));
            Assert.That(cam.CentreY - cam.HalfHeight, Is.GreaterThanOrEqualTo(b.bottom - cam.HalfHeight * 1.3f - 1e-3f), "only the south edge has room for a sheet");

            // A tapped point can be lifted into the top of the screen, above a bottom sheet.
            var lift = new MapCamera(g, 16f / 9f);
            lift.FocusWorld(0f, -1.5f, lift.MinHalfHeight * 2f);
            (float tx, float ty) = lift.CentreFor(0f, -1.5f, 0.2f);
            Assert.That(tx, Is.EqualTo(0f));
            Assert.That(ty, Is.EqualTo(-1.5f - lift.HalfHeight * 0.6f).Within(1e-4f), "the point ends 20% from the top");

            // Zooming keeps the point under the fingers where it was.
            var cam2 = new MapCamera(g, 16f / 9f);
            cam2.Focus(4, 2, cam2.MaxHalfHeight);
            (float px, float py) = g.Centre(4, 2);
            float offBefore = px - cam2.CentreX;
            cam2.Zoom(0.5f, px, py);
            Assert.That(px - cam2.CentreX, Is.EqualTo(offBefore * 0.5f).Within(0.05f));
        }

        // Spec 025 §3.4 (ADR 0125): before the Township the camera stays in the 16 × 12 map; after it the whole 24 × 18 map is reachable but the
        // furthest zoom-out is 90% of the old window, so the ring adds no draw calls.
        [Test]
        public void MapCamera_RingLimit()
        {
            var old = new MapCamera(new IsoGrid(16, 12, 1f), 16f / 9f);
            var g = new IsoGrid(24, 18, 1f);
            var cam = new MapCamera(g, 16f / 9f);
            cam.Limit(4, 3, 19, 14, 16, 12, 1f);
            Assert.That(cam.MaxHalfHeight, Is.EqualTo(old.MaxHalfHeight).Within(1e-4f), "closed: the same furthest zoom as the 16 × 12 map had");
            cam.Zoom(100f, cam.CentreX, cam.CentreY);
            (float cx, float cy) = g.Centre(11, 8);
            Assert.That(cam.CentreX, Is.EqualTo(g.Centre(11, 8).x).Within(0.6f), "the old map's middle");
            cam.Focus(11, 8, cam.MinHalfHeight);
            cam.Pan(-10000, 0);
            Assert.That(cam.CentreX - cam.HalfHeight * 16f / 9f, Is.GreaterThanOrEqualTo(g.Centre(4, 14).x - 1f - 1e-3f), "it cannot pan into the ring");
            cam.Pan(10000, 0);
            Assert.That(cam.CentreX + cam.HalfHeight * 16f / 9f, Is.LessThanOrEqualTo(g.Centre(19, 3).x + 1f + 1e-3f));
            cam.Limit(0, 0, 23, 17, 16, 12, MapCamera.RingZoomOut);
            Assert.That(cam.MaxHalfHeight, Is.EqualTo(old.MaxHalfHeight * 0.85f).Within(1e-4f), "open: 85% of the old window");
            cam.Focus(0, 17, cam.MinHalfHeight);
            Assert.That(cam.CentreX, Is.LessThan(g.Centre(4, 14).x), "now it reaches the west ring");
            _ = cx; _ = cy;
        }

        // ---- tints and the look data ----

        [Test]
        public void Tint_NightDayAndSeasons()
        {
            UiDef ui = ViewKit2.Ui();
            Assert.That(ui.TintAt(2 * Hour).B, Is.EqualTo(0.8f).Within(1e-5f), "night is blue");
            Assert.That(ui.TintAt(2 * Hour).R, Is.EqualTo(0.55f).Within(1e-5f));
            Assert.That(ui.TintAt(12 * Hour).R, Is.EqualTo(1f), "day is white");
            Rgb dusk = ui.TintAt(18 * Hour + Hour / 2);
            Assert.That(dusk.B, Is.LessThan(ui.TintAt(12 * Hour).B).And.GreaterThan(ui.TintAt(2 * Hour).B - 0.3f), "dusk is warm");
            Rgb mid = ui.TintAt(20 * Hour + Hour / 2);
            Rgb a = ui.TintAt(20 * Hour), z = ui.TintAt(21 * Hour);
            Assert.That(mid.R, Is.EqualTo((a.R + z.R) / 2f).Within(1e-4f), "interpolated between hours");
            Assert.That(ui.TintAt(24 * Hour + 5 * Hour).R, Is.EqualTo(ui.TintAt(5 * Hour).R), "wraps at midnight");
            Assert.That(ui.TintAt(-Hour).R, Is.EqualTo(ui.TintAt(23 * Hour).R));

            Rgb spring = Tint.Map(ui, 0, 12 * Hour), summer = Tint.Map(ui, 1, 12 * Hour);
            Assert.That(summer.B, Is.LessThan(spring.B), "Summer is golden");
            Assert.That(Tint.Map(ui, 2, 12 * Hour).G, Is.GreaterThan(Tint.Map(ui, 2, 12 * Hour).R), "Monsoon is green");
        }

        [Test]
        public void UiLoader_Validation()
        {
            string good = ViewKit.ReadContent("ui.json");
            Assert.That(UiLoader.Load(good).Motions.Count, Is.GreaterThan(15));
            Assert.That(UiLoader.Load(good).DayTint.Count, Is.EqualTo(24));
            Assert.That(UiLoader.Load(good).Motion("TapTile").Kind, Is.EqualTo("Squash"));

            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"reducedKind\": \"Flash\"", "\"reducedKind\": \"Squash\""))).FieldPath, Does.EndWith("reducedKind"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"reducedMs\": 100", "\"reducedMs\": 500"))).FieldPath, Does.EndWith("reducedMs"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"maxFlyingTotal\": 20", "\"maxFlyingTotal\": 99"))).FieldPath, Is.EqualTo("ui.maxFlyingTotal"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"easing\": \"OutBack\"", "\"easing\": \"Bounce\""))).FieldPath, Does.EndWith("easing"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("[0.55, 0.6, 0.8]", "[0.55, 0.6]"))).FieldPath, Does.StartWith("ui.dayTint"));
            // The crop calendar's rungs (spec 020 §3.6b): upper bounds in minutes, strictly ascending.
            Assert.That(UiLoader.Load(good).CalendarRungMinutes, Is.EqualTo(new[] { 60, 180, 300, 540, 900 }));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"calendarRungMinutes\": [60, 180, 300, 540, 900]", "\"calendarRungMinutes\": [60, 180, 180, 540]"))).FieldPath, Is.EqualTo("ui.calendarRungMinutes[2]"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"calendarRungMinutes\": [60, 180, 300, 540, 900]", "\"calendarRungMinutes\": []"))).FieldPath, Is.EqualTo("ui.calendarRungMinutes"));
            // The comeBack letter's quicker crops (spec 020 G20): [from, to] minutes, from ≤ to.
            Assert.That(UiLoader.Load(good).ComeBackQuickMinMinutes + "–" + UiLoader.Load(good).ComeBackQuickMaxMinutes, Is.EqualTo("181–540"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"comeBackQuickMinutes\": [181, 540]", "\"comeBackQuickMinutes\": [540, 181]"))).FieldPath, Is.EqualTo("ui.comeBackQuickMinutes[1]"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("\"comeBackQuickMinutes\": [181, 540]", "\"comeBackQuickMinutes\": [181]"))).FieldPath, Is.EqualTo("ui.comeBackQuickMinutes"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(good.Replace("  \"comeBackQuickMinutes\": [181, 540],\n", ""))).FieldPath, Is.EqualTo("ui.comeBackQuickMinutes"));
        }

        // AC-10: reduced motion is at most 0.1 s and never bounces or flies.
        [Test]
        public void ReducedMotion()
        {
            UiDef ui = ViewKit2.Ui();
            string[] forbidden = { "Squash", "Pop", "Bob", "FlyToStore", "FlyCoins", "Shake", "Roll", "Grow", "Droop", "Scale", "SlideUp", "SlideDown", "CardIn" };
            foreach (MotionDef m in ui.Motions)
            {
                Assert.That(m.ReducedMs, Is.LessThanOrEqualTo(100), m.Trigger);
                Assert.That(forbidden, Does.Not.Contain(m.ReducedKind), m.Trigger);
            }
            Assert.That(ui.Motions.Select(m => m.Trigger).Distinct().Count(), Is.EqualTo(ui.Motions.Count), "one motion per trigger");
        }
    }
}
