using System.Collections.Generic;
using Sim.View.Content;
using Sim.View.Views;
using UnityEngine;
using UnityEngine.UIElements;

namespace Game.Presentation.Ui
{
    /// <summary>
    /// The loader (spec 034 §3.2, US-289, Preview 45): the farm-to-city panorama covering the screen, the title, a tip from the Codex, a bullock cart on
    /// the road that is the progress, one wisp of smoke from the hut, and the step under the road. Its own panel above the game's, so it covers the
    /// game while the game is built underneath; it fades out and destroys itself. Reduced motion: the cart still moves (it is the progress), the smoke
    /// holds still and the tips change without a fade.
    /// </summary>
    public sealed class LoaderScreen : MonoBehaviour
    {
        // Where things are on the panorama (measured from loader_panorama, Preview 45): the hut's smoke mouth and the cart's road, as fractions of the picture.
        private const float PanoAspect = 2560f / 1184f;
        private const float SmokeLeft = 0.089f, SmokeTop = 0.395f, SmokeWidth = 0.0805f;
        private const float CartWidth = 0.22f, CartTop = 0.695f, CartFrom = 0.10f, CartTo = 0.88f;
        private static readonly Color Ink = UiKit.C("loaderInk");

        private LoaderDef _def;
        private bool _reduced;
        private List<string> _tips;
        private int _tip;
        private float _shownAt, _tipAt, _tipFade = -1f, _cartShown;
        private bool _swapped;
        private VisualElement _root, _pano, _smoke, _cart;
        private Label _title, _tipLabel, _step;
        private VisualElement _tipBox;
        private float _fadeFrom = -1f;

        /// <summary>The bar the boot moves; the cart follows it.</summary>
        public LoaderBar Bar { get; } = new LoaderBar();

        /// <summary>True once the fade has finished and the loader is gone.</summary>
        public bool Gone { get; private set; }

        /// <summary>A root object of its own: a UIDocument under the game's would join the game's panel instead of covering it.</summary>
        public static LoaderScreen Show(LoaderDef def, string title, string words, List<string> tips, bool reduced)
        {
            var go = new GameObject("Loader");
            LoaderScreen l = go.AddComponent<LoaderScreen>();
            l.Build(def, title, words, tips, reduced);
            return l;
        }

        private void Build(LoaderDef def, string title, string words, List<string> tips, bool reduced)
        {
            _def = def;
            _reduced = reduced;
            _tips = tips;
            _tip = tips.Count > 0 ? Random.Range(0, tips.Count) : 0; // a different tip each launch
            _shownAt = _tipAt = Time.unscaledTime;

            var settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = Resources.Load<ThemeStyleSheet>("UI/DefaultTheme");
            settings.scaleMode = PanelScaleMode.ConstantPixelSize; // laid out in screen pixels: every size below is a share of the screen
            settings.sortingOrder = 1000; // above the game's panel
            var doc = gameObject.AddComponent<UIDocument>();
            doc.panelSettings = settings;
            _root = doc.rootVisualElement;
            _root.style.position = Position.Absolute;
            _root.style.left = 0; _root.style.right = 0; _root.style.top = 0; _root.style.bottom = 0;
            _root.style.overflow = Overflow.Hidden;
            _root.style.backgroundColor = UiKit.C("loaderSky"); // the sky's top, under the picture while it loads
            _root.pickingMode = PickingMode.Position; // takes every tap while it is up

            _pano = Picture("loader_panorama");
            _pano.style.position = Position.Absolute;
            _root.Add(_pano);
            _smoke = Picture("loader_smoke");
            _smoke.style.position = Position.Absolute;
            _smoke.style.left = Length.Percent(SmokeLeft * 100f);
            _smoke.style.top = Length.Percent(SmokeTop * 100f);
            _smoke.style.width = Length.Percent(SmokeWidth * 100f);
            _smoke.style.transformOrigin = new TransformOrigin(Length.Percent(50), Length.Percent(100));
            _pano.Add(_smoke);
            _cart = Picture("loader_cart");
            _cart.style.position = Position.Absolute;
            _cart.style.translate = new Translate(Length.Percent(-50), 0);
            _root.Add(_cart);

            _title = Text(title, UiKit.Heading);
            _title.style.left = Length.Percent(6);
            _title.style.top = Length.Percent(4.5f);
            _root.Add(_title);
            // The tip's tag is a box with the words inside it, so the box grows with the wrapped lines.
            _tipBox = new VisualElement { pickingMode = PickingMode.Ignore };
            _tipBox.style.position = Position.Absolute;
            _tipBox.style.left = Length.Percent(6);
            _tipBox.style.top = Length.Percent(16.5f);
            _tipBox.style.maxWidth = Length.Percent(46);
            _tipBox.style.backgroundColor = UiKit.C("loaderTag");
            _tipBox.style.display = tips.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
            _tipLabel = Text(tips.Count > 0 ? tips[_tip] : "", UiKit.Body);
            _tipLabel.style.position = Position.Relative;
            _tipLabel.style.whiteSpace = WhiteSpace.Normal;
            _tipBox.Add(_tipLabel);
            _root.Add(_tipBox);
            _step = Text(words, UiKit.BodyBold);
            _step.style.backgroundColor = UiKit.C("loaderStep");
            _step.style.unityTextAlign = TextAnchor.MiddleCenter;
            _step.style.translate = new Translate(Length.Percent(-50), 0);
            _step.style.left = Length.Percent(50);
            _step.style.bottom = Length.Percent(1.1f);
            _root.Add(_step);

            _root.RegisterCallback<GeometryChangedEvent>(_ => Layout());
        }

