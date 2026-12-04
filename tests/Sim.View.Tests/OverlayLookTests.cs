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

        // AC-17: the key is anchored left past Collect all (left 32 + width 380 = 412) and, at its full width (5 steps of 150 plus padding and
        // edges), ends before the round buttons; never centred across the bottom, where it covered Businesses.
        [Test]
        public void KeyClearsTheRoundButtons()
        {
            string key = Between(Source(), "public void ShowKey(", "public void HideKey()");
            Assert.That(key, Does.Contain("_key.style.left = KeyLeft;"));
            Assert.That(key, Does.Not.Contain("_key.style.right = 0"), "a key stretched across the bottom is centred over the buttons");
            Assert.That(key, Does.Contain("Align.FlexStart"));
            const float collectRight = 32.46f + 380f, businessesLeft = 1246f, keyWidth = 5 * 150f + 2 * 24f + 2 * 4f; // the Editor's 16:9 view, the narrowest
            Match m = Regex.Match(Source(), @"public const float KeyLeft = ([\d.]+)f;");
            Assert.That(m.Success, Is.True, "OverlayPresenter.KeyLeft");
            float left = float.Parse(m.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture);
            Assert.That(left, Is.GreaterThan(collectRight));
            Assert.That(left + keyWidth, Is.LessThan(businessesLeft));
        }
    }
}
