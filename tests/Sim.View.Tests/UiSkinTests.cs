using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The UI's skin (spec 033, US-284, ADR 0200): today's glossy look recoloured, the madder ribbon, contrast, no colour or outline in code.</summary>
    public class UiSkinTests
    {
        private static string Assets => Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets");
        private static string UiDir => Path.Combine(Assets, "Resources", "Art", "Ui");
        private static string Presentation => Path.Combine(Assets, "Game", "Presentation");

        internal static UiSkin Skin() => UiSkin.Parse(File.ReadAllText(Path.Combine(UiDir, "ui-skin.json")));

        /// <summary>The screens' code: the UI's builders and the GameRoot partials that make cards and toasts (not the map, not the dev panel).</summary>
        private static IEnumerable<string> UiCode() =>
            Directory.GetFiles(Path.Combine(Presentation, "Ui"), "*.cs").Concat(Directory.GetFiles(Presentation, "GameRoot*.cs"));

        // AC-1: the rendered frames (the owner took the glossy look, Preview 38: only the ribbon is rendered), each no larger than
        // 512 px, sliced, and the manifest matches the files.
        [Test]
        public void EveryFrameIsRenderedAndSliced()
        {
            UiSkin skin = Skin();
            Assert.That(skin.Frames.Select(f => f.Name), Is.EquivalentTo(new[] { "ribbon" }), "the frames spec 033 §3.1 lists");
            foreach (UiSkin.Frame f in skin.Frames)
            {
                Assert.That(f.W <= 512 && f.H <= 512, f.Name + " at most 512 px");
                Assert.That(MarkArtTests.PngSize(UiDir, f.Name, (f.W, f.H)), Is.EqualTo((f.W, f.H)), f.Name + "'s PNG matches its row");
                Assert.That(f.Look, Is.EqualTo("material"), f.Name + " rendered");
                Assert.That(f.Slice.Length, Is.EqualTo(4), f.Name + " has four slice borders");
                Assert.That(f.Slice.All(x => x >= 0) && f.Slice.Any(x => x > 0), f.Name + " is sliced");
                Assert.That(f.Slice[0] + f.Slice[2] < f.W && f.Slice[1] + f.Slice[3] < f.H, f.Name + "'s borders leave a middle");
            }
            string[] pngs = Directory.GetFiles(UiDir, "*.png").Select(Path.GetFileNameWithoutExtension).ToArray();
            Assert.That(pngs, Is.EquivalentTo(skin.Frames.Select(f => f.Name)), "every PNG in Art/Ui has a row, and every row a PNG");
        }

        // AC-2: every text colour the skin pairs with a face is at least 4.5:1 (WCAG); disabled controls are exempt and not listed.
        [Test]
        public void EveryTextPairPasses()
        {
            UiSkin skin = Skin();
            Assert.That(skin.Pairs, Is.Not.Empty);
            foreach ((string text, string on) in skin.Pairs)
            {
                double c = UiSkin.Contrast(skin.Colour(text), skin.Colour(on));
                Assert.That(c, Is.GreaterThanOrEqualTo(4.5), text + " on " + on + " is " + c.ToString("0.00") + ":1");
            }
            // The pairs the glossy buttons, badges, HUD and ribbon draw are among them (a pair left out is a pair never checked).
            var pairs = skin.Pairs.ToList();
            Assert.That(pairs.Distinct().Count(), Is.EqualTo(pairs.Count), "no pair listed twice");
            foreach ((string, string) must in new[] { ("white", "green"), ("white", "red"), ("ink", "sand"), ("ink", "cream"), ("wood", "cream"),
                                                      ("cream", "woodBar"), ("gold", "woodBar"), ("cream", "ribbon"), ("saffronInk", "cream"), ("detail", "creamDark"),
                                                      ("white", "saffronInk"), ("white", "sandDark"), ("white", "redDark"),
                                                      ("detail", "lockedFace") }) // a locked tile's reason (spec 033 §3.7 gap 2)
                Assert.That(pairs, Does.Contain(must), must + " is checked");
        }

        // AC-3: the skin's frames take at most 5 MB (w × h × 4/3) and the icons at most 6.8 MB for the 78 of spec 033 plus 0.3 MB for the 3 goods icons US-304 adds (milled rice, mustard oil, oil cake) and 0.4 MB for the 4 US-162 adds, and 0.2 MB for cotton and cottonseed (US-352, US-353).
        [Test]
        public void SkinMemoryUnderBudget()
        {
            Assert.That(Skin().MemoryBytes(), Is.LessThanOrEqualTo(5_000_000), "the frames");
            long icons = MarkArtTests.Rows().Where(r => r.Key.StartsWith("icon_")).Sum(r => (long)r.Value.W * r.Value.H * 4 / 3);
            Assert.That(icons, Is.LessThanOrEqualTo(9_640_000), "the icons"); // 0.44 MB for the City titles' 5 crests (US-165), 0.8 MB for the share market and its companies' 8 signs (US-357), 0.7 MB for the mall's 8 trades (US-354), 0.2 MB for cotton and cottonseed (US-352, US-353, spec 050's picture list), 0.4 MB for the 4 packed goods icons US-162 adds (chips, cornflakes, fruit pulp, packed milk)
        }

        private static readonly Regex ColourLiteral = new Regex(@"Painter\.Hex\(|new Color\(|new Color32\(|\bColor\.(white|black|clear|red|green|blue|yellow|grey|gray|cyan|magenta)\b");

        // AC-6: no colour is written in the UI's code outside UiKit (which reads them all from the skin).
        [Test]
        public void NoColourOutsideTheSkin()
        {
            var found = new List<string>();
            foreach (string file in UiCode().Where(f => Path.GetFileName(f) != "UiKit.cs"))
            {
                string[] lines = File.ReadAllLines(file);
                for (int i = 0; i < lines.Length; i++)
                    if (ColourLiteral.IsMatch(lines[i])) found.Add(Path.GetFileName(file) + ":" + (i + 1) + "  " + lines[i].Trim());
            }
            Assert.That(found, Is.Empty, "colours written outside the skin");
            string kit = File.ReadAllText(Path.Combine(Presentation, "Ui", "UiKit.cs"));
            Assert.That(Regex.IsMatch(kit, @"Painter\.Hex\(|0x[0-9A-Fa-f]{6}"), Is.False, "UiKit reads its colours from the skin, not from hex in code");
        }

        // AC-7: no text has an outline (white on the green passes 4.5:1 without one).
        [Test]
        public void NoTextOutline()
        {
            foreach (string file in UiCode())
                Assert.That(File.ReadAllText(file), Does.Not.Contain("unityTextOutline"), Path.GetFileName(file) + " outlines text");
        }

        // AC-13: the fonts are Baloo 2 Bold and Noto Sans (Regular, Bold); English only, so no Devanagari font anywhere.
        [Test]
        public void FontsAreTheEnglishSet()
        {
            string[] fonts = Directory.GetFiles(Path.Combine(Assets, "Resources", "Fonts"), "*.ttf").Select(Path.GetFileName).ToArray();
            Assert.That(fonts, Is.EquivalentTo(new[] { "Baloo2-Bold.ttf", "NotoSans-Regular.ttf", "NotoSans-Bold.ttf" }));
            Assert.That(Directory.GetFiles(Assets, "*", SearchOption.AllDirectories).Where(f => f.IndexOf("devanagari", System.StringComparison.OrdinalIgnoreCase) >= 0), Is.Empty);
        }
    }
}