        private static VisualElement Picture(string name)
        {
            var e = new VisualElement { pickingMode = PickingMode.Ignore };
            Texture2D t = Resources.Load<Texture2D>("Art/Loader/" + name);
            if (t != null)
            {
                e.style.backgroundImage = new StyleBackground(t);
                e.userData = (float)t.width / t.height;
            }
            return e;
        }

        private static Label Text(string text, Font font)
        {
            var l = new Label(text) { pickingMode = PickingMode.Ignore };
            UiKit.SetFont(l, font);
            l.style.position = Position.Absolute;
            l.style.color = Ink;
            l.style.marginLeft = l.style.marginRight = l.style.marginTop = l.style.marginBottom = 0;
            return l;
        }

        /// <summary>The panorama covers the screen (cropped, never stretched); the words are sized by the screen's height as Preview 45 has them.</summary>
        private void Layout()
        {
            float w = _root.resolvedStyle.width, h = _root.resolvedStyle.height;
            if (w <= 0f || h <= 0f) return;
            float pw = Mathf.Max(w, h * PanoAspect), ph = pw / PanoAspect;
            _pano.style.width = pw;
            _pano.style.height = ph;
            _pano.style.left = (w - pw) / 2f;
            _pano.style.top = (h - ph) / 2f;
            float smokeAspect = _smoke.userData is float sa ? sa : 1f;
            _smoke.style.height = pw * SmokeWidth / smokeAspect;
            float cartAspect = _cart.userData is float ca ? ca : 1f;
            _cart.style.width = pw * CartWidth;
            _cart.style.height = pw * CartWidth / cartAspect;
            _cart.style.top = (h - ph) / 2f + ph * CartTop;

            _title.style.fontSize = h * 0.10f;
            _tipLabel.style.fontSize = h * 0.03f;
            Pad(_tipBox, h * 0.01f, h * 0.02f, h * 0.016f);
            _step.style.fontSize = h * 0.032f;
            Pad(_step, h * 0.0035f, h * 0.032f, h * 0.05f);
            PlaceCart();
        }

        private static void Pad(VisualElement e, float v, float hz, float radius)
        {
            e.style.paddingTop = e.style.paddingBottom = v;
            e.style.paddingLeft = e.style.paddingRight = hz;
            e.style.borderTopLeftRadius = e.style.borderTopRightRadius = e.style.borderBottomLeftRadius = e.style.borderBottomRightRadius = radius;
        }

        /// <summary>The cart from the farm to the city along the road, kept on screen where the panorama is cropped.</summary>
        private void PlaceCart()
        {
            float w = _root.resolvedStyle.width, h = _root.resolvedStyle.height;
            if (w <= 0f) return;
            float pw = Mathf.Max(w, h * PanoAspect), x0 = (w - pw) / 2f, half = pw * CartWidth / 2f;
            float from = Mathf.Max(x0 + pw * CartFrom, half), to = Mathf.Min(x0 + pw * CartTo, w - half);
            _cart.style.left = Mathf.Lerp(from, to, _cartShown);
        }

