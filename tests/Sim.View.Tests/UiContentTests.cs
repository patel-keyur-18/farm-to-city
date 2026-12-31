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
            Assert.That((ui.Camera.DefaultAcresAcross, ui.Camera.ClosestAcresAcross, ui.Camera.FurthestAcresAcross), Is.EqualTo((3f, 2f, 6.1f)));
            // Bounds: default 2 to 6 acres, closest 1.5 to 3, and the closest zoom may not be farther than the default; the furthest 4 to 16 and no closer than it (ADR 0384).
            string Bad(string from, string to) { return Good().Replace(from, to); }
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Bad("\"defaultAcresAcross\": 3", "\"defaultAcresAcross\": 7"))).FieldPath, Is.EqualTo("ui.camera.defaultAcresAcross"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Bad("\"closestAcresAcross\": 2", "\"closestAcresAcross\": 1"))).FieldPath, Is.EqualTo("ui.camera.closestAcresAcross"));
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Bad("\"closestAcresAcross\": 2", "\"closestAcresAcross\": 3.5"))).FieldPath, Is.EqualTo("ui.camera.closestAcresAcross"));
            foreach (string bad in new[] { "3.5", "17" })
                Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(Bad("\"furthestAcresAcross\": 6.1", "\"furthestAcresAcross\": " + bad))).FieldPath, Is.EqualTo("ui.camera.furthestAcresAcross"));
            string near = Bad("\"furthestAcresAcross\": 6.1", "\"furthestAcresAcross\": 4").Replace("\"defaultAcresAcross\": 3", "\"defaultAcresAcross\": 5");
            Assert.That(Assert.Throws<ContentException>(() => UiLoader.Load(near)).FieldPath, Is.EqualTo("ui.camera.furthestAcresAcross"));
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
            // Every field of all seven, as approved in Preview 36 (the four unchanged weathers as approved on 2026-10-30).
            using System.Text.Json.JsonDocument file = System.Text.Json.JsonDocument.Parse(Good());
            using System.Text.Json.JsonDocument approved = System.Text.Json.JsonDocument.Parse(Approved);
            Assert.That(System.Text.Json.JsonElement.DeepEquals(file.RootElement.GetProperty("weatherLook").GetProperty("weathers"), approved.RootElement), Is.True,
                "ui.json's weathers are the approved ones");
        }

        private const string Approved = @"{""sun"":{""multiply"":[1.0,0.81,0.56],""multiplyAlpha"":0.08,""saturation"":1.06,""brightness"":1.05},""cloudy"":{""multiply"":[0.725,0.765,0.8],""multiplyAlpha"":0.3,""saturation"":0.88,""brightness"":0.98,""clouds"":{""count"":6,""alpha"":0.3,""speed"":14}},""rain"":{""multiply"":[0.557,0.62,0.671],""multiplyAlpha"":0.4,""saturation"":0.92,""brightness"":0.95,""clouds"":{""count"":5,""alpha"":0.12,""speed"":22},""streaks"":{""count"":220,""alpha"":0.35,""length"":16,""slant"":0.18,""speed"":820,""width"":1.1,""gust"":0}},""heavy_rain"":{""multiply"":[0.463,0.529,0.604],""multiplyAlpha"":0.52,""saturation"":0.82,""brightness"":0.92,""streaks"":{""count"":420,""alpha"":0.42,""length"":22,""slant"":0.22,""speed"":1050,""width"":1.2,""gust"":0},""splashesPerSecond"":70,""mist"":[0.78,0.816,0.847],""mistAlpha"":0.14},""storm"":{""multiply"":[0.345,0.396,0.478],""multiplyAlpha"":0.6,""saturation"":0.78,""brightness"":0.92,""clouds"":{""count"":5,""alpha"":0.18,""speed"":40},""streaks"":{""count"":380,""alpha"":0.4,""length"":22,""slant"":0.35,""speed"":1100,""width"":1.2,""gust"":0.15},""splashesPerSecond"":50,""glow"":{""peak"":0.32,""riseSeconds"":0.4,""fadeSeconds"":1.0,""minGap"":15,""maxGap"":25}},""heatwave"":{""multiply"":[1.0,0.82,0.6],""multiplyAlpha"":0.25,""overlay"":[1.0,0.824,0.604],""overlayAlpha"":0,""saturation"":0.9,""brightness"":1.08,""haze"":0.06,""shimmer"":1.2},""frost"":{""multiply"":[0.82,0.88,0.96],""multiplyAlpha"":0.3,""overlay"":[0.914,0.945,0.984],""overlayAlpha"":0.04,""saturation"":0.82,""brightness"":1.02,""rime"":0.95}}";
    }
}
