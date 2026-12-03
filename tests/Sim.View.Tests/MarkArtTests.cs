using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The map's code-drawn pictures and markers, rendered at 8x (US-281, spec 032 §3.13).</summary>
    public class MarkArtTests
    {
        internal sealed class Row { public int W, H; public double PivotX, PivotY, Ppu; }

        internal static string ArtDir => Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender");

        internal static Dictionary<string, Row> Rows()
        {
            using JsonDocument doc = JsonDocument.Parse(File.ReadAllText(Path.Combine(ArtDir, "sprites.json")));
            double manifest = doc.RootElement.GetProperty("pixelsPerUnit").GetDouble();
            return doc.RootElement.GetProperty("sprites").EnumerateArray().ToDictionary(e => e.GetProperty("name").GetString(), e => new Row
            {
                W = e.GetProperty("w").GetInt32(), H = e.GetProperty("h").GetInt32(),
                PivotX = e.GetProperty("pivotX").GetDouble(), PivotY = e.GetProperty("pivotY").GetDouble(),
                Ppu = e.TryGetProperty("ppu", out JsonElement p) ? p.GetDouble() : manifest,
            });
        }

        /// <summary>
        /// A PNG's width and height, from its header. CI checks the art out without Git LFS, so there the file is LFS's pointer and holds no
        /// size: then <paramref name="row"/> is returned and only a full checkout (every local run) compares the pixels. Anything that is
        /// neither a PNG nor an LFS pointer fails.
        /// </summary>
        internal static (int, int) PngSize(string name, (int, int) row) => PngSize(ArtDir, name, row);

        /// <summary>The same, for a PNG in another folder (the UI's frames in <c>Resources/Art/Ui</c>).</summary>
        internal static (int, int) PngSize(string dir, string name, (int, int) row)
        {
            byte[] b = new byte[24];
            using (FileStream f = File.OpenRead(Path.Combine(dir, name + ".png"))) f.ReadExactly(b, 0, 24);
            if (System.Text.Encoding.ASCII.GetString(b).StartsWith("version https://git-lfs", System.StringComparison.Ordinal)) return row; // a Git LFS pointer
            Assert.That(b.Take(8), Is.EqualTo(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }), name + " is a PNG");
            return ((b[16] << 24) | (b[17] << 16) | (b[18] << 8) | b[19], (b[20] << 24) | (b[21] << 16) | (b[22] << 8) | b[23]);
        }

        // AC-34: each mark at 1,056 px a unit; the oval and the acre marks keep the old Painter frame (132 x 66 and 140 x 74 at 132 px a unit)
        // and centre pivot; the arrow and markers keep their pivot (the arrow's tip, the marker's foot) at their new, smaller size.
        [Test]
        public void EveryMarkIsRenderedAt8xAtItsSize()
        {
            Dictionary<string, Row> rows = Rows();
            var acre = new[] { "mark_ring", "mark_lit", "mark_smoke", "mark_hatch" };
            var pieces = new[] { "mark_arrow", "marker_ready", "marker_spoil", "marker_pest" };
            foreach (string n in acre.Concat(pieces).Append("mark_oval"))
            {
                Assert.That(rows.ContainsKey(n), n + " rendered");
                Row r = rows[n];
                Assert.That(r.Ppu, Is.EqualTo(1056), n + " at 8x");
                Assert.That(PngSize(n, (r.W, r.H)), Is.EqualTo((r.W, r.H)), n + "'s PNG matches its row");
            }
            Row oval = rows["mark_oval"];
            Assert.That((oval.W / oval.Ppu, oval.H / oval.Ppu, oval.PivotX, oval.PivotY), Is.EqualTo((132 / 132.0, 66 / 132.0, 0.5, 0.5)), "the oval's old frame and pivot");
            foreach (string n in acre)
            {
                Row r = rows[n];
                Assert.That(r.W / r.Ppu, Is.EqualTo(140 / 132.0).Within(1e-9), n + " width");
                Assert.That(r.H / r.Ppu, Is.EqualTo(74 / 132.0).Within(1e-9), n + " height");
                Assert.That((r.PivotX, r.PivotY), Is.EqualTo((0.5, 0.5)), n + " pivot");
            }
            Row arrow = rows["mark_arrow"];
            Assert.That((arrow.PivotX, arrow.PivotY), Is.EqualTo((0.5, 0.0)), "the arrow's pivot at its tip");
            Assert.That(arrow.W / arrow.Ppu, Is.InRange(0.10, 0.12), "the arrow about 0.11 units wide (was 0.20)");
            foreach (string n in pieces.Skip(1))
            {
                Row r = rows[n];
                Assert.That((r.PivotX, r.PivotY), Is.EqualTo((0.5, 0.0)), n + " stands on its foot");
                Assert.That(r.W / r.Ppu, Is.InRange(0.15, 0.20), n + " about 0.18 units wide (was 0.35)");
            }
        }

        // AC-35: every animal picture the map draws stands on an oval no wider than the picture.
        [Test]
        public void EveryAnimalHasAnOval()
        {
            Dictionary<string, Row> rows = Rows();
            var animals = new List<string> { "village_cow", "village_buffalo" };
            foreach (string kind in new[] { "buffalo", "cow", "bullock" })
                animals.AddRange(new[] { "stand", "eat", "lie" }.Select(pose => "animal_" + kind + "_" + pose));
            Row oval = rows["mark_oval"];
            foreach (string n in animals)
            {
                float k = ContactOvals.For(n);
                Assert.That(k, Is.GreaterThan(0f), n + " has an oval");
                Assert.That(k * oval.W / oval.Ppu, Is.LessThanOrEqualTo(rows[n].W / rows[n].Ppu), n + "'s oval no wider than its picture");
            }
            Assert.That(ContactOvals.For("animal_cow_lie"), Is.GreaterThan(ContactOvals.For("animal_cow_stand")), "a lying animal spreads wider");
            Assert.That(new[] { "hut", "tree_neem", "cattle_manger", null }.Select(ContactOvals.For), Is.All.EqualTo(0f), "only animals");
        }
    }
}
