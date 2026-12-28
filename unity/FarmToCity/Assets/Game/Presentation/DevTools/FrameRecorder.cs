#if DEVELOPMENT_BUILD || UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Game.Presentation.DevTools
{
    /// <summary>
    /// The frame-time check of the release candidate (ADR 0047 §4, ADR 0035's method): after a 3-second wait, 20 seconds of
    /// <see cref="FrameTimingManager"/> samples, then main thread avg / p95 / max, GPU avg / p95, frames over 25 ms and fps.
    /// The build step turns on frame-timing stats in Development builds; without them the CPU and GPU times read 0.
    /// The pass (ADR 0094): main thread p95 within half the 60 fps frame, GPU p95 within two-thirds (it runs alongside the CPU).
    /// </summary>
    public sealed class FrameRecorder : MonoBehaviour
    {
        private const float Wait = 3f, Span = 20f;
        private const double MainP95 = 8.3, GpuP95 = 11.0;
        private readonly List<double> _main = new List<double>(), _gpu = new List<double>(), _interval = new List<double>();
        private readonly FrameTiming[] _one = new FrameTiming[1];
        private float _start;
        private Action<string> _done;

        /// <summary>Measures from 3 seconds on and calls <paramref name="done"/> with the report. Only while playing: made in edit mode, the recorder would stay in the open scene and run at every start of play.</summary>
        public static void Measure(Action<string> done)
        {
            if (!Application.isPlaying)
            {
                Debug.LogWarning("Frame time is measured only while the game plays.");
                return;
            }
            var go = new GameObject("FrameRecorder");
            FrameRecorder r = go.AddComponent<FrameRecorder>();
            r._done = done;
            r._start = Time.realtimeSinceStartup + Wait;
        }

        /// <summary>Seconds left, for the countdown; negative while waiting to start.</summary>
        public static float Remaining { get; private set; }

        private void Update()
        {
            if (_done == null) // whoever asked is gone: a recompile during play drops the callback
            {
                Remaining = 0;
                Destroy(gameObject);
                return;
            }
            float now = Time.realtimeSinceStartup;
            Remaining = _start + Span - now;
            FrameTimingManager.CaptureFrameTimings();
            if (now < _start) return;
            if (FrameTimingManager.GetLatestTimings(1, _one) == 1)
            {
                _main.Add(_one[0].cpuMainThreadFrameTime);
                _gpu.Add(_one[0].gpuFrameTime);
            }
            _interval.Add(Time.unscaledDeltaTime * 1000.0);
            if (now < _start + Span) return;
            Remaining = 0;
            string report = Report();
            Debug.Log("Frame time: " + report);
            Destroy(gameObject);
            _done(report);
        }

        private string Report()
        {
            if (_interval.Count == 0) return "no frames";
            double dropped = 100.0 * _interval.Count(x => x > 25) / _interval.Count;
            bool pass = P95(_main) <= MainP95 && P95(_gpu) <= GpuP95 && dropped < 1.0 && _main.Any(x => x > 0);
            return "main " + Ms(_main.DefaultIfEmpty().Average()) + " / p95 " + Ms(P95(_main)) + " / max " + Ms(_main.DefaultIfEmpty().Max())
                + " · GPU " + Ms(_gpu.DefaultIfEmpty().Average()) + " / p95 " + Ms(P95(_gpu))
                + "\nover 25 ms " + dropped.ToString("0.00") + "% · " + (_interval.Count / Span).ToString("0.0") + " fps · " + _interval.Count + " frames"
                + "\n" + Memory()
                + "\n" + (pass ? "PASS" : "FAIL") + " (main p95 ≤ " + MainP95 + " ms, GPU p95 ≤ " + GpuP95 + " ms, under 1% over 25 ms" + (_main.Any(x => x > 0) ? ")" : "; no timings: frame-timing stats off)");
        }

        /// <summary>The memory the build holds now (US-283): the graphics driver's share is where the textures are. Xcode's memory report is the one to quote; this is the in-game cross-check.</summary>
        private static string Memory()
        {
            const double MB = 1000000.0;
            long spare = Game.Services.NativeFeel.AvailableMemoryBytes; // ADR 0230 §3: under 150 MB with the art check on, no more art
            return "memory: " + (spare < 0 ? "" : "iOS will still give " + (spare / MB).ToString("0") + " MB · ") + "total " + (UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / MB).ToString("0") + " MB · graphics driver "
                + (UnityEngine.Profiling.Profiler.GetAllocatedMemoryForGraphicsDriver() / MB).ToString("0") + " MB · art check " + (Art.ArtCheck.On ? "ON (" + Art.ArtCheck.Preloaded + "; ballast " + Art.ArtCheck.BallastMegabytes + " MB)" : "off");
        }

        private static double P95(List<double> xs)
        {
            if (xs.Count == 0) return 0;
            var s = xs.OrderBy(x => x).ToList();
            return s[Math.Min(s.Count - 1, (int)(0.95 * s.Count))];
        }

        private static string Ms(double ms) { return ms.ToString("0.00") + " ms"; }
    }
}
#endif
