using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using Row = Sim.View.Tests.MarkArtTests.Row;

namespace Sim.View.Tests
{
    /// <summary>The fire, the signs and the weather's textures, rendered realistic (US-282, spec 032 §3.14).</summary>
    public class EffectArtTests
    {
        /// <summary>The size table's row (AC-1): frame width and height, and the pivot from the left and bottom, in world units.</summary>
        private static Dictionary<string, (double W, double H, double Px, double Py)> Recorded()
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "docs", "art", "sprite-world-sizes.json")));
            return doc.RootElement.GetProperty("sprites").EnumerateArray().ToDictionary(e => e.GetProperty("name").GetString(),
                e => (e.GetProperty("w").GetDouble(), e.GetProperty("h").GetDouble(), e.GetProperty("px").GetDouble(), e.GetProperty("py").GetDouble()));
        }

        /// <summary>The rendered sprite at 8x, its PNG matching its row, within AC-1 of the recorded picture (frame 5%, anchor 0.01 units).</summary>
        private static void AtTodaysFrame(Dictionary<string, Row> rows, string name, (double W, double H, double Px, double Py) was)
        {
            Assert.That(rows.ContainsKey(name), name + " rendered");
            Row r = rows[name];
            Assert.That(r.Ppu, Is.EqualTo(1056), name + " at 8x");
            Assert.That(MarkArtTests.PngSize(name, (r.W, r.H)), Is.EqualTo((r.W, r.H)), name + "'s PNG matches its row");
            double w = r.W / r.Ppu, h = r.H / r.Ppu;
            Assert.That(w, Is.EqualTo(was.W).Within(0.05 * was.W), name + " width");
            Assert.That(h, Is.EqualTo(was.H).Within(0.05 * was.H), name + " height");
            Assert.That(r.PivotX * w - w / 2, Is.EqualTo(was.Px - was.W / 2).Within(0.01), name + " anchor across");
            Assert.That(r.PivotY * h, Is.EqualTo(was.Py).Within(0.01), name + " anchor up");
        }

        // AC-36: the fire's 8 frames, its smoke and the two signs at 8x within AC-1; the frames one size and pivot (within a pixel); the
        // old single fire_flames gone.
        [Test]
        public void EveryEffectIsRenderedAt8x()
        {
            Dictionary<string, Row> rows = MarkArtTests.Rows();
            var recorded = Recorded();
            string[] frames = Enumerable.Range(0, 8).Select(i => "fire_flames_" + i).ToArray();
            foreach (string n in frames) AtTodaysFrame(rows, n, recorded["fire_flames"]);
            Row first = rows[frames[0]];
            foreach (string n in frames.Skip(1))
            {
                Row r = rows[n];
                Assert.That((r.W, r.H), Is.EqualTo((first.W, first.H)), n + " the first frame's size");
                Assert.That(r.PivotX * r.W, Is.EqualTo(first.PivotX * first.W).Within(1.0), n + " the first frame's pivot across");
                Assert.That(r.PivotY * r.H, Is.EqualTo(first.PivotY * first.H).Within(1.0), n + " the first frame's pivot up");
            }
            Assert.That(rows.ContainsKey("fire_flames_8"), Is.False, "8 frames, no more");
            Assert.That(rows.ContainsKey("fire_flames"), Is.False, "the old single picture has no row");
            Assert.That(File.Exists(Path.Combine(MarkArtTests.ArtDir, "fire_flames.png")), Is.False, "the old single picture is deleted");
            foreach (string n in new[] { "fire_smoke", "sign_sale", "sign_locked" }) AtTodaysFrame(rows, n, recorded[n]);
        }

        // AC-38: the rime a rendered 2-unit tile (1,056 px at 528 a unit, as the old 256 px at 128), the cloud shadow a rendered one-unit
        // shape (512 px at 512, as the old soft blob), each centred.
        [Test]
        public void WeatherTexturesAreRendered()
        {
            Dictionary<string, Row> rows = MarkArtTests.Rows();
            var recorded = Recorded();
            foreach ((string n, int px, double ppu, double units) in new[] { ("weather_rime", 1056, 528.0, 2.0), ("weather_cloud", 512, 512.0, 1.0) })
            {
                Assert.That(rows.ContainsKey(n), n + " rendered");
                Row r = rows[n];
                Assert.That((r.W, r.H, r.Ppu), Is.EqualTo((px, px, ppu)), n + "'s size and pixels a unit");
                Assert.That(MarkArtTests.PngSize(n, (r.W, r.H)), Is.EqualTo((px, px)), n + "'s PNG matches its row");
                Assert.That((r.PivotX, r.PivotY), Is.EqualTo((0.5, 0.5)), n + " centred");
                Assert.That(recorded[n], Is.EqualTo((units, units, units / 2, units / 2)), n + "'s row in the size table");
            }
        }
    }
}
