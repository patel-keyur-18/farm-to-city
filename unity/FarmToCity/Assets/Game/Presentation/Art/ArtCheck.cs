using System.Collections;
using UnityEngine;

namespace Game.Presentation.Art
{
    /// <summary>
    /// The device check's memory load (US-283, spec 032 §3.5, ADR 0182; recomputed in Sprint 33): every real picture loaded at once, the
    /// worst case a player reaches, plus dummy ASTC textures for the UI art spec 033 adds. Its stand-in sprites are gone: every category
    /// they stood for is rendered (the village last, US-280).
    /// <b>Development builds and the Editor only; off unless the developer panel's switch is on</b> (it takes effect on the next
    /// launch). Release builds compile it to nothing.
    /// </summary>
    public static class ArtCheck
    {
        public const string Pref = "dev.artcheck";

#if DEVELOPMENT_BUILD || UNITY_EDITOR
        private static int _on = -1;

        /// <summary>Whether the art check is on (read once from the saved switch; the panel's button flips it for the next launch).</summary>
        public static bool On
        {
            get { if (_on < 0) _on = PlayerPrefs.GetInt(Pref, 0); return _on == 1; }
            set { _on = value ? 1 : 0; PlayerPrefs.SetInt(Pref, _on); PlayerPrefs.Save(); }
        }

        // ---- the worst case: every real picture, and a ballast for what is not drawn yet ----

        /// <summary>
        /// What the finished redesign adds that is not in the game yet: spec 033's 77th icon (0.1 MB), by <c>sprites.json</c>'s rule
        /// (w x h x 4/3). Every map picture is real now (US-282), so it is loaded itself; the UI's one rendered frame, the ribbon (0.1 MB),
        /// is in the game since US-284 (ADR 0200: the glossy look kept, so the 5 MB of material frames never came).
        /// </summary>
        public const long BallastBytes = 100_000L;

        private static readonly System.Collections.Generic.List<Texture2D> Ballasts = new System.Collections.Generic.List<Texture2D>();
        private static int _preloaded;
        private static long _preloadedBytes;

        /// <summary>
        /// Loads every rendered picture in <c>sprites.json</c> into <see cref="SpriteBank"/>'s cache, as if a player had seen them all, a few a
        /// frame; then, on iOS, dummy ASTC 4x4 textures (512 x 512, mips) until <see cref="BallastBytes"/> are held. The pictures load in the
        /// Editor too (nothing to measure there, but it shows the load is harmless).
        /// </summary>
        public static IEnumerator LoadBallast()
        {
            if (!On || _preloaded > 0) yield break;
            var names = new System.Collections.Generic.List<string>(SpriteBank.RenderedNames);
            foreach (string n in names)
            {
                Sprite s = SpriteBank.Exactly(n);
                if (s != null) { _preloaded++; _preloadedBytes += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(s.texture); }
                if (_preloaded % 8 == 0) yield return null;
            }
            Debug.Log("ArtCheck: " + _preloaded + " of " + names.Count + " pictures loaded, " + (_preloadedBytes / 1000000) + " MB");
#if UNITY_IOS && !UNITY_EDITOR
            long held = 0;
            byte[] filler = null;
            var rng = new System.Random(2711);
            while (held < BallastBytes)
            {
                var t = new Texture2D(512, 512, TextureFormat.ASTC_4x4, true);
                if (filler == null) { filler = new byte[t.GetRawTextureData<byte>().Length]; rng.NextBytes(filler); }
                t.LoadRawTextureData(filler);
                t.Apply(false, true); // uploaded, the CPU copy freed: the memory is the GPU's, as a sprite's is
                Ballasts.Add(t);
                held += filler.Length;
                if (Ballasts.Count % 4 == 0) yield return null;
            }
            Debug.Log("ArtCheck: ballast " + Ballasts.Count + " textures, " + (held / 1000000) + " MB");
#endif
        }

        /// <summary>The ballast held now, in MB (for the developer panel's memory line).</summary>
        public static long BallastMegabytes { get { long b = 0; foreach (Texture2D t in Ballasts) b += UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t); return b / 1000000; } }

        /// <summary>The real pictures the art check loaded, and their texture memory in MB (for the memory line).</summary>
        public static string Preloaded { get { return _preloaded + " pictures, " + (_preloadedBytes / 1000000) + " MB"; } }
#else
        public static bool On { get { return false; } set { } }
        public static IEnumerator LoadBallast() { yield break; }
        public static long BallastMegabytes { get { return 0; } }
        public static string Preloaded { get { return ""; } }
#endif
    }
}
