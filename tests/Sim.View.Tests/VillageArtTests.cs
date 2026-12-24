using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sim.View.Tests
{
    /// <summary>The village and town, realistic (US-280, spec 032 §3.12).</summary>
    public class VillageArtTests
    {
        private static readonly string[] Plots = { "school", "clinic", "quarters", "watchman", "hall", "playground", "tower", "generator", "grid", "drains", "collection" };

        private static string Art(string file) => Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender", file);

        // AC-29: every village picture the game draws (39, and the recycling yard's two, US-330) is rendered at 8x.
        [Test]
        public void EveryVillagePictureIsRenderedAt8x()
        {
            var wanted = new List<string>();
            wanted.AddRange(new[] { "house_0_s", "house_0_e", "house_1_e", "house_2_s", "grocery_s", "chemist_e", "dealer_e", "tea_stall_s", "temple_e", "council_hall_s", "dairy_e", "pond", "handpump" }.Select(n => "village_" + n));
            wanted.AddRange(new[] { "school", "school_building", "clinic", "clinic_building", "quarters", "quarters_building", "watchman", "hall", "playground", "tower", "generator", "generator_off", "grid", "drains", "collection", "recycling", "recycling_building" }.Select(n => "village_" + n + "_e"));
            wanted.AddRange(Plots.Select(p => "place_" + p + "_plot"));
            Assert.That(wanted.Distinct().Count(), Is.EqualTo(41));
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(wanted.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(wanted.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x (1,056 px a unit)");
            Assert.That(wanted.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
        }

        // AC-29: the 28 views nothing draws, the co-op's sheet-only view and the 9 old screen pictures are gone, from the manifest,
        // the files and the size table.
        [Test]
        public void RemovedPicturesAreGone()
        {
            var gone = new List<string>();
            foreach (string b in new[] { "chemist", "dealer", "temple" }) gone.AddRange(new[] { "s", "n", "w" }.Select(f => "village_" + b + "_" + f));
            foreach (string b in new[] { "council_hall", "grocery", "tea_stall" }) gone.AddRange(new[] { "e", "n", "w" }.Select(f => "village_" + b + "_" + f));
            gone.AddRange(new[] { "0_n", "0_w", "1_s", "1_n", "1_w", "2_e", "2_n", "2_w" }.Select(f => "village_house_" + f));
            gone.AddRange(new[] { "village_dairy_n", "village_dairy_w" });
            Assert.That(gone.Count, Is.EqualTo(28), "never drawn");
            gone.Add("village_dairy_s");
            gone.AddRange(new[] { "chemist", "council_hall", "dealer", "grocery", "pond", "tea_stall", "temple", "house_0", "house_1" }.Select(p => "place_" + p));
            Assert.That(gone.Distinct().Count(), Is.EqualTo(38));
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(gone.Where(ppu.ContainsKey), Is.Empty, "no manifest row");
            Assert.That(gone.Where(n => File.Exists(Art(n + ".png")) || File.Exists(Art(n + ".png.meta"))), Is.Empty, "no file");
            string sizes = File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "docs", "art", "sprite-world-sizes.json"));
            Assert.That(gone.Where(n => sizes.Contains("\"" + n + "\"")), Is.Empty, "no row in the size table");
        }
    }
}
