using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>What the village draws and where, and the screens that show it (US-280, spec 032 §3.12).</summary>
    public class VillagePictureTests
    {
        private static bool Rendered(string name) => CropArtTests.PpuByName().ContainsKey(name);

        private static List<PlaceDef> Places(Simulation sim) => sim.Config.Game.Map.Places.ToList();

        // AC-30: a village building's screen picture is its picture on the map.
        [Test]
        public void EveryPlaceScreenShowsItsMapPicture()
        {
            Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            var checkedIds = new List<string>();
            foreach (PlaceDef p in Places(sim))
            {
                if (p.Kind == "spare_plot" || p.Kind == "police_plot" || p.Kind == "fire_plot" || p.Kind == "treatment_plot" || p.Kind == "sewage_plot" || p.Kind == "embankment_plot" || p.Kind == "solar_plot" || p.Kind == "college_plot" || p.Kind == "hospital_plot" || p.Kind == "mall_plot" || p.Kind == "it_plot" || p.Kind == "export_plot" || p.Kind == "banyan" || p.Kind == "dairy") continue; // bare until their era; its own new panel picture; the co-op's milk can
                string shown = VillagePictures.Screen(FieldSheets.ForTile(ctx, p.Tile).Icon);
                Assert.That(shown, Is.EqualTo(VillagePictures.Pieces(p.Id, p.Kind)[0].Sprite), p.Id);
                Assert.That(Rendered(shown), Is.True, p.Id + " " + shown);
                checkedIds.Add(p.Id);
            }
            Assert.That(checkedIds, Does.Contain("old_house_3").And.Contain("tea_stall_well").And.Contain("chemist").And.Contain("house_6"));

            // Rows elsewhere name a building by a "place_" picture: each one written in the views is a map picture that is there.
            Assert.That(VillagePictures.Screen("place_grocery"), Is.EqualTo("village_grocery_s"));
            Assert.That(VillagePictures.Screen("place_tea_stall"), Is.EqualTo("village_tea_stall_s"));
            Assert.That(VillagePictures.Screen("place_council_hall"), Is.EqualTo("village_council_hall_s"));
            Assert.That(VillagePictures.Screen("place_halwai"), Is.EqualTo("sweet_shop_s"), "the town's halwai, off the map");
            foreach (string name in new[] { "place_police_plot", "place_fire_plot", "village_police_e", "village_police_building_e", "village_fire_e", "village_fire_building_e",
                "place_treatment_plot", "place_sewage_plot", "village_treatment_e", "village_treatment_building_e", "village_sewage_e", "village_sewage_building_e", "place_embankment_plot", "village_embankment_e", "village_embankment_building_e" }) Assert.That(Rendered(name), Is.True, name);
            var written = Directory.GetFiles(Path.Combine(ViewKit.RepoRoot, "sim", "Sim.View", "Views"), "*.cs")
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\"(place_[a-z_0-9]*[a-z0-9])\"").Cast<Match>().Select(m => m.Groups[1].Value))
                .Distinct().ToList();
            Assert.That(written, Does.Contain("place_house_1"));
            Assert.That(written.Where(n => !Rendered(VillagePictures.Screen(n))), Is.Empty);
        }

        // AC-31: every place on the map but the spare plot has a picture that exists, the old village's houses and wells included.
        [Test]
        public void EveryPlaceButTheSparePlotIsDrawn()
        {
            Simulation sim = ViewKit.NewGame();
            MapVm map = MapView.Build(ViewKit2.Context(sim));
            List<TileVm> places = map.Tiles.Where(t => t.Place != null).ToList();
            Assert.That(places.Count, Is.EqualTo(Places(sim).Count));
            foreach (TileVm t in places)
            {
                IReadOnlyList<VillagePiece> pieces = VillagePictures.Pieces(t.PlaceId, t.Place);
                if (t.Place == "spare_plot" || t.Place == "police_plot" || t.Place == "fire_plot" || t.Place == "treatment_plot" || t.Place == "sewage_plot" || t.Place == "embankment_plot" || t.Place == "solar_plot" || t.Place == "college_plot" || t.Place == "hospital_plot" || t.Place == "mall_plot" || t.Place == "it_plot" || t.Place == "export_plot") { Assert.That(pieces, Is.Empty, "bare"); continue; }
                Assert.That(pieces, Is.Not.Empty, t.PlaceId);
                Assert.That(pieces.Where(q => !Rendered(q.Sprite)).Select(q => q.Sprite), Is.Empty, t.PlaceId);
            }
            string[] First(string kind) => places.Where(t => t.Place == kind).OrderBy(t => t.Id).Select(t => VillagePictures.Pieces(t.PlaceId, t.Place)[0].Sprite).ToArray();
            Assert.That(First("old_house"), Is.EqualTo(new[] { "village_house_0_s", "village_house_1_e", "village_house_2_s", "village_house_0_e", "village_house_1_e" }));
            Assert.That(First("village_well").Concat(First("tea_stall_well")), Is.EqualTo(new[] { "well", "well" }));
        }

        // AC-32: the main street and the side lane stay in the village centre, whatever other village acres the map has.
        [Test]
        public void StreetsKeepToTheVillageCentre()
        {
            MapVm map = MapView.Build(ViewKit2.Context(ViewKit.NewGame()));
            Assert.That(map.Tiles.Count(t => t.Kind == TileKind.Village && (t.X > 23 || t.Y > 17)), Is.GreaterThan(0), "the old village is on the map");
            List<StreetPiece> streets = VillagePictures.Streets(map);
            Assert.That(streets.Where(s => s.Sprite == "street_x").Select(s => (s.X, s.Y)), Is.EqualTo(Enumerable.Range(18, 5).Select(x => (x, 10))), "from the village lane to the fields");
            Assert.That(streets.Where(s => s.Sprite == "street_y").Select(s => (s.X, s.Y)), Is.EqualTo(Enumerable.Range(9, 4).Select(y => (20, y))), "the side lane");
            Assert.That(streets.Count, Is.EqualTo(9));
            Assert.That((streets[0].OffsetX, streets[0].OffsetY), Is.EqualTo((0.5f, -0.5f)), "from the lane's middle");
        }
    }
}
