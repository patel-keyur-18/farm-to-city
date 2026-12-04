using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>US-286 (spec 033 §3.7): a paper plate behind map pictures in lists (gap 1), locked tiles that keep their reason readable (gap 2).</summary>
    public class ListPictureTests
    {
        private static string Ui => Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Game", "Presentation", "Ui");

        // AC-14: every map picture (a building, stall, machine, place, crop or tree) sits on a plate in a list; icons, portraits and stars stay bare.
        [Test]
        public void PlateOnlyForMapPictures()
        {
            var names = MarkArtTests.Rows().Keys.ToList();
            Assert.That(names, Is.Not.Empty);
            foreach (string n in names)
            {
                bool ui = n.StartsWith("icon_") || n.StartsWith("portrait_");
                Assert.That(ListPictures.Plated(n), Is.EqualTo(!ui), n);
            }
            foreach (string n in new[] { "flour_mill_s", "tea_stall_building_s", "granary", "plough_team", "tractor", "village_school_e" })
                Assert.That(ListPictures.Plated(n), Is.True, n + " is a map picture");
            foreach (string n in new[] { "icon_coin", "icon_star_2", "icon_orders", "portrait_hand" })
                Assert.That(ListPictures.Plated(n), Is.False, n + " is drawn for the UI");
            Assert.That(ListPictures.Plated(null), Is.False, "no picture, no plate");
        }

        // AC-14: the three places a list shows a picture (picture tiles, a row's picture, a card's choice) draw it through UiKit.ListPicture,
        // which puts the plate behind it; no list builds a bare UiKit.Icon of its own.
        [Test]
        public void ListsDrawPicturesOnThePlate()
        {
            string sheet = File.ReadAllText(Path.Combine(Ui, "SheetPresenter.cs"));
            string Body(string signature)
            {
                int at = sheet.IndexOf(signature, System.StringComparison.Ordinal);
                Assert.That(at, Is.GreaterThanOrEqualTo(0), signature);
                int open = sheet.IndexOf('{', at), depth = 0, i = open;
                for (; i < sheet.Length; i++) { if (sheet[i] == '{') depth++; else if (sheet[i] == '}' && --depth == 0) break; }
                return sheet.Substring(open, i - open);
            }
            foreach (string m in new[] { "private VisualElement PictureButtons(", "private static VisualElement WithIcon(", "public void Card(" })
            {
                string body = Body(m);
                Assert.That(body, Does.Contain("UiKit.ListPicture("), m + " draws its picture on the plate");
                Assert.That(Regex.IsMatch(body, @"UiKit\.Icon\("), Is.False, m + " draws a bare picture");
            }
        }

        // AC-15: a locked tile overrides the theme's half opacity: the tile at full strength on lockedFace with a grey edge, the picture
        // faded, the title muted and the reason in detail (its pair is in the skin and passes 4.5:1, UiSkinTests.EveryTextPairPasses).
        [Test]
        public void LockedTileKeepsItsReason()
        {
            string body = File.ReadAllText(Path.Combine(Ui, "SheetPresenter.cs"));
            int at = body.IndexOf("private VisualElement PictureButtons(", System.StringComparison.Ordinal);
            string tiles = body.Substring(at, body.IndexOf("private static bool HasWhy", at) - at);
            Assert.That(tiles, Does.Contain("UiKit.Locked("), "a locked tile is drawn by UiKit.Locked");
            string kit = File.ReadAllText(Path.Combine(Ui, "UiKit.cs"));
            int k = kit.IndexOf("public static void Locked(", System.StringComparison.Ordinal);
            Assert.That(k, Is.GreaterThanOrEqualTo(0), "UiKit.Locked");
            string locked = kit.Substring(k, kit.IndexOf("\n        }", k) - k);
            foreach (string part in new[] { "\"lockedFace\"", "Grey", "Muted", "Detail", "opacity = 1", "LockedPictureOpacity" })
                Assert.That(locked, Does.Contain(part), "UiKit.Locked sets " + part);
            Assert.That(UiSkinTests.Skin().Colour("lockedFace"), Is.Not.Null);
        }
    }
}
