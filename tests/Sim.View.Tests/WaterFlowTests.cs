using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The flowing river and the ground's variants (US-273, ADR 0184): the loop, and that every rendered frame and variant exists at one size.</summary>
    public class WaterFlowTests
    {
        private sealed record Entry(string Name, int W, int H, double PivotX, double PivotY, double Ppu);

        private static Entry[] Manifest()
        {
            string path = Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender", "sprites.json");
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(path));
            return doc.RootElement.GetProperty("sprites").EnumerateArray()
                .Select(e => new Entry(e.GetProperty("name").GetString(), e.GetProperty("w").GetInt32(), e.GetProperty("h").GetInt32(), e.GetProperty("pivotX").GetDouble(), e.GetProperty("pivotY").GetDouble(),
                    e.TryGetProperty("ppu", out JsonElement p) ? p.GetDouble() : 0))
                .ToArray();
        }

        // 12 frames at 10 a second: a loop of 1.2 s that comes back to frame 0, every frame in range, none skipped.
        [Test]
        public void TheLoopIsTwelveFramesAtTenAndComesBack()
        {
            Assert.That(WaterFlow.Frame(0f, false), Is.EqualTo(0));
            Assert.That(WaterFlow.Frame(0.95f, false), Is.EqualTo(9));
            Assert.That(WaterFlow.Frame(1.19f, false), Is.EqualTo(11));
            Assert.That(WaterFlow.Frame(1.2f, false), Is.EqualTo(0), "back to the start after 1.2 s");
            int last = WaterFlow.Frame(0f, false);
            for (int i = 1; i < 600; i++)
            {
                int f = WaterFlow.Frame(i * 0.1f + 0.01f, false);
                Assert.That(f, Is.InRange(0, WaterFlow.Frames - 1));
                Assert.That(f, Is.EqualTo((last + 1) % WaterFlow.Frames), "one frame at a time");
                last = f;
            }
        }

        // Reduced motion holds the first frame at any time.
        [Test]
        public void ReducedMotionHoldsFrameZero()
        {
            foreach (float t in new[] { 0f, 0.35f, 7.7f, 1234.5f }) Assert.That(WaterFlow.Frame(t, true), Is.EqualTo(0));
        }

        // AC-23: the river and the canal in water flow; the dry canal, both channels, the pours and everything else stay still.
        [Test]
        public void OnlyTheRiverAndTheCanalInWaterFlow()
        {
            foreach (string flowing in new[] { "ground_water", "edge_water", "canal_x" })
            {
                Assert.That(WaterFlow.FrameName(flowing, 3), Is.EqualTo(flowing + "_3"));
                Assert.That(WaterFlow.FrameName(flowing + "_11", 0), Is.EqualTo(flowing + "_0"), "from any frame to any frame");
            }
            foreach (string still in new[] { "canal_x_dry", "canal_end", "channel_y", "channel_y_dry", "channel_gate", "pump_outlet", "tubewell", "water_trough",
                "ground_soil", "ground_grass_1", "canal_x_", "canal_x_-1", "ground_water_dry", "", null })
                Assert.That(WaterFlow.FrameName(still, 5), Is.Null, still);
        }

        // The ground and edge water and the canal each have all 12 frames, every frame the same size and pivot as the others (a swap never
        // moves the water), and no two frames the same picture (a render that ignored the frame would stand still).
        [Test]
        public void EveryWaterFrameIsRenderedAtOneSizeAndPivot()
        {
            Entry[] all = Manifest();
            foreach (string prefix in new[] { "ground_water", "edge_water", "canal_x" })
            {
                Entry[] frames = Enumerable.Range(0, WaterFlow.Frames).Select(i => all.SingleOrDefault(e => e.Name == prefix + "_" + i)).ToArray();
                Assert.That(frames, Has.None.Null, prefix + " has all " + WaterFlow.Frames + " frames");
                Assert.That(frames.Select(f => (f.W, f.H, f.Ppu)).Distinct().Count(), Is.EqualTo(1), prefix + " frames share one size and scale");
                Assert.That(frames.Select(f => (Math.Round(f.PivotX, 4), Math.Round(f.PivotY, 4))).Distinct().Count(), Is.EqualTo(1), prefix + " frames share one pivot");
                string folder = Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender");
                var pictures = Enumerable.Range(0, WaterFlow.Frames).Select(i => Convert.ToBase64String(SHA256.HashData(File.ReadAllBytes(Path.Combine(folder, prefix + "_" + i + ".png")))));
                Assert.That(pictures.Distinct().Count(), Is.EqualTo(WaterFlow.Frames), prefix + " frames all differ");
            }
        }

        // Grass, earth, soil and scrub each have every variant the hash can pick, at the base's size and pivot (a variant never moves an acre).
        [Test]
        public void EveryGroundVariantIsRenderedAtTheBaseSizeAndPivot()
        {
            Entry[] all = Manifest();
            foreach (string kind in new[] { "ground_grass", "ground_earth", "ground_soil", "ground_scrub" })
            {
                Entry baseEntry = all.Single(e => e.Name == kind);
                for (int v = 1; v < GroundVariants.Count; v++)
                {
                    Entry variant = all.SingleOrDefault(e => e.Name == kind + "_" + v);
                    Assert.That(variant, Is.Not.Null, kind + " variant " + v);
                    Assert.That((variant.W, variant.H), Is.EqualTo((baseEntry.W, baseEntry.H)), kind + "_" + v + " size");
                    Assert.That(variant.PivotX, Is.EqualTo(baseEntry.PivotX).Within(1e-4), kind + "_" + v + " pivot x");
                    Assert.That(variant.PivotY, Is.EqualTo(baseEntry.PivotY).Within(1e-4), kind + "_" + v + " pivot y");
                }
            }
        }
    }
}
