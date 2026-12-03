using System;

namespace Sim.View.Views
{
    /// <summary>
    /// A fire's flames on the map (spec 032 §3.14, US-282): a loop of 8 rendered frames played at 10 a second, fires whose keys are under 8 apart out of
    /// step (a house and a business of the same id too); reduced motion holds frame 0. Presentation only: the clock is the app's, not the game's.
    /// </summary>
    public static class FireFlicker
    {
        public const int Frames = 8;
        public const int Fps = 10;

        /// <summary>The frame of the fire <paramref name="key"/> after <paramref name="seconds"/> of app time.</summary>
        public static int Frame(float seconds, long key, bool reducedMotion)
        {
            if (reducedMotion) return 0;
            // Each fire starts 3 frames on from the id before it, so fires whose ids are less than 8 apart are out of step; a business's
            // fire (its key is the id negated) starts one frame later than a house of the same id. Ids 8 apart share a start (8 frames).
            long id = key < 0 ? -key : key;
            long start = (id % Frames) * 3 + (key < 0 ? 1 : 0);
            long tick = (long)Math.Floor(seconds * Fps) + start;
            return (int)(((tick % Frames) + Frames) % Frames);
        }

        /// <summary>The flames' picture for a frame.</summary>
        public static string Picture(int frame) { return "fire_flames_" + frame; }
    }
}
