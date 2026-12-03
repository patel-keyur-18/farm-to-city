using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Sim.View.Tests
{
    /// <summary>The UI's icons (spec 033 §3.4, US-285): all rendered realistic, at their sizes, the old art gone, and every icon the game asks for there.</summary>
    public class IconArtTests
    {
        private static string Root => ViewKit.RepoRoot;
        private static string Presentation => Path.Combine(Root, "unity", "FarmToCity", "Assets", "Game", "Presentation");
        private static string Blender => Path.Combine(Root, "tools", "blender");

        /// <summary>The icon rows of sprites.json: name, width, height and look.</summary>
        private static Dictionary<string, (int W, int H, string Look)> Icons()
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(MarkArtTests.ArtDir, "sprites.json")));
            return doc.RootElement.GetProperty("sprites").EnumerateArray()
                .Where(e => e.GetProperty("name").GetString().StartsWith("icon_"))
                .ToDictionary(e => e.GetProperty("name").GetString(),
                              e => (e.GetProperty("w").GetInt32(), e.GetProperty("h").GetInt32(), e.TryGetProperty("look", out JsonElement l) ? l.GetString() : null));
        }

        // AC-4: the 78 icons are rendered (look "material"), 256 square (the business icon 224, gap 5), their PNGs match; the old art is gone:
        // no icon builder left in render.py, the Overlays picture no longer drawn in code; health is a green cross, not the Red Cross emblem.
        [Test]
        public void EveryIconIsMaterial()
        {
            var icons = Icons();
            Assert.That(icons.Count, Is.EqualTo(78), "33 goods, 29 objects, 7 weather, 3 stars, 6 medallions");
            foreach (var kv in icons)
            {
                Assert.That(kv.Value.Look, Is.EqualTo("material"), kv.Key + " is rendered by real_icons.py");
                int side = kv.Key == "icon_business" ? 224 : 256;
                Assert.That((kv.Value.W, kv.Value.H), Is.EqualTo((side, side)), kv.Key + " is " + side + " square");
                Assert.That(MarkArtTests.PngSize(kv.Key, (kv.Value.W, kv.Value.H)), Is.EqualTo((kv.Value.W, kv.Value.H)), kv.Key + "'s PNG matches its row");
            }
            string render = File.ReadAllText(Path.Combine(Blender, "render.py"));
            Assert.That(Regex.Matches(render, @"^def icon_\w+\(", RegexOptions.Multiline), Is.Empty, "render.py builds no icon");
            Assert.That(Regex.IsMatch(render, "ICONS\\[\"icon_"), Is.False, "render.py registers no icon");
            string real = File.ReadAllText(Path.Combine(Blender, "real_icons.py"));
            foreach (string name in icons.Keys)
                Assert.That(real, Does.Contain("\"" + name + "\":"), name + " is in real_icons.py's list");
            Assert.That(File.ReadAllText(Path.Combine(Presentation, "Art", "SpriteBank.cs")), Does.Not.Contain("OverlaysIcon"), "the Overlays picture is no longer drawn in code");
            Match health = Regex.Match(real, "MARK = \\{\"health\": 0x([0-9A-Fa-f]{6})\\}");
            Assert.That(health.Success, "the health mark's colour is named");
            int rgb = System.Convert.ToInt32(health.Groups[1].Value, 16);
            Assert.That((rgb >> 8) & 255, Is.GreaterThan(((rgb >> 16) & 255) + 40), "the health cross is green, not red (gap 3)");
        }

        // AC-5: every icon the game asks for exists: each good in content by IconBank.Good's rules, every weather, the three stars, and every
        // "icon_..." literal in the UI's code and Sim.View.
        [Test]
        public void EveryAskedIconExists()
        {
            var icons = Icons();
            var missing = new List<string>();
            using (JsonDocument goods = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "content", "goods.json"))))
                foreach (JsonElement g in goods.RootElement.GetProperty("goods").EnumerateArray())
                {
                    string id = g.GetProperty("id").GetString();
                    string asked = IconFor(id, icons);   // IconBank.Good: seeds, saplings, chemical fertiliser and milk by kind, then icon_good_<id>, then icon_<id>
                    if (!icons.ContainsKey(asked)) missing.Add("good " + id + " (" + asked + ")");
                }
            using (JsonDocument weather = JsonDocument.Parse(File.ReadAllText(Path.Combine(Root, "content", "weather.json"))))
                foreach (JsonElement w in weather.RootElement.GetProperty("weatherTypes").EnumerateArray())
                    if (!icons.ContainsKey("icon_weather_" + w.GetProperty("id").GetString())) missing.Add("weather " + w.GetProperty("id").GetString());
            for (int k = 0; k < 3; k++)
                if (!icons.ContainsKey("icon_star_" + k)) missing.Add("star " + k);
            var literal = new Regex("\"(icon_[a-z0-9_]*[a-z0-9])\"");   // whole names, not prefixes like "icon_good_"
            foreach (string file in Directory.EnumerateFiles(Presentation, "*.cs", SearchOption.AllDirectories)
                                             .Concat(Directory.EnumerateFiles(Path.Combine(Root, "sim", "Sim.View"), "*.cs", SearchOption.AllDirectories)))
                foreach (Match m in literal.Matches(File.ReadAllText(file)))
                    if (!icons.ContainsKey(m.Groups[1].Value)) missing.Add(Path.GetFileName(file) + " " + m.Groups[1].Value);
            // A bare picture name a view asks for ("business", "savings") resolves: a case of SheetPresenter.Thumbnail, a sprite of its own
            // name, icon_<name> or icon_good_<name> (IconBank.Good's fallbacks), or a person or place drawn by its own path. A typo would
            // otherwise draw the sack or nothing.
            var sprites = new HashSet<string>(Sprites());
            var cases = new HashSet<string>(Regex.Matches(File.ReadAllText(Path.Combine(Presentation, "Ui", "SheetPresenter.cs")), "case \"([a-z0-9_]+)\":")
                                                 .Select(m => m.Groups[1].Value));
            var bare = new Regex("Icon = \"([a-z0-9_]*[a-z0-9])\"");
            foreach (string file in Directory.EnumerateFiles(Path.Combine(Root, "sim", "Sim.View"), "*.cs", SearchOption.AllDirectories))
                foreach (Match m in bare.Matches(File.ReadAllText(file)))
                {
                    string n = m.Groups[1].Value;
                    bool drawn = cases.Contains(n) || sprites.Contains(n) || icons.ContainsKey("icon_" + n) || icons.ContainsKey("icon_good_" + n)
                                 || n == "people" || n.StartsWith("person_") || n.StartsWith("place_") || NoPictureYet.Contains(n);
                    if (!drawn) missing.Add(Path.GetFileName(file) + " Icon " + n);
                }
            Assert.That(missing, Is.Empty);
        }

        // Sheet headers that draw no picture since Sprints 23 and 25 (the building-materials sheet, a manager's report), found by the
        // Sprint 34 review and left to the owner (ADR 0202). Nothing else may join this list unnoticed.
        private static readonly string[] NoPictureYet = { "brick", "chart" };

        private static IEnumerable<string> Sprites()
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(MarkArtTests.ArtDir, "sprites.json")));
            return doc.RootElement.GetProperty("sprites").EnumerateArray().Select(e => e.GetProperty("name").GetString()).ToList();
        }

        // A copy of IconBank.Good's rules (Presentation can't be referenced from here): change both together.
        private static string IconFor(string id, Dictionary<string, (int, int, string)> icons)
        {
            if (id.StartsWith("seed_")) return "icon_seed";
            if (id.StartsWith("sapling_")) return "icon_sapling";
            if (id == "fertiliser_chemical") return "icon_fertiliser";
            if (id.StartsWith("milk_")) return "icon_good_milk";
            return icons.ContainsKey("icon_good_" + id) ? "icon_good_" + id : "icon_" + id;
        }
    }
}
