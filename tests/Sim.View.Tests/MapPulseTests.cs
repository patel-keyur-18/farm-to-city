using System;
using System.Linq;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The map's looping attention motions (spec 008 §3.12, AC-10): they move, and reduced motion holds each still.</summary>
    public class MapPulseTests
    {
        private static readonly float[] Times = Enumerable.Range(0, 50).Select(i => i * 0.037f).ToArray();

        private static readonly (string Name, Func<float, bool, float> At)[] Loops =
        {
            ("marker bob", MapPulse.MarkerBob), ("ring pulse", MapPulse.RingAlpha), ("arrow bob", MapPulse.ArrowLift), ("ghost pulse", MapPulse.GhostScale),
        };

        // Each loop moves with motion on, within its range.
        [Test]
        public void LoopsMove()
        {
            foreach (var (name, at) in Loops) Assert.That(Times.Select(t => at(t, false)).Distinct().Count(), Is.GreaterThan(10), name + " moves");
            Assert.That(Times.Select(t => MapPulse.MarkerBob(t, false)), Is.All.InRange(-0.03f, 0.03f));
            Assert.That(Times.Select(t => MapPulse.RingAlpha(t, false)), Is.All.InRange(0.4f, 1f));
        }

        // AC-10 and the catalogue's "a static marker": with reduced motion every loop holds one value, the marker at its spot and the
        // ring, arrow and ghost at their resting look.
        [Test]
        public void ReducedMotionHoldsStill()
        {
            foreach (var (name, at) in Loops) Assert.That(Times.Select(t => at(t, true)).Distinct().Count(), Is.EqualTo(1), name + " still");
            Assert.That((MapPulse.MarkerBob(1.3f, true), MapPulse.RingAlpha(1.3f, true), MapPulse.ArrowLift(1.3f, true), MapPulse.GhostScale(1.3f, true)),
                Is.EqualTo((0f, 0.85f, 0.05f, 1f)));
        }
    }
}
