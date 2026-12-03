using System;

namespace Sim.View.Views
{
    /// <summary>
    /// A fire's flames on the map (spec 032 §3.14, US-282): a loop of 8 rendered frames played at 10 a second, each fire out of step with the
    /// others by its key; reduced motion holds frame 0. Presentation only: the clock is the app's, not the game's.
    /// </summary>
    public static class FireFlicker
    {
        public const int Frames = 8;
        public const int Fps = 10;

        /// <summary>The frame of the fire <paramref name="key"/> after <paramref name="seconds"/> of app time.</summary>
        public static int Frame(float seconds, long key, bool reducedMotion)
        {
            if (reducedMotion) return 0;
            long tick = (long)Math.Floor(seconds * Fps) + Math.Abs(key % 997) * 3; // a different start for each fire
            return (int)(((tick % Frames) + Frames) % Frames);
        }

        /// <summary>The flames' picture for a frame.</summary>
        public static string Picture(int frame) { return "fire_flames_" + frame; }
    }
}
