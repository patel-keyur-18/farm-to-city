using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;

namespace Sim.View.Tests
{
    /// <summary>Your farm, realistic: houses, sheds, stores, water and the cattle yard (US-278, spec 032 §3.10).</summary>
    public class FarmArtTests
    {
        private static string Art(string file) => Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender", file);

        // AC-22: every farm picture the game draws, with the haystack and charpai beside the houses, is rendered at 8x.
        [Test]
        public void EveryFarmPictureIsRenderedAt8x()
        {
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            var wanted = new List<string>
            {
                "canal_x", "canal_x_dry", "canal_end", "channel_y", "channel_y_dry", "channel_gate", "drip", "pump_outlet",
                "well", "well_pump", "tubewell", "solar_panel",
                "hut", "hand_hut", "hand_hut_building", "tulsi", "woodpile",
                "family_house_s", "family_house_building_s", "pucca_house_s", "pucca_house_building_s",
                "cattle_shed", "cattle_shed_front", "cattle_shed_building", "cattle_manger", "water_trough",
                "straw_stack_empty", "straw_stack_low", "straw_stack_mid", "straw_stack_high", "compost_pit_0", "compost_pit_1", "compost_pit_2",
                "silage_pit", "chaff_cutter", "chhappar", "granary", "cold_store", "village_haystack", "village_charpai",
            };
            wanted.AddRange(Enumerable.Range(0, Sim.View.Views.WaterFlow.Frames).Select(i => "canal_x_" + i));
            Assert.That(wanted.Count, Is.EqualTo(40 + 12));
            Assert.That(wanted.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(wanted.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x (1,056 px a unit)");
            Assert.That(wanted.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
        }

        // The roof and front pillars drawn over the animals lying in the shed's bays (the owner's bug, 2026-12-06): the same canvas and anchor as the
        // whole shed, so it lies exactly on it, and the size table has its row.
        [Test]
        public void ShedFrontLiesExactlyOnTheShed()
        {
            using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Art("sprites.json")));
            var rows = doc.RootElement.GetProperty("sprites").EnumerateArray().ToDictionary(r => r.GetProperty("name").GetString(), r => r);
            foreach (string key in new[] { "w", "h", "pivotX", "pivotY", "ppu" })
                Assert.That(rows["cattle_shed_front"].GetProperty(key).GetDouble(), Is.EqualTo(rows["cattle_shed"].GetProperty(key).GetDouble()), key);
            var table = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "docs", "art", "sprite-world-sizes.json")))
                .RootElement.GetProperty("sprites").EnumerateArray().ToDictionary(r => r.GetProperty("name").GetString(), r => r);
            foreach (string key in new[] { "w", "h", "px", "py" })
                Assert.That(table["cattle_shed_front"].GetProperty(key).GetDouble(), Is.EqualTo(table["cattle_shed"].GetProperty(key).GetDouble()), key);
        }

        // Spec 034 AC-16: every home step and its build site is rendered at 8x, recorded in the size table (spec 032 AC-1) and stands on the hut's
        // footprint (no wider than the hut by more than AC-1's 5%), so the yard never looks cramped.
        [Test]
        public void FounderHomes()
        {
            var steps = ViewKit.Config().Game.Home.Steps;
            var names = new List<string>();
            foreach (var step in steps.Skip(1)) names.AddRange(new[] { Sim.View.Views.HomeView.StepPicture(step), Sim.View.Views.HomeView.StepPicture(step) + "_building" });
            Assert.That(names, Is.EqualTo(new[] { "home_khaprail", "home_khaprail_building", "home_pucca", "home_pucca_building", "home_haveli", "home_haveli_building", "home_bungalow", "home_bungalow_building" }));
            Assert.That(Sim.View.Views.HomeView.StepPicture(steps[0]), Is.EqualTo("hut"));
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(names.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(names.Where(n => ppu[n] < 1056), Is.Empty, "at 8x");
            Assert.That(names.Where(n => !File.Exists(Art(n + ".png"))), Is.Empty, "its file is there");
            var table = System.Text.Json.JsonDocument.Parse(File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "docs", "art", "sprite-world-sizes.json")))
                .RootElement.GetProperty("sprites").EnumerateArray().ToDictionary(r => r.GetProperty("name").GetString(), r => r.GetProperty("w").GetDouble());
            Assert.That(names.Where(n => !table.ContainsKey(n)), Is.Empty, "a row in the size table");
            Assert.That(names.Where(n => table[n] > table["hut"] * 1.05), Is.Empty, "on the hut's footprint");
        }

        // AC-22: the 13 pictures nothing draws are gone, from the manifest and the files.
        [Test]
        public void NeverDrawnPicturesAreGone()
        {
            var gone = new List<string> { "haystack" };
            foreach (string house in new[] { "family_house", "family_house_building", "pucca_house", "pucca_house_building" })
                gone.AddRange(new[] { "e", "n", "w" }.Select(f => house + "_" + f));
            Assert.That(gone.Count, Is.EqualTo(13));
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            Assert.That(gone.Where(ppu.ContainsKey), Is.Empty, "no manifest row");
            Assert.That(gone.Where(n => File.Exists(Art(n + ".png"))), Is.Empty, "no file");
            string sizes = File.ReadAllText(Path.Combine(ViewKit.RepoRoot, "docs", "art", "sprite-world-sizes.json"));
            Assert.That(gone.Where(n => sizes.Contains("\"" + n + "\"")), Is.Empty, "no row in the size table");
        }
    }
}
