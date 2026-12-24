using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sim.View.Tests
{
    /// <summary>Your businesses and stalls, realistic (US-279, spec 032 §3.11).</summary>
    public class BusinessArtTests
    {
        private static readonly string[] Houses = { "flour_mill", "bakery", "dairy", "brick_kiln", "tuition", "restaurant", "kirana" };
        private static readonly string[] SmallShops = { "veg_stall", "tea_stall", "sweet_shop" };

        private static string Art(string file) => Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender", file);

        // AC-25: every business picture the game draws (51 as before, the 6 new) and the two smoke pictures are rendered at 8x.
        [Test]
        public void EveryBusinessPictureIsRenderedAt8x()
        {
            var wanted = new List<string>();
            foreach (string b in Houses) wanted.AddRange(new[] { b + "_s", b + "_building_s" });
            foreach (string s in SmallShops) wanted.AddRange(new[] { s + "_s", s + "_building_s" });
            for (int p = 1; p <= 3; p++)
            {
                foreach (string s in SmallShops.Concat(new[] { "restaurant", "kirana" })) wanted.Add(s + "_pitch_" + p);
                wanted.AddRange(new[] { "pitch_empty_" + p, "pitch_building_" + p });
                wanted.AddRange(new[] { "veg", "chai", "sweets", "meals" }.Select(k => "newcomer_" + k + "_pitch_" + p));
            }
            wanted.AddRange(new[] { "veg", "chai", "sweets", "meals" }.Select(k => "newcomer_" + k + "_cart_s"));
            Assert.That(wanted.Distinct().Count(), Is.EqualTo(51 + 6));
            wanted.AddRange(new[] { "kiln_smoke", "kitchen_smoke" });
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(wanted.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(wanted.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x (1,056 px a unit)");
            Assert.That(wanted.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
        }

        // US-304 (spec 038 §12): the rice and oil mill's nine pictures (three sizes open and going up, three smokes) are rendered at 8x.
        [Test]
        public void RiceMillPicturesAreRendered()
        {
            var wanted = new List<string>();
            foreach (string size in new[] { "", "_1", "_2" })
                wanted.AddRange(new[] { "rice_oil_mill" + size + "_s", "rice_oil_mill" + size + "_building_s", "rice_mill_smoke" + size });
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(wanted.Count, Is.EqualTo(9));
            Assert.That(wanted.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(wanted.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x");
            Assert.That(wanted.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
        }

        // US-305 (spec 038 §12): the construction firm's six yards (three sizes open and going up) and the For sale sign are rendered at 8x.
        [Test]
        public void ConstructionFirmPicturesAreRendered()
        {
            var wanted = new List<string> { "house_for_sale_sign", "truck_company_s", "truck_company_building_s", "bus_company_s", "bus_company_building_s" };
            foreach (string size in new[] { "", "_1", "_2" })
                wanted.AddRange(new[] { "construction_firm" + size + "_s", "construction_firm" + size + "_building_s" });
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(wanted.Count, Is.EqualTo(11));
            Assert.That(wanted.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(wanted.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x");
            Assert.That(wanted.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
        }

        // US-316 (spec 038 §12): the hardware store, open and going up, is rendered at 8x.
        [Test]
        public void HardwareStorePicturesAreRendered()
        {
            var wanted = new List<string> { "hardware_store_s", "hardware_store_building_s" };
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(wanted.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(wanted.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x");
            Assert.That(wanted.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
        }

        // US-329 (spec 043 §3.8): the tailor's and carpenter's pictures (acre, going up, three pitches) and the cloth are rendered.
        [Test]
        public void TailorAndCarpenterPicturesAreRendered()
        {
            var wanted = new List<string> { "icon_good_cloth" };
            foreach (string s in new[] { "tailor", "carpenter" })
                wanted.AddRange(new[] { s + "_s", s + "_building_s", s + "_pitch_1", s + "_pitch_2", s + "_pitch_3" });
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(wanted.Where(n => n != "icon_good_cloth" && (!ppu.ContainsKey(n) || ppu[n] < 1056)), Is.Empty, "rendered at 8x");
            Assert.That(wanted.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
        }

        // AC-25: the 42 views nothing draws are gone, from the manifest, the files and the size table.
        [Test]
        public void NeverDrawnPicturesAreGone()
        {
            var gone = new List<string>();
            foreach (string b in Houses)
                foreach (string stage in new[] { b, b + "_building" })
                    gone.AddRange(new[] { "e", "n", "w" }.Select(f => stage + "_" + f));
            Assert.That(gone.Count, Is.EqualTo(42));
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(gone.Where(ppu.ContainsKey), Is.Empty, "no manifest row");
            Assert.That(gone.Where(n => File.Exists(Art(n + ".png"))), Is.Empty, "no file");
            string sizes = File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "docs", "art", "sprite-world-sizes.json"));
            Assert.That(gone.Where(n => sizes.Contains("\"" + n + "\"")), Is.Empty, "no row in the size table");
        }
    }
}
