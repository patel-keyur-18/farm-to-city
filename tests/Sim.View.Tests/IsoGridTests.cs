using NUnit.Framework;
using Sim.View.Content;
using Sim.View.Views;

namespace Sim.View.Tests
{
    /// <summary>The map camera's zoom stops (spec 032 §3.4, AC-4 and AC-5; the furthest, ADR 0384).</summary>
    public class IsoGridTests
    {
        private const float Aspect = 2.16f; // an iPhone 13 held sideways

        private static CameraDef Cam() { return UiLoader.Load(ViewKit.ReadContent("ui.json")).Camera; }

        /// <summary>The acres a view shows across the screen: its width in world units over one tile's width (one acre, 2 × the half width).</summary>
        private static float AcresAcross(IsoGrid g, float halfHeight, float aspect) { return halfHeight * 2f * aspect / (g.HalfWidth * 2f); }

        // AC-4: the default view is 3 acres across, the closest zoom is 2 acres across, the furthest about 6 (ADR 0384).
        [Test]
        public void DefaultAndClosestZoom()
        {
            var g = new IsoGrid(16, 12, 0.5f);
            CameraDef def = Cam();
            Assert.That((def.DefaultAcresAcross, def.ClosestAcresAcross, def.FurthestAcresAcross), Is.EqualTo((3f, 2f, 6.1f)), "content/ui.json camera");
            var cam = new MapCamera(g, Aspect, def.DefaultAcresAcross, def.ClosestAcresAcross, def.FurthestAcresAcross);
            Assert.That(AcresAcross(g, cam.DefaultHalfHeight, Aspect), Is.EqualTo(3f).Within(1e-3f), "default: 3 acres across");
            Assert.That(AcresAcross(g, cam.MinHalfHeight, Aspect), Is.EqualTo(2f).Within(1e-3f), "closest: 2 acres across");
            Assert.That(AcresAcross(g, cam.MaxHalfHeight, Aspect), Is.EqualTo(6.1f).Within(1e-3f), "furthest: 6.1 acres across");
            Assert.That(new MapCamera(g, Aspect).MaxHalfHeight, Is.EqualTo(3.80625f).Within(1e-3f), "without one: the whole map");
            cam.Focus(4, 3, cam.DefaultHalfHeight);
            Assert.That(cam.HalfHeight, Is.EqualTo(cam.DefaultHalfHeight).Within(1e-5f), "a view focused on the yard opens at the default");

            cam.Zoom(0.001f, cam.CentreX, cam.CentreY);
            Assert.That(cam.HalfHeight, Is.EqualTo(cam.MinHalfHeight), "pinch in stops at 2 acres");
            cam.Zoom(1000f, cam.CentreX, cam.CentreY);
            Assert.That(AcresAcross(g, cam.HalfHeight, Aspect), Is.EqualTo(6.1f).Within(1e-3f), "pinch out stops at 6.1 acres");
        }

        // ADR 0384: choosing a place (a house, a watchman's post) you may look as far out as before; done, the view comes back to the furthest zoom,
        // in every town's map.
        [Test]
        public void WiderWhileChoosingAPlace()
        {
            var g = new IsoGrid(32, 24, 0.5f);
            CameraDef def = Cam();
            var cam = new MapCamera(g, Aspect, def.DefaultAcresAcross, def.ClosestAcresAcross, def.FurthestAcresAcross);
            foreach (bool town in new[] { false, true })
            {
                if (town) cam.Limit(0, 0, 31, 23, 16, 12, MapCamera.RingZoomOut); else cam.Limit(8, 6, 23, 17, 16, 12, 1f);
                cam.Zoom(1000f, cam.CentreX, cam.CentreY);
                Assert.That(AcresAcross(g, cam.HalfHeight, Aspect), Is.EqualTo(6.1f).Within(1e-3f));
                cam.Wide = true;
                Assert.That(AcresAcross(g, cam.HalfHeight, Aspect), Is.EqualTo(6.1f).Within(1e-3f), "the view stays where it was");
                cam.Zoom(1000f, cam.CentreX, cam.CentreY);
                Assert.That(AcresAcross(g, cam.HalfHeight, Aspect), Is.GreaterThan(13f), "as far out as before");
                cam.Wide = false;
                Assert.That(AcresAcross(g, cam.HalfHeight, Aspect), Is.EqualTo(6.1f).Within(1e-3f), "back inside the furthest zoom");
            }
        }

        // AC-5: a saved camera outside the new bounds opens clamped into them (a town saved with the old 3-acre closest zoom is still inside; one
        // zoomed in further than 2 acres, or out past the whole map, is brought back).
        [Test]
        public void SavedZoomClamped()
        {
            var g = new IsoGrid(16, 12, 0.5f);
            var cam = new MapCamera(g, Aspect, 3f, 2f);
            cam.FocusWorld(0f, -2f, 0.01f);
            Assert.That(cam.HalfHeight, Is.EqualTo(cam.MinHalfHeight), "too close: clamped to 2 acres across");
            cam.FocusWorld(0f, -2f, 1000f);
            Assert.That(cam.HalfHeight, Is.EqualTo(cam.MaxHalfHeight), "too far: clamped to the whole map");
            cam.FocusWorld(0f, -2f, 0.6f);
            Assert.That(cam.HalfHeight, Is.EqualTo(0.6f), "inside the bounds it is kept");
        }
    }
}
