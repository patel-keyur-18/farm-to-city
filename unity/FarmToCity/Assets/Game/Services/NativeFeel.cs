using System.Runtime.InteropServices;

namespace Game.Services
{
    /// <summary>
    /// iOS's Reduce Motion setting and a light haptic tap (spec 008 §3.13, ADR 0043 §9), and the memory iOS will still give the app
    /// (ADR 0230 §2), from <c>Plugins/iOS/FarmToCityNative.mm</c>. Elsewhere (the Editor, Android for now) motion is full, there is no tap
    /// and the memory is unknown.
    /// </summary>
    public static class NativeFeel
    {
#if UNITY_IOS && !UNITY_EDITOR
        [DllImport("__Internal")] private static extern bool ftc_reduce_motion();
        [DllImport("__Internal")] private static extern void ftc_haptic_light();
        [DllImport("__Internal")] private static extern long ftc_memory_available();

        public static bool SystemReducesMotion { get { return ftc_reduce_motion(); } }

        public static void LightTap() { ftc_haptic_light(); }

        /// <summary>Bytes iOS will still give the app before it closes it, or -1 where it can't be asked.</summary>
        public static long AvailableMemoryBytes { get { return ftc_memory_available(); } }
#else
        public static bool SystemReducesMotion { get { return false; } }

        public static void LightTap() { }

        public static long AvailableMemoryBytes { get { return -1; } }
#endif
    }
}
