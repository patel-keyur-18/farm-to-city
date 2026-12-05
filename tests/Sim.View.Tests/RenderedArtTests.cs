using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Sim.View.Tests
{
    /// <summary>
    /// Every map picture has its realistic render (spec 032 AC-2): each name the game asks <c>SpriteBank</c> for by a fixed string has a
    /// row in <c>sprites.json</c> and its PNG, and the manifest and the files match both ways. Names made from content (a crop and its
    /// stage, a tree, an animal's pose, a person, a building) are checked family by family in the category tests (AC-2's other tests).
    /// </summary>
    public class RenderedArtTests
    {
        private static string Presentation => Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Game", "Presentation");

        /// <summary>The names asked for by fixed strings: every literal in a <c>Rendered(...)</c> or <c>Exactly(...)</c> call that builds no name with <c>+</c>, comparisons left out.</summary>
        private static SortedSet<string> FixedNames()
        {
            var names = new SortedSet<string>();
            var call = new Regex(@"\b(?:Rendered|Exactly)\(([^()]*)\)");
            var literal = new Regex("(?<![=!]=\\s*)\"([a-z0-9_]+)\""); // not a comparison (goodId == "school")
            foreach (string file in Directory.EnumerateFiles(Presentation, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in call.Matches(File.ReadAllText(file)))
                {
                    string args = m.Groups[1].Value;
                    if (args.Contains('+')) continue; // a name made from content: the category tests
                    foreach (Match l in literal.Matches(args)) names.Add(l.Groups[1].Value);
                }
            return names;
        }

        // AC-2: every fixed name the game asks for is rendered; every manifest row has its PNG at its size, and every PNG has its row.
        [Test]
        public void EveryNameSpriteBankAsksForIsRendered()
        {
            var rows = MarkArtTests.Rows();
            SortedSet<string> asked = FixedNames();
            Assert.That(asked.Count, Is.GreaterThan(40), "the scan finds the calls");
            Assert.That(asked.Where(n => !rows.ContainsKey(n)), Is.Empty, "asked for but not rendered");
            foreach (var kv in rows)
            {
                Assert.That(File.Exists(Path.Combine(MarkArtTests.ArtDir, kv.Key + ".png")), kv.Key + " has its PNG");
                Assert.That(MarkArtTests.PngSize(kv.Key, (kv.Value.W, kv.Value.H)), Is.EqualTo((kv.Value.W, kv.Value.H)), kv.Key + "'s PNG matches its row");
            }
            var files = Directory.EnumerateFiles(MarkArtTests.ArtDir, "*.png").Select(f => Path.GetFileNameWithoutExtension(f));
            Assert.That(files.Where(n => !rows.ContainsKey(n)), Is.Empty, "a PNG with no manifest row");
        }

        /// <summary><c>RenderStats.Record</c> rewrites the log one reading a line: a pretty-printed reading breaks its comma join (it did at 9e9e69d3).</summary>
        [Test]
        public void RenderStatsLogIsOneReadingALine()
        {
            string[] lines = File.ReadAllLines(Path.Combine(ViewKit.RepoRoot, "docs", "planning", "render-stats.json"));
            using var doc = System.Text.Json.JsonDocument.Parse(string.Join("\n", lines));
            Assert.That(lines.Length, Is.EqualTo(doc.RootElement.GetArrayLength() + 2), "one reading a line between [ and ]");
            foreach (var r in doc.RootElement.EnumerateArray())
                Assert.That(r.TryGetProperty("view", out _) && r.TryGetProperty("drawCalls", out _), Is.True, "a reading without view or drawCalls");
        }
    }
}
