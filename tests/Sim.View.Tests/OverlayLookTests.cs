using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Sim.View.Tests
{
    /// <summary>US-286 (spec 033 §3.7): the overlay chooser's text readable (gap 5) and its key clear of the round buttons (gap 6).</summary>
    public class OverlayLookTests
    {
        private static string Source()
        {
            return File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Game", "Presentation", "Ui", "OverlayPresenter.cs"));
        }

        private static string Between(string text, string from, string to)
        {
            int a = text.IndexOf(from, System.StringComparison.Ordinal);
            Assert.That(a, Is.GreaterThanOrEqualTo(0), from);
            int b = text.IndexOf(to, a, System.StringComparison.Ordinal);
            Assert.That(b, Is.GreaterThan(a), to);
            return text.Substring(a, b - a);
        }

        // AC-16: the chooser's names and subtitles are ink on sand (6.98:1; wood was 4.05:1) and a layer not open yet takes the locked tiles'
        // look (UiKit.Locked: its reason detail on lockedFace, 6.04:1); both pairs are in UiSkinTests' must-list.
        [Test]
        public void ChooserTextIsReadable()
        {
            string chooser = Between(Source(), "foreach (OverlayChoiceVm c in choices)", "_root.Add(_chooser);");
            Assert.That(chooser, Does.Not.Contain("UiKit.Wood"), "a subtitle in wood on sand is 4.05:1");
            Assert.That(chooser, Does.Not.Contain("GreyDark"), "the muted row's grey on grey is 2.1:1");
            Assert.That(chooser, Does.Contain("if (c.Muted) UiKit.Locked(row, name, sub, null);"), "a muted row is drawn locked");
            Assert.That(chooser, Does.Contain("UiKit.Text(c.Name, 34, UiKit.Ink,"), "the name in ink");
            Assert.That(chooser, Does.Contain("UiKit.Text(c.Sub, 22, UiKit.Ink,"), "the subtitle in ink");
            var skin = UiSkinTests.Skin();
            Assert.That(Sim.View.Views.UiSkin.Contrast(skin.Colour("ink"), skin.Colour("sand")), Is.GreaterThanOrEqualTo(4.5));
            Assert.That(Sim.View.Views.UiSkin.Contrast(skin.Colour("detail"), skin.Colour("lockedFace")), Is.GreaterThanOrEqualTo(4.5));
        }

        // AC-17: the key is anchored left past Collect all and, while it is up, People, Orders and Businesses step aside (Sprint 35's review,
        // Preview 43), so at its full width (5 steps of 150 plus padding and edges) it ends before Menu and the Close button on every screen
        // the game runs on: the HUD's width in units inside the safe area, at 80, 100 and 125% text.
        [Test]
        public void KeyClearsTheRoundButtons()
        {
            string key = Between(Source(), "public void ShowKey(", "public void HideKey()");
            Assert.That(key, Does.Contain("_key.style.left = KeyLeft;"));
            Assert.That(key, Does.Not.Contain("_key.style.right = 0"), "a key stretched across the bottom is centred over the buttons");
            Assert.That(key, Does.Contain("Align.FlexStart"));

            string hud = File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Game", "Presentation", "Ui", "HudPresenter.cs"));
            string aside = Between(hud, "private void ShowRoundButtons()", "\n        }");
            foreach (string b in new[] { "_people", "_orders", "_businesses", "_council" })
                Assert.That(aside, Does.Contain(b + ".style.display = _has"), b + " shown by ShowRoundButtons");
            Assert.That(Regex.Matches(aside, "&& !_overlayOpen").Count, Is.EqualTo(4), "all four step aside while an overlay is up (the council button too, US-104)");
            string setOpen = Between(hud, "public void SetOverlayOpen(bool open)", "\n        }");
            Assert.That(setOpen, Does.Contain("_overlayOpen = open;"));
            Assert.That(setOpen, Does.Contain("ShowRoundButtons();"));
            Assert.That(Regex.Matches(hud, @"_(people|orders|businesses|council)\.style\.display = hud\.").Count, Is.Zero, "no other line shows them from the HUD's model");

            float collectRight = Num(hud, @"_collectHolder\.style\.left = ([\d.]+);") + Num(hud, @"_collect\.style\.minWidth = ([\d.]+);");
            float menuRight = Num(hud, @"menu\.style\.right = ([\d.]+);") + Num(hud, @"VisualElement menu = RoundButton\(([\d.]+),");
            Assert.That(Num(hud, @"_overlays\.style\.right = ([\d.]+);"), Is.LessThanOrEqualTo(Num(hud, @"menu\.style\.right = ([\d.]+);")), "Close stands over Menu");
            const float keyWidth = 5 * 150f + 2 * 24f + 2 * 4f, gap = 12f;
            float left = Num(Source(), @"public const float KeyLeft = ([\d.]+)f;");
            Assert.That(left, Is.GreaterThan(collectRight), "past Collect all");
            // iPhone 13 (2,119 units, 118 of safe area each side) and a 16:9 screen (1,920), each at 80, 100 and 125% text.
            foreach (float screen in new[] { 2119f - 2 * 118f, 1920f })
                foreach (float text in new[] { 0.8f, 1.0f, 1.25f })
                {
                    float width = screen / text;
                    Assert.That(left + keyWidth + gap, Is.LessThanOrEqualTo(width - menuRight), "the key ends before Menu at " + width + " units");
                }
        }

        private static float Num(string text, string pattern)
        {
            Match m = Regex.Match(text, pattern);
            Assert.That(m.Success, Is.True, pattern);
            return float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
        }
    }
}
