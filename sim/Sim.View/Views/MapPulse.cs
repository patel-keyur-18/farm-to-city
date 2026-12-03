using System;

namespace Sim.View.Views
{
    /// <summary>
    /// The map's looping attention motions (spec 008 §3.12): the ready markers' bob, the selection ring's pulse, the guide arrow's bob
    /// and the placing ghost's pulse. Reduced motion holds each still (a static marker, ring, arrow and ghost). Presentation only: the
    /// clock is the app's.
    /// </summary>
    public static class MapPulse
    {
        /// <summary>A marker's lift in world units: ±0.03 over a 1.2 s loop; 0 with reduced motion.</summary>
        public static float MarkerBob(float seconds, bool reducedMotion)
        {
            return reducedMotion ? 0f : (float)Math.Sin(seconds * Math.PI * 2 / 1.2) * 0.03f;
        }

        /// <summary>The selection ring's opacity: 0.4 to 1.0; a steady 0.85 with reduced motion.</summary>
        public static float RingAlpha(float seconds, bool reducedMotion)
        {
            return reducedMotion ? 0.85f : 0.7f + 0.3f * (float)Math.Sin(seconds * 5);
        }

        /// <summary>The guide arrow's lift above its spot: 0 to 0.10 over a 1.1 s loop; a steady 0.05 with reduced motion.</summary>
        public static float ArrowLift(float seconds, bool reducedMotion)
        {
            return reducedMotion ? 0.05f : 0.05f + 0.05f * (float)Math.Sin(seconds * Math.PI * 2 / 1.1);
        }

        /// <summary>The placing ghost's scale: 0.97 to 1.03; 1 with reduced motion.</summary>
        public static float GhostScale(float seconds, bool reducedMotion)
        {
            return reducedMotion ? 1f : 1f + 0.03f * (float)Math.Sin(seconds * 6);
        }
    }
}
