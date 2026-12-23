using System.Linq;
using NUnit.Framework;
using Sim.Core.Definitions;
using Sim.Core.Town;
using static Sim.Core.Tests.TestSim;

namespace Sim.Core.Tests
{
    /// <summary>Steel in the pucca builds (spec 038 §3.6, G7, AC-12; ADR 0276).</summary>
    public class SteelTests
    {
        // Each build's total at base prices stays within 2% of what it was before steel (the old recipes, without steel).
        [TestCase("pucca_upgrade", 8000, 80, 24)]
        [TestCase("pucca_new", 10400, 96, 36)]
        [TestCase("founder_haveli", 16000, 160, 48)]
        [TestCase("water_tower", 6000, 60, 30)]
        public void SameTotal(string kind, int bricks, int cement, int timber)
        {
            Simulation sim = Uses.Town();
            ConstructionDef d = ConstructionRules.Def(sim);
            BuildKindDef k = d.Kind(kind);
            long before = bricks * d.BrickPrice + cement * d.CementPrice + timber * d.TimberPrice;
            long after = ConstructionRules.Value(d, 0, k.Bricks) + ConstructionRules.Value(d, 1, k.Cement) + ConstructionRules.Value(d, 2, k.Timber) + ConstructionRules.Value(d, 3, k.Steel);
            Assert.That(k.Steel, Is.GreaterThan(0), kind + " takes steel");
            Assert.That(System.Math.Abs(after - before), Is.LessThanOrEqualTo(before / 50), kind);
        }

        [Test]
        public void TraderBrings600KgADay()
        {
            Simulation sim = Uses.Town();
            Assert.That(ConstructionRules.Limit(sim, 3), Is.EqualTo(600_000), "grams");
        }
    }
}