        /// <summary>The tips once the Codex is read (the boot reads it after the loader is up).</summary>
        public void SetTips(List<string> tips)
        {
            _tips = tips;
            _tip = tips.Count > 0 ? Random.Range(0, tips.Count) : 0;
            _tipAt = Time.unscaledTime;
            _tipLabel.text = tips.Count > 0 ? tips[_tip] : "";
            _tipBox.style.display = tips.Count > 0 ? DisplayStyle.Flex : DisplayStyle.None;
        }

        public void Words(string words) { _step.text = words; _step.style.display = string.IsNullOrEmpty(words) ? DisplayStyle.None : DisplayStyle.Flex; }

        /// <summary>Seconds still to wait before the fade may start: the loader stays at least <see cref="LoaderDef.MinSeconds"/>.</summary>
        public float StillToShow { get { return Mathf.Max(0f, _def.MinSeconds - (Time.unscaledTime - _shownAt)); } }

        /// <summary>The end: the cart at the city, then the fade into the game.</summary>
        public void FadeOut()
        {
            Bar.Set(LoaderStep.Fade, 1f);
            Words("");
            if (_fadeFrom < 0f) _fadeFrom = Time.unscaledTime;
        }

        private void Update()
        {
            if (_root == null) return;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            // The cart glides to where the bar is (Preview 45's 0.22 s), never past it and never back: the bar only rises.
            _cartShown = Mathf.Lerp(_cartShown, Bar.Progress, 1f - Mathf.Exp(-dt / 0.08f));
            PlaceCart();
            Smoke(now);
            Tips(now);
            if (_fadeFrom >= 0f)
            {
                float k = Mathf.Clamp01((now - _fadeFrom) / Mathf.Max(0.01f, _def.FadeSeconds));
                _root.style.opacity = 1f - k;
                if (k >= 1f) { Gone = true; Destroy(gameObject); }
            }
        }

        /// <summary>One slow wisp: rises, drifts and fades over 7 s, then again. Held still with reduced motion.</summary>
        private void Smoke(float now)
        {
            if (_reduced) { _smoke.style.opacity = 0.85f; _smoke.style.translate = new Translate(0, 0); _smoke.style.scale = new Scale(Vector2.one); return; }
            float t = (now - _shownAt) % 7f / 7f, e = Mathf.SmoothStep(0f, 1f, t);
            float alpha = t < 0.25f ? Mathf.Lerp(0f, 0.9f, t / 0.25f) : t < 0.75f ? Mathf.Lerp(0.9f, 0.75f, (t - 0.25f) / 0.5f) : Mathf.Lerp(0.75f, 0f, (t - 0.75f) / 0.25f);
            _smoke.style.opacity = alpha;
            _smoke.style.translate = new Translate(Length.Percent(14f * e), Length.Percent(Mathf.Lerp(6f, -38f, e)));
            float s = Mathf.Lerp(0.85f, 1.15f, e);
            _smoke.style.scale = new Scale(new Vector2(s, s));
        }

        /// <summary>A new tip every <see cref="LoaderDef.TipSeconds"/>: a 0.35 s fade out, the next tip, a 0.35 s fade in; at once with reduced motion.</summary>
        private void Tips(float now)
        {
            if (_tips.Count < 2) return;
            if (_tipFade < 0f)
            {
                if (now - _tipAt < _def.TipSeconds) return;
                _tipAt = now;
                if (_reduced) { NextTip(); return; }
                _tipFade = now;
                _swapped = false;
            }
            float k = (now - _tipFade) / 0.35f;
            if (k >= 1f && !_swapped) { NextTip(); _swapped = true; }
            _tipBox.style.opacity = k < 1f ? 1f - k : Mathf.Clamp01(k - 1f);
            if (k >= 2f) _tipFade = -1f;
        }

        private void NextTip() { _tip = (_tip + 1) % _tips.Count; _tipLabel.text = _tips[_tip]; }
    }
}
