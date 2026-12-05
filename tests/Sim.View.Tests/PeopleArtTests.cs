using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The realistic people and portraits (US-276): every picture the game can ask for a person is there.</summary>
    public class PeopleArtTests
    {
        private static readonly string[] Kinds = { "founder", "hand_m", "hand_f", "labourer_m", "labourer_f", "town_m", "town_f", "boy", "girl", "elder_m", "elder_f", "wife" };
        private static readonly string[] Working = { "founder", "hand_m", "hand_f", "labourer_m", "labourer_f", "town_m", "town_f", "wife" };
        private static readonly string[] Advisors = { "advisor_farm", "advisor_bank", "advisor_people", "advisor_planner" };

        // AC-17: 12 kinds on the map (the wife since spec 035), front and back, standing and walking, work frames for the eight who hoe, all at 8x; 16 portraits.
        [Test]
        public void EveryPersonPictureIsRendered()
        {
            Dictionary<string, double> ppu = CropArtTests.PpuByName();
            var map = new List<string>();
            foreach (string kind in Kinds)
                foreach (string facing in new[] { "front", "back" })
                {
                    string stem = "person_" + kind + "_" + facing;
                    map.Add(stem);
                    map.AddRange(Enumerable.Range(0, 4).Select(i => stem + "_walk" + i));
                    if (Working.Contains(kind)) map.Add(stem + "_work");
                }
            Assert.That(map.Count, Is.EqualTo(136));
            Assert.That(map.Where(n => !ppu.ContainsKey(n)), Is.Empty, "rendered");
            Assert.That(map.Where(n => ppu.ContainsKey(n) && ppu[n] < 1056), Is.Empty, "at 8x (1,056 px a unit): none left at the old scale");

            // A realistic portrait keeps today's 528 px a unit but states it on its own entry: that is also how render.py knows to leave it.
            Dictionary<string, double> own = CropArtTests.OwnPpuByName();
            string[] portraits = Kinds.Concat(Advisors).Select(k => "portrait_" + k).ToArray();
            Assert.That(portraits.Length, Is.EqualTo(16));
            Assert.That(portraits.Where(n => !own.ContainsKey(n)), Is.Empty, "realistic portraits, each with its own ppu");
        }

        // Spec 035 AC-16 (US-295, Preview 49 B): the wife's 12 map pictures at 8x and her portrait exist, and the map, her card, the Family
        // section and the tree all ask for them; the rest of the family keep the town's looks.
        [Test]
        public void Wife()
        {
            Dictionary<string, double> ppu = CropArtTests.PpuByName(), own = CropArtTests.OwnPpuByName();
            string[] map = new[] { "front", "back" }.SelectMany(f => new[] { "", "_walk0", "_walk1", "_walk2", "_walk3", "_work" }.Select(p => "person_wife_" + f + p)).ToArray();
            Assert.That(map.Length, Is.EqualTo(12));
            Assert.That(map.Where(n => !ppu.ContainsKey(n) || ppu[n] < 1056), Is.Empty, "rendered at 8x");
            Assert.That(own.ContainsKey("portrait_wife"), Is.True, "her portrait, realistic");
            Assert.That(PersonPictures.InUi("person_wife"), Is.EqualTo("portrait_wife"));

            Sim.Core.Simulation sim = ViewKit.NewGame();
            ViewContext ctx = ViewKit2.Context(sim);
            Assert.That(sim.Execute(new Sim.Core.Commands.NameTown(sim.State.Clock.SimTime, "Ravi", "Kesarpur")).Accepted, Is.True);
            sim.State.Ledger.Post(sim.State.Clock.SimTime, sim.Period, "test", "test", new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Cash, 50_000_00), new Sim.Core.Finance.Posting(Sim.Core.Finance.Account.Sales, -50_000_00));
            var eras = sim.Config.Game.Onboarding.Eras;
            for (int i = 0; i < eras.Count; i++) if (eras[i].Id == "hamlet") sim.State.Era.Current = i;
            Assert.That(sim.Execute(new Sim.Core.Commands.Marry(sim.State.Clock.SimTime, "Sita")).Accepted, Is.True);
            Sim.Core.People.Citizen wife = Sim.Core.People.FamilyRules.Wife(sim);
            Assert.That(MapView.Look(sim, wife), Is.EqualTo("wife"), "the map draws her as herself");
            Assert.That(TownWords.Portrait(ctx, wife), Is.EqualTo("portrait_wife"), "her card, her row and the tree");
            Assert.That(FounderSheet.Build(ctx).Lines.Single(l => l.Label == "Sita, your wife").Icon, Is.EqualTo("portrait_wife"));
        }

        // AC-18: every person picture the UI asks for is a portrait that is there. The names are read from the views' and the UI's own code,
        // so a new one without a portrait fails here.
        [Test]
        public void EveryUiPersonPictureIsAPortrait()
        {
            Dictionary<string, double> art = CropArtTests.PpuByName();
            string[] folders =
            {
                Path.Combine(ViewKit.RepoRoot, "sim", "Sim.View", "Views"),
                Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Game", "Presentation", "Ui"),
            };
            var asked = folders.SelectMany(f => Directory.GetFiles(f, "*.cs"))
                .SelectMany(f => Regex.Matches(File.ReadAllText(f), "\"(person_[a-z_]*[a-z])\"|Icon = \"(person)\"").Select(m => m.Groups[1].Value + m.Groups[2].Value))
                .Concat(new[] { "people", "person_founder" }).Concat(Kinds.Select(k => "person_" + k)).Distinct().ToList();
            Assert.That(asked, Does.Contain("person_labourer_f").And.Contain("person_boy"));
            foreach (string name in asked)
            {
                string shown = PersonPictures.InUi(name);
                Assert.That(shown, Does.StartWith("portrait_"), name);
                Assert.That(art.Keys, Does.Contain(shown), name);
            }
            Assert.That(PersonPictures.InUi("people"), Is.EqualTo("portrait_founder"));
            foreach (string other in new[] { "coin", "family_house", "portrait_advisor_bank", "icon_population", "population", null })
                Assert.That(PersonPictures.InUi(other), Is.EqualTo(other), "any other picture is unchanged");
        }
    }
}
