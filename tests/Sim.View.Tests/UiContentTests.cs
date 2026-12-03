using NUnit.Framework;
using Sim.Content;
using Sim.View.Content;

namespace Sim.View.Tests
{
    /// <summary><c>content/ui.json</c>'s map camera (spec 032 §4, AC-6) and the weather's look retuned for the realistic map (§3.14, AC-39).</summary>
    public class UiContentTests
    {
        private static string Good() { return ViewKit.ReadContent("ui.json"); }

        // AC-6: the camera fields load with their values and are validated against their bounds.
        [Test]
        public void Camera()
        {
            UiDef ui = UiLoader.Load(Good());
            Assert.That((ui.Camera.DefaultAcresAcross, ui.Camera.ClosestAcresAcross), Is.EqualTo((3f, 2f)));
            // Bounds: default 2 to 6 acres, closest 1.5 to 3, and the closest zoom may not be farther than the default.
            string Bad(string from, string to) { return Good().Replace(from, to); }
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Bad("\"defaultAcresAcross\": 3", "\"defaultAcresAcross\": 7"))).FieldPath, Is.EqualTo("ui.camera.defaultAcresAcross"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Bad("\"closestAcresAcross\": 2", "\"closestAcresAcross\": 1"))).FieldPath, Is.EqualTo("ui.camera.closestAcresAcross"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Bad("\"closestAcresAcross\": 2", "\"closestAcresAcross\": 3.5"))).FieldPath, Is.EqualTo("ui.camera.closestAcresAcross"));
        }

        // AC-39: the weathers load within the loader's bounds with the grades approved in Preview 36 (2026-12-03): the heatwave and frost
        // retuned, the cloudy day's cloud shadows darker, sun, rain, heavy rain and storm as in October.
        [Test]
        public void WeatherLookIsTheApprovedOne()
        {
            WeatherLookDef w = UiLoader.Load(Good()).WeatherLook;
            WeatherStyle heat = w.Style("heatwave"), frost = w.Style("frost");
            Assert.That((heat.Multiply.R, heat.Multiply.G, heat.Multiply.B, heat.MultiplyAlpha), Is.EqualTo((1.0f, 0.82f, 0.6f, 0.25f)));
            Assert.That((heat.OverlayAlpha, heat.Haze, heat.Saturation, heat.Brightness), Is.EqualTo((0f, 0.06f, 0.9f, 1.08f)), "heatwave: no pale wash, light haze");
            Assert.That((frost.Multiply.R, frost.Multiply.G, frost.Multiply.B, frost.MultiplyAlpha), Is.EqualTo((0.82f, 0.88f, 0.96f, 0.3f)));
            Assert.That((frost.OverlayAlpha, frost.Saturation, frost.Brightness, frost.Rime), Is.EqualTo((0.04f, 0.82f, 1.02f, 0.95f)), "frost: colour kept, crisp rime");
            Assert.That(w.Style("cloudy").Clouds.Alpha, Is.EqualTo(0.3f));
            Assert.That((w.Style("sun").MultiplyAlpha, w.Style("rain").MultiplyAlpha, w.Style("heavy_rain").MultiplyAlpha, w.Style("storm").MultiplyAlpha),
                Is.EqualTo((0.08f, 0.4f, 0.52f, 0.6f)), "the other grades unchanged");
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Good().Replace("\"rime\": 0.95", "\"rime\": 1.2"))).FieldPath, Is.EqualTo("ui.weatherLook.weathers.frost.rime"));
        }
    }
}
