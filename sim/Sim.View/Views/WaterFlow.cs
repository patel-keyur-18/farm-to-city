using System;

namespace Sim.View.Views
{
    /// <summary>
    /// The river's and the canal's flow (spec 032 US-273, ADR 0184; US-278): the water is a loop of 12 rendered frames played at 10 a second, one loop 1.2 s; reduced motion
    /// holds the first frame. Presentation only: the clock is the app's, not the game's, so a paused or fast-forwarded game never changes it.
    /// </summary>
    public static class WaterFlow
    {
        public const int Frames = 12;
        public const int Fps = 10;

        // The water that moves: the river on the map and past its edge, and the minor canal in water (US-278, spec 032 §3.10). The dry canal,
        // the field channels and the water at the pumps stay still pictures.
        private static readonly string[] Flowing = { "ground_water", "edge_water", "canal_x" };

        /// <summary>The picture to show for <paramref name="picture"/> at <paramref name="frame"/> when it is flowing water (or one of its frames); null when it stays still.</summary>
        public static string FrameName(string picture, int frame)
        {
            if (string.IsNullOrEmpty(picture)) return null;
            foreach (string water in Flowing)
            {
                if (!picture.StartsWith(water, StringComparison.Ordinal)) continue;
                if (picture.Length == water.Length) return water + "_" + frame;
                // a frame of it: "_" and digits only, so "canal_x_dry" is not the canal in water
                if (picture[water.Length] == '_' && int.TryParse(picture.Substring(water.Length + 1), System.Globalization.NumberStyles.None, System.Globalization.CultureInfo.InvariantCulture, out _))
                    return water + "_" + frame;
            }
            return null;
        }

        /// <summary>The frame to show after <paramref name="seconds"/> of app time.</summary>
        public static int Frame(float seconds, bool reducedMotion)
        {
            if (reducedMotion) return 0;
            int tick = (int)Math.Floor(seconds * Fps);
            return ((tick % Frames) + Frames) % Frames;
        }
    }
}
