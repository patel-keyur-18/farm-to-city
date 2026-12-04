using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;

namespace Sim.View.Tests
{
    /// <summary>Spec 034 §3.2 (US-289, ADR 0206): Unity's splash stays off and the iOS launch screen is the loader's picture.</summary>
    public class LoaderTests
    {
        private static string Unity { get { return Path.Combine(ViewKit.RepoRoot, "unity", "FarmToCity"); } }

        // AC-7: ProjectSettings has the splash off and the launch image set.
        [Test]
        public void SplashOff()
        {
            string settings = File.ReadAllText(Path.Combine(Unity, "ProjectSettings", "ProjectSettings.asset"));
            Assert.That(Value(settings, "m_ShowUnitySplashScreen"), Is.EqualTo("0"), "Made with Unity off");
            Assert.That(Value(settings, "m_ShowUnitySplashLogo"), Is.EqualTo("0"), "the Unity logo off");
            Assert.That(Value(settings, "iOSLaunchScreenType"), Is.EqualTo("1"), "an image and background (relative)");

            string meta = File.ReadAllText(Path.Combine(Unity, "Assets", "Art", "Launch", "loader_launch.jpg.meta"));
            string guid = Regex.Match(meta, @"(?m)^guid: ([0-9a-f]{32})$").Groups[1].Value;
            Assert.That(guid, Is.Not.Empty);
            Assert.That(Value(settings, "iOSLaunchScreenLandscape"), Does.Contain("guid: " + guid), "the launch image is loader_launch");
            foreach (string name in new[] { "loader_panorama.jpg", "loader_cart.png", "loader_smoke.png" })
                Assert.That(File.Exists(Path.Combine(Unity, "Assets", "Resources", "Art", "Loader", name)), Is.True, name);
        }

        private static string Value(string yaml, string key)
        {
            Match m = Regex.Match(yaml, @"(?m)^  " + key + @": (.*)$");
            Assert.That(m.Success, Is.True, key + " is in ProjectSettings");
            return m.Groups[1].Value.Trim();
        }
    }
}
