using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>People, animals and machines at a natural size beside houses and vehicles (ADR 0385, US-369).</summary>
    public class FigureSizesTests
    {
        private static IEnumerable<string> Pictures()
        {
            string dir = Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity", "Assets", "Resources", "Art", "Blender");
            return Directory.GetFiles(dir, "*.png").Select(Path.GetFileNameWithoutExtension);
        }

        [Test]
        public void EveryLivingThingInStep()
        {
            string[] all = Pictures().ToArray();
            string[] people = all.Where(n => n.StartsWith("person_") || n.StartsWith("traffic_constable")).ToArray();
            string[] animals = all.Where(n => n.StartsWith("animal_") || n == "village_cow" || n == "village_buffalo" || n == "plough_team").ToArray();
            Assert.That(people.Length, Is.GreaterThan(100), "the people's pictures are found");
            Assert.That(animals.Length, Is.GreaterThanOrEqualTo(12));
            Assert.That(people.Concat(animals).Select(FigureSizes.For), Is.All.EqualTo(0.55f), "people and animals share one size, so nobody is a giant beside another");
            foreach (string machine in new[] { "tractor", "tractor_cultivator", "tractor_trolley", "tempo" })
            {
                Assert.That(all, Does.Contain(machine));
                Assert.That(FigureSizes.For(machine), Is.EqualTo(0.5f), machine);
            }
            foreach (string trough in new[] { "cattle_manger", "water_trough" })
            {
                Assert.That(all, Does.Contain(trough));
                Assert.That(FigureSizes.For(trough), Is.EqualTo(0.72f), trough);
            }
        }

        [Test]
        public void NothingElseChanges()
        {
            string[] rest = Pictures().Where(n => !n.StartsWith("person_") && !n.StartsWith("animal_") && !n.StartsWith("traffic_constable")
                && n != "village_charpai" && n != "truck_front" && n != "village_cow" && n != "village_buffalo" && n != "plough_team" && !n.StartsWith("tractor") && n != "tempo" && n != "cattle_manger" && n != "water_trough").ToArray();
            Assert.That(rest.Length, Is.GreaterThan(300));
            Assert.That(rest.Where(n => FigureSizes.For(n) != 1f), Is.Empty, "houses, shops, fields and trees");
            Assert.That((FigureSizes.For("village_charpai"), FigureSizes.For("truck_front")), Is.EqualTo((0.55f, 0.45f)), "the rope cot goes with the people, the waiting truck with the road's");
            Assert.That(FigureSizes.For(null), Is.EqualTo(1f));
        }
    }
}
