using System.Linq;
using NUnit.Framework;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>A fire's flames on the map flicker through 8 rendered frames (US-282, spec 032 §3.14, AC-37).</summary>
    public class FireFlickerTests
    {
        // AC-37: one frame every tenth of a second, each the next of 8 in a loop; eight fires lit together all show different frames.
        [Test]
        public void LoopIsEightFramesAtTenOutOfStep()
        {
            Assert.That((FireFlicker.Frames, FireFlicker.Fps), Is.EqualTo((8, 10)));
            foreach (long key in new long[] { 0, 1, 7, 996, 12345, -3 })
            {
                int[] seen = Enumerable.Range(0, 17).Select(i => FireFlicker.Frame(0.05f + i * 0.1f, key, false)).ToArray();
                for (int i = 1; i < seen.Length; i++) Assert.That(seen[i], Is.EqualTo((seen[i - 1] + 1) % 8), "fire " + key + " steps to the next frame");
                Assert.That(seen.Take(8).OrderBy(f => f), Is.EqualTo(Enumerable.Range(0, 8)), "fire " + key + " shows all 8 in 0.8 s");
                Assert.That(FireFlicker.Frame(0.01f, key, false), Is.EqualTo(FireFlicker.Frame(0.09f, key, false)), "a frame holds a tenth of a second");
            }
            foreach (float t in new[] { 0f, 1.23f, 60f, 3600.5f })
                Assert.That(Enumerable.Range(0, 8).Select(k => FireFlicker.Frame(t, k, false)).Distinct().Count(), Is.EqualTo(8), "eight fires out of step at " + t);
            Assert.That(Enumerable.Range(0, 8).Select(FireFlicker.Picture), Is.EqualTo(Enumerable.Range(0, 8).Select(i => "fire_flames_" + i)));
        }

        // AC-37: reduced motion holds every fire on frame 0.
        [Test]
        public void ReducedMotionHoldsFrameZero()
        {
            for (int i = 0; i < 40; i++)
                foreach (long key in new long[] { 0, 1, 5, 12345 })
                    Assert.That(FireFlicker.Frame(i * 0.037f, key, true), Is.EqualTo(0));
        }
    }
}
